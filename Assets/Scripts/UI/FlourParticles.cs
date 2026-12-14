using UnityEngine;
using UnityEngine.UI;

// Harina y azúcar flotando en el menú. Un ParticleSystem no se dibuja dentro de un Canvas Overlay,
// así que son unas cuantas Images pequeñas que caen despacio y se reciclan al salir por abajo.
[RequireComponent(typeof(RectTransform))]
public class FlourParticles : MonoBehaviour
{
    [SerializeField] Sprite dot;
    [SerializeField] int count = 40;
    [SerializeField] Vector2 sizeRange = new Vector2(6f, 16f);
    [SerializeField] Vector2 alphaRange = new Vector2(0.25f, 0.6f);
    [SerializeField] Vector2 fallSpeed = new Vector2(15f, 40f);   // píxeles por segundo

    RectTransform area;
    RectTransform[] flakes;
    float[] speeds, sway, swaySpeed, phase, baseX;

    void Start()
    {
        area = (RectTransform)transform;
        flakes = new RectTransform[count];
        speeds = new float[count]; sway = new float[count]; swaySpeed = new float[count];
        phase = new float[count]; baseX = new float[count];

        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject("Flake", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            Image img = go.AddComponent<Image>();
            img.sprite = dot;
            img.raycastTarget = false;   // que no bloquee clics
            img.color = new Color(1f, 1f, 1f, Random.Range(alphaRange.x, alphaRange.y));
            flakes[i] = (RectTransform)go.transform;
            flakes[i].sizeDelta = Vector2.one * Random.Range(sizeRange.x, sizeRange.y);
            Respawn(i, Random.Range(0f, 1f));
        }
    }

    // Coloca un copo arriba (o a una altura al azar al empezar)
    void Respawn(int i, float height01)
    {
        Rect r = area.rect;
        baseX[i] = Random.Range(r.xMin, r.xMax);
        speeds[i] = Random.Range(fallSpeed.x, fallSpeed.y);
        sway[i] = Random.Range(10f, 25f);
        swaySpeed[i] = Random.Range(0.3f, 0.8f);
        phase[i] = Random.Range(0f, 10f);
        flakes[i].anchoredPosition = new Vector2(baseX[i], Mathf.Lerp(r.yMax, r.yMin, height01));
    }

    void Update()
    {
        if (flakes == null) return;
        float time = Time.unscaledTime;
        float bottom = area.rect.yMin - 20f;
        for (int i = 0; i < flakes.Length; i++)
        {
            Vector2 p = flakes[i].anchoredPosition;
            p.y -= speeds[i] * Time.unscaledDeltaTime;
            p.x = baseX[i] + Mathf.Sin((time + phase[i]) * swaySpeed[i] * Mathf.PI * 2f) * sway[i];
            flakes[i].anchoredPosition = p;
            if (p.y < bottom) Respawn(i, 0f);
        }
    }
}
