using UnityEngine;

// Guía de estaciones en el mundo 3D:
//   - Un aro en el piso de cada estación; el de la estación donde está el jugador se ilumina.
//   - Una flecha que rebota sobre la estación a la que hay que ir (en el tutorial y en modo Fácil).
// También decide cuál es la siguiente estación comparando el pastel con el pedido (lo usa el tutorial).
public class StationGuide : MonoBehaviour
{
    public static StationGuide Instance { get; private set; }

    public bool ShowArrow { get; set; }   // el tutorial la enciende

    StationZone[] zones;
    SpriteRenderer[] rings;
    Vector3[] baseScales;   // escala de cada aro según el tamaño de su estación
    Transform arrow;
    Transform player;
    float floorY;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        player = p != null ? p.transform : null;
        floorY = player != null ? player.position.y : 0f;

        zones = FindObjectsByType<StationZone>(FindObjectsSortMode.None);
        rings = new SpriteRenderer[zones.Length];
        baseScales = new Vector3[zones.Length];
        Sprite ringSprite = Resources.Load<Sprite>("Fx/ring");
        for (int i = 0; i < zones.Length; i++)
        {
            Bounds b = zones[i].GetComponent<BoxCollider>().bounds;
            GameObject r = new GameObject("Aro " + zones[i].name);
            r.transform.SetParent(transform, false);
            r.transform.position = new Vector3(b.center.x, floorY + 0.03f, b.center.z);
            r.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // acostado en el piso
            SpriteRenderer sr = r.AddComponent<SpriteRenderer>();
            sr.sprite = ringSprite;
            float size = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * 0.9f, 0.8f, 2.5f);
            if (ringSprite != null) r.transform.localScale = Vector3.one * size / ringSprite.bounds.size.x;
            rings[i] = sr;
            baseScales[i] = r.transform.localScale;
        }

        Sprite arrowSprite = Resources.Load<Sprite>("Fx/arrow");
        if (arrowSprite != null)
        {
            GameObject a = new GameObject("FlechaGuia");
            a.transform.SetParent(transform, false);
            SpriteRenderer sr = a.AddComponent<SpriteRenderer>();
            sr.sprite = arrowSprite;
            sr.sortingOrder = 5;
            a.transform.localScale = Vector3.one * 0.7f / arrowSprite.bounds.size.y;
            arrow = a.transform;
            a.SetActive(false);
        }
    }

    void Update()
    {
        if (zones == null) return;
        UITheme th = UITheme.Current;
        Color active = th != null ? th.caramel : Color.yellow;
        Color idle = th != null ? th.flour : Color.white;
        idle.a = 0.35f;

        StationZone target = null;
        if ((ShowArrow || GameSettings.Mode == GameMode.Easy) && TryGetNext(out StationType next, out _))
            target = FindZone(next);

        for (int i = 0; i < zones.Length; i++)
        {
            bool inside = player != null && IsInside(zones[i], player.position);
            float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.04f;
            rings[i].color = inside ? active : (zones[i] == target ? Color.Lerp(idle, active, 0.5f) : idle);
            rings[i].transform.localScale = baseScales[i] * (inside ? pulse : 1f);
        }

        if (arrow != null)
        {
            bool show = target != null && !(player != null && IsInside(target, player.position));
            arrow.gameObject.SetActive(show);
            if (show)
            {
                Bounds b = target.GetComponent<BoxCollider>().bounds;
                float bounce = Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.35f;
                arrow.position = new Vector3(b.center.x, floorY + 2.6f + bounce, b.center.z);
                if (Camera.main != null) arrow.rotation = Camera.main.transform.rotation;   // de frente a la cámara
            }
        }
    }

    static bool IsInside(StationZone zone, Vector3 pos)
    {
        Bounds b = zone.GetComponent<BoxCollider>().bounds;
        return pos.x >= b.min.x && pos.x <= b.max.x && pos.z >= b.min.z && pos.z <= b.max.z;
    }

    StationZone FindZone(StationType type)
    {
        foreach (StationZone z in zones) if (z.type == type) return z;
        return null;
    }

    // --- ¿A qué estación hay que ir? ---
    // Recorre las capas del pedido de abajo hacia arriba. El sabor solo se le puede cambiar a la última
    // capa, así que si una capa de abajo está mal, hay que quitar las de arriba.
    public static bool TryGetNext(out StationType type, out string hint)
    {
        type = StationType.Layers;
        hint = "";
        CustomerManager cm = CustomerManager.Instance;
        if (cm == null || !cm.OrderActive || cm.CurrentOrder == null) return false;

        OrderData order = cm.CurrentOrder;
        CakeBuilder cake = cm.Cake;
        string size = cake.GetSet(order.size).name.ToLower();

        if (cake.LayerCount > 0 && cake.LockedSize != order.size)
        {
            hint = "Ese no es el tamaño del pedido: en la <b>estación 1</b> quita las capas";
            return true;
        }

        for (int i = 0; i < order.pieces.Count; i++)
        {
            if (i >= cake.LayerCount)
            {
                hint = i == 0
                    ? "Ve a la <b>estación 1</b> y pon una capa <b>" + size + "</b>"
                    : "Vuelve a la <b>estación 1</b> y agrega la capa " + (i + 1);
                return true;
            }
            if (cake.Layers[i].pieceIndex != order.pieces[i])
            {
                if (i == cake.LayerCount - 1)
                {
                    type = StationType.Colors;
                    hint = "Ve a la <b>estación 2</b> y elige el sabor de la capa " + (i + 1) + " (míralo en el ticket)";
                }
                else
                    hint = "La capa " + (i + 1) + " tiene otro sabor: en la <b>estación 1</b> quita las de arriba";
                return true;
            }
        }

        if (cake.LayerCount > order.pieces.Count)
        {
            hint = "Sobran capas: quítalas en la <b>estación 1</b>";
            return true;
        }

        if (cake.ToppingIndex != order.topping)
        {
            type = StationType.Topping;
            hint = order.topping < 0
                ? "Este pedido no lleva topping: quítalo en la <b>estación 3</b>"
                : "Ve a la <b>estación 3</b> y ponle el topping del ticket";
            return true;
        }

        type = StationType.Deliver;
        hint = "¡Quedó igual al pedido! Llévalo a la <b>entrega</b> y pulsa Entregar";
        return true;
    }
}
