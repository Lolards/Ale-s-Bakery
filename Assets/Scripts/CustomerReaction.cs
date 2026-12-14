using UnityEngine;

// Reacción del cliente al recibir (o no) su pastel:
//   un globo con carita sobre la cabeza que mira a la cámara, y partículas según las estrellas.
//   3★ confeti + estrellas · 2★ estrellitas · 1★ solo el globo · 0 (se acabó el tiempo) humo de enojo
// Los sprites están en Resources/Reactions, así no hay que asignarlos en el Inspector.
public class CustomerReaction : MonoBehaviour
{
    const float BubbleSize = 0.9f;   // tamaño del globo en unidades del mundo
    const float CrownSize = 0.6f;

    Transform bubble;
    float bubbleSize = BubbleSize;
    float age;
    float headHeight;

    public static void Show(GameObject customer, int stars)
    {
        CustomerReaction r = customer.GetComponent<CustomerReaction>();
        if (r == null) r = customer.AddComponent<CustomerReaction>();
        r.Play(stars);
    }

    // Cliente VIP: corona dorada sobre la cabeza mientras espera su pedido
    public static void ShowVip(GameObject customer)
    {
        CustomerReaction r = customer.GetComponent<CustomerReaction>();
        if (r == null) r = customer.AddComponent<CustomerReaction>();
        r.MeasureHead();
        r.SetBubble(Resources.Load<Sprite>("Fx/crown"), CrownSize);
    }

    void MeasureHead()
    {
        // Altura de la cabeza: la parte más alta del modelo
        // (sin contar la corona ni los globos, que son SpriteRenderer)
        float top = transform.position.y + 1.8f;
        bool any = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is SpriteRenderer) continue;
            top = any ? Mathf.Max(top, r.bounds.max.y) : r.bounds.max.y;
            any = true;
        }
        headHeight = top - transform.position.y + 0.15f;
    }

    void SetBubble(Sprite sprite, float size)
    {
        if (sprite == null) return;
        if (bubble != null) Destroy(bubble.gameObject);
        GameObject go = new GameObject("Reaccion");
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 10;
        bubble = go.transform;
        bubbleSize = size;
        age = 0f;
    }

    void Play(int stars)
    {
        MeasureHead();
        string face = stars >= 3 ? "react_love" : stars == 2 ? "react_happy" : stars == 1 ? "react_meh" : "react_angry";
        SetBubble(Resources.Load<Sprite>("Reactions/" + face), BubbleSize);

        Vector3 head = transform.position + Vector3.up * headHeight;
        if (stars >= 3)
        {
            Burst(head, null, 45, Palette(), 0.07f, 0.14f, 3.5f, 0.8f, true);     // confeti de colores
            Burst(head, StarTexture(), 10, Gold(), 0.15f, 0.25f, 2.5f, 0.3f, false);
        }
        else if (stars == 2)
            Burst(head, StarTexture(), 14, Gold(), 0.12f, 0.22f, 2.2f, 0.3f, false);
        else if (stars <= 0)
            Burst(head, Resources.Load<Texture2D>("Reactions/puff"), 12, Smoke(), 0.25f, 0.45f, 1.2f, -0.15f, false);
    }

    void LateUpdate()
    {
        if (bubble == null) return;
        age += Time.deltaTime;

        // Aparece con un rebote y luego flota un poco
        float k = Mathf.Clamp01(age / 0.35f);
        float pop = 1f + 2.70158f * Mathf.Pow(k - 1f, 3) + 1.70158f * Mathf.Pow(k - 1f, 2);
        float size = bubbleSize * pop;
        Vector3 s = transform.lossyScale;   // compensa la escala del cliente
        float spriteUnits = bubble.GetComponent<SpriteRenderer>().sprite.bounds.size.y;
        bubble.localScale = new Vector3(size / spriteUnits / s.x, size / spriteUnits / s.y, size / spriteUnits / s.z);

        bubble.position = transform.position + Vector3.up * (headHeight + bubbleSize * 0.5f + Mathf.Sin(age * 3f) * 0.05f);
        if (Camera.main != null) bubble.rotation = Camera.main.transform.rotation;   // siempre de frente a la cámara
    }

    // --- Partículas creadas desde código ---

    static void Burst(Vector3 pos, Texture texture, int count, Gradient colors, float minSize, float maxSize,
                      float speed, float gravity, bool spin)
    {
        GameObject go = new GameObject("ParticulasReaccion");
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(-90f, 0f, 0f));   // el cono apunta hacia arriba
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // se configura antes de reproducir

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;    // se borra solo al terminar
        main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.1f;

        // Se desvanecen al final
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = fade;

        if (spin)
        {
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        }

        // Sprites/Default viene incluido siempre en el juego compilado
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default"));
        if (texture != null) renderer.material.mainTexture = texture;

        ps.Play();
    }

    static Texture StarTexture()
    {
        UITheme th = UITheme.Current;
        return th != null && th.starSprite != null ? th.starSprite.texture : null;
    }

    static Gradient Palette()
    {
        UITheme th = UITheme.Current;
        Color[] c = th != null
            ? new[] { th.strawberry, th.mint, th.blueberry, th.caramel, th.strawberryLight }
            : new[] { Color.red, Color.green, Color.blue, Color.yellow, Color.magenta };
        return Fixed(c);
    }

    static Gradient Gold()
    {
        UITheme th = UITheme.Current;
        return Fixed(th != null ? new[] { th.caramel, th.flour } : new[] { Color.yellow, Color.white });
    }

    static Gradient Smoke()
    {
        return Fixed(new[] { new Color(0.55f, 0.55f, 0.55f, 0.8f), new Color(0.4f, 0.4f, 0.4f, 0.8f) });
    }

    // Degradado "a saltos": RandomColor elige uno de estos colores exactos, sin mezclarlos
    static Gradient Fixed(Color[] colors)
    {
        Gradient g = new Gradient { mode = GradientMode.Fixed };
        var keys = new GradientColorKey[colors.Length];
        for (int i = 0; i < colors.Length; i++) keys[i] = new GradientColorKey(colors[i], (i + 1f) / colors.Length);
        g.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }
}
