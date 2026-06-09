using UnityEngine;
using System.Collections;

// Controla la expansión visual de la purificación sobre uno o varios materiales.
// CrystalPurification puede llamar a StartPurification() para lanzar este efecto.
public class Interactor : MonoBehaviour
{
    #region Material References

    public Material[] targetMaterials;

    #endregion

    #region Purification Settings

    [Header("Purification")]
    public float maxRadius = 50f;
    public float baseSpeed = 2f;

    #endregion

    #region Acceleration Settings

    [Header("Acceleration")]
    [Tooltip("Cuánto aumenta la velocidad por segundo")]
    public float acceleration = 3f;

    [Tooltip("Límite opcional de velocidad máxima. Pon 0 para que no tenga límite")]
    public float maxSpeed = 0f;

    #endregion

    #region Runtime State

    private float radius = 0f;
    private float currentSpeed = 0f;

    public float CurrentRadius => radius;

    #endregion

    #region Unity Lifecycle

    void Start()
    {
        foreach (var mat in targetMaterials)
        {
            if (mat != null)
            {
                // El shader empieza con radio cero para que la purificación no aparezca desde el inicio.
                mat.SetFloat("_radius", 0f);

                Renderer r = GetComponent<Renderer>();
                Vector3 center = transform.position;

                // Si hay Renderer, se usa el centro real de sus bounds como posición inicial del efecto.
                if (r != null)
                {
                    center = r.bounds.center;
                }

                mat.SetVector("_position", center);
            }
        }
    }

    #endregion

    #region Purification Control

    public void StartPurification()
    {
        // Evita que haya varias rutinas de expansión ejecutándose al mismo tiempo.
        StopAllCoroutines();
        StartCoroutine(PurificationRoutine());
    }

    private IEnumerator PurificationRoutine()
    {
        radius = 0f;
        currentSpeed = baseSpeed;

        while (radius < maxRadius)
        {
            // La velocidad aumenta cada vez más con el tiempo
            currentSpeed += acceleration * Time.deltaTime;

            // Si maxSpeed es mayor que cero, se usa como límite superior de velocidad.
            if (maxSpeed > 0f)
            {
                currentSpeed = Mathf.Min(currentSpeed, maxSpeed);
            }

            radius += currentSpeed * Time.deltaTime;
            radius = Mathf.Min(radius, maxRadius);

            foreach (var mat in targetMaterials)
            {
                if (mat != null)
                {
                    // Estos valores alimentan el shader que dibuja la expansión de purificación.
                    mat.SetFloat("_radius", radius);
                    mat.SetVector("_position", transform.position);
                }
            }

            yield return null;
        }

        radius = maxRadius;

        foreach (var mat in targetMaterials)
        {
            if (mat != null)
            {
                // Asegura que el shader termina exactamente en el radio máximo.
                mat.SetFloat("_radius", radius);
                mat.SetVector("_position", transform.position);
            }
        }
    }

    #endregion

    #region Editor Gizmos

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }

    #endregion
}