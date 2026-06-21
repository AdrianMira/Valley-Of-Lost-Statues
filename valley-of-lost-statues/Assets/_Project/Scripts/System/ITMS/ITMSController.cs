using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

// Controla el modo ITMS.
// Bloquea el control normal del jugador, activa controles de manipulación,
// permite seleccionar, mover, rotar y resetear objetos ITMS,
// y gestiona cámara especial, outlines, partículas y entrada/salida del modo.
public class ITMSController : MonoBehaviour
{
    #region ITMS State

    // Estados principales del modo ITMS.
    // Determinan qué input y qué lógica se procesa en cada momento.
    public enum ITMSState
    {
        Inactive,
        Idle,
        Dragging,
        Exiting
    }

    private ITMSState currentState = ITMSState.Inactive;

    public ITMSState CurrentState => currentState;

    public bool IsInITMS => currentState != ITMSState.Inactive && currentState != ITMSState.Exiting;

    #endregion

    #region References

    [Header("References")]
    public Camera playerCamera;
    public PlayerController playerController;
    public IsometricCameraPivot cameraPivot;

    private Animator animator;

    #endregion

    #region Interaction Settings

    [Header("Settings")]
    public LayerMask interactableMask;
    public float maxDistance = 20f;
    public float rotationDeg = 45f;
    public float rotationSpeed = 180f;

    #endregion

    #region Entry and Exit Settings

    [Header("Entry / Exit Timing")]
    public float enterLockTime = 0.6f;
    public float exitLockTime = 0.6f;

    private bool canExitITMS = true;
    private bool canEnterITMS = true;

    #endregion

    #region Visual Effects

    [Header("FX / Visuals")]
    public ParticleSystem itmsParticles;

    #endregion

    #region Runtime State

    private PlayerControls controls;
    private ITMSInteractable currentTarget;
    private ITMSInteractable hoveredTarget;
    private Quaternion targetRotation;
    private Ray mouseRay;

    private readonly List<ITMSInteractable> interactables = new();

    public bool isPausedByMenu = false;

    #endregion

    #region Unity Lifecycle

    // Inicializa controles, cámara, referencias del jugador, Animator y lista de objetos manipulables.
    private void Awake()
    {
        // PlayerControls contiene tanto el mapa normal del jugador como el mapa específico de ITMS.
        controls = new PlayerControls();

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerController != null)
            animator = playerController.GetComponent<Animator>();

