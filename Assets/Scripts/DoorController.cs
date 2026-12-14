using UnityEngine;

// Puerta de la tienda (Door2.fbx: Frame + BigDoor + SmallDoor).
// - Las hojas giran sobre su bisagra cuando un cliente se acerca, y suena la campanita.
// - El BoxCollider de la puerta se ajusta al tamaño del modelo: el jugador no puede salir por ahí
//   (los clientes no usan física, así que pasan igual cuando la puerta está abierta).
// Las bisagras se calculan con el tamaño de cada hoja, así funciona aunque el pivote del FBX esté en el centro.
public class DoorController : MonoBehaviour
{
    public static DoorController Instance { get; private set; }

    [SerializeField] Transform insideHint;           // algo dentro de la tienda (el mostrador): indica hacia dónde abre
    [SerializeField] float openAngle = 95f;
    [SerializeField] float openRadius = 2.3f;        // distancia a la que un cliente abre la puerta
    [SerializeField] float openSpeed = 4f;

    Transform[] hinges;
    float[] signs;
    Quaternion[] closedRotations;
    float amount;                 // 0 = cerrada, 1 = abierta
    bool wasOpen;

    Vector3 center;               // centro del hueco de la puerta, a nivel del piso
    Vector3 inward;               // dirección hacia dentro de la tienda

    void Awake()
    {
        Instance = this;
        Setup();
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Setup()
    {
        // Todo se mide en el espacio LOCAL de la puerta: así funciona aunque la puerta esté girada
        Renderer[] all = GetComponentsInChildren<Renderer>();
        var leaves = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in all)
            if (r.name.Contains("Door") && r.transform != transform) leaves.Add(r);   // BigDoor, SmallDoor
        if (all.Length == 0) return;

        Bounds whole = LocalBounds(all[0]);
        foreach (Renderer r in all) whole.Encapsulate(LocalBounds(r));
        Bounds leavesBounds = leaves.Count > 0 ? LocalBounds(leaves[0]) : whole;
        foreach (Renderer r in leaves) leavesBounds.Encapsulate(LocalBounds(r));

        // La puerta es ancha en un eje local (el de la pared) y delgada en el otro
        Vector3 acrossL = leavesBounds.size.x >= leavesBounds.size.z ? Vector3.right : Vector3.forward;
        Vector3 normalL = Vector3.Cross(Vector3.up, acrossL);
        if (insideHint != null && Vector3.Dot(transform.InverseTransformPoint(insideHint.position) - leavesBounds.center, normalL) < 0f)
            normalL = -normalL;
        inward = Flat(transform.TransformDirection(normalL));

        Vector3 c = transform.TransformPoint(leavesBounds.center);
        center = new Vector3(c.x, transform.position.y, c.z);

        hinges = new Transform[leaves.Count];
        signs = new float[leaves.Count];
        closedRotations = new Quaternion[leaves.Count];
        for (int i = 0; i < leaves.Count; i++)
        {
            Bounds b = LocalBounds(leaves[i]);
            // La bisagra va en el borde de la hoja más alejado del centro de la puerta
            float side = Vector3.Dot(b.center - leavesBounds.center, acrossL) >= 0f ? 1f : -1f;
            Vector3 hingeL = b.center + acrossL * side * Vector3.Dot(b.extents, Abs(acrossL));
            Vector3 hingePos = transform.TransformPoint(hingeL);

            GameObject h = new GameObject(leaves[i].name + "_Bisagra");
            h.transform.SetPositionAndRotation(hingePos, transform.rotation);
            h.transform.SetParent(leaves[i].transform.parent, true);
            leaves[i].transform.SetParent(h.transform, true);   // la hoja cuelga de la bisagra

            // Sentido de giro: el que lleva la hoja hacia dentro de la tienda
            Vector3 arm = Flat(transform.TransformPoint(b.center) - hingePos);
            signs[i] = Vector3.Dot(Quaternion.AngleAxis(90f, transform.up) * arm, inward) >= 0f ? 1f : -1f;
            hinges[i] = h.transform;
            closedRotations[i] = h.transform.rotation;
        }

        // Collider que tapa todo el hueco (las coordenadas locales ya son las del BoxCollider)
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) box = gameObject.AddComponent<BoxCollider>();
        box.center = whole.center;
        box.size = whole.size;
    }

    // Caja de la malla de una pieza, medida en el espacio local de la puerta
    Bounds LocalBounds(Renderer r)
    {
        MeshFilter mf = r.GetComponent<MeshFilter>();
        Bounds m = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.zero);
        Bounds result = new Bounds(transform.InverseTransformPoint(r.transform.TransformPoint(m.center)), Vector3.zero);
        for (int k = 0; k < 8; k++)
        {
            Vector3 corner = m.center + Vector3.Scale(m.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
            result.Encapsulate(transform.InverseTransformPoint(r.transform.TransformPoint(corner)));
        }
        return result;
    }

    static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }

    // Puntos de paso para los clientes: delante (afuera) y detrás (adentro) de la puerta
    public Vector3 OutsidePoint(float distance) { return center - inward * distance; }
    public Vector3 InsidePoint(float distance) { return center + inward * distance; }

    void Update()
    {
        if (hinges == null) return;

        bool open = false;
        foreach (CustomerWalker c in CustomerWalker.All)
        {
            Vector3 d = c.transform.position - center;
            d.y = 0f;
            if (d.magnitude < openRadius) { open = true; break; }
        }
        if (open && !wasOpen) AudioManager.Play(Sfx.DoorBell);
        wasOpen = open;

        amount = Mathf.MoveTowards(amount, open ? 1f : 0f, openSpeed * Time.deltaTime);
        float eased = Mathf.SmoothStep(0f, 1f, amount);
        for (int i = 0; i < hinges.Length; i++)
            hinges[i].rotation = Quaternion.AngleAxis(signs[i] * openAngle * eased, transform.up) * closedRotations[i];
    }
}
