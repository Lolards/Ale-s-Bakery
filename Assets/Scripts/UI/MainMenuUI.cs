using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Menú principal: cambia entre el panel principal (Jugar, Ajustes, Salir) y las tarjetas de modo,
// con una entrada escalonada (cada elemento aparece un poco después del anterior).
public class MainMenuUI : MonoBehaviour
{
    public static MainMenuUI Instance { get; private set; }

    [SerializeField] GameObject mainPanel;
    [SerializeField] GameObject modesPanel;
    [SerializeField] GameObject howToPanel;
    [SerializeField] TMPro.TMP_Text tutorialNote;   // aviso al pulsar "Repetir tutorial"
    [SerializeField] Selectable firstMain;    // Jugar
    [SerializeField] Selectable firstModes;   // tarjeta Normal
    [SerializeField] Selectable firstHowTo;   // Volver
    [SerializeField] float stagger = 0.06f;   // retraso entre elementos
    [SerializeField] float itemTime = 0.3f;   // duración de la entrada de cada elemento

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start() { ShowMain(); }

    public void ShowMain() { Switch(mainPanel, firstMain); }
    public void ShowModes() { Switch(modesPanel, firstModes); }
    public void ShowHowTo()
    {
        if (tutorialNote != null) tutorialNote.text = "";
        Switch(howToPanel, firstHowTo);
    }

    // Botón "Repetir tutorial": se mostrará otra vez en la próxima partida
    public void ResetTutorial()
    {
        Progress.TutorialDone = false;
        if (tutorialNote != null) tutorialNote.text = "¡Listo! El tutorial saldrá en tu próxima partida.";
    }

    // Esc / botón B: de las tarjetas o de "Cómo jugar" vuelve al panel principal. Devuelve true si hizo algo.
    public static bool Back()
    {
        if (Instance == null || Instance.mainPanel.activeSelf) return false;
        Instance.ShowMain();
        return true;
    }

    void Switch(GameObject show, Selectable first)
    {
        foreach (GameObject p in new[] { mainPanel, modesPanel, howToPanel })
            if (p != null && p != show) p.SetActive(false);
        show.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Intro(show.transform, first));
    }

    IEnumerator Intro(Transform panel, Selectable first)
    {
        // Elementos a animar: los hijos del panel; si un hijo es una fila (HorizontalLayoutGroup), sus hijos
        var items = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in panel)
        {
            if (child.GetComponent<HorizontalLayoutGroup>() != null)
                foreach (Transform c in child) items.Add(c);
            else items.Add(child);
        }

        float total = stagger * items.Count + itemTime;
        BakeryButtonFx.SilentUntil = Time.unscaledTime + total;   // sin "pop" durante la entrada

        foreach (Transform item in items) SetIntro(item, 0f);
        if (first != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(first.gameObject);

        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < total)
        {
            float elapsed = Time.unscaledTime - start;
            for (int i = 0; i < items.Count; i++)
                SetIntro(items[i], Mathf.Clamp01((elapsed - i * stagger) / itemTime));
            yield return null;
        }
        foreach (Transform item in items) SetIntro(item, 1f);
    }

    // k va de 0 (oculto) a 1 (en su lugar): aparece y crece de 0.8 a 1 con un pequeño rebote
    static void SetIntro(Transform item, float k)
    {
        CanvasGroup g = item.GetComponent<CanvasGroup>();
        if (g == null) g = item.gameObject.AddComponent<CanvasGroup>();
        g.alpha = k;

        float s = Mathf.LerpUnclamped(0.8f, 1f, EaseOutBack(k));
        IIntroScale fx = item.GetComponent<IIntroScale>();
        if (fx != null) fx.IntroScale = s;          // botones y título animan su propia escala
        else item.localScale = Vector3.one * s;
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }
}
