using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OrderUI : MonoBehaviour
{
    [SerializeField] CakeBuilder cake;
    [SerializeField] GameObject orderPanel;
    [SerializeField] TMP_Text sizeText;
    [SerializeField] Transform iconsContainer;
    [SerializeField] Image iconPrefab;
    [SerializeField] Image timerFill;      // Image de tipo Filled
    [SerializeField] TMP_Text resultText;
    [SerializeField] GameObject timerBar;   // el objeto TimerBack

    [Header("Barra de tiempo")]
    [SerializeField, Range(0f, 1f)] float warnFraction = 0.5f;    // por debajo: caramelo
    [SerializeField, Range(0f, 1f)] float dangerFraction = 0.25f; // por debajo: fresa y late

    OrderData shownOrder;
    TMP_Text secondsText;      // segundos restantes, encima de la barra (se crea desde código)
    Image patienceFace;        // carita del cliente en la punta de la barra
    Sprite faceHappy, faceMeh, faceAngry;
    float ticketAnim = 1f;     // 0 → 1 mientras el ticket entra

    void Awake()
    {
        // Texto de segundos dentro de la barra, ocupando todo su tamaño
        GameObject go = new GameObject("SecondsText", typeof(RectTransform));
        go.transform.SetParent(timerBar.transform, false);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        secondsText = go.AddComponent<TextMeshProUGUI>();
        secondsText.alignment = TextAlignmentOptions.Center;
        secondsText.enableAutoSizing = true;
        secondsText.fontSizeMin = 12;
        secondsText.fontSizeMax = 24;
        secondsText.raycastTarget = false;
        UITheme th = UITheme.Current;
        if (th != null)
        {
            if (th.font != null) secondsText.font = th.font;
            secondsText.color = th.chocolate;
        }

        // Carita de paciencia: a la izquierda de la barra, un poco salida
        faceHappy = Resources.Load<Sprite>("Reactions/react_happy");
        faceMeh = Resources.Load<Sprite>("Reactions/react_meh");
        faceAngry = Resources.Load<Sprite>("Reactions/react_angry");
        GameObject f = new GameObject("Paciencia", typeof(RectTransform));
        f.transform.SetParent(timerBar.transform, false);
        RectTransform fr = (RectTransform)f.transform;
        fr.anchorMin = fr.anchorMax = new Vector2(0f, 0.5f);
        fr.pivot = new Vector2(0.5f, 0.5f);
        fr.anchoredPosition = new Vector2(-4f, 0f);
        fr.sizeDelta = new Vector2(46f, 46f);
        patienceFace = f.AddComponent<Image>();
        patienceFace.preserveAspect = true;
        patienceFace.raycastTarget = false;
        patienceFace.sprite = faceHappy;

        sizeText.enableAutoSizing = true;   // con la etiqueta VIP pueden ser dos líneas
        sizeText.fontSizeMin = 14;
    }

    void Update()
    {
        CustomerManager cm = CustomerManager.Instance;
        bool show = cm.OrderActive || cm.ShowingResult;

        orderPanel.SetActive(show);
        if (!show)
        {
            shownOrder = null;
            return;
        }

        timerBar.SetActive(GameSettings.HasTimer);

        if (cm.CurrentOrder != shownOrder) Build(cm.CurrentOrder);

        float fraction = cm.TimeTotal > 0f ? Mathf.Clamp01(cm.TimeLeft / cm.TimeTotal) : 0f;
        timerFill.fillAmount = fraction;
        UpdateTimerLook(fraction, cm.TimeLeft);
        AnimateTicket();

        if (cm.ShowingResult)
            resultText.text = cm.LastStars <= 0
                ? "¡Se acabó el tiempo!" + (cm.LastLifeLost ? "\n<color=#D9474F>¡Perdiste una vida!</color>" : "")
                : ResultLine(cm);
        else
            resultText.text = "";
    }

    // Color de la barra: menta → caramelo → fresa. Con poco tiempo, la barra late.
    void UpdateTimerLook(float fraction, float timeLeft)
    {
        UITheme th = UITheme.Current;
        if (th == null) return;

        Color c;
        if (fraction > warnFraction)
            c = th.mint;
        else if (fraction > dangerFraction)   // mezcla suave entre menta y caramelo, luego caramelo y fresa
            c = Color.Lerp(th.caramel, th.mint, (fraction - dangerFraction) / (warnFraction - dangerFraction));
        else
            c = Color.Lerp(th.strawberry, th.caramel, fraction / dangerFraction);
        timerFill.color = c;

        bool danger = fraction <= dangerFraction && fraction > 0f;
        float pulse = danger ? 1f + 0.06f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 1f;
        timerBar.transform.localScale = new Vector3(1f, pulse, 1f);

        secondsText.text = Mathf.CeilToInt(Mathf.Max(0f, timeLeft)) + " s";

        // Paciencia: feliz → meh → enojado. Con poco tiempo, la carita tiembla
        patienceFace.sprite = fraction > 0.6f ? faceHappy : fraction > dangerFraction ? faceMeh : faceAngry;
        float shake = danger ? Mathf.Sin(Time.time * 40f) * 6f : 0f;
        patienceFace.rectTransform.localRotation = Quaternion.Euler(0f, 0f, shake);
    }

    // "Estrellas: 3 (170 pts)" y debajo los bonos que se ganaron
    static string ResultLine(CustomerManager cm)
    {
        string line = "Estrellas: " + cm.LastStars + "  (" + cm.LastScore + " pts)";
        var bonus = new System.Collections.Generic.List<string>();
        if (cm.CurrentIsVip) bonus.Add("VIP x2");
        if (cm.LastStreakMultiplier > 1) bonus.Add("¡Racha x" + cm.LastStreakMultiplier + "!");
        if (cm.LastTip > 0) bonus.Add("Propina +" + cm.LastTip);
        if (bonus.Count > 0) line += "\n<color=#C8833F>" + string.Join(" · ", bonus) + "</color>";
        if (cm.LastLifeLost) line += "\n<color=#D9474F>¡Perdiste una vida!</color>";
        return line;
    }

    // El ticket llega "colgándose": crece desde arriba y se balancea hasta quedar quieto
    void AnimateTicket()
    {
        if (ticketAnim >= 1f) return;
        ticketAnim = Mathf.Min(1f, ticketAnim + Time.unscaledDeltaTime / 0.5f);
        float k = ticketAnim;
        float scale = Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(k));
        float angle = Mathf.Sin(k * Mathf.PI * 3f) * 8f * (1f - k);   // vaivén que se apaga
        orderPanel.transform.localScale = Vector3.one * scale;
        orderPanel.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }

    void Build(OrderData order)
    {
        shownOrder = order;
        if (order == null) return;
        ticketAnim = 0f;   // pedido nuevo: el ticket entra con animación

        CakeLayerSet set = cake.GetSet(order.size);
        sizeText.text = "Pastel " + set.name;
        if (CustomerManager.Instance.CurrentIsVip)
            sizeText.text += "\n<color=#C8833F>Cliente VIP · puntos x2</color>";

        foreach (Transform child in iconsContainer)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        // Capas de abajo hacia arriba, y el topping al final
        foreach (int pieceIndex in order.pieces)
            AddIcon(set.pieces[pieceIndex].icon);

        if (order.topping >= 0)
            AddIcon(set.toppings[order.topping].icon);
    }

    void AddIcon(Sprite sprite)
    {
        Image img = Instantiate(iconPrefab, iconsContainer);
        img.sprite = sprite;
    }
}