using UnityEngine;
using UnityEngine.Animations.Rigging;

// Controla el rig del brazo usado durante el apuntado.
// CombatController activa o desactiva este componente, decide si usa un AimPoint externo
// y le pasa el punto del mundo al que debe orientar el brazo.
public class BowArmAimController : MonoBehaviour
{
    #region References

    [Header("References")]
    [SerializeField] private Rig armRig;
    [SerializeField] private Transform shoulder;
    [SerializeField] private Transform handTarget;
    [SerializeField] private Transform aimTarget;
    [SerializeField] private Transform defaultAimTarget;

    #endregion

    #region Placement Settings

    [Header("Placement")]
    [SerializeField] private float handDistanceFromShoulder = 0.65f;
    [SerializeField] private Vector3 handOffset = Vector3.zero;
    [SerializeField] private float targetSmoothSpeed = 20f;

    #endregion

    #region Rig Blend Settings

    [Header("Rig Blend")]
    [SerializeField] private float rigBlendSpeed = 10f;

    #endregion

    #region Rotation Offset Settings

    [Header("Rotation Offset")]
    [SerializeField] private Vector3 handRotationOffsetEuler;

    #endregion

    #region Runtime State

    private bool isAiming;
    private bool useExternalAimPoint;
    private Vector3 desiredAimPoint;

    #endregion

    #region Public Aim Control

    // Activa o desactiva el modo de apuntado del brazo.
    // CombatController llama a este método al empezar o cancelar el apuntado.
    public void SetAiming(bool aiming)
    {
        isAiming = aiming;
    }

    // Define si el brazo debe apuntar a un punto externo o al objetivo por defecto.
    // CombatController lo activa cuando hay un objetivo de autoaim seleccionado.
    public void SetUseExternalAimPoint(bool value)
    {
        useExternalAimPoint = value;
    }

    // Guarda el punto del mundo al que debe mirar el brazo cuando se usa apuntado externo.
    // CombatController actualiza este valor con el AimPoint del objetivo o con el punto suavizado de apuntado.
    public void SetAimPoint(Vector3 worldPoint)
    {
        desiredAimPoint = worldPoint;
    }

    #endregion

    #region Rig Update

    // Actualiza el rig después de las animaciones del frame.
    // Mezcla el peso del rig, suaviza el objetivo y coloca la mano en dirección al punto final.
    private void LateUpdate()
    {
        // Sin las referencias esenciales no se puede calcular ni aplicar el apuntado del brazo.
        // Sin estas referencias no se puede calcular ni aplicar el apuntado del brazo.
        if (armRig == null || shoulder == null || handTarget == null || aimTarget == null)
            return;

        // El rig entra o sale del apuntado progresivamente en lugar de cambiar de forma instantánea.
        // El peso del rig entra o sale progresivamente para evitar cortes bruscos en la animación.
        float targetWeight = isAiming ? 1f : 0f;
        armRig.weight = Mathf.MoveTowards(
            armRig.weight,
            targetWeight,
            rigBlendSpeed * Time.deltaTime
        );

        // Cuando el rig ya no influye visualmente, se evita actualizar objetivos innecesariamente.
        // Si el rig ya no tiene influencia visible, se evita seguir actualizando objetivos.
        if (armRig.weight <= 0.001f)
            return;

        Vector3 finalAimPoint;

        // Se elige entre el punto indicado por otro controlador o el objetivo fijo de reposo/apuntado.
        // Con autoaim o apuntado externo, CombatController proporciona el punto final.
        if (useExternalAimPoint)
        {
            finalAimPoint = desiredAimPoint;
        }
        else
        {
            // Sin objetivo externo, se usa el objetivo por defecto colocado en la escena.
            if (defaultAimTarget == null)
                return;

            finalAimPoint = defaultAimTarget.position;
        }

        // Suaviza el movimiento del objetivo del rig hacia el punto que se debe seguir.
        // Suaviza el movimiento del objetivo del rig hacia el punto elegido.
        aimTarget.position = Vector3.Lerp(
            aimTarget.position,
            finalAimPoint,
            targetSmoothSpeed * Time.deltaTime
        );

        Vector3 dir = aimTarget.position - shoulder.position;

        // Evita calcular una rotación sin dirección válida si objetivo y hombro coinciden.
        // Evita calcular una rotación si el objetivo y el hombro están prácticamente en la misma posición.
        if (dir.sqrMagnitude < 0.0001f)
            return;

        dir.Normalize();

        // Mantiene la mano a una distancia fija del hombro y aplica el desplazamiento configurado.
        // Mantiene la mano a una distancia fija desde el hombro y aplica el offset manual configurado.
        Vector3 desiredHandPos = shoulder.position + dir * handDistanceFromShoulder + handOffset;

        handTarget.position = Vector3.Lerp(
            handTarget.position,
            desiredHandPos,
            targetSmoothSpeed * Time.deltaTime
        );

        // Orienta la mano hacia el objetivo y añade el ajuste manual necesario para encajar el arco.
        // La rotación final mira hacia el objetivo y suma el offset necesario para encajar el arco/tirachinas.
        Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);
        Quaternion offsetRot = Quaternion.Euler(handRotationOffsetEuler);
        handTarget.rotation = lookRot * offsetRot;
    }

    #endregion
}
