using UnityEngine;

public enum GameMode { Easy, Normal, Hard, Free, Endless }   // Endless va al final: los modos guardados son números

public static class GameSettings
{
    public static GameMode Mode = GameMode.Normal;

    public static bool HasTimer => Mode != GameMode.Free;

    // El modo libre no termina nunca
    public static bool EndsAfterOrders => Mode != GameMode.Free && Mode != GameMode.Endless;

    // Modo infinito: no termina por pedidos, sino al perder todas las vidas
    public static bool HasLives => Mode == GameMode.Endless;
    public const int StartingLives = 3;

    // Pasteles que hay que entregar para ganar
    public static int RequiredCakes => RequiredCakesFor(Mode);

    // Multiplicador del tiempo de cada pedido
    public static float TimeMultiplier => TimeMultiplierFor(Mode);

    // Versiones para cualquier modo (las usan las tarjetas del menú para describir cada modo)
    public static int RequiredCakesFor(GameMode mode) => mode == GameMode.Hard ? 5 : 3;

    // --- Récord por modo (se guarda en PlayerPrefs, igual que el volumen) ---

    public static int BestScore(GameMode mode) => PlayerPrefs.GetInt("record." + mode, 0);

    // Guarda la puntuación si supera el récord. Devuelve true si es récord nuevo.
    public static bool SubmitScore(GameMode mode, int score)
    {
        if (score <= BestScore(mode)) return false;
        PlayerPrefs.SetInt("record." + mode, score);
        PlayerPrefs.Save();
        return true;
    }

    public static float TimeMultiplierFor(GameMode mode)
    {
        switch (mode)
        {
            case GameMode.Easy: return 1.5f;
            case GameMode.Hard: return 0.6f;
            case GameMode.Endless: return 1.2f;   // empieza holgado; CustomerManager lo va reduciendo
            default: return 1f;
        }
    }
}
