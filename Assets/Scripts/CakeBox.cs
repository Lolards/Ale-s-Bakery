using System.Collections;
using UnityEngine;

// Caja de pastelería armada con cubos y esferas (sin modelos externos), con los colores del tema:
// caja crema, tapa rosa claro, listón de fresa y moño.
//   1. Las paredes suben alrededor del pastel   2. Cae la tapa   3. Aparecen listón y moño
//   4. Vuela en arco a las manos del cliente y se queda pegada a él (se va con él)
public class CakeBox : MonoBehaviour
{
    Transform body;     // paredes y fondo (crecen desde abajo)
    Transform lid;      // tapa (cae desde arriba)
    Transform ribbon;   // listón y moño (aparecen con un "pop")
    float height, side;

    static Mesh cube, sphere;

    // Arma la caja alrededor del pastel (bounds = caja del pastel en el mundo)
    public static CakeBox Build(Bounds cake)
    {
        if (cube == null) cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        if (sphere == null) sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

        UITheme th = UITheme.Current;
        Color boxColor = th != null ? th.cream : new Color(1f, 0.9f, 0.75f);
        Color lidColor = th != null ? th.strawberryLight : new Color(1f, 0.75f, 0.8f);
        Color ribbonColor = th != null ? th.strawberry : new Color(0.9f, 0.4f, 0.5f);

        GameObject root = new GameObject("CajaPastel");
        root.transform.position = new Vector3(cake.center.x, cake.min.y, cake.center.z);
        CakeBox box = root.AddComponent<CakeBox>();

        float s = Mathf.Max(cake.size.x, cake.size.z) * 1.15f;   // un poco más grande que el pastel
        float h = cake.size.y * 1.08f;
        float wall = s * 0.04f;
        box.side = s;
        box.height = h;

        Material boxMat = NewMaterial(boxColor);
        Material lidMat = NewMaterial(lidColor);
        Material ribbonMat = NewMaterial(ribbonColor);

        // Cuerpo: fondo y 4 paredes. El pivote está abajo, así al escalar en Y "crece" hacia arriba
        box.body = new GameObject("Cuerpo").transform;
        box.body.SetParent(root.transform, false);
        Part(box.body, cube, boxMat, new Vector3(0, wall / 2, 0), new Vector3(s, wall, s));
        Part(box.body, cube, boxMat, new Vector3(0, h / 2, s / 2 - wall / 2), new Vector3(s, h, wall));
        Part(box.body, cube, boxMat, new Vector3(0, h / 2, -s / 2 + wall / 2), new Vector3(s, h, wall));
        Part(box.body, cube, boxMat, new Vector3(s / 2 - wall / 2, h / 2, 0), new Vector3(wall, h, s));
        Part(box.body, cube, boxMat, new Vector3(-s / 2 + wall / 2, h / 2, 0), new Vector3(wall, h, s));

        // Tapa: un poco más ancha que la caja
        box.lid = new GameObject("Tapa").transform;
        box.lid.SetParent(root.transform, false);
        box.lid.localPosition = new Vector3(0, h, 0);
        Part(box.lid, cube, lidMat, new Vector3(0, wall, 0), new Vector3(s * 1.06f, wall * 2f, s * 1.06f));

        // Listón: dos tiras que rodean la caja (encima y bajando por los lados) y un moño
        box.ribbon = new GameObject("Liston").transform;
        box.ribbon.SetParent(root.transform, false);
        float r = s * 0.12f;                // ancho del listón
        float t = wall * 0.6f;              // grosor
        float top = h + wall * 2f + t / 2;
        Part(box.ribbon, cube, ribbonMat, new Vector3(0, top, 0), new Vector3(s * 1.08f, t, r));
        Part(box.ribbon, cube, ribbonMat, new Vector3(0, top, 0), new Vector3(r, t, s * 1.08f));
        foreach (float sign in new[] { -1f, 1f })
        {
            Part(box.ribbon, cube, ribbonMat, new Vector3(sign * s * 0.54f, h / 2 + wall, 0), new Vector3(t, h + wall * 2f, r));
            Part(box.ribbon, cube, ribbonMat, new Vector3(0, h / 2 + wall, sign * s * 0.54f), new Vector3(r, h + wall * 2f, t));
        }
        float bow = s * 0.16f;
        Part(box.ribbon, sphere, ribbonMat, new Vector3(-bow * 0.7f, top + bow * 0.3f, 0), new Vector3(bow * 1.4f, bow * 0.7f, bow * 0.9f));
        Part(box.ribbon, sphere, ribbonMat, new Vector3(bow * 0.7f, top + bow * 0.3f, 0), new Vector3(bow * 1.4f, bow * 0.7f, bow * 0.9f));
        Part(box.ribbon, sphere, ribbonMat, new Vector3(0, top + bow * 0.3f, 0), Vector3.one * bow * 0.6f);

        // Estado inicial: sin paredes, tapa arriba fuera de vista, sin listón
        box.body.localScale = new Vector3(1f, 0.01f, 1f);
        box.lid.gameObject.SetActive(false);
        box.ribbon.localScale = Vector3.zero;
        return box;
    }

