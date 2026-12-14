using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    [SerializeField] string gameScene = "Game";      // nombre exacto de tu escena de juego
    [SerializeField] string menuScene = "MainMenu";  // nombre exacto de la escena del menú

    public void PlayEasy()   { Play(GameMode.Easy); }
    public void PlayNormal() { Play(GameMode.Normal); }
    public void PlayHard()   { Play(GameMode.Hard); }
    public void PlayFree()   { Play(GameMode.Free); }
    public void PlayEndless() { Play(GameMode.Endless); }

    void Play(GameMode mode)
    {
        GameSettings.Mode = mode;
        Load(gameScene);
    }

    // Cambia de escena con la cortinilla de mantel (si existe GameMenus) o directo
    void Load(string scene)
    {
        if (GameMenus.Instance != null) GameMenus.Instance.LoadScene(scene);
        else SceneManager.LoadScene(scene);
    }

    // Botón "Ajustes" del menú principal
    public void OpenSettings()
    {
        if (GameMenus.Instance != null) GameMenus.Instance.OpenSettings();
    }

    // Botón "Menú" del juego: abre la pausa (Reanudar / Ajustes / Salir al menú)
    public void OpenPause()
    {
        if (GameMenus.Instance != null) GameMenus.Instance.OpenPause();
        else GoToMenu();
    }

    public void GoToMenu()
    {
        Load(menuScene);
    }

    public void Retry()
    {
        Load(gameScene); // el modo elegido se conserva en GameSettings
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}