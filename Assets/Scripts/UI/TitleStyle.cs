using UnityEngine;
using TMPro;

// Título del menú: degradado de fresa, contorno de harina, sombra de chocolate y un bamboleo suave.
[RequireComponent(typeof(TMP_Text))]
public class TitleStyle : MonoBehaviour, IIntroScale
{
    [SerializeField] float wobbleDegrees = 2f;
    [SerializeField] float wobbleSpeed = 1.2f;
    [SerializeField] float breathe = 0.015f;

    public float IntroScale { get; set; } = 1f;

    void Start()
    {
        TMP_Text txt = GetComponent<TMP_Text>();
        UITheme th = UITheme.Current;
        if (th == null) return;
        if (th.font != null) txt.font = th.font;

        txt.color = Color.white;   // el degradado se multiplica por este color
        txt.enableVertexGradient = true;
        txt.colorGradient = new VertexGradient(th.strawberry, th.strawberry, th.toast, th.toast);

        // El contorno y la sombra crean una copia del material (solo en Play, para no ensuciar el editor)
        Material m = txt.fontMaterial;
        txt.outlineWidth = 0.22f;
        txt.outlineColor = th.flour;
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(th.chocolate.r, th.chocolate.g, th.chocolate.b, 0.6f));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.2f);
    }

    void Update()
    {
        float time = Time.unscaledTime;
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * wobbleSpeed) * wobbleDegrees);
        transform.localScale = Vector3.one * (1f + Mathf.Sin(time * wobbleSpeed * 2f) * breathe) * IntroScale;
    }
}
