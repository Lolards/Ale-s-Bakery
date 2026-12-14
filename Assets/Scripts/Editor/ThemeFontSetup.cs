using UnityEditor;
using UnityEngine;
using TMPro;

// Script de editor (no va en el juego): la primera vez que Unity compila, crea el Font Asset
// de TextMeshPro a partir de Fredoka-SemiBold.ttf y lo asigna al UITheme.
// Usa el mismo menú que harías a mano: Create > TextMeshPro > Font Asset > SDF.
// Si el tema ya tiene fuente, no hace nada.
[InitializeOnLoad]
static class ThemeFontSetup
{
    const string ThemePath = "Assets/Resources/UITheme.asset";
    const string FontPath = "Assets/UI/Fonts/Fredoka-SemiBold.ttf";
    const string FontAssetPath = "Assets/UI/Fonts/Fredoka-SemiBold SDF.asset";

    // Caracteres que se agregan al atlas desde el inicio (el resto se agrega solo, es dinámico)
    const string Characters =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
        "ñÑáéíóúÁÉÍÓÚüÜ¿¡·…–—“”‘’";

    static ThemeFontSetup()
    {
        // Espera a que el editor termine de cargar antes de tocar assets
        EditorApplication.delayCall += Run;
    }

    [MenuItem("Tools/Ale's Bakery/Crear fuente del tema")]
    static void Run()
    {
        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
        if (theme == null || theme.font != null) return;

        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (fontAsset == null)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) return;   // todavía no se importó el .ttf

            Selection.activeObject = font;
            if (!EditorApplication.ExecuteMenuItem("Assets/Create/TextMeshPro/Font Asset/SDF"))
            {
                Debug.LogWarning("ThemeFontSetup: no se pudo crear el Font Asset. Hazlo a mano con clic derecho en " + FontPath);
                return;
            }
            fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (fontAsset == null) return;

            fontAsset.TryAddCharacters(Characters, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.Log("ThemeFontSetup: la fuente no tiene: " + missing);
            EditorUtility.SetDirty(fontAsset);
        }

        theme.font = fontAsset;
        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        Debug.Log("ThemeFontSetup: Fredoka asignada al UITheme.", theme);

        // Aplica la fuente nueva a todo lo que ya usa el tema
        foreach (ThemedElement e in Object.FindObjectsByType<ThemedElement>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            e.Apply();
    }
}
