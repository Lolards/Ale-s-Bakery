using UnityEngine;
using UnityEngine.UI;

// Fondo de mantel que se desplaza lento. La textura se repite (Wrap Mode = Repeat)
// y solo se mueve la parte que se ve (uvRect), así que es casi gratis para el rendimiento.
[RequireComponent(typeof(RawImage))]
public class ScrollingBackground : MonoBehaviour
{
    [SerializeField] float tilePixels = 128f;                  // tamaño en pantalla de un cuadro del mantel
    [SerializeField] Vector2 speed = new Vector2(0.03f, 0.02f); // cuadros por segundo

    RawImage raw;
    RectTransform rt;

    void Awake()
    {
        raw = GetComponent<RawImage>();
        rt = (RectTransform)transform;
    }

    void Update()
    {
        Rect r = raw.uvRect;
        r.width = rt.rect.width / tilePixels;
        r.height = rt.rect.height / tilePixels;
        r.x = Mathf.Repeat(r.x + speed.x * Time.unscaledDeltaTime, 1f);
        r.y = Mathf.Repeat(r.y + speed.y * Time.unscaledDeltaTime, 1f);
        raw.uvRect = r;
    }
}
