using UnityEngine;
using Cinemachine;

// Controla qué cámara virtual debe tener prioridad dentro de la zona del cristal del boss.
// Cambia entre cámara de combate y cámara de purificación según si el jugador está dentro
// y si el cristal del boss todavía no ha sido purificado.
public class BossCrystalCameraZone : MonoBehaviour
{
    #region References

    [Header("References")]
    public BoarBoss boss;
    public CinemachineVirtualCamera combatCamera;
    public CinemachineVirtualCamera purifyCamera;
    public BossCrystalPurification bossCrystal;

    #endregion

    #region Priority Settings

    [Header("Priority")]
    public int activePriority = 20;
    public int inactivePriority = 10;

    #endregion

    #region Runtime State

    private bool playerInside = false;
    private bool usingPurifyCam = false;

    #endregion

    #region Unity Lifecycle

    // Configura el estado inicial de cámaras al arrancar.
    // Por defecto deja activa la cámara de combate y baja la prioridad de la cámara de purificación.
    private void Start()
    {
        SetPurifyCamera(false, true);
    }

    // Revisa continuamente si debe usarse la cámara de purificación.
    // Solo cambia prioridades cuando el estado real cambia para evitar reasignaciones innecesarias.
    private void Update()
    {
        bool shouldUsePurify =
            playerInside &&
            bossCrystal != null &&
            !bossCrystal.isPurified;

        if (shouldUsePurify && !usingPurifyCam)
        {
            SetPurifyCamera(true);
        }
        else if (!shouldUsePurify && usingPurifyCam)
        {
            SetPurifyCamera(false);
        }
    }

    #endregion

    #region Trigger Detection

    // Marca que el jugador ha entrado en la zona de cámara del cristal.
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInside = true;
    }

    // Marca que el jugador ha salido de la zona de cámara del cristal.
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            playerInside = false;
    }

    #endregion

    #region Camera Priority Control

    // Cambia las prioridades de las cámaras virtuales de Cinemachine.
    // La cámara con mayor prioridad será la que Cinemachine use como cámara activa.
    private void SetPurifyCamera(bool enabled, bool instant = false)
    {
        usingPurifyCam = enabled;

        if (enabled)
        {
            purifyCamera.Priority = activePriority;
            combatCamera.Priority = inactivePriority;
        }
        else
        {
            purifyCamera.Priority = inactivePriority;
            combatCamera.Priority = activePriority;
        }
    }

    #endregion
}