using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Marco caramelo alrededor del botón seleccionado, para saber dónde está el foco con teclado o mando.
// Vive en el Canvas de GameMenus (encima de todo) y se desliza de un botón a otro.
// Con el ratón se oculta: ahí ya se ve el botón que se hincha bajo el cursor.
[RequireComponent(typeof(Image))]
public class FocusRing : MonoBehaviour
{
    [SerializeField] float padding = 10f;     // cuánto sobresale del botón
    [SerializeField] float followSpeed = 18f;

    Image img;
    RectTransform rt, parent;
    bool usingMouse = true;
    bool wasVisible;

    void Awake()
    {
        img = GetComponent<Image>();
        img.raycastTarget = false;
        rt = (RectTransform)transform;
        parent = (RectTransform)transform.parent;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
    }

    void LateUpdate()   // después de que los botones cambien de escala
    {
        DetectInput();

        GameObject sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        RectTransform target = sel != null && sel.activeInHierarchy && sel.GetComponent<Selectable>() != null
            ? sel.transform as RectTransform : null;
        bool visible = target != null && !usingMouse && GameMenus.Instance != null && GameMenus.Instance.ShowFocusRing;

        img.enabled = visible;
        if (!visible) { wasVisible = false; return; }

        // Esquinas del botón en pantalla → coordenadas del Canvas de GameMenus
        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3[] c = new Vector3[4];
        target.GetWorldCorners(c);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, RectTransformUtility.WorldToScreenPoint(cam, c[0]), null, out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, RectTransformUtility.WorldToScreenPoint(cam, c[2]), null, out Vector2 max);

        float pulse = Mathf.Sin(Time.unscaledTime * 5f) * 3f;   // late un poco para llamar la atención
        Vector2 pos = (min + max) / 2f;
        Vector2 size = (max - min) + Vector2.one * (padding * 2f + pulse);

        if (!wasVisible) { rt.anchoredPosition = pos; rt.sizeDelta = size; }   // aparece directo, sin deslizarse desde lejos
        else
        {
            float k = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
            rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, pos, k);
            rt.sizeDelta = Vector2.Lerp(rt.sizeDelta, size, k);
        }
        wasVisible = true;
    }

    // El último dispositivo usado decide: ratón = sin marco, teclado/mando = con marco
    void DetectInput()
    {
        Mouse m = Mouse.current;
        if (m != null && (m.delta.ReadValue().sqrMagnitude > 4f || m.leftButton.wasPressedThisFrame))
            usingMouse = true;
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            usingMouse = false;
        Gamepad g = Gamepad.current;
        if (g != null && (g.dpad.ReadValue().sqrMagnitude > 0.25f || g.leftStick.ReadValue().sqrMagnitude > 0.25f
                          || g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame))
            usingMouse = false;
    }
}