    static Material NewMaterial(Color c)
    {
        // "Standard" es el shader del proyecto (Built-in), así que viene incluido en el juego compilado
        Material m = new Material(Shader.Find("Standard")) { color = c };
        m.SetFloat("_Glossiness", 0.25f);
        return m;
    }

    // Una pieza sin collider (no debe estorbar al jugador)
    static void Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 size)
    {
        GameObject go = new GameObject("Pieza");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // --- Animaciones ---

    public IEnumerator Close()
    {
        // 1. Suben las paredes
        yield return Animate(0.35f, k => body.localScale = new Vector3(1f, Mathf.Max(0.01f, Back(k)), 1f));

        // 2. Cae la tapa desde arriba
        lid.gameObject.SetActive(true);
        Vector3 closed = lid.localPosition;
        Vector3 open = closed + Vector3.up * height * 0.8f;
        yield return Animate(0.25f, k => lid.localPosition = Vector3.LerpUnclamped(open, closed, k * k));
        AudioManager.Play(Sfx.Piece);
        yield return Animate(0.12f, k => lid.localScale = new Vector3(1f + 0.08f * Mathf.Sin(k * Mathf.PI), 1f - 0.15f * Mathf.Sin(k * Mathf.PI), 1f + 0.08f * Mathf.Sin(k * Mathf.PI)));

        // 3. Listón y moño
        AudioManager.Play(Sfx.Topping);
        yield return Animate(0.25f, k => ribbon.localScale = Vector3.one * Back(k));
    }

    // Vuela en arco hasta las manos del cliente y se queda pegada a él (y el cliente levanta los brazos)
    public IEnumerator FlyTo(GameObject customer)
    {
        if (customer == null) { Destroy(gameObject); yield break; }

        // Empieza a levantar los brazos mientras la caja va en el aire
        if (customer.GetComponent<CarryPose>() == null) customer.AddComponent<CarryPose>();

        // Tamaño: un poco más ancha que los hombros. Si el modelo no tiene esos huesos, se usa su altura
        Bounds cb = BoundsOf(customer);
        bool hasArms = CarryPose.TryGetShoulders(customer, out Vector3 shoulders, out float shoulderWidth);
        float targetWidth = hasArms ? shoulderWidth * 1.5f : cb.size.y * 0.35f;
        float targetScale = Mathf.Min(1f, targetWidth / Mathf.Max(0.01f, side));

        Vector3 from = transform.position;
        Vector3 startScale = transform.localScale;
        Quaternion startRot = transform.rotation;
        AudioManager.Play(Sfx.Whoosh);

        yield return Animate(0.5f, k =>
        {
            if (customer == null) return;
            Vector3 hands = HandsPoint(customer, cb, targetScale);
            Vector3 p = Vector3.Lerp(from, hands, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 0.8f;   // arco
            transform.position = p;
            transform.localScale = Vector3.Lerp(startScale, Vector3.one * targetScale, k);
            transform.rotation = Quaternion.Slerp(startRot, customer.transform.rotation, k);
        });

        if (customer == null) { Destroy(gameObject); yield break; }
        transform.position = HandsPoint(customer, cb, targetScale);
        transform.SetParent(customer.transform, true);   // ahora se mueve con el cliente
        AudioManager.Play(Sfx.Piece);
    }

    // Dónde queda la caja: delante del pecho, con la parte de arriba a la altura de los hombros
    // (con los brazos al frente, las manos quedan sobre la caja). El pivote de la caja está abajo.
    Vector3 HandsPoint(GameObject customer, Bounds cb, float scale)
    {
        Transform c = customer.transform;
        float boxHeight = (height + side * 0.25f) * scale;   // con tapa y moño
        float forward = side * scale * 0.5f + cb.extents.z * 0.35f;
        float shouldersY = CarryPose.TryGetShoulders(customer, out Vector3 s, out _)
            ? s.y
            : Mathf.Lerp(cb.min.y, cb.max.y, 0.45f);
        Vector3 basePos = c.position + c.forward * forward;
        basePos.y = shouldersY - boxHeight * 0.85f;
        return basePos;
    }

    static Bounds BoundsOf(GameObject go)
    {
        Bounds b = new Bounds(go.transform.position + Vector3.up, Vector3.one);
        bool any = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is SpriteRenderer || r.GetComponentInParent<CakeBox>() != null) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static IEnumerator Animate(float time, System.Action<float> step)
    {
        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / time);
            step(t);
            yield return null;
        }
    }

    static float Back(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }

    void OnDestroy()
    {
        // Los materiales se crearon desde código: se liberan con la caja
        foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
            if (r.sharedMaterial != null) Destroy(r.sharedMaterial);
    }
}
