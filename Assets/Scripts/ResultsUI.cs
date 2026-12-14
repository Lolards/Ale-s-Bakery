using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class ResultsUI : MonoBehaviour
{
    [SerializeField] GameObject endPanel;
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text detailsText;
    [SerializeField] Button defaultButton;  // se selecciona al aparecer la pantalla final (teclado/mando)
    [Header("HUD (opcionales)")]
    [SerializeField] TMP_Text hudText;      // pedido actual
    [SerializeField] TMP_Text passedText;   // pasteles aprobados
    [SerializeField] TMP_Text scoreText;    // puntos

    [Header("Animación de la pantalla final")]
    [SerializeField] float starSize = 96f;
    [SerializeField] float starDelay = 0.35f;   // tiempo entre estrella y estrella
    [SerializeField] float countTime = 1.2f;    // lo que tarda en contar los puntos

    bool filled;
    bool skip;   // el jugador pulsó algo: la animación termina de golpe

    void Update()
    {
        CustomerManager cm = CustomerManager.Instance;

        endPanel.SetActive(cm.GameOver);

        // Textos de progreso, cada uno en su caja
        bool hasGoal = GameSettings.EndsAfterOrders; // el modo libre y el infinito no tienen meta de pedidos
        bool endless = GameSettings.HasLives;

        if (hudText != null)
            hudText.text = hasGoal ? "Pedido " + Mathf.Min(cm.OrdersStarted, cm.OrdersTotal) + "/" + cm.OrdersTotal
                         : endless ? "Infinito · Pedido " + Mathf.Max(1, cm.OrdersStarted)
                         : "Modo libre";

        if (passedText != null)
        {
            // En modo libre se oculta la caja completa (el padre con el fondo); en el infinito muestra las vidas
            passedText.transform.parent.gameObject.SetActive(hasGoal || endless);
            passedText.text = endless
                ? "Vidas: " + Mathf.Max(0, cm.Lives) + "/" + GameSettings.StartingLives
                : "Aprobados: " + cm.Passed + "/" + GameSettings.RequiredCakes;
        }

        if (scoreText != null)
            scoreText.text = "Puntos: " + cm.TotalScore;

        if (cm.GameOver && filled && SkipPressed()) skip = true;

        // Pantalla final (se llena una sola vez)
        if (!cm.GameOver || filled) return;
        filled = true;
        StartCoroutine(ShowResults(cm));
    }

    // Cualquier tecla, clic o botón del mando adelanta la animación
    static bool SkipPressed()
    {
        return (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
    }

    IEnumerator ShowResults(CustomerManager cm)
    {
        // Mientras dura la animación no se puede pulsar Reintentar/Menú por accidente
        Selectable[] buttons = endPanel.GetComponentsInChildren<Selectable>(true);
        foreach (Selectable s in buttons) s.interactable = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        bool endless = GameSettings.HasLives;
        titleText.text = endless ? "¡Fin del turno!" : cm.Victory ? "¡Victoria!" : "Derrota";
        detailsText.text = "";
        // Ahora son 5 líneas: el texto se ajusta solo para caber en su caja
        detailsText.enableAutoSizing = true;
        detailsText.fontSizeMin = 20;
        detailsText.fontSizeMax = 36;

        // Calificación general: promedio de estrellas por pedido (los no entregados cuentan 0)
        // (en el infinito, sobre los pedidos que llegaron)
        int orders = endless ? cm.OrdersStarted : cm.OrdersTotal;
        int rating = orders > 0 ? Mathf.Clamp(Mathf.RoundToInt((float)cm.TotalStars / orders), 0, 3) : 0;
        Image[] stars = BuildStarRow();

        // 1. El título aparece con un rebote
        yield return Pop(titleText.transform, 1.6f, 0.35f);

        // 2. Las estrellas, una a una (las ganadas en dorado con sonido, las demás grises)
        for (int i = 0; i < stars.Length; i++)
        {
            bool earned = i < rating;
            stars[i].color = earned ? UITheme.Current.caramel : UITheme.Current.disabled;
            stars[i].gameObject.SetActive(true);
            if (earned && !skip) AudioManager.Play(Sfx.Topping, true);
            yield return Pop(stars[i].transform, earned ? 1.8f : 1.2f, 0.25f);
            if (!skip) yield return new WaitForSecondsRealtime(starDelay - 0.25f);
        }

        // 3. Los datos, con los puntos contando desde 0
        string lines = endless
            ? "Clientes atendidos: " + cm.OrdersStarted + "\n" +
              "Pasteles aprobados: " + cm.Passed + "\n" +
              "Estrellas: " + cm.TotalStars + "\n"
            : "Pasteles entregados: " + cm.Delivered + "/" + cm.OrdersTotal + "\n" +
            "Pasteles aprobados (" + cm.MinStarsToPass + "+ estrellas): " + cm.Passed + "/" + GameSettings.RequiredCakes + "\n" +
            "Estrellas: " + cm.TotalStars + "/" + (cm.OrdersTotal * 3) + "\n";
        string maxScore = "";   // con los bonos (VIP, racha, propina) ya no hay un máximo fijo

        float t = 0f;
        while (t < 1f && !skip)
        {
            t += Time.unscaledDeltaTime / countTime;
            int shown = Mathf.RoundToInt(Mathf.Lerp(0, cm.TotalScore, 1f - (1f - t) * (1f - t)));
            detailsText.text = lines + "Puntuación: " + shown + maxScore;
            AudioManager.Play(Sfx.Hover, true);   // "tic" de contador (tiene cooldown, no satura)
            yield return null;
        }
        detailsText.text = lines + "Puntuación: " + cm.TotalScore + maxScore;

        // 4. Récord del modo: si se superó, aparece "¡Nuevo récord!" con un rebote
        if (cm.NewRecord)
        {
            detailsText.text += "\n<color=#" + ColorUtility.ToHtmlStringRGB(UITheme.Current.strawberry) + ">¡Nuevo récord!</color>";
            AudioManager.Play(Sfx.Confirm, true);
            yield return Pop(detailsText.transform, 1.15f, 0.3f);
        }
        else
        {
            if (cm.PreviousBest > 0) detailsText.text += "\nRécord: " + cm.PreviousBest;
            if (cm.Victory) AudioManager.Play(Sfx.Confirm, true);   // campanita final
        }

        // 5. Desbloqueos
        string unlocks = "";
        if (cm.HardUnlockedNow) unlocks += "\n<color=#6C7BD9>¡Desbloqueaste el modo Difícil!</color>";
        if (cm.NewToppingsUnlocked > 0) unlocks += "\n<color=#6C7BD9>¡" + cm.NewToppingsUnlocked + " toppings nuevos desbloqueados!</color>";
        if (unlocks != "")
        {
            if (!skip) yield return new WaitForSecondsRealtime(0.4f);
            detailsText.text += unlocks;
            AudioManager.Play(Sfx.Topping, true);
        }

        foreach (Selectable s in buttons) s.interactable = true;
        if (defaultButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(defaultButton.gameObject);
    }

    // Fila de 3 estrellas debajo del título (se crea desde código, ocultas al inicio)
    Image[] BuildStarRow()
    {
        Transform box = titleText.transform.parent;
        GameObject row = new GameObject("Stars", typeof(RectTransform));
        row.transform.SetParent(box, false);
        row.transform.SetSiblingIndex(titleText.transform.GetSiblingIndex() + 1);
        HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 16;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        row.AddComponent<LayoutElement>().preferredHeight = starSize + 10;

        // La caja crece para que quepan la fila nueva y las líneas de récord y desbloqueos
        RectTransform boxRect = (RectTransform)box;
        boxRect.sizeDelta += new Vector2(0f, starSize + 25f + 90f);
        LayoutElement details = detailsText.GetComponent<LayoutElement>();
        if (details != null) details.preferredHeight += 90f;

        Image[] stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject s = new GameObject("Star", typeof(RectTransform));
            s.transform.SetParent(row.transform, false);
            ((RectTransform)s.transform).sizeDelta = Vector2.one * starSize * (i == 1 ? 1.2f : 1f);   // la del medio, más grande
            stars[i] = s.AddComponent<Image>();
            stars[i].sprite = UITheme.Current.starSprite;
            stars[i].preserveAspect = true;
            stars[i].raycastTarget = false;
            s.SetActive(false);
        }
        return stars;
    }

    // Aparece grande y se asienta con rebote
    IEnumerator Pop(Transform target, float fromScale, float time)
    {
        float t = 0f;
        while (t < 1f && !skip)
        {
            t += Time.unscaledDeltaTime / time;
            float k = Mathf.Clamp01(t);
            float back = 1f + 2.70158f * Mathf.Pow(k - 1f, 3) + 1.70158f * Mathf.Pow(k - 1f, 2);
            target.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1f, back);
            yield return null;
        }
        target.localScale = Vector3.one;
    }
}
