using UnityEngine;
using Cinemachine;
using UnityEngine.InputSystem;

// Controla el pivote de una cámara isométrica basada en Cinemachine.
// Gestiona rotación horizontal, inclinación vertical, zoom, suavizado,
// límites de pantalla para el ratón y reseteo del encuadre desde otros sistemas.
public class IsometricCameraPivot : MonoBehaviour
{
    #region Cinemachine Reference

    [Header("Cinemachine")]
    public CinemachineVirtualCamera virtualCamera;

    #endregion

    #region Camera Settings

    [Header("Camera Settings")]
    public float defaultDistance = 15f;
    public float defaultHeight = 0f;
    public float defaultYaw = 0f;
    public float defaultPitch = 45f;

    public float rotationSpeed = 50f;
    public float verticalSpeed = 50f;
    public float zoomSpeed = 10f;

    public float mouseYawSpeed = 0.15f;
    public float mousePitchSpeed = 0.15f;

    public float smoothTime = 0.5f;

    #endregion

    #region Limits

    [Header("Limits")]
    public float minVerticalAngle = 5f;
    public float maxVerticalAngle = 60f;
    public float minDistance = 10f;
    public float maxDistance = 60f;
    public float screenEdgeSize = 40f;

    #endregion

    #region Runtime State

    [Header("Runtime State")]
    public float currentYaw;
    public float currentPitch;
    public float targetYaw;
    public float targetPitch;
    public float distance;
    public float targetDistance;
    public float height;

    #endregion

    #region Optional Target

    [Header("Target (optional)")]
    public Transform target;

    #endregion

    #region Internal References

    private CinemachineTransposer transposer;
    private Transform followTarget;

    private float yawVelocity, pitchVelocity, distanceVelocity;

    #endregion

    #region Unity Lifecycle

    // Valida la cámara virtual, obtiene el CinemachineTransposer y prepara el objetivo de seguimiento.
    // También aplica los valores iniciales de yaw, pitch, distancia y altura.
    private void Start()
    {
        // Sin cámara virtual no se puede aplicar ningún offset de Cinemachine.
        if (!virtualCamera)
        {
            Debug.LogError("Virtual Camera missing!");
            return;
        }

        // El Transposer es el componente que permite modificar el FollowOffset de la cámara.
        transposer = virtualCamera.GetCinemachineComponent<CinemachineTransposer>();
        if (!transposer)
        {
            Debug.LogError("Transposer not found in Virtual Camera!");
            return;
        }

        // Si la cámara no tiene Follow, se crea un objetivo auxiliar para que Cinemachine lo siga.
        if (!virtualCamera.Follow)
        {
            GameObject pivotTarget = new GameObject("CameraFollowTarget");
            pivotTarget.transform.position = transform.position;
            virtualCamera.Follow = pivotTarget.transform;
        }

        followTarget = virtualCamera.Follow;

        currentYaw = targetYaw = defaultYaw;
        currentPitch = targetPitch = Mathf.Clamp(defaultPitch, minVerticalAngle, maxVerticalAngle);
        distance = targetDistance = Mathf.Clamp(defaultDistance, minDistance, maxDistance);
        height = defaultHeight;

        UpdateRotationImmediate();
    }

    // Actualiza la cámara cada frame mientras el juego no está pausado.
    // Lee el movimiento del ratón, aplica límites de pantalla y suaviza yaw, pitch y distancia.
    private void Update()
    {

        // Si el juego está pausado, la cámara no procesa input ni suavizado.
        if (Time.timeScale == 0f)
            return;

        if (virtualCamera == null || transposer == null)
            return;
            
        if (UnityEngine.InputSystem.Mouse.current != null)
        {
            Vector2 mousePos = Mouse.current.position.ReadValue();
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            // Comprobar si el ratón está dentro del marco seguro
            bool insideHorizontal = mousePos.x > screenEdgeSize && mousePos.x < Screen.width - screenEdgeSize;
            bool insideVertical = mousePos.y > screenEdgeSize && mousePos.y < Screen.height - screenEdgeSize;

            // Solo rota horizontalmente si el cursor no está pegado al borde lateral de pantalla.
            if (insideHorizontal)
            {
                targetYaw += mouseDelta.x * mouseYawSpeed;
            }

            // Solo modifica pitch si el cursor no está pegado al borde vertical de pantalla.
            if (insideVertical)
            {
                targetPitch = Mathf.Clamp(targetPitch - mouseDelta.y * mousePitchSpeed, minVerticalAngle, maxVerticalAngle);
            }

            // Suavizado
            currentYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref yawVelocity, smoothTime);
            currentPitch = Mathf.SmoothDampAngle(currentPitch, targetPitch, ref pitchVelocity, smoothTime);
            distance = Mathf.SmoothDamp(distance, targetDistance, ref distanceVelocity, smoothTime);
        }

