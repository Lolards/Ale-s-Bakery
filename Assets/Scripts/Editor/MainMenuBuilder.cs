using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Script de editor: construye el menú principal de panadería dentro de MainMenu.unity.
//   Fondo de mantel que se desplaza + harina flotando + decoraciones que flotan
//   Panel principal: título, Jugar, Ajustes, Salir
//   Panel de modos: 4 tarjetas (Fácil, Normal, Difícil, Libre) + Volver
// Se ejecuta solo una vez (si la escena todavía tiene el MenuPanel viejo) o desde
// Tools > Ale's Bakery > Construir menú principal (borra lo anterior y lo vuelve a hacer).
[InitializeOnLoad]
static class MainMenuBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string ThemePath = "Assets/Resources/UITheme.asset";
    const string IconFolder = "Assets/UI/Decor/decor_";   // ilustraciones propias a 256 px

    static UITheme th;
    static TMP_Text tutorialNoteText;

    static MainMenuBuilder()
    {
        EditorApplication.delayCall += AutoBuildOnce;
    }

    // Primera vez: si la escena del menú todavía es la vieja, la construye sola
    static void AutoBuildOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        string text = System.IO.File.ReadAllText(ScenePath);
        // Construye si la escena tiene el menú viejo, o el nuevo con los iconos viejos de Kenney (64 px)
        bool oldMenu = text.Contains("m_Name: MenuPanel") && !text.Contains("m_Name: MainPanel");
        string decorGuid = AssetDatabase.AssetPathToGUID(IconFolder + "cupcake.png");
        bool oldIcons = text.Contains("m_Name: MainPanel") && decorGuid != "" && !text.Contains(decorGuid);
        bool noHowTo = text.Contains("m_Name: MainPanel") && !text.Contains("m_Name: HowToPanel");   // versión sin "Cómo jugar"
        bool noEndless = text.Contains("m_Name: MainPanel") && !text.Contains("m_Name: Card Infinito");   // versión sin modo infinito
        if (!oldMenu && !oldIcons && !noHowTo && !noEndless) return;
        if (SceneManager.GetActiveScene().isDirty)
        {
            Debug.Log("MainMenuBuilder: guarda la escena abierta y usa Tools > Ale's Bakery > Construir menú principal.");
            return;
        }
        Build();
    }

    [MenuItem("Tools/Ale's Bakery/Construir menú principal")]
    static void Build()
    {
        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        th = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
        Canvas canvas = null;
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas) { canvas = c; break; }
        MenuController menu = Object.FindAnyObjectByType<MenuController>();
        if (th == null || canvas == null || menu == null)
        {
            Debug.LogWarning("MainMenuBuilder: falta el UITheme, el Canvas o el MenuController en MainMenu.");
            return;
        }
        Transform root = canvas.transform;

        // Quita el menú viejo y lo construido antes
        foreach (string n in new[] { "MenuPanel", "Background", "Flour", "Decor", "MainPanel", "ModesPanel", "HowToPanel" })
        {
            Transform old = root.Find(n);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }

        MainMenuUI ui = canvas.GetComponent<MainMenuUI>();
        if (ui == null) ui = Undo.AddComponent<MainMenuUI>(canvas.gameObject);

        // --- Fondo, harina y decoraciones ---
        GameObject bg = Rect("Background", root); Stretch(bg);
        RawImage cloth = bg.AddComponent<RawImage>();
        cloth.texture = th.tableclothSprite.texture;
        cloth.raycastTarget = false;
        bg.AddComponent<ScrollingBackground>();

        GameObject flour = Rect("Flour", root); Stretch(flour);
        FlourParticles fp = flour.AddComponent<FlourParticles>();
        SetField(fp, "dot", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Theme/flour_dot.png"));

        GameObject decor = Rect("Decor", root); Stretch(decor);
        Decoration(decor.transform, "cake_candles", new Vector2(-400, 40), 300, 0f, 0f);
        Decoration(decor.transform, "cupcake", new Vector2(-700, -250), 210, -8f, 1.3f);
        Decoration(decor.transform, "rollingpin", new Vector2(-190, -300), 220, 0f, 2.1f);
        Decoration(decor.transform, "whisk", new Vector2(-690, 250), 200, 0f, 0.7f);
        Decoration(decor.transform, "croissant", new Vector2(-170, 320), 200, 8f, 2.8f);
        Decoration(decor.transform, "donut", new Vector2(-150, 30), 170, 0f, 3.6f);

        // --- Panel principal ---
        GameObject main = Rect("MainPanel", root);
        RectTransform mr = (RectTransform)main.transform;
        mr.anchorMin = mr.anchorMax = mr.pivot = new Vector2(0f, 0.5f);
        mr.anchoredPosition = new Vector2(120, 0);
        mr.sizeDelta = new Vector2(720, 1000);
        VerticalLayoutGroup v = main.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(60, 60, 10, 10);
        v.spacing = 20;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        TMP_Text title = Text(main.transform, "Ale's\n<size=80%>Bakery</size>", 140, th.chocolate);
        title.lineSpacing = -25;
        title.gameObject.name = "Title";
        Prefer(title.gameObject, 340);
        title.gameObject.AddComponent<TitleStyle>();

        Button play = NewButton(main.transform, "Jugar", 56, 110, true, false, ui.ShowModes);
        Button howTo = NewButton(main.transform, "Cómo jugar", 40, 88, false, false, ui.ShowHowTo);
        Button settings = NewButton(main.transform, "Ajustes", 40, 88, false, false, menu.OpenSettings);
        Button quit = NewButton(main.transform, "Salir", 40, 88, false, false, menu.Quit);
        Vertical(play, howTo, settings, quit);

        // Estadísticas del jugador (pasteles, estrellas, mejor racha)
        GameObject statsBox = Rect("Stats", main.transform);
        statsBox.AddComponent<Image>();
        Theme(statsBox, ThemedElement.Kind.PanelDark);
        Prefer(statsBox, 56);
        TMP_Text stats = Text(statsBox.transform, "", 24, th.flour);
        Stretch(stats.gameObject);
        stats.margin = new Vector4(16, 4, 16, 4);
        stats.enableAutoSizing = true;
        stats.fontSizeMin = 14;
        stats.fontSizeMax = 24;
        stats.gameObject.AddComponent<MenuStats>();

        // --- Panel de modos ---
        GameObject modes = Rect("ModesPanel", root); Stretch(modes);

        GameObject header = Rect("Header", modes.transform);
        RectTransform hr = (RectTransform)header.transform;
        hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(0.5f, 1f);
        hr.anchoredPosition = new Vector2(0, -60);
        hr.sizeDelta = new Vector2(1000, 150);
        header.AddComponent<Image>();
        Theme(header, ThemedElement.Kind.Panel);
        TMP_Text ht = Text(header.transform, "¿Qué turno toca hoy?", 64, th.chocolate);
        Stretch(ht.gameObject);

        GameObject cards = Rect("Cards", modes.transform);
        RectTransform cr = (RectTransform)cards.transform;
        cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 0.5f);
        cr.anchoredPosition = new Vector2(0, -20);
        cr.sizeDelta = new Vector2(1720, 480);
        HorizontalLayoutGroup h = cards.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 28;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        Button easy = Card(cards.transform, "Fácil", "cupcake", GameMode.Easy, false, menu.PlayEasy);
        Button normal = Card(cards.transform, "Normal", "cake", GameMode.Normal, true, menu.PlayNormal);
        Button hard = Card(cards.transform, "Difícil", "cake_candles", GameMode.Hard, false, menu.PlayHard);
        Button free = Card(cards.transform, "Libre", "donut", GameMode.Free, false, menu.PlayFree);
        Button endless = Card(cards.transform, "Infinito", "croissant", GameMode.Endless, false, menu.PlayEndless);

        Button back = NewButton(modes.transform, "Volver", 40, 100, false, false, ui.ShowMain);
        RectTransform br = (RectTransform)back.transform;
        br.anchorMin = br.anchorMax = br.pivot = Vector2.zero;
        br.anchoredPosition = new Vector2(80, 70);
        br.sizeDelta = new Vector2(300, 100);
        Object.DestroyImmediate(back.GetComponent<LayoutElement>());

        // Navegación explícita: izquierda/derecha entre tarjetas, abajo a Volver
        Button[] row = { easy, normal, hard, free, endless };
        for (int i = 0; i < row.Length; i++)
        {
            Navigation n = new Navigation { mode = Navigation.Mode.Explicit };
            n.selectOnLeft = row[(i + row.Length - 1) % row.Length];
            n.selectOnRight = row[(i + 1) % row.Length];
            n.selectOnDown = back;
            row[i].navigation = n;
        }
        back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = normal, selectOnRight = normal };

        // --- Panel "Cómo jugar" ---
        GameObject howToPanel = Rect("HowToPanel", root); Stretch(howToPanel);

        GameObject hh = Rect("Header", howToPanel.transform);
        RectTransform hhr = (RectTransform)hh.transform;
        hhr.anchorMin = hhr.anchorMax = hhr.pivot = new Vector2(0.5f, 1f);
        hhr.anchoredPosition = new Vector2(0, -60);
        hhr.sizeDelta = new Vector2(800, 140);
        hh.AddComponent<Image>();
        Theme(hh, ThemedElement.Kind.Panel);
        Stretch(Text(hh.transform, "Cómo jugar", 64, th.chocolate).gameObject);

        GameObject infos = Rect("Cards", howToPanel.transform);
        RectTransform ir = (RectTransform)infos.transform;
        ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0.5f, 0.5f);
        ir.anchoredPosition = new Vector2(0, -10);
        ir.sizeDelta = new Vector2(1560, 520);
        HorizontalLayoutGroup ih = infos.AddComponent<HorizontalLayoutGroup>();
        ih.spacing = 40;
        ih.childAlignment = TextAnchor.MiddleCenter;
        ih.childControlWidth = ih.childControlHeight = false;
        ih.childForceExpandWidth = ih.childForceExpandHeight = false;

        InfoCard(infos.transform, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Reactions/react_happy.png"), Color.white,
            "1. Mira el pedido",
            "Cada cliente pide un pastel. En el <b>ticket</b> ves el tamaño, las capas (de abajo hacia arriba) y el topping.");
        InfoCard(infos.transform, AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "cake.png"), Color.white,
            "2. Arma el pastel",
            "Muévete con <b>WASD</b>.\n<b>Estación 1:</b> tamaño y capas.\n<b>Estación 2:</b> sabor de la capa de arriba.\n<b>Estación 3:</b> topping.");
        InfoCard(infos.transform, th.starSprite, th.caramel,
            "3. Entrégalo a tiempo",
            "Más parecido = más estrellas. Rápido = <b>propina</b>. 3 estrellas seguidas = <b>racha</b>. Cliente con corona = <b>VIP</b> x2.");

        tutorialNoteText = Text(howToPanel.transform, "", 28, th.chocolate);
        RectTransform tnr = tutorialNoteText.rectTransform;
        tnr.anchorMin = tnr.anchorMax = tnr.pivot = new Vector2(0.5f, 0f);
        tnr.anchoredPosition = new Vector2(0, 190);
        tnr.sizeDelta = new Vector2(1000, 50);

        Button repeat = NewButton(howToPanel.transform, "Repetir tutorial", 36, 100, false, false, ui.ResetTutorial);
        RectTransform rr = (RectTransform)repeat.transform;
        rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(1f, 0f);
        rr.anchoredPosition = new Vector2(-80, 70);
        rr.sizeDelta = new Vector2(380, 100);
        Object.DestroyImmediate(repeat.GetComponent<LayoutElement>());

        Button howBack = NewButton(howToPanel.transform, "Volver", 40, 100, true, false, ui.ShowMain);
        RectTransform hbr = (RectTransform)howBack.transform;
        hbr.anchorMin = hbr.anchorMax = hbr.pivot = Vector2.zero;
        hbr.anchoredPosition = new Vector2(80, 70);
        hbr.sizeDelta = new Vector2(300, 100);
        Object.DestroyImmediate(howBack.GetComponent<LayoutElement>());

        howBack.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = repeat, selectOnLeft = repeat };
        repeat.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = howBack, selectOnRight = howBack };
        howToPanel.SetActive(false);

        // Orden de dibujo: fondo, harina, decoraciones, paneles
        bg.transform.SetSiblingIndex(0);
        flour.transform.SetSiblingIndex(1);
        decor.transform.SetSiblingIndex(2);
        modes.SetActive(false);

        SetField(ui, "mainPanel", main);
        SetField(ui, "modesPanel", modes);
        SetField(ui, "firstMain", play);
        SetField(ui, "firstModes", normal);
        SetField(ui, "howToPanel", howToPanel);
        SetField(ui, "firstHowTo", howBack);
        SetField(ui, "tutorialNote", tutorialNoteText);

        foreach (GameObject go in new[] { bg, flour, decor, main, modes, howToPanel })
            Undo.RegisterCreatedObjectUndo(go, "Construir menú principal");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("MainMenuBuilder: menú principal construido y escena guardada.");
    }

    // --- Piezas ---

    static Button Card(Transform parent, string label, string icon, GameMode mode, bool primary, UnityAction onClick)
    {
        GameObject go = Rect("Card " + label, parent);
        ((RectTransform)go.transform).sizeDelta = new Vector2(310, 440);
        go.AddComponent<Image>();
        Button b = go.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(b.onClick, onClick);

        VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(28, 28, 44, 40);
        v.spacing = 8;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        GameObject ic = Rect("Icon", go.transform);
        Image img = ic.AddComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + icon + ".png");
        img.preserveAspect = true;
        img.raycastTarget = false;
        Prefer(ic, 150);

        TMP_Text name = Text(go.transform, label, 50, th.chocolate);
        Prefer(name.gameObject, 70);

        TMP_Text desc = Text(go.transform, "", 28, th.chocolate);
        desc.enableAutoSizing = true;
        desc.fontSizeMin = 18;
        desc.fontSizeMax = 28;
        Prefer(desc.gameObject, 130);

        // Candado (lo enciende ModeCard si el modo está bloqueado)
        GameObject lockGo = Rect("Lock", go.transform);
        lockGo.AddComponent<LayoutElement>().ignoreLayout = true;
        RectTransform lr = (RectTransform)lockGo.transform;
        lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(1f, 1f);
        lr.anchoredPosition = new Vector2(-20, -20);
        lr.sizeDelta = new Vector2(90, 90);
        Image lockImg = lockGo.AddComponent<Image>();
        lockImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Fx/lock.png");
        lockImg.preserveAspect = true;
        lockImg.raycastTarget = false;
        lockGo.SetActive(false);

        ModeCard card = go.AddComponent<ModeCard>();
        SetField(card, "mode", (int)mode);
        SetField(card, "description", desc);
        SetField(card, "lockIcon", lockGo);
        SetField(card, "icon", img);

        BakeryButtonFx fx = go.AddComponent<BakeryButtonFx>();
        fx.confirmSound = true;
        SetField(fx, "hoverScale", 1.06f);

        Theme(go, primary ? ThemedElement.Kind.ButtonPrimary : ThemedElement.Kind.ButtonSecondary);
        return b;
    }

    // Tarjeta informativa de "Cómo jugar" (no es botón): dibujo, título y explicación
    static void InfoCard(Transform parent, Sprite sprite, Color tint, string title, string body)
    {
        GameObject go = Rect("Info " + title, parent);
        ((RectTransform)go.transform).sizeDelta = new Vector2(460, 500);
        go.AddComponent<Image>();
        VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(40, 40, 44, 40);
        v.spacing = 10;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        GameObject ic = Rect("Icon", go.transform);
        Image img = ic.AddComponent<Image>();
        img.sprite = sprite;
        img.color = tint;
        img.preserveAspect = true;
        img.raycastTarget = false;
        Prefer(ic, 130);

        Prefer(Text(go.transform, title, 40, th.chocolate).gameObject, 56);

        TMP_Text b = Text(go.transform, body, 26, th.chocolate);
        b.enableAutoSizing = true;
        b.fontSizeMin = 16;
        b.fontSizeMax = 26;
        Prefer(b.gameObject, 210);

        Theme(go, ThemedElement.Kind.Panel);
    }

    static Button NewButton(Transform parent, string label, float size, float height, bool primary, bool confirm, UnityAction onClick)
    {
        GameObject go = Rect(label + "Button", parent);
        go.AddComponent<Image>();
        Button b = go.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(b.onClick, onClick);
        Prefer(go, height);

        TMP_Text t = Text(go.transform, label, size, th.chocolate);
        Stretch(t.gameObject);
        t.margin = new Vector4(24, 6, 24, 6);
        t.enableAutoSizing = true;
        t.fontSizeMin = 20;
        t.fontSizeMax = size;

        BakeryButtonFx fx = go.AddComponent<BakeryButtonFx>();
        fx.confirmSound = confirm;
        Theme(go, primary ? ThemedElement.Kind.ButtonPrimary : ThemedElement.Kind.ButtonSecondary);
        return b;
    }

    static void Decoration(Transform parent, string icon, Vector2 pos, float size, float angle, float phase)
    {
        GameObject go = Rect(icon, parent);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(1f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = Vector2.one * size;
        r.localEulerAngles = new Vector3(0, 0, angle);
        Image img = go.AddComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + icon + ".png");
        img.preserveAspect = true;
        img.raycastTarget = false;
        FloatBob bob = go.AddComponent<FloatBob>();
        SetField(bob, "phase", phase);
    }

    static void Vertical(params Button[] buttons)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            Navigation n = new Navigation { mode = Navigation.Mode.Explicit };
            n.selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length];
            n.selectOnDown = buttons[(i + 1) % buttons.Length];
            buttons[i].navigation = n;
        }
    }

    static TMP_Text Text(Transform parent, string text, float size, Color color)
    {
        GameObject go = Rect("Text", parent);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (th.font != null) t.font = th.font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    static void Theme(GameObject go, ThemedElement.Kind kind)
    {
        ThemedElement e = go.AddComponent<ThemedElement>();
        e.kind = kind;
        e.Apply();
    }

    static GameObject Rect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(GameObject go)
    {
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static void Prefer(GameObject go, float height)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
    }

    // Asigna un campo privado [SerializeField] como lo haría el Inspector
    static void SetField(Object target, string field, object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("MainMenuBuilder: no existe el campo " + field); return; }
        switch (value)
        {
            case Object o: p.objectReferenceValue = o; break;
            case int i: p.intValue = i; break;   // también enums
            case float f: p.floatValue = f; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
