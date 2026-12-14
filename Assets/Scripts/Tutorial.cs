using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Tutorial del primer pedido (solo la primera vez que se juega).
// Un cartel arriba dice qué hacer, la flecha marca la estación y el reloj se congela mientras dura.
// Los pasos salen de StationGuide.TryGetNext: comparan el pastel con el pedido.
public class Tutorial : MonoBehaviour
{
    public static bool Active { get; private set; }

    RectTransform banner;
    TMP_Text text;
    string shown = "";
    float popAge = 1f;
    bool skipped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Active = false; }

    void Start()
    {
        if (Progress.TutorialDone) { Destroy(this); return; }
        BuildBanner();
        StartCoroutine(Run());
    }

    void OnDestroy() { Finish(false); }

    IEnumerator Run()
    {
        CustomerManager cm = CustomerManager.Instance;
        while (cm != null && !cm.OrderActive) yield return null;
        if (cm == null) yield break;

        Active = true;
        cm.TimerFrozen = true;
        if (StationGuide.Instance != null) StationGuide.Instance.ShowArrow = true;
        banner.gameObject.SetActive(true);

        Say("¡Llegó tu primer cliente! Su pedido está en el <b>ticket</b>.\nMuévete con <b>WASD</b>. (El reloj espera mientras aprendes)");
        yield return new WaitForSeconds(4.5f);

        while (cm.OrderActive && !skipped)
        {
            if (StationGuide.TryGetNext(out _, out string hint)) Say(hint);
            yield return null;
        }

        if (!skipped)
        {
            Say("¡Muy bien! Mientras más se parezca al pedido, más estrellas.\nAhora el reloj sí corre. ¡Suerte!");
            yield return new WaitForSeconds(4f);
        }
        Finish(true);
    }

    void Finish(bool markDone)
    {
        if (!Active) return;
        Active = false;
        if (markDone) Progress.TutorialDone = true;
        if (CustomerManager.Instance != null) CustomerManager.Instance.TimerFrozen = false;
        if (StationGuide.Instance != null) StationGuide.Instance.ShowArrow = false;
        if (banner != null) banner.gameObject.SetActive(false);
    }

    void Say(string message)
    {
        if (message == shown) return;
        shown = message;
        text.text = message;
        popAge = 0f;
        AudioManager.Play(Sfx.Hover);
    }

    void Update()
    {
        if (banner == null || popAge >= 1f) return;
        popAge = Mathf.Min(1f, popAge + Time.unscaledDeltaTime / 0.3f);
        float k = popAge;
        float back = 1f + 2.70158f * Mathf.Pow(k - 1f, 3) + 1.70158f * Mathf.Pow(k - 1f, 2);
        banner.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, back);
    }

    // --- Cartel (Canvas propio, debajo de los menús de pausa) ---

    void BuildBanner()
    {
        GameObject c = new GameObject("TutorialCanvas", typeof(RectTransform));
        c.transform.SetParent(transform, false);
        Canvas canvas = c.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = c.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        c.AddComponent<GraphicRaycaster>();

        GameObject b = new GameObject("Cartel", typeof(RectTransform));
        b.transform.SetParent(c.transform, false);
        banner = (RectTransform)b.transform;
        banner.anchorMin = banner.anchorMax = banner.pivot = new Vector2(0.5f, 1f);
        banner.anchoredPosition = new Vector2(0, -20);
        banner.sizeDelta = new Vector2(980, 150);
        b.AddComponent<Image>();
        ThemedElement te = b.AddComponent<ThemedElement>();
        te.kind = ThemedElement.Kind.Panel;

        GameObject tg = new GameObject("Texto", typeof(RectTransform));
        tg.transform.SetParent(b.transform, false);
        RectTransform tr = (RectTransform)tg.transform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(40, 30); tr.offsetMax = new Vector2(-200, -30);
        text = tg.AddComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enableAutoSizing = true;
        text.fontSizeMin = 18;
        text.fontSizeMax = 32;
        text.raycastTarget = false;

        // Botón para saltarlo
        GameObject sk = new GameObject("Saltar", typeof(RectTransform));
        sk.transform.SetParent(b.transform, false);
        RectTransform sr = (RectTransform)sk.transform;
        sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(1f, 0.5f);
        sr.anchoredPosition = new Vector2(-30, 0);
        sr.sizeDelta = new Vector2(150, 64);
        sk.AddComponent<Image>();
        Button btn = sk.AddComponent<Button>();
        btn.onClick.AddListener(() => skipped = true);
        GameObject st = new GameObject("Texto", typeof(RectTransform));
        st.transform.SetParent(sk.transform, false);
        RectTransform str = (RectTransform)st.transform;
        str.anchorMin = Vector2.zero; str.anchorMax = Vector2.one;
        str.offsetMin = str.offsetMax = Vector2.zero;
        TMP_Text stt = st.AddComponent<TextMeshProUGUI>();
        stt.text = "Saltar";
        stt.alignment = TextAlignmentOptions.Center;
        stt.fontSize = 26;
        ThemedElement ste = sk.AddComponent<ThemedElement>();
        ste.kind = ThemedElement.Kind.ButtonSecondary;
        sk.AddComponent<BakeryButtonFx>();

        te.Apply();
        ste.Apply();
        b.SetActive(false);
    }
}
