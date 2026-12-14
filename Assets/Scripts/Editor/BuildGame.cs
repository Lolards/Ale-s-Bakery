using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Script de editor: compila el juego para Windows y lo deja comprimido, listo para subir a GitHub Releases.
//   Tools > Ale's Bakery > Build para Windows
// Resultado: Builds/Windows/ (el juego) y Builds/AlesBakery-Windows.zip (lo que se sube).
// La carpeta Builds/ está en el .gitignore, así que no se sube al repo.
static class BuildGame
{
    const string ProductName = "Ale's Bakery";
    const string Version = "1.0";

    [MenuItem("Tools/Ale's Bakery/Build para Windows")]
    static void BuildWindows()
    {
        // Sin el módulo "Windows Build Support (Mono)" de Unity Hub no se puede compilar para Windows
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            EditorUtility.DisplayDialog("Falta un módulo",
                "Instala \"Windows Build Support (Mono)\" desde Unity Hub:\nInstalls → ⚙ de 6000.3.28f1 → Add modules.\n\nLuego reinicia Unity y vuelve a intentarlo.",
                "OK");
            return;
        }

        // Nombre y versión que se ven en la ventana y en el ejecutable
        PlayerSettings.productName = ProductName;
        PlayerSettings.bundleVersion = Version;

        string project = Path.GetDirectoryName(Application.dataPath);
        string folder = Path.Combine(project, "Builds", "Windows");
        string zip = Path.Combine(project, "Builds", "AlesBakery-Windows.zip");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);   // build limpia, sin restos de otra

        // Las escenas marcadas en Build Profiles (MainMenu primero, luego SampleScene)
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            locationPathName = Path.Combine(folder, "AlesBakery.exe"),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Build falló", "Revisa la Console para ver los errores.", "OK");
            return;
        }

        // Comprime toda la carpeta (el .exe solo no funciona: necesita AlesBakery_Data y los .dll)
        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(folder, zip, System.IO.Compression.CompressionLevel.Optimal, true);

        long mb = new FileInfo(zip).Length / (1024 * 1024);
        Debug.Log("BuildGame: listo → " + zip + " (" + mb + " MB)");
        EditorUtility.RevealInFinder(zip);
        EditorUtility.DisplayDialog("¡Build lista!",
            "Se creó AlesBakery-Windows.zip (" + mb + " MB) en la carpeta Builds.\nSúbelo a GitHub → Releases.", "OK");
    }
}
