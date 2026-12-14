using UnityEngine;

// Decoración que flota arriba y abajo y se balancea (pasteles, rodillo, batidor del menú)
public class FloatBob : MonoBehaviour
{
    [SerializeField] float height = 12f;     // píxeles
    [SerializeField] float degrees = 6f;
    [SerializeField] float speed = 0.8f;
    [SerializeField] float phase;            // desfase para que no se muevan todos igual

    Vector2 start;
    float baseAngle;
    RectTransform rt;

    void Awake()
    {
        rt = (RectTransform)transform;
        start = rt.anchoredPosition;
        baseAngle = rt.localEulerAngles.z;
    }

    void Update()
    {
        float s = Mathf.Sin((Time.unscaledTime + phase) * speed);
        rt.anchoredPosition = start + Vector2.up * s * height;
        rt.localRotation = Quaternion.Euler(0f, 0f, baseAngle + Mathf.Cos((Time.unscaledTime + phase) * speed) * degrees);
    }
}
