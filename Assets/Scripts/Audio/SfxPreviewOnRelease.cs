using UnityEngine;
using UnityEngine.EventSystems;

// Al soltar el slider de efectos suena un ejemplo con el volumen nuevo.
// Usa las fuentes de UI para que también se oiga desde el menú de pausa.
public class SfxPreviewOnRelease : MonoBehaviour, IPointerUpHandler
{
    public void OnPointerUp(PointerEventData eventData) { AudioManager.Play(Sfx.Piece, true); }
}