        UpdateRotationImmediate();
    }

    #endregion

    #region Input Methods
    // Desplaza el objetivo de yaw hacia la izquierda usando la velocidad configurada.
    // Puede llamarse desde botones o sistemas de input externos.
    public void RotateLeft()
    {
        targetYaw -= rotationSpeed * Time.deltaTime;
    }

    // Desplaza el objetivo de yaw hacia la derecha usando la velocidad configurada.
    // Puede llamarse desde botones o sistemas de input externos.
    public void RotateRight()
    {
        targetYaw += rotationSpeed * Time.deltaTime;
    }

    // Aumenta la inclinación vertical objetivo respetando los límites configurados.
    public void LookUp()
    {
        targetPitch = Mathf.Clamp(targetPitch + verticalSpeed * Time.deltaTime, minVerticalAngle, maxVerticalAngle);
    }

    // Reduce la inclinación vertical objetivo respetando los límites configurados.
    public void LookDown()
    {
        targetPitch = Mathf.Clamp(targetPitch - verticalSpeed * Time.deltaTime, minVerticalAngle, maxVerticalAngle);
    }

    // Acerca la cámara reduciendo la distancia objetivo dentro del rango permitido.
    public void ZoomIn()
    {
        targetDistance = Mathf.Clamp(targetDistance - zoomSpeed * Time.deltaTime, minDistance, maxDistance);
    }

    // Aleja la cámara aumentando la distancia objetivo dentro del rango permitido.
    public void ZoomOut()
    {
        targetDistance = Mathf.Clamp(targetDistance + zoomSpeed * Time.deltaTime, minDistance, maxDistance);
    }
    #endregion

    #region Pivot Reset and Cinemachine Update

    // Restaura la cámara a sus valores por defecto y recoloca el pivote.
    // ITMSController u otros sistemas pueden usarlo para recuperar el encuadre tras modos especiales.
    public void ResetPivot(Vector3? overridePosition = null)
    {
        targetYaw = currentYaw = defaultYaw;
        targetPitch = currentPitch = Mathf.Clamp(defaultPitch, minVerticalAngle, maxVerticalAngle);
        distance = targetDistance = Mathf.Clamp(defaultDistance, minDistance, maxDistance);
        height = defaultHeight;

        Vector3 basePos;
        // Si hay target asignado, el pivote vuelve a colocarse sobre él.
        if (target != null)
            basePos = target.position;
        // Si otro sistema proporciona una posición concreta, se usa como punto de reseteo.
        else if (overridePosition.HasValue)
            basePos = overridePosition.Value;
        else
            basePos = Vector3.zero;

        transform.position = basePos;

        if (followTarget != null)
            followTarget.position = basePos;

        UpdateRotationImmediate();
    }

    // Calcula el offset final del CinemachineTransposer a partir de pitch, yaw, altura y distancia.
    // Después orienta la cámara virtual hacia el objetivo de seguimiento.
    public void UpdateRotationImmediate()
    {
        if (!transposer) return;

        Quaternion rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Vector3 offset = rotation * new Vector3(0f, height, -distance);

        // Cinemachine usa este offset para colocar la cámara alrededor del followTarget.
        transposer.m_FollowOffset = offset;

        if (followTarget != null)
            virtualCamera.transform.LookAt(followTarget.position);
    }

    #endregion
}