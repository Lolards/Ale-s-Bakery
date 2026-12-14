using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Se pone en un panel, botón o texto y le aplica el estilo del UITheme según su papel.
// Funciona también en el editor (ExecuteAlways) para ver el resultado sin dar Play.
[ExecuteAlways]
[DisallowMultipleComponent]
public class ThemedElement : MonoBehaviour
{
    public enum Kind
    {
        Panel,            // marco de galleta
        PanelDark,        // caja de chocolate (HUD)
        Overlay,          // velo de pantalla completa detrás de un menú
        ButtonPrimary,    // panecillo de fresa (acción principal)
        ButtonSecondary,  // panecillo de crema
        Text,             // texto chocolate sobre fondo claro
        TextOnDark,       // texto harina sobre fondo oscuro
        Title,            // título grande
        BarBack,          // fondo de una barra
        BarFill,          // relleno de una barra (Image Filled)
        Tablecloth,       // fondo de mantel que se repite
        Ticket,           // ticket de pedido de papel
    }

    public Kind kind;

    void OnEnable() { Apply(); }

#if UNITY_EDITOR
    // Al cambiar "kind" en el Inspector se vuelve a aplicar (un frame después, como pide Unity)
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
    }
#endif

    public void Apply()
    {
        UITheme th = UITheme.Current;
        if (th == null) return;

        Image img = GetComponent<Image>();
        TMP_Text txt = GetComponent<TMP_Text>();

        switch (kind)
        {
            case Kind.Panel:
                SetImage(img, th.panelSprite, Image.Type.Sliced, th.panelPixelsPerUnit, Color.white);
                ThemeChildTexts(th, th.chocolate);
                break;
            case Kind.PanelDark:
                SetImage(img, th.panelPlainSprite, Image.Type.Sliced, th.plainPixelsPerUnit, WithAlpha(th.chocolate, 0.92f));
                ThemeChildTexts(th, th.flour);
                break;
            case Kind.Overlay:
                // Color liso sin sprite: un sprite con esquinas redondeadas, estirado a toda la pantalla,
                // dejaría las esquinas sin oscurecer
                if (img != null) img.sprite = null;
                SetImage(img, null, Image.Type.Simple, 1f, th.overlay);
                break;
            case Kind.ButtonPrimary:
                SetImage(img, th.buttonSprite, Image.Type.Sliced, th.buttonPixelsPerUnit, th.strawberry);
                SetButtonColors(th);
                ThemeChildTexts(th, th.flour);
                break;
            case Kind.ButtonSecondary:
                SetImage(img, th.buttonSprite, Image.Type.Sliced, th.buttonPixelsPerUnit, th.cream);
                SetButtonColors(th);
                ThemeChildTexts(th, th.chocolate);
                break;
            case Kind.Text:
                SetText(txt, th, th.chocolate);
                break;
            case Kind.TextOnDark:
                SetText(txt, th, th.flour);
                break;
            case Kind.Title:
                SetText(txt, th, th.chocolate);
                break;
            case Kind.BarBack:
                SetImage(img, th.barSprite, Image.Type.Sliced, th.barPixelsPerUnit, WithAlpha(th.crust, 0.6f));
                break;
            case Kind.BarFill:
                // Conserva el tipo Filled (la barra de tiempo usa fillAmount)
                SetImage(img, th.barSprite, img != null ? img.type : Image.Type.Filled, th.barPixelsPerUnit, th.mint);
                break;
            case Kind.Ticket:
                // Tiled: la franja, la línea punteada y el zigzag se repiten en vez de estirarse
                SetImage(img, th.ticketSprite, Image.Type.Tiled, th.ticketPixelsPerUnit, Color.white);
                ThemeChildTexts(th, th.chocolate);
                break;
            case Kind.Tablecloth:
                SetImage(img, th.tableclothSprite, Image.Type.Tiled, 1f, Color.white);
                break;
        }
    }

    static void SetImage(Image img, Sprite sprite, Image.Type type, float pixelsPerUnit, Color color)
    {
        if (img == null) return;
        if (sprite != null) img.sprite = sprite;
        img.type = type;
        img.pixelsPerUnitMultiplier = pixelsPerUnit;
        img.color = color;
    }

    static void SetText(TMP_Text txt, UITheme th, Color color)
    {
        if (txt == null) return;
        if (th.font != null) txt.font = th.font;   // hasta que exista el Font Asset, deja la fuente actual
        txt.color = color;
    }

    // Textos hijos que no tienen su propio estilo (por ejemplo, la etiqueta de un botón).
    // Se salta los que están dentro de otro ThemedElement: ese elemento ya pinta sus textos.
    void ThemeChildTexts(UITheme th, Color color)
    {
        foreach (TMP_Text t in GetComponentsInChildren<TMP_Text>(true))
            if (t.gameObject != gameObject && ClosestThemed(t.transform) == this)
                SetText(t, th, color);
    }

    // El ThemedElement más cercano hacia arriba (sin contar al propio texto si no tiene uno)
    static ThemedElement ClosestThemed(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            ThemedElement e = p.GetComponent<ThemedElement>();
            if (e != null) return e;
        }
        return null;
    }

    void SetButtonColors(UITheme th)
    {
        Button b = GetComponent<Button>();
        if (b == null) return;
        // El ColorBlock multiplica el color de la Image: blanco = sin cambio
        ColorBlock c = b.colors;
        c.normalColor = Color.white;
        c.highlightedColor = new Color(1f, 0.93f, 0.85f);   // un poco más tostado al pasar el ratón
        c.selectedColor = new Color(1f, 0.85f, 0.55f);      // dorado: se nota qué botón tiene el foco del teclado
        c.pressedColor = new Color(0.85f, 0.78f, 0.72f);
        c.disabledColor = new Color(0.8f, 0.78f, 0.75f, 0.7f);
        c.fadeDuration = 0.08f;
        b.colors = c;
    }

    static Color WithAlpha(Color c, float a) { c.a = a; return c; }
}
