using System.Collections;
using UnityEngine;

public class StationController : MonoBehaviour
{
    public static StationController Instance { get; private set; }

    [SerializeField] CakeBuilder cake;
    [SerializeField] Transform plate;      // el plato que viaja por la plataforma
    [SerializeField] Transform plateHome;  // punto de inicio (normalmente PlatePoint1)
    [SerializeField] float plateSpeed = 3f;

    StationZone currentZone;
    Transform plateTarget;
    bool plateAtTeleportSpot;

    bool PlateArrived => plateTarget == null || plate.position == plateTarget.position;

    // Mientras se empaqueta el pastel no se puede usar ninguna estación
    public bool IsPacking { get; private set; }

    void Awake() { Instance = this; }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        plateTarget = plateHome;
        plate.position = plateHome.position;
    }

    public void EnterZone(StationZone zone)
    {
        currentZone = zone;
        if (zone.platePoint == null) return;

        plateTarget = zone.platePoint;

        if (zone.teleportPlate || plateAtTeleportSpot)
            plate.position = zone.platePoint.position;

        plateAtTeleportSpot = zone.teleportPlate;
    }

    public void ExitZone(StationZone zone)
    {
        if (currentZone == zone) currentZone = null;
    }

    void Update()
    {
        if (plateTarget != null)
            plate.position = Vector3.MoveTowards(plate.position, plateTarget.position, plateSpeed * Time.deltaTime);
    }

    // La interfaz pregunta qué estación está activa (solo si el plato ya llegó)
    public bool TryGetActiveStation(out StationType type)
    {
        type = StationType.Layers;
        if (currentZone == null || !PlateArrived) return false;
        type = currentZone.type;
        return true;
    }

    // --- Acciones que llaman los botones ---

    public void AddLayer(int size) { cake.AddLayer(size, -1, true); }

    public void RemoveLastLayer()
    {
        if (cake.LayerCount > 0) AudioManager.Play(Sfx.Remove);
        cake.RemoveLastLayer();
    }

    public void SetPiece(int index) { cake.SetLastLayerPiece(index); }

    public void SetTopping(int index) { cake.SetTopping(index); }

    public void Deliver()
    {
        if (cake.LayerCount == 0 || IsPacking) return;
        GameObject customer = CustomerManager.Instance.CurrentCustomer;
        if (!CustomerManager.Instance.TryDeliver()) return; // no hay un cliente esperando

        if (cake.TryGetCakeBounds(out Bounds bounds)) StartCoroutine(PackAndHandOver(bounds, customer));
        else ResetAll();
    }

    // Se arma la caja alrededor del pastel, se cierra, y vuela a las manos del cliente
    IEnumerator PackAndHandOver(Bounds bounds, GameObject customer)
    {
        IsPacking = true;
        CakeBox box = CakeBox.Build(bounds);
        yield return box.Close();
        ResetAll();          // el pastel ya quedó dentro de la caja: se quita y el plato vuelve al inicio
        IsPacking = false;   // ya se puede empezar el siguiente pastel
        yield return box.FlyTo(customer);
    }

    // Vacía el pastel y regresa el plato al inicio
    public void ResetAll()
    {
        cake.ResetCake();
        plateTarget = plateHome;
        plate.position = plateHome.position;
        plateAtTeleportSpot = false;
    }
}