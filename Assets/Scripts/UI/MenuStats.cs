using UnityEngine;
using TMPro;

// Estadísticas del jugador en el menú principal (pasteles, estrellas y mejor racha)
[RequireComponent(typeof(TMP_Text))]
public class MenuStats : MonoBehaviour
{
    void OnEnable()
    {
        TMP_Text t = GetComponent<TMP_Text>();
        t.text = Progress.TotalCakes == 0
            ? "¡Tu primer turno en la panadería te espera!"
            : "Pasteles: " + Progress.TotalCakes + "   ·   Estrellas: " + Progress.TotalStars +
              "   ·   Mejor racha: " + Progress.BestStreak;
    }
}
