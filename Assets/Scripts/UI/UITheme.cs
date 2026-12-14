using UnityEngine;
using TMPro;

// Estilo visual de todo el juego en un solo lugar: paleta, fuente y sprites.
// Vive en Assets/Resources/UITheme.asset para que el código lo encuentre con UITheme.Current.
[CreateAssetMenu(menuName = "Ale's Bakery/UI Theme", fileName = "UITheme")]
public class UITheme : ScriptableObject
{
    [Header("Paleta de panadería")]
    public Color flour = Hex("FFF8EC");           // harina: fondo de paneles claros, texto sobre oscuro
    public Color cream = Hex("F6E3C0");           // crema: botón secundario
    public Color dough = Hex("EAC48A");           // masa: hover
    public Color toast = Hex("C8833F");           // pan tostado: barras, pulsado
    public Color crust = Hex("8A5A2B");           // corteza: bordes
    public Color chocolate = Hex("4A2C1D");       // chocolate: texto sobre claro, paneles oscuros
    public Color strawberry = Hex("E86A7E");      // fresa: botón principal (Jugar, Entregar)
    public Color strawberryLight = Hex("F7B6C2");
    public Color blueberry = Hex("6C7BD9");       // arándano: acento secundario
    public Color mint = Hex("7CCB8F");            // éxito
    public Color cherry = Hex("D9474F");          // error
    public Color caramel = Hex("F2B544");         // advertencia, foco de teclado
    public Color disabled = Hex("CFC6B8");
    public Color disabledText = Hex("7A6F60");
    public Color overlay = new Color(0.17f, 0.10f, 0.06f, 0.6f);  // velo detrás de los menús

    [Header("Fuente (TMP Font Asset creado desde Fredoka-SemiBold.ttf)")]
    public TMP_FontAsset font;

    [Header("Sprites (Assets/UI/Theme)")]
    public Sprite panelSprite;       // marco de galleta (a color real)
    public Sprite panelPlainSprite;  // rectángulo redondeado liso (se tiñe)
    public Sprite buttonSprite;      // panecillo (se tiñe)
    public Sprite donutSprite;       // control de los sliders
    public Sprite barSprite;         // barra de glaseado
    public Sprite tableclothSprite;  // mantel de cuadros (se repite)
    public Sprite starSprite;
    public Sprite focusSprite;       // contorno del foco de teclado/mando
    public Sprite ticketSprite;      // ticket de pedido (papel con franja y borde rasgado)

    [Header("Grosor de los bordes 9-slice (más alto = borde más fino)")]
    public float panelPixelsPerUnit = 1.5f;
    public float plainPixelsPerUnit = 2.5f;
    public float buttonPixelsPerUnit = 2f;
    public float barPixelsPerUnit = 2f;
    public float ticketPixelsPerUnit = 1f;

    static UITheme current;

    // El tema activo (se carga una vez desde Resources)
    public static UITheme Current
    {
        get
        {
            if (current == null) current = Resources.Load<UITheme>("UITheme");
            return current;
        }
    }

    static Color Hex(string hex)
    {
        Color c;
        ColorUtility.TryParseHtmlString("#" + hex, out c);
        return c;
    }

#if UNITY_EDITOR
    // Al cambiar un color en el Inspector, se actualiza todo lo que usa el tema
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            foreach (ThemedElement e in FindObjectsByType<ThemedElement>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                e.Apply();
        };
    }
#endif
}
