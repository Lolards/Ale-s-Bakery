using UnityEngine;
using UnityEngine.SceneManagement;

// Al cargar la escena del juego (la que tiene CustomerManager), crea solo:
// la guía de estaciones, el tutorial y el vapor. Así no hay que agregar nada a mano a la escena.
static class GameplayExtras
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { SceneManager.sceneLoaded -= OnLoaded; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);   // la primera escena ya cargó
    }

    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Object.FindAnyObjectByType<CustomerManager>() == null) return;
        if (Object.FindAnyObjectByType<StationGuide>() != null) return;   // ya existe

        GameObject go = new GameObject("GameplayExtras");
        go.AddComponent<StationGuide>();
        go.AddComponent<Tutorial>();
        go.AddComponent<KitchenSteam>();
    }
}