        RefreshInteractablesList();
    }

    // Activa el mapa de controles del jugador y registra los callbacks de entrada, selección, reset, rotación y salida.
    private void OnEnable()
    {
        controls.Player.Enable();

        controls.Player.ActivateITMS.performed += OnActivateITMS;
        controls.ITMS.Select.performed += OnSelectPerformed;
        controls.ITMS.Reset.performed += OnResetPerformed;
        controls.ITMS.Rotate.performed += OnRotatePerformed;
        controls.ITMS.Exit.performed += OnExitITMS;
    }

    // Desregistra todos los callbacks y desactiva los mapas de controles Player e ITMS.
    private void OnDisable()
    {
        controls.Player.ActivateITMS.performed -= OnActivateITMS;
        controls.ITMS.Select.performed -= OnSelectPerformed;
        controls.ITMS.Reset.performed -= OnResetPerformed;
        controls.ITMS.Rotate.performed -= OnRotatePerformed;
        controls.ITMS.Exit.performed -= OnExitITMS;

        controls.Player.Disable();
        controls.ITMS.Disable();
    }

    // Procesa la lógica activa del modo ITMS según el estado actual.
    // PauseMenu puede bloquear este update mediante isPausedByMenu.
    private void Update()
    {
        // PauseMenu activa este flag para impedir inputs de ITMS mientras el menú está abierto.
        if (isPausedByMenu)
            return;

        if (currentState == ITMSState.Inactive || currentState == ITMSState.Exiting)
            return;

        HandleCameraInput();

        if (playerCamera == null || Mouse.current == null)
            return;

        mouseRay = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        switch (currentState)
        {
            case ITMSState.Idle:
                if (Physics.Raycast(mouseRay, out RaycastHit hoverHit, maxDistance, ~LayerMask.GetMask("Checkpoint"), QueryTriggerInteraction.Ignore))
                {
                    ITMSInteractable interactable = hoverHit.collider.GetComponent<ITMSInteractable>();

                    if (interactable != hoveredTarget)
                    {
                        hoveredTarget?.Highlight(false);
                        hoveredTarget = interactable;
                        hoveredTarget?.Highlight(true);
                    }
                }
                else
                {
                    ClearHover();
                }
                break;

            case ITMSState.Dragging:
                if (currentTarget == null)
                    return;

                if (Physics.Raycast(mouseRay, out _, maxDistance, ~0))
                    currentTarget.SetTargetPosition(mouseRay);

                if (currentTarget.canRotate && !currentTarget.IsSnapped)
                {
                    currentTarget.transform.rotation = Quaternion.RotateTowards(
                        currentTarget.transform.rotation,
                        targetRotation,
                        rotationSpeed * Time.deltaTime
                    );
                }
                break;
        }
    }

    #endregion

    #region State Management

    // Cambia el estado interno del modo ITMS.
    private void ChangeState(ITMSState newState)
    {
        currentState = newState;
    }

    #endregion

    #region Interaction List

    // Reconstruye la lista de objetos ITMSInteractable presentes en escena.
    private void RefreshInteractablesList()
    {
        interactables.Clear();
        // ITMSInteractable expone física, selección, reset, snap, outline y posición objetivo.
        interactables.AddRange(FindObjectsByType<ITMSInteractable>(FindObjectsSortMode.None));
    }

    // Bloquea o libera la física de todos los interactuables registrados.
    // Al liberar, confirma la posición final de cada ITMSInteractable.
    private void SetInteractablesKinematic(bool isKinematic)
    {
        foreach (var interactable in interactables)
        {
            if (interactable == null) continue;

            if (interactable.rb != null)
                interactable.rb.isKinematic = isKinematic;

            if (!isKinematic)
                // Al salir de ITMS, cada objeto confirma su posición final y actualiza su snap si corresponde.
                interactable.ConfirmCurrentPosition();
        }
    }

    // Activa o desactiva el outline especial de todos los objetos compatibles con ITMS.
    private void SetInteractablesOutline(bool enabled)
    {
        foreach (var interactable in interactables)
        {
            if (interactable == null) continue;

            if (enabled) interactable.EnableITMSOutline();
            else interactable.DisableITMSOutline();
        }
    }

    #endregion

    #region Camera Input

    // Lee las entradas de cámara propias de ITMS y las envía a IsometricCameraPivot.
    // Permite rotar, inclinar y hacer zoom mientras el jugador está en este modo.
    private void HandleCameraInput()
    {
        if (cameraPivot == null) return;

        // IsometricCameraPivot recibe comandos de cámara desde el mapa de input ITMS.
        if (controls.ITMS.RotateCameraLeft.ReadValue<float>() > 0f) cameraPivot.RotateLeft();
        if (controls.ITMS.RotateCameraRight.ReadValue<float>() > 0f) cameraPivot.RotateRight();
        if (controls.ITMS.LookUp.ReadValue<float>() > 0f) cameraPivot.LookUp();
        if (controls.ITMS.LookDown.ReadValue<float>() > 0f) cameraPivot.LookDown();
        if (controls.ITMS.ZoomIn.ReadValue<float>() > 0f) cameraPivot.ZoomIn();
        if (controls.ITMS.ZoomOut.ReadValue<float>() > 0f) cameraPivot.ZoomOut();
    }

    #endregion

    #region Hover Feedback

    // Limpia el resaltado del interactuable actualmente señalado por el cursor.
    private void ClearHover()
    {
        hoveredTarget?.Highlight(false);
        hoveredTarget = null;
    }

    #endregion

    #region ITMS Entry and Exit Input

    // Intenta activar el modo ITMS desde el control normal del jugador.
    // Se ignora si hay pausa, bloqueo temporal, pendiente pronunciada o el jugador no está en el suelo.
    private void OnActivateITMS(InputAction.CallbackContext ctx)
    {
        if (isPausedByMenu) return;

        if (!ctx.performed || currentState != ITMSState.Inactive)
            return;

        if (!canEnterITMS)
            return;

        if (playerController != null &&
            (playerController.isOnSteepSlope || !playerController.isGrounded))
            return;

        EnterITMSMode();
    }

    // Intenta salir del modo ITMS desde reposo o arrastre.
    // No permite salir si el objeto seleccionado está dentro de otro.
    private void OnExitITMS(InputAction.CallbackContext ctx)
    {
        if (isPausedByMenu) return;

        if (!ctx.performed || (currentState != ITMSState.Idle && currentState != ITMSState.Dragging))
            return;

        if (!canExitITMS)
            return;

        if (currentTarget != null && currentTarget.IsInsideAnother)
        {
            Debug.Log("No puedes salir de ITMS: Hay un objeto dentro de otro.");
            return;
        }

        ExitITMSMode(exitLockTime);
    }

    #endregion

    #region ITMS Entry and Exit Flow

    // Activa el modo ITMS.
    // Bloquea el control normal del jugador, cambia mapas de input, activa cámara ITMS, partículas, física bloqueada y outlines.
    private void EnterITMSMode()
    {
        if (currentState != ITMSState.Inactive)
            return;

        // Al entrar en ITMS se detienen las pisadas del PlayerController.
        playerController?.StopCurrentVFX();

        // Se cambia del mapa Player al mapa ITMS para evitar controles simultáneos.
        controls.Player.Disable();
        controls.ITMS.Enable();

        if (playerController != null)
            playerController.enabled = false;

        if (animator != null)
        {
            animator.SetLayerWeight(1, 1f);
            animator.SetBool("IsInITMS", true);
        }

        if (cameraPivot != null)
        {
            cameraPivot.enabled = true;

            if (cameraPivot.virtualCamera != null)
                cameraPivot.virtualCamera.Priority = 20;

            // La cámara ITMS se recoloca desde la posición actual de la cámara del jugador.
            Vector3 cameraPosition = Vector3.zero;

            if (playerCamera != null)
                cameraPosition = playerCamera.transform.position;

            cameraPivot.ResetPivot(cameraPosition);
        }

        if (itmsParticles != null)
        {
            var emission = itmsParticles.emission;
            emission.enabled = true;
            itmsParticles.Play();
        }

        RefreshInteractablesList();
        // Mientras se manipulan, los objetos se vuelven kinematic para evitar interferencias físicas.
        SetInteractablesKinematic(true);
        SetInteractablesOutline(true);
        ClearHover();

        currentTarget = null;

        canExitITMS = false;
        StartCoroutine(EnableExitAfterDelay());

        ChangeState(ITMSState.Idle);
    }

    // Inicia la salida del modo ITMS.
    // Restaura controles del jugador, cámara, física de interactuables, partículas, outlines y selección actual.
    private void ExitITMSMode(float exitDuration)
    {
        if (currentState == ITMSState.Inactive || currentState == ITMSState.Exiting)
            return;

        ChangeState(ITMSState.Exiting);

        canEnterITMS = false;

        // Al salir de ITMS se permite que PlayerController vuelva a reproducir VFX de pisadas si corresponde.
        playerController?.StartCurrentVFX();

        controls.ITMS.Disable();
        controls.Player.Enable();

        if (playerController != null)
            playerController.enabled = true;

        StartCoroutine(ExitITMSRoutine(exitDuration));

        if (cameraPivot != null)
        {
            if (cameraPivot.virtualCamera != null)
                cameraPivot.virtualCamera.Priority = 0;

            cameraPivot.enabled = false;
        }

        // Al salir, los objetos recuperan física y confirman posición final.
        SetInteractablesKinematic(false);

        if (itmsParticles != null)
        {
            var emission = itmsParticles.emission;
            emission.enabled = false;
            itmsParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (currentTarget != null)
        {
            currentTarget.OnDeselected();
            currentTarget = null;
        }
        ClearHover();
        SetInteractablesOutline(false);
    }

    // Mantiene bloqueada la salida durante un tiempo breve después de entrar en ITMS.
    private IEnumerator EnableExitAfterDelay()
    {
        yield return new WaitForSeconds(enterLockTime);
        canExitITMS = true;
    }

    // Gestiona el tramo final de salida de ITMS.
    // Bloquea movimiento durante la animación de salida y después reactiva el control normal.
    private IEnumerator ExitITMSRoutine(float exitDuration)
    {
        if (playerController != null)
            playerController.canMove = false;

        if (animator != null)
            animator.SetBool("IsInITMS", false);

        yield return new WaitForSeconds(exitDuration);

        if (animator != null)
            animator.SetLayerWeight(1, 0f);

        if (playerController != null)
            playerController.canMove = true;

        ChangeState(ITMSState.Inactive);

        canEnterITMS = true;
    }

    // Fuerza una salida rápida de ITMS si el modo está activo.
    // PlayerController y CombatController pueden necesitarlo cuando el jugador recibe daño o se bloquea el combate.
    public void ForceExitITMS()
    {
        if (currentState == ITMSState.Inactive || currentState == ITMSState.Exiting)
            return;

        ExitITMSMode(0.1f);
    }

    #endregion

    #region Selection, Reset and Rotation Input

    // Alterna entre seleccionar un objeto disponible y soltar el objeto actualmente arrastrado.
    private void OnSelectPerformed(InputAction.CallbackContext ctx)
    {
        if (isPausedByMenu) return;

        if (!ctx.performed) return;

        if (currentState == ITMSState.Idle)
        {
            TrySelectObject();
            return;
        }

        if (currentState == ITMSState.Dragging)
        {
            TryReleaseObject();
        }
    }

    // Selecciona el interactuable bajo el cursor, guarda su rotación y cambia al estado Dragging.
    private void TrySelectObject()
    {
        if (playerCamera == null || Mouse.current == null)
            return;

        mouseRay = playerCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (!Physics.Raycast(mouseRay, out RaycastHit hit, maxDistance, ~LayerMask.GetMask("Checkpoint"), QueryTriggerInteraction.Ignore))
            return;

        currentTarget = hit.collider.GetComponent<ITMSInteractable>();

        if (currentTarget == null)
            return;

        // ITMSInteractable guarda su estado inicial y prepara el arrastre.
        currentTarget.OnSelected();
        targetRotation = currentTarget.transform.rotation;

        ClearHover();
        ChangeState(ITMSState.Dragging);
    }

    // Libera el objeto seleccionado si su colocación es válida.
    // Si está dentro de otro objeto, mantiene el arrastre activo.
    private void TryReleaseObject()
    {
        if (currentTarget == null)
        {
            ChangeState(ITMSState.Idle);
            return;
        }

        if (currentTarget.IsInsideAnother)
        {
            Debug.Log("No puedes colocar este objeto aquí. Hay un objeto dentro de otro.");
            return;
        }

        // ITMSInteractable confirma/desactiva su estado de selección al soltarlo.
        currentTarget.OnDeselected();
        currentTarget = null;
        ChangeState(ITMSState.Idle);
    }

    // Devuelve el objeto arrastrado a su estado inicial y cancela su selección.
    private void OnResetPerformed(InputAction.CallbackContext ctx)
    {
        if (isPausedByMenu) return;

        if (!ctx.performed || currentState != ITMSState.Dragging || currentTarget == null)
            return;

        // ITMSInteractable vuelve a la posición/rotación inicial guardada al seleccionarlo.
        currentTarget.ResetToInitial();
        targetRotation = currentTarget.transform.rotation;

        if (currentTarget != null)
        {
            currentTarget.OnDeselected();
            currentTarget = null;
        }
        ChangeState(ITMSState.Idle);
    }

    // Modifica la rotación objetivo del objeto arrastrado en incrementos configurados.
    // Solo funciona si el objeto permite rotación y no está encajado.
    private void OnRotatePerformed(InputAction.CallbackContext ctx)
    {
        if (isPausedByMenu) return;

        if (!ctx.performed || currentState != ITMSState.Dragging || currentTarget == null || currentTarget.IsSnapped)
            return;

        float scroll = ctx.ReadValue<float>();

        if (scroll > 0f)
            targetRotation *= Quaternion.Euler(0f, rotationDeg, 0f);
        else if (scroll < 0f)
            targetRotation *= Quaternion.Euler(0f, -rotationDeg, 0f);
    }

    #endregion
}
