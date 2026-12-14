using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CustomerWalker : MonoBehaviour
{
    [SerializeField] float speed = 2f;
    [SerializeField] float turnSpeed = 8f;

    [Header("Esquivar a otros clientes")]
    [SerializeField] float personalSpace = 0.9f;   // distancia a la que empieza a apartarse
    [SerializeField] float avoidStrength = 1.6f;

    // Todos los clientes que existen (la puerta los revisa para saber si abrirse)
    public static readonly List<CustomerWalker> All = new List<CustomerWalker>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); }

    // Multiplica la velocidad (por ejemplo, un cliente enojado se va más rápido)
    public float SpeedMultiplier { get; set; } = 1f;

    Animator animator;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void WalkTo(Vector3 target, Action onArrived)
    {
        WalkPath(new[] { target }, onArrived);
    }

    // Camina por varios puntos seguidos (afuera de la puerta → adentro → mostrador)
    public void WalkPath(Vector3[] points, Action onArrived)
    {
        StopAllCoroutines();
        StartCoroutine(PathRoutine(points, onArrived));
    }

    IEnumerator PathRoutine(Vector3[] points, Action onArrived)
    {
        SetSpeed(1f);
        foreach (Vector3 p in points)
            yield return WalkRoutine(p);
        SetSpeed(0f);
        if (onArrived != null) onArrived();
    }

    IEnumerator WalkRoutine(Vector3 target)
    {
        while (true)
        {
            Vector3 flat = new Vector3(target.x, transform.position.y, target.z);
            Vector3 dir = flat - transform.position;
            float dist = dir.magnitude;
            if (dist < 0.05f) break;

            // Hacia el destino, más un empujón para apartarse de los demás clientes.
            // Cerca del destino el empujón se apaga, para que siempre pueda llegar.
            Vector3 move = dir / dist + Avoidance() * avoidStrength * Mathf.Clamp01(dist / 1.2f);
            move.y = 0f;
            if (move.sqrMagnitude > 1f) move.Normalize();

            float step = speed * SpeedMultiplier * Time.deltaTime;
            if (step >= dist) transform.position = flat;   // le alcanza el paso: llega sin pasarse
            else transform.position += move * step;

            if (move.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, Quaternion.LookRotation(move), turnSpeed * Time.deltaTime);

            yield return null;
        }
    }

    // Separación de los clientes cercanos: se aleja de ellos y se hace a su derecha,
    // así dos clientes que se cruzan de frente se pasan de lado (cada uno por su derecha)
    Vector3 Avoidance()
    {
        Vector3 push = Vector3.zero;
        Vector3 right = transform.right;
        right.y = 0f;
        foreach (CustomerWalker other in All)
        {
            if (other == this) continue;
            Vector3 away = transform.position - other.transform.position;
            away.y = 0f;
            float d = away.magnitude;
            if (d >= personalSpace || d < 0.001f) continue;
            float strength = (personalSpace - d) / personalSpace;   // más fuerte mientras más cerca
            push += away / d * strength + right.normalized * strength * 0.8f;
        }
        return push;
    }

    void SetSpeed(float value)
    {
        if (animator != null) animator.SetFloat("velocidad", value);
    }
}
