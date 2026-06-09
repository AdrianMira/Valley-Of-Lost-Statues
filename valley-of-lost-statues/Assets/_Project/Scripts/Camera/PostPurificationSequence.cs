using UnityEngine;
using System.Collections;
using Cinemachine;

// Ejecuta la secuencia posterior a la purificación.
// BossCrystalPurification llama a PlaySequence() cuando el cristal llega al 100%.
// Durante la secuencia bloquea al jugador, reproduce una animación de cámara y restaura el control al terminar.
public class PostPurificationSequence : MonoBehaviour
{
    #region References

    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private CinemachineVirtualCamera purificationCamera;
    [SerializeField] private Animator purificationCameraAnimator;

    #endregion

    #region Timing Settings

    [Header("Timing")]
    [Tooltip("Tiempo extra después de que la dolly vuelva a prioridad 0")]
    [SerializeField] private float extraDelayAfterReturn = 1f;

    #endregion

    #region Animation Settings

    [Header("Animation")]
    [Tooltip("Nombre del estado que reproduce la animación")]
    [SerializeField] private string animationStateName = "Dolly_Purificacion";

    #endregion

    #region Runtime State

    private bool isRunning = false;

    #endregion

    #region Unity Lifecycle

    // Busca automáticamente el PlayerController si no se ha asignado desde el inspector.
    // Se necesita para bloquear y desbloquear el movimiento durante la secuencia.
    private void Awake()
    {
        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();
    }

    // Mantiene desactivado el Animator de la cámara hasta que la secuencia se reproduzca.
    // Así se evita que la animación de Cinemachine empiece antes de tiempo.
    private void Start()
    {
        if (purificationCameraAnimator != null)
            purificationCameraAnimator.enabled = false;
    }

    #endregion

    #region Sequence Control

    // Inicia la secuencia posterior a la purificación si no hay otra ya en curso.
    // BossCrystalPurification llama a este método al completar el cristal.
    public void PlaySequence()
    {
        if (isRunning) return;
        StartCoroutine(PlaySequenceCoroutine());
    }

    // Ejecuta la secuencia completa.
    // Bloquea al jugador, reproduce la animación de cámara y espera a que Cinemachine devuelva la prioridad.
    private IEnumerator PlaySequenceCoroutine()
    {
        isRunning = true;

        // PlayerController bloquea input, movimiento, apuntado y VFX mientras dura la cinemática.
        if (playerController != null)
            playerController.LockMovement();

        if (purificationCameraAnimator != null)
        {
            // Se reinicia el Animator para reproducir siempre la animación desde el primer frame.
            purificationCameraAnimator.enabled = true;
            purificationCameraAnimator.Rebind();
            purificationCameraAnimator.Update(0f);
            purificationCameraAnimator.Play(animationStateName, 0, 0f);
        }

        // Esperar hasta que la animación haya devuelto la prioridad de la dolly a 0
        if (purificationCamera != null)
        {
            while (purificationCamera.Priority > 0)
            {
                yield return null;
            }
        }

        // Espera extra para dejar terminar bien la transición visual
        yield return new WaitForSeconds(extraDelayAfterReturn);

        if (purificationCameraAnimator != null)
            purificationCameraAnimator.enabled = false;

        // PlayerController recupera el control cuando la cámara ya ha terminado su transición.
        if (playerController != null)
            playerController.UnlockMovement();

        isRunning = false;
    }

    #endregion
}