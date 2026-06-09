using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CollisionResolver : MonoBehaviour
{
    [Header("Ajustes")]
    public float moveSpeed = 1f;          // Velocidad de separación
    public float checkInterval = 0.02f;   // Tiempo entre comprobaciones
    public float minOverlapXZ = 0.01f;    // Umbral mínimo de solapamiento en XZ
    public float topMarginY = 0.01f;      // Tolerancia para considerar objetos apilados

    private Collider selfCollider;
    private float timer = 0f;

    private void Awake()
    {
        selfCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer < checkInterval) return;
        timer = 0f;

        ResolveOverlap();
    }

    private void ResolveOverlap()
    {
        // Reducir ligeramente extents para ignorar bordes
        Vector3 reducedExtents = selfCollider.bounds.extents * 0.95f;

        Collider[] overlaps = Physics.OverlapBox(
            selfCollider.bounds.center,
            reducedExtents,
            transform.rotation,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        foreach (var other in overlaps)
        {
            if (other == selfCollider) continue;

            // Solo procesar si el otro collider tiene ITMSInteractable
            ITMSInteractable otherInteractable = other.GetComponent<ITMSInteractable>();
            ITMSInteractable selfInteractable = selfCollider.GetComponent<ITMSInteractable>();
            if (otherInteractable == null || selfInteractable == null) continue;

            Bounds a = selfCollider.bounds;
            Bounds b = other.bounds;

            // Evitar separar si está encima de otro
            float aBottom = a.min.y;
            float bTop = b.max.y;
            if (aBottom >= bTop - topMarginY) continue;

            // Penetración en el plano XZ
            float overlapX = Mathf.Max(0, Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x));
            float overlapZ = Mathf.Max(0, Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z));

            if (overlapX > minOverlapXZ && overlapZ > minOverlapXZ)
            {
                Vector3 dir = (a.center - b.center).normalized;
                dir.y = 0f;

                Vector3 newPos = transform.position + dir * moveSpeed * Time.deltaTime;
                newPos.y = transform.position.y;
                transform.position = newPos;
            }
        }
    }
}
