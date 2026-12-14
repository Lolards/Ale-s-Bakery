using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Menú de pausa y de ajustes de audio. Se arma desde código y vive entre escenas,
// así el mismo panel sirve en el menú principal y en el juego.
public class GameMenus : MonoBehaviour
{
    public static GameMenus Instance { get; private set; }

    // Los colores, la fuente y los sprites salen del UITheme (Assets/Resources/UITheme)

    GameObject pausePanel;
    GameObject settingsPanel;
    GameObject firstPauseButton;
    GameObject returnSelection;    // qué estaba seleccionado antes de abrir los ajustes

    RectTransform curtain;         // cortinilla de mantel para cambiar de escena
    bool transitioning;

    Slider masterSlider, musicSlider, sfxSlider;
    TMP_Text masterValue, musicValue, sfxValue, muteLabel;
    TMP_Text fullscreenLabel, resolutionLabel;
    Vector2Int pendingResolution;   // Screen.width cambia un frame después de SetResolution

    public bool IsPaused { get; private set; }
    bool InGame => CustomerManager.Instance != null;   // la escena del juego tiene CustomerManager

    // Se puede pausar solo durante la partida (no con la pantalla final visible)
    bool CanPause => InGame && !CustomerManager.Instance.GameOver && !transitioning;

    // El marco de foco solo se muestra en menús (en la partida el teclado mueve al personaje)
    public bool ShowFocusRing => !transitioning &&
        (!InGame || IsPaused || settingsPanel.activeSelf || CustomerManager.Instance.GameOver);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance == null) new GameObject("GameMenus").AddComponent<GameMenus>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildUI();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Cada escena empieza sin pausa (por si se salió del juego estando en pausa)
        SetPaused(false);
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    void Update()
    {
        // Volver: Esc en el teclado o B (botón derecho) en el mando
        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                 || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        // Start del mando: pausa / reanuda
        if (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame && !transitioning)
        {
            if (IsPaused) Resume();
            else if (CanPause) OpenPause();
            return;
        }
        if (!back || transitioning) return;

        if (settingsPanel.activeSelf) CloseSettings();
        else if (IsPaused) Resume();
        else if (CanPause) OpenPause();
        else if (!InGame) MainMenuUI.Back();   // de las tarjetas de modo al menú principal
    }

    // --- Cambio de escena con cortinilla ---

    public void LoadScene(string sceneName)
    {
        if (transitioning) return;   // evita doble clic
        StartCoroutine(CurtainLoad(sceneName));
    }

    IEnumerator CurtainLoad(string sceneName)
    {
        transitioning = true;
        curtain.gameObject.SetActive(true);   // también bloquea los clics mientras dura
        AudioManager.Play(Sfx.Whoosh, true);
        yield return MoveCurtain(1f, 0f, 0.35f);     // baja y tapa la pantalla

        Resume();
        SceneManager.LoadScene(sceneName);
        yield return null;                            // espera a que cargue la escena nueva

        yield return MoveCurtain(0f, -1f, 0.35f);    // sigue bajando y descubre la escena
        curtain.gameObject.SetActive(false);
        transitioning = false;
    }

    // Mueve la cortinilla: 1 = arriba (fuera), 0 = tapando, -1 = abajo (fuera)
    IEnumerator MoveCurtain(float from, float to, float time)
    {
        float t = 0f;
        float height = ((RectTransform)transform).rect.height;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / time;   // tiempo real: funciona aunque el juego esté en pausa
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            curtain.anchoredPosition = new Vector2(0f, Mathf.Lerp(from, to, k) * height);
            yield return null;
        }
    }

    // Si la ventana pierde el foco (Alt+Tab, minimizar), el juego se pausa solo
    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && CanPause && !IsPaused) OpenPause();
    }

    // --- Pausa ---

    public void OpenPause()
    {
        if (!CanPause) return;
        SetPaused(true);
        pausePanel.SetActive(true);
        Select(firstPauseButton);
    }

    public void Resume()
    {
        settingsPanel.SetActive(false);
        pausePanel.SetActive(false);
        SetPaused(false);
    }

    void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;   // congela movimiento, temporizador y clientes
        AudioListener.pause = paused;        // pausa los efectos; la música y la UI siguen
    }

    void QuitToMenu()
    {
        Resume();
        MenuController menu = FindAnyObjectByType<MenuController>();
        if (menu != null) menu.GoToMenu();
        else SceneManager.LoadScene("MainMenu");
    }

    // --- Ajustes ---

    public void OpenSettings()
    {
        if (EventSystem.current != null) returnSelection = EventSystem.current.currentSelectedGameObject;
        RefreshSettings();
        settingsPanel.SetActive(true);
        Select(masterSlider.gameObject);
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        if (AudioManager.Instance != null) AudioManager.Instance.SaveSettings();
        // Devuelve el foco a donde estaba (Reanudar en la pausa, Ajustes en el menú)
        Select(IsPaused ? firstPauseButton : returnSelection);
    }

    // Pone los sliders con los valores guardados sin disparar sus eventos
    void RefreshSettings()
    {
        AudioManager am = AudioManager.Instance;
        if (am == null) return;
        masterSlider.SetValueWithoutNotify(am.MasterVolume);
        musicSlider.SetValueWithoutNotify(am.MusicVolume);
        sfxSlider.SetValueWithoutNotify(am.SfxVolume);
        // SetValueWithoutNotify no avisa a los listeners: se gira el donut a mano
        foreach (Slider s in new[] { masterSlider, musicSlider, sfxSlider })
            s.handleRect.localEulerAngles = new Vector3(0f, 0f, -s.value * 540f);
        UpdateLabels();
    }

    void UpdateLabels()
    {
        AudioManager am = AudioManager.Instance;
        if (am == null) return;
        masterValue.text = Mathf.RoundToInt(am.MasterVolume * 100).ToString();
        musicValue.text = Mathf.RoundToInt(am.MusicVolume * 100).ToString();
        sfxValue.text = Mathf.RoundToInt(am.SfxVolume * 100).ToString();
        muteLabel.text = am.Muted ? "Silencio: Sí" : "Silencio: No";
        UpdateScreenLabels();
    }

    // --- Pantalla (Unity guarda solo la resolución y el modo en el juego compilado) ---

    void ToggleFullscreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        fullscreenLabel.text = "Pantalla completa: " + (!Screen.fullScreen ? "Sí" : "No");   // el cambio llega el siguiente frame
    }

    // Pasa a la siguiente resolución disponible del monitor (sin repetir tamaños)
    void NextResolution()
    {
        var sizes = new System.Collections.Generic.List<Vector2Int>();
        foreach (Resolution r in Screen.resolutions)
        {
            Vector2Int s = new Vector2Int(r.width, r.height);
            if (s.x >= 800 && !sizes.Contains(s)) sizes.Add(s);
        }
        if (sizes.Count == 0) return;
        Vector2Int current = pendingResolution != Vector2Int.zero ? pendingResolution : new Vector2Int(Screen.width, Screen.height);
        int index = sizes.IndexOf(current);
        Vector2Int next = sizes[(index + 1) % sizes.Count];
        Screen.SetResolution(next.x, next.y, Screen.fullScreenMode);
        pendingResolution = next;
        resolutionLabel.text = "Resolución: " + next.x + "×" + next.y;
    }

    void UpdateScreenLabels()
    {
        pendingResolution = Vector2Int.zero;
        fullscreenLabel.text = "Pantalla completa: " + (Screen.fullScreen ? "Sí" : "No");
        resolutionLabel.text = "Resolución: " + Screen.width + "×" + Screen.height;
    }

    static void Select(GameObject go)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
    }

    // --- Construcción de la interfaz ---

    void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;   // encima de la UI de cada escena
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // Panel de pausa
        Transform pauseBox;
        pausePanel = NewPanel("PausePanel", out pauseBox);
        NewText(pauseBox, "Pausa", 56, 80);
        firstPauseButton = NewButton(pauseBox, "Reanudar", Resume, true).gameObject;
        NewButton(pauseBox, "Ajustes", OpenSettings);
        NewButton(pauseBox, "Salir al menú", QuitToMenu);

        // Panel de ajustes (va después para quedar encima del de pausa)
        Transform box;
        settingsPanel = NewPanel("SettingsPanel", out box);
        NewText(box, "Ajustes", 48, 70);
        masterSlider = NewSliderRow(box, "General", out masterValue,
            v => { AudioManager.Instance.SetMasterVolume(v); UpdateLabels(); });
        musicSlider = NewSliderRow(box, "Música", out musicValue,
            v => { AudioManager.Instance.SetMusicVolume(v); UpdateLabels(); });
        sfxSlider = NewSliderRow(box, "Efectos", out sfxValue,
            v => { AudioManager.Instance.SetSfxVolume(v); UpdateLabels(); });
        sfxSlider.gameObject.AddComponent<SfxPreviewOnRelease>();   // sonido de prueba al soltar

        Button mute = NewButton(box, "Silencio: No", () =>
        {
            AudioManager.Instance.SetMuted(!AudioManager.Instance.Muted);
            UpdateLabels();
        });
        muteLabel = mute.GetComponentInChildren<TMP_Text>();
        fullscreenLabel = NewButton(box, "Pantalla completa", ToggleFullscreen).GetComponentInChildren<TMP_Text>();
        resolutionLabel = NewButton(box, "Resolución", NextResolution).GetComponentInChildren<TMP_Text>();
        NewButton(box, "Restablecer", () => { AudioManager.Instance.ResetSettings(); RefreshSettings(); });
        NewButton(box, "Volver", CloseSettings);

        // Marco de foco para teclado/mando (debajo de la cortinilla)
        GameObject ring = NewRect("FocusRing", transform);
        Image ringImg = ring.AddComponent<Image>();
        UITheme th = UITheme.Current;
        if (th != null)
        {
            ringImg.sprite = th.focusSprite;
            ringImg.type = Image.Type.Sliced;
            ringImg.pixelsPerUnitMultiplier = 2f;
            ringImg.color = th.caramel;
        }
        ring.AddComponent<FocusRing>();

        // Cortinilla de mantel (va al final para quedar encima de todo)
        GameObject c = NewRect("Curtain", transform);
        curtain = (RectTransform)c.transform;
        Stretch(curtain);
        RawImage cloth = c.AddComponent<RawImage>();
        if (UITheme.Current != null && UITheme.Current.tableclothSprite != null)
            cloth.texture = UITheme.Current.tableclothSprite.texture;
        c.AddComponent<ScrollingBackground>();
        c.SetActive(false);

        // Aplica el tema al final, cuando ya existen todos los textos
        foreach (ThemedElement e in GetComponentsInChildren<ThemedElement>(true)) e.Apply();

        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    // Le pone a un objeto el estilo del tema según su papel
    static void Theme(GameObject go, ThemedElement.Kind kind)
    {
        ThemedElement e = go.AddComponent<ThemedElement>();
        e.kind = kind;
        e.Apply();
    }

    // Velo que tapa toda la pantalla (bloquea clics) + caja de galleta en el centro
    GameObject NewPanel(string name, out Transform box)
    {
        GameObject panel = NewRect(name, transform);
        RectTransform pr = (RectTransform)panel.transform;
        Stretch(pr);
        // Sobresale de la pantalla por todos lados: así tapa todo aunque la ventana cambie de tamaño
        // o tenga otra proporción (lo que queda fuera de la pantalla simplemente no se ve)
        pr.offsetMin = new Vector2(-2000f, -2000f);
        pr.offsetMax = new Vector2(2000f, 2000f);
        panel.AddComponent<Image>();
        Theme(panel, ThemedElement.Kind.Overlay);

        GameObject b = NewRect("Box", panel.transform);
        RectTransform br = (RectTransform)b.transform;
        br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(760, 0);
        b.AddComponent<Image>();
        Theme(b, ThemedElement.Kind.Panel);

        VerticalLayoutGroup layout = b.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(50, 50, 40, 50);   // deja libre el borde de galleta
        layout.spacing = 16;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        b.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        box = b.transform;
        return panel;
    }

    Slider NewSliderRow(Transform parent, string label, out TMP_Text valueText, UnityAction<float> onChange)
    {
        GameObject row = NewRect(label + "Row", parent);
        HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 20;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        Prefer(row, -1, 50);

        TMP_Text name = NewText(row.transform, label, 32, 50);
        name.alignment = TextAlignmentOptions.Left;
        Prefer(name.gameObject, 170, 50);

        // Slider estándar de Unity con piezas de panadería: barra de glaseado y donut
        GameObject sGo = DefaultControls.CreateSlider(new DefaultControls.Resources());
        sGo.transform.SetParent(row.transform, false);
        Slider slider = sGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        UITheme th = UITheme.Current;
        if (th != null)
        {
            Image back = slider.transform.Find("Background").GetComponent<Image>();
            back.sprite = th.barSprite; back.type = Image.Type.Sliced;
            back.pixelsPerUnitMultiplier = th.barPixelsPerUnit;
            back.color = new Color(th.crust.r, th.crust.g, th.crust.b, 0.35f);

            Image fill = slider.fillRect.GetComponent<Image>();
            fill.sprite = th.barSprite; fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = th.barPixelsPerUnit;
            fill.color = th.strawberry;

            Image handle = slider.handleRect.GetComponent<Image>();
            handle.sprite = th.donutSprite; handle.type = Image.Type.Simple;
            handle.preserveAspect = true;
            handle.color = Color.white;
            slider.handleRect.sizeDelta = new Vector2(56, 30);   // donut más grande que la barra (56 px)

            // El donut "rueda" sobre la barra: gira según el valor (una vuelta y media de punta a punta)
            RectTransform knob = slider.handleRect;
            slider.onValueChanged.AddListener(v => knob.localEulerAngles = new Vector3(0f, 0f, -v * 540f));
        }
        ColorBlock c = slider.colors;
        c.selectedColor = new Color(1f, 0.85f, 0.55f);   // se nota cuál está seleccionado con el teclado
        slider.colors = c;
        slider.onValueChanged.AddListener(onChange);
        Prefer(sGo, 380, 30);

        valueText = NewText(row.transform, "100", 32, 50);
        Prefer(valueText.gameObject, 80, 50);
        return slider;
    }

    // Botón panecillo: de fresa si es la acción principal, de crema si no
    Button NewButton(Transform parent, string label, UnityAction onClick, bool primary = false)
    {
        GameObject go = NewRect(label, parent);
        go.AddComponent<Image>();
        Button b = go.AddComponent<Button>();
        b.onClick.AddListener(() => AudioManager.Play(Sfx.Click));
        b.onClick.AddListener(onClick);
        Prefer(go, -1, 70);

        TMP_Text t = NewText(go.transform, label, 32, 70);
        Stretch((RectTransform)t.transform);
        t.margin = new Vector4(20, 4, 20, 4);   // que el texto no pise el borde del panecillo
        t.enableAutoSizing = true;              // si no cabe, se achica en vez de salirse
        t.fontSizeMin = 18;
        t.fontSizeMax = 32;

        go.AddComponent<BakeryButtonFx>();   // se hincha al pasar el ratón o seleccionarlo
        Theme(go, primary ? ThemedElement.Kind.ButtonPrimary : ThemedElement.Kind.ButtonSecondary);
        return b;
    }

    TMP_Text NewText(Transform parent, string text, float size, float height)
    {
        GameObject go = NewRect("Text", parent);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        Prefer(go, -1, height);
        return t;
    }

    static GameObject NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static void Prefer(GameObject go, float width, float height)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        if (width >= 0) le.preferredWidth = width;
        if (height >= 0) le.preferredHeight = height;
    }
}

