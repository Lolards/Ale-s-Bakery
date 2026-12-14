using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Botón que "se hincha como masa": crece con rebote al pasar el ratón o al seleccionarlo con teclado/mando,
// y se aplasta un poco al pulsarlo. Usa tiempo real para funcionar también en pausa.
// Solo cambia la escala, que no afecta a los Layout Groups (no recalcula la interfaz).
public class BakeryButtonFx : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler,
                              IPointerDownHandler, IPointerUpHandler, ISubmitHandler, IIntroScale
{
    [SerializeField] float hoverScale = 1.08f;
    [Tooltip("Suena la campanita de horno al confirmar (en lugar del clic normal)")]
    public bool confirmSound;

    // Mientras el menú hace su animación de entrada, no suena el "pop" al seleccionar
    public static float SilentUntil;

    Vector3 from = Vector3.one, to = Vector3.one, current = Vector3.one;
    float t = 1f, duration = 0.15f;
    bool bounce;
    Selectable selectable;

    public float IntroScale { get; set; } = 1f;   // lo usa la animación de entrada del menú

    void Awake()
    {
        selectable = GetComponent<Selectable>();
        Button b = GetComponent<Button>();
        if (confirmSound && b != null) b.onClick.AddListener(() => AudioManager.Play(Sfx.Confirm, true));
    }

    void OnDisable()
    {
        current = to = Vector3.one;
        t = 1f;
        transform.localScale = Vector3.one * IntroScale;
    }

    bool IsSelected => EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;

    // El ratón selecciona el botón: así ratón y teclado comparten el mismo estado y la misma animación
    public void OnPointerEnter(PointerEventData e)
    {
        if (selectable != null && selectable.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData e)
    {
        Go(Vector3.one * hoverScale, 0.15f, true);
        if (Time.unscaledTime > SilentUntil) AudioManager.Play(Sfx.Hover, true);
    }

    public void OnDeselect(BaseEventData e) { Go(Vector3.one, 0.12f, false); }

    public void OnPointerDown(PointerEventData e) { Go(new Vector3(1.04f, 0.95f, 1f), 0.06f, false); }

    public void OnPointerUp(PointerEventData e) { Go(Vector3.one * (IsSelected ? hoverScale : 1f), 0.12f, true); }

    // Con teclado/mando (Enter, A) también se aplasta y vuelve
    public void OnSubmit(BaseEventData e)
    {
        if (isActiveAndEnabled) StartCoroutine(Squash());
    }

    IEnumerator Squash()
    {
        Go(new Vector3(1.04f, 0.95f, 1f), 0.06f, false);
        yield return new WaitForSecondsRealtime(0.06f);
        Go(Vector3.one * hoverScale, 0.12f, true);
    }

    void Go(Vector3 target, float time, bool withBounce)
    {
        from = current;
        to = target;
        duration = time;
        bounce = withBounce;
        t = 0f;
    }

    void Update()
    {
        if (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / duration);
            float k = bounce ? EaseOutBack(t) : 1f - (1f - t) * (1f - t);
            current = Vector3.LerpUnclamped(from, to, k);
        }
        transform.localScale = current * IntroScale;
    }

    // Se pasa un poco del objetivo y regresa: el "rebote" de la masa
    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }
}

// Lo implementan los elementos que animan su propia escala, para que la entrada del menú no la pise
public interface IIntroScale
{
    float IntroScale { get; set; }
}
