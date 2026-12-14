using UnityEngine;
using TMPro;

// Tarjeta de modo del menú: escribe su descripción a partir de GameSettings,
// así si cambian los tiempos o los pasteles requeridos, la tarjeta se actualiza sola.
public class ModeCard : MonoBehaviour
{
    [SerializeField] GameMode mode;
    [SerializeField] TMP_Text description;
    [SerializeField] GameObject lockIcon;    // candado (solo en la tarjeta Difícil)
    [SerializeField] UnityEngine.UI.Image icon;

    void OnEnable()
    {
        bool unlocked = Progress.IsUnlocked(mode);
        if (description != null)
            description.text = unlocked ? Describe(mode) : "Gana una partida en\n<b>Normal</b> para desbloquear";
        GetComponent<UnityEngine.UI.Button>().interactable = unlocked;
        if (lockIcon != null) lockIcon.SetActive(!unlocked);
        if (icon != null) icon.color = unlocked ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.6f);
    }

    public static string Describe(GameMode mode)
    {
        if (mode == GameMode.Free) return "Sin reloj ni final\nPara practicar";
        if (mode == GameMode.Endless)
        {
            string e = "Sin final · " + GameSettings.StartingLives + " vidas\nCada pedido, más rápido";
            int b = GameSettings.BestScore(mode);
            if (b > 0) e += "\n<color=#E86A7E>Récord: " + b + "</color>";
            return e;
        }
        float t = GameSettings.TimeMultiplierFor(mode);
        string time = Mathf.Approximately(t, 1f) ? "Tiempo normal" : "Tiempo ×" + t.ToString("0.#");
        string text = time + "\nGana con " + GameSettings.RequiredCakesFor(mode) + " pasteles";
        int best = GameSettings.BestScore(mode);
        if (best > 0) text += "\n<color=#E86A7E>Récord: " + best + "</color>";
        return text;
    }
}
