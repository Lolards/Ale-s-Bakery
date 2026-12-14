using UnityEngine;

// Pose de "cargar la caja con las dos manos", hecha desde código (sin animaciones extra).
// Al empezar se calcula UNA pose fija para cada brazo (al frente, un poco abajo y hacia el centro)
// y en LateUpdate, después de que el Animator puso la pose de caminar, se vuelve a imponer:
// así los brazos quedan quietos sosteniendo la caja y ya no se balancean. Las piernas no se tocan.
[DefaultExecutionOrder(10000)]   // corre después de los demás scripts
public class CarryPose : MonoBehaviour
{
    [SerializeField] float forward = 1f;     // cuánto apuntan los brazos al frente...
    [SerializeField] float down = 0.45f;     // ...y hacia abajo
    [SerializeField] float inward = 0.25f;   // un poco hacia el centro (abrazan la caja)

    Transform leftArm, rightArm;
    Quaternion leftHold, rightHold;   // rotación local fija de cada brazo mientras carga
    float weight;
    bool ready;

    void Start()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>())
        {
            if (t.name == "arm-left") leftArm = t;
            else if (t.name == "arm-right") rightArm = t;
        }
        if (leftArm == null || rightArm == null)
        {
            Debug.LogWarning("CarryPose: " + name + " no tiene huesos arm-left / arm-right.");
            enabled = false;
            return;
        }
        // El cliente está quieto en el mostrador con los brazos colgando: a partir de esa pose
        // se calcula la rotación que los deja al frente, y se guarda en espacio local (relativa al torso)
        leftHold = HoldRotation(leftArm, -1f);
        rightHold = HoldRotation(rightArm, 1f);
        ready = true;
    }

    Quaternion HoldRotation(Transform arm, float side)
    {
        Vector3 toCenter = -side * transform.right;   // el brazo izquierdo se cierra hacia +right
        Vector3 desired = (transform.forward * forward + Vector3.down * down + toCenter * inward).normalized;
        Vector3 along = Vector3.down;                 // colgando, el brazo apunta hacia abajo
        Quaternion world = Quaternion.FromToRotation(along, desired) * arm.rotation;
        return Quaternion.Inverse(arm.parent.rotation) * world;
    }

    void LateUpdate()   // después del Animator: la pose fija gana sobre el balanceo de caminar
    {
        if (!ready) return;
        weight = Mathf.MoveTowards(weight, 1f, Time.deltaTime * 5f);   // 0.2 s en levantar los brazos
        leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, leftHold, weight);
        rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, rightHold, weight);
    }

    // Altura y centro de los hombros (los huesos de los brazos)
    public static bool TryGetShoulders(GameObject character, out Vector3 center, out float width)
    {
        Transform left = null, right = null;
        foreach (Transform t in character.GetComponentsInChildren<Transform>())
        {
            if (t.name == "arm-left") left = t;
            else if (t.name == "arm-right") right = t;
        }
        center = default;
        width = 0f;
        if (left == null || right == null) return false;
        center = (left.position + right.position) / 2f;
        width = Vector3.Distance(left.position, right.position);
        return true;
    }
}
