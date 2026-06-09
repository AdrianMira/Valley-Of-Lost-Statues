using System.Collections.Generic;
using UnityEngine;

// Desvanece obstáculos que se colocan entre la cámara y su objetivo.
// Normalmente se usa en la cámara principal o en el pivote de cámara,
// con target apuntando al jugador u otro punto seguido por la cámara.
public class CameraObstacleDitherFade : MonoBehaviour
{
    #region References

    [Header("References")]
    [SerializeField] private Transform target;

    #endregion

    #region Detection Settings

    [Header("Detection")]
    [SerializeField] private LayerMask obstacleMask;

    #endregion

    #region Fade Settings

    [Header("Fade")]
    [SerializeField] private float visibleAlpha = 1f;
    [SerializeField] private float fadedAlpha = 0f;
    [SerializeField] private float fadeSpeed = 6f;

    #endregion

    #region Runtime Collections

    // Renderers detectados en el frame actual entre la cámara y el objetivo.
    private readonly HashSet<Renderer> currentObstacles = new();

    // Materiales asociados a cada renderer detectado para poder actualizar su transparencia.
    private readonly Dictionary<Renderer, Material[]> rendererMaterials = new();

    // Diccionario reservado para objetivos de alpha por material.
    private readonly Dictionary<Material, float> materialTargetAlpha = new();

    #endregion

    #region Shader Properties

    // Identificador de la propiedad de color usada por los materiales que se van a desvanecer.
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    #endregion

    #region Unity Lifecycle

    // Se ejecuta después del movimiento de cámara para usar la posición final del frame.
    // Lanza un RaycastAll entre la cámara y el target para detectar obstáculos visuales.
    private void LateUpdate()
    {
        // Se limpia cada frame para guardar solo los obstáculos que bloquean ahora mismo.
        currentObstacles.Clear();

        // Dirección desde la cámara hasta el objetivo seguido, normalmente el jugador.
        Vector3 direction = target.position - transform.position;
        float distance = direction.magnitude;

        // RaycastAll permite detectar todos los obstáculos entre cámara y objetivo, no solo el primero.
        RaycastHit[] hits = Physics.RaycastAll(
            transform.position,
            direction.normalized,
            distance,
            obstacleMask
        );

        foreach (RaycastHit hit in hits)
        {
            // Se busca el Renderer en el padre por si el collider está en un hijo del objeto visual.
            Renderer rend = hit.collider.GetComponentInParent<Renderer>();

            if (rend == null)
                continue;

            currentObstacles.Add(rend);

            // Se guarda la instancia de materiales del renderer para poder modificar su alpha progresivamente.
            if (!rendererMaterials.ContainsKey(rend))
                rendererMaterials.Add(rend, rend.materials);
        }

        UpdateFade();
    }

    #endregion

    #region Fade Logic

    // Actualiza el alpha de todos los renderers registrados.
    // Los obstáculos del frame actual se desvanecen y los que ya no bloquean vuelven a ser visibles.
    private void UpdateFade()
    {
        foreach (var pair in rendererMaterials)
        {
            Renderer rend = pair.Key;

            if (rend == null)
                continue;

            // Si el renderer está en currentObstacles, bloquea la vista en este frame.
            bool shouldFade = currentObstacles.Contains(rend);
            float targetAlpha = shouldFade ? fadedAlpha : visibleAlpha;

            foreach (Material mat in pair.Value)
            {
                // Solo se modifican materiales que tengan propiedad _Color.
                if (mat == null || !mat.HasProperty(ColorProperty))
                    continue;

                Color color = mat.GetColor(ColorProperty);

                // El alpha se interpola para evitar cambios bruscos de visibilidad.
                color.a = Mathf.Lerp(
                    color.a,
                    targetAlpha,
                    Time.deltaTime * fadeSpeed
                );

                mat.SetColor(ColorProperty, color);
            }
        }
    }

    #endregion
}