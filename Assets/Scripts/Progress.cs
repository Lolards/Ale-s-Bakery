using UnityEngine;

// Progreso del jugador entre partidas (se guarda en PlayerPrefs, igual que el volumen y el récord):
// estadísticas, modo Difícil desbloqueado, toppings desbloqueados y si ya vio el tutorial.
public static class Progress
{
    const string CakesKey = "stats.cakes";
    const string StarsKey = "stats.stars";
    const string StreakKey = "stats.bestStreak";
    const string GamesKey = "stats.games";
    const string HardKey = "unlock.hard";
    const string TutorialKey = "tutorial.done";

    // Toppings: los primeros 6 desde el inicio, y 2 más cada 15 estrellas juntadas
    public const int StartingToppings = 6;
    public const int ToppingsPerStep = 2;
    public const int StarsPerStep = 15;

    public static int TotalCakes => PlayerPrefs.GetInt(CakesKey, 0);
    public static int TotalStars => PlayerPrefs.GetInt(StarsKey, 0);
    public static int BestStreak => PlayerPrefs.GetInt(StreakKey, 0);
    public static int GamesPlayed => PlayerPrefs.GetInt(GamesKey, 0);

    public static bool HardUnlocked => PlayerPrefs.GetInt(HardKey, 0) == 1;
    public static bool TutorialDone
    {
        get => PlayerPrefs.GetInt(TutorialKey, 0) == 1;
        set { PlayerPrefs.SetInt(TutorialKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool IsUnlocked(GameMode mode) => mode != GameMode.Hard || HardUnlocked;

    // Cuántos toppings (de los primeros de la lista) se pueden usar con cierta cantidad de estrellas
    public static int UnlockedToppings(int total, int stars)
    {
        return Mathf.Clamp(StartingToppings + ToppingsPerStep * (stars / StarsPerStep), 0, total);
    }

    public static int UnlockedToppings(int total) => UnlockedToppings(total, TotalStars);

    // Estrellas que faltan para el siguiente desbloqueo de toppings
    public static int StarsToNextTopping(int total)
    {
        if (UnlockedToppings(total) >= total) return 0;
        return StarsPerStep - TotalStars % StarsPerStep;
    }

    public static void RecordDelivery(int stars, int streak)
    {
        PlayerPrefs.SetInt(CakesKey, TotalCakes + 1);
        PlayerPrefs.SetInt(StarsKey, TotalStars + stars);
        if (streak > BestStreak) PlayerPrefs.SetInt(StreakKey, streak);
        PlayerPrefs.Save();
    }

    // Devuelve true si en esta partida se desbloqueó el modo Difícil
    public static bool RecordGame(GameMode mode, bool victory)
    {
        PlayerPrefs.SetInt(GamesKey, GamesPlayed + 1);
        bool unlockedNow = false;
        if (victory && (mode == GameMode.Normal || mode == GameMode.Hard) && !HardUnlocked)
        {
            PlayerPrefs.SetInt(HardKey, 1);
            unlockedNow = true;
        }
        PlayerPrefs.Save();
        return unlockedNow;
    }
}
