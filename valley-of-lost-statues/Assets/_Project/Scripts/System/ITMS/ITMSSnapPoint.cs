using UnityEngine;

// Punto de encaje para objetos manipulables con ITMS.
// ITMSInteractable consulta estos puntos para saber si puede encajarse,
// qué rotaciones son válidas y dónde debe colocarse exactamente al hacer snap.
[ExecuteAlways]
public class ITMSSnapPoint : MonoBehaviour
{
    #region Snap Configuration

    [Header("Snap Settings")]
    public string allowedType = "Default"; // Tipo de objeto compatible con este SnapPoint.
    public float snapRadius = 1.0f; // Radio de detección para snap.
    public Vector3 snapLocalOffset = Vector3.zero; // Offset local aplicado al snap.

    [Range(0f, 360f)]
    public float[] allowedRotationsY = new float[] { 0f }; // Rotación Y exacta para snap.
    public bool lockRotationOnSnap = true; // Bloquea rotación al confirmar el snap.

    [Header("Gizmo")]
    public Color gizmoColor = new Color(0f, 0.8f, 1f, 0.25f); // Color del gizmo.
    public bool isOccupied = false; // Indica si hay un objeto dentro del SnapPoint.

    [HideInInspector] public Collider snapCollider; // Collider del SnapPoint, activado solo cuando corresponde

    #endregion

    #region Initialization

    // Inicializa el collider del punto de snap.
    // Empieza desactivado y configurado como trigger para que solo participe cuando un ITMSInteractable válido lo necesite.
    private void Awake()
    {
        snapCollider = GetComponent<Collider>();
        if (snapCollider != null)
        {
            // El collider solo se activa cuando ITMSInteractable está seleccionado y es compatible.
            snapCollider.enabled = false; // Collider desactivado por defecto
            snapCollider.isTrigger = true;
        }
    }

    #endregion

    #region Snap Position and Rotation

    // Devuelve la posición exacta de encaje en mundo.
    // ITMSInteractable la usa al aplicar o confirmar un snap.
    public Vector3 GetSnapWorldPosition()
    {
        // Calcula la posición final en mundo del objeto considerando offset local
        return transform.TransformPoint(snapLocalOffset);
    }

    // Devuelve la rotación final del objeto encajado.
    // Conserva la inclinación del SnapPoint y aplica la rotación Y validada por TryGetMatchingRotation().
    public Quaternion GetSnapWorldRotation(float snappedYRotation)
    {
        Vector3 e = transform.eulerAngles;
        return Quaternion.Euler(e.x, snappedYRotation, e.z);
    }

    #endregion

    #region Compatibility and Occupation

    // Comprueba si un ITMSInteractable puede usar este punto de snap.
    // Si allowedType está vacío o en Default, acepta cualquier tipo.
    public bool IsCompatible(ITMSInteractable obj)
    {
        if (obj == null) return false;
        // Default funciona como tipo comodín para aceptar cualquier interactuable.
        if (string.IsNullOrEmpty(allowedType) || allowedType == "Default") return true;
        return obj.allowedType == allowedType;
    }

    // Marca o desmarca este punto como ocupado por un objeto encajado.
    public void SetOccupied(bool occupied)
    {
        // Marca o desmarca el SnapPoint como ocupado
        isOccupied = occupied;
    }

    // Busca la rotación permitida más cercana a la rotación actual del objeto.
    // ITMSInteractable usa esta validación antes de aplicar el snap.
    public bool TryGetMatchingRotation(float objectYRotation, float threshold, out float matchedRotation)
    {
        matchedRotation = 0f;

        if (allowedRotationsY == null || allowedRotationsY.Length == 0)
            return false;

        float bestDiff = Mathf.Infinity;
        bool found = false;

        foreach (float rotation in allowedRotationsY)
        {
            // DeltaAngle compara correctamente rotaciones aunque crucen 0/360 grados.
            float diff = Mathf.Abs(Mathf.DeltaAngle(objectYRotation, rotation));
            if (diff <= threshold && diff < bestDiff)
            {
                bestDiff = diff;
                matchedRotation = rotation;
                found = true;
            }
        }

        return found;
    }

    #endregion

    #region Collider Activation

    // Activa o desactiva el collider del SnapPoint para el objeto seleccionado.
    // ITMSInteractable lo llama durante el arrastre para habilitar solo snaps compatibles y con rotación válida.
    public void UpdateColliderForObject(ITMSInteractable obj)
    {
        if (snapCollider == null || obj == null)
            return;

        // Solo el objeto actualmente seleccionado por ITMS puede activar puntos de snap.
        if (!obj.IsSelected)
        {
            snapCollider.enabled = false;
            return;
        }

        // Si el tipo no coincide, este punto no debe ser detectable por el objeto.
        if (!IsCompatible(obj))
        {
            snapCollider.enabled = false;
            return;
        }

        // El collider solo se activa si la rotación del objeto entra dentro del margen permitido.
        snapCollider.enabled = TryGetMatchingRotation(
            obj.transform.eulerAngles.y,
            obj.rotationSnapThreshold,
            out _
        );
    }

    #endregion

    #region Editor Gizmos

    // Dibuja en el editor el radio de snap, la posición final de encaje y las rotaciones permitidas.
    private void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, snapRadius);

        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(GetSnapWorldPosition(), 0.05f);

        if (allowedRotationsY == null || allowedRotationsY.Length == 0)
            return;

        Gizmos.color = Color.green;

        // Cada línea verde muestra una rotación Y permitida para encajar el objeto.
        foreach (float rotY in allowedRotationsY)
        {
            Vector3 dir = Quaternion.Euler(0f, rotY, 0f) * Vector3.forward * 0.4f;
            Gizmos.DrawLine(GetSnapWorldPosition(), GetSnapWorldPosition() + dir);
        }
    }

    #endregion
}
