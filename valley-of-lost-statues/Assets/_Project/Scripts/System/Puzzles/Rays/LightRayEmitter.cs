using UnityEngine;
using System.Collections.Generic;

// Emite un rayo de luz visible mediante LineRenderer.
// El rayo puede impactar LightRayReceiver, rebotar en LightRayReflector
// y notificar qué receptores empiezan o dejan de recibir luz cada frame.
[RequireComponent(typeof(LineRenderer))]
public class LightRayEmitter : MonoBehaviour
{
    #region Ray Settings

    [Header("Ray Settings")]
    public Vector3 offset = Vector3.zero;
    public float maxDistance = 20f;
    public int maxReflections = 10;
    public LayerMask hitMask = ~0;

    #endregion

    #region Visual Settings

    [Header("Visual")]
    public Color rayColor = Color.yellow;
    public float rayWidth = 0.2f;

    #endregion

    #region Runtime State

    private LineRenderer lineRenderer;
    private List<LightRayReceiver> receiversHitThisFrame = new List<LightRayReceiver>();
    private List<LightRayReceiver> receiversHitLastFrame = new List<LightRayReceiver>();

    #endregion

    #region Unity Lifecycle

    // Obtiene el LineRenderer obligatorio y configura su grosor, material y color inicial.
    // El atributo RequireComponent asegura que el objeto tenga LineRenderer.
    private void Awake()
    {
        // El LineRenderer es el componente encargado de mostrar visualmente el rayo.
        lineRenderer = GetComponent<LineRenderer>();

        lineRenderer.startWidth = rayWidth;
        lineRenderer.endWidth = rayWidth;

        // Se usa un shader simple para dibujar el rayo con color plano.
        Shader shader = Shader.Find("Sprites/Default");
        lineRenderer.material = new Material(shader);
        lineRenderer.startColor = rayColor;
        lineRenderer.endColor = rayColor;
    }

    // Recalcula el rayo cada frame.
    // Esto mantiene actualizados rebotes, impactos y receptores iluminados.
    private void Update()
    {
        ShootRay();
    }

    #endregion

    #region Ray Casting

    // Lanza el rayo desde el emisor y dibuja sus segmentos en el LineRenderer.
    // Continúa rebotando mientras encuentre LightRayReflector y no supere maxReflections.
    void ShootRay()
    {
        // Se limpia cada frame para reconstruir la lista real de receptores iluminados.
        receiversHitThisFrame.Clear();

        // El rayo empieza en la posición del emisor más el offset configurado y avanza hacia delante.
        Vector3 origin = transform.position + offset;
        Vector3 direction = transform.forward;

        // Primer punto visual del LineRenderer: origen del rayo.
        lineRenderer.positionCount = 1;
        lineRenderer.SetPosition(0, origin);

        for (int i = 0; i < maxReflections; i++)
        {
            // Cada segmento del rayo busca el primer impacto en la dirección actual.
            if (Physics.Raycast(origin, direction, out RaycastHit hit, maxDistance, hitMask))
            {
                lineRenderer.positionCount++;
                lineRenderer.SetPosition(lineRenderer.positionCount - 1, hit.point);

                // Si golpea receptor
                LightRayReceiver receiver = hit.collider.GetComponent<LightRayReceiver>();
                if (receiver != null)
                {
                    // LightRayReceiver acumula qué emisores lo están iluminando.
                    receiversHitThisFrame.Add(receiver);
                }

                // Si golpea reflector, usar dirección configurada para rebote
                LightRayReflector reflector = hit.collider.GetComponent<LightRayReflector>();
                if (reflector != null)
                {
                    // El pequeño offset evita que el siguiente raycast vuelva a golpear la misma superficie.
                    origin = hit.point + hit.normal * 0.01f; // pequeño offset
                    // LightRayReflector define manualmente la dirección del siguiente rebote.
                    direction = Quaternion.Euler(reflector.eulerDirection) * Vector3.forward;
                    continue; // seguir con el siguiente rebote
                }

                // Si no es receptor ni reflector, terminamos
                break;

            }
            else
            {
                lineRenderer.positionCount++;
                // Si no golpea nada, se dibuja el último tramo hasta la distancia máxima.
                lineRenderer.SetPosition(lineRenderer.positionCount - 1, origin + direction * maxDistance);
                break;
            }
        }

        UpdateReceiversState();
    }

    #endregion

    #region Receiver State

    // Compara los receptores golpeados este frame con los del frame anterior.
    // Notifica entradas y salidas de luz a LightRayReceiver.
    void UpdateReceiversState()
    {
        // Activar nuevos
        foreach (var r in receiversHitThisFrame)
        {
            if (!receiversHitLastFrame.Contains(r))
                // LightRayReceiver recibe una referencia al emisor que lo está iluminando.
                r.OnHitByRay(this);
        }

        // Desactivar los que ya no están
        foreach (var r in receiversHitLastFrame)
        {
            if (!receiversHitThisFrame.Contains(r))
                // Al dejar de recibir luz, el receptor puede desactivar su estado para puzzles de luz.
                r.OnRayExit();
        }

        receiversHitLastFrame.Clear();
        receiversHitLastFrame.AddRange(receiversHitThisFrame);
    }

    #endregion
}