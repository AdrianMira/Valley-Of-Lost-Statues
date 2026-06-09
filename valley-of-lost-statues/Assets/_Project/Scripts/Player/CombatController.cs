using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

// Configuración de un nivel de carga del disparo.
// Define cuánto tiempo hay que cargar y qué distancia/velocidad tendrá el proyectil.
[System.Serializable]
public struct ChargeLevel
{
    public float chargeTime;
    public float distance;
    public float velocityMultiplier;
}

// Controla las acciones de combate del jugador.
// Gestiona apuntado, disparo cargado, patada, autoaim,
// resaltado de objetivos, brazo del arco y trayectoria visual.
public class CombatController : MonoBehaviour
{
    #region Combat State

    // Estados principales del flujo de combate.
    // Evitan que apuntar, disparar y patear ocurran a la vez.
    private enum CombatState
    {
        Idle,
        Aiming,
        Shooting,
        Kicking
    }

    private CombatState currentState = CombatState.Idle;

    #endregion

    #region References

    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Transform firePoint;
    [SerializeField] private ITMSController itmsController;
    [SerializeField] private BowArmAimController bowArmAim;

    private PlayerControls controls;
    private Animator animator;

    #endregion

    #region Combat Prefabs

    [Header("Combat Prefabs")]
    [SerializeField] private GameObject bulletPrefab;

    #endregion

    #region Shoot Settings

    [Header("Shoot Settings")]
    public float minShootForce = 8f;
    public float maxShootForce = 25f;
    public float maxCharge = 2f;
    public float bulletSpeed = 15f;
    public float shootDelay = 0.15f;
    public float postShootDelay = 0.1f;

    #endregion

    #region Aim Settings

    [Header("Aim Settings")]
    [SerializeField] private LayerMask aimTargetLayer;
    [SerializeField] private float aimSnapRadius = 20f;
    [SerializeField] private float aimSmoothSpeed = 15f;
    [SerializeField] private float autoAimLerpSpeed = 5f;
    [SerializeField] private float autoAimShootAngleTolerance = 8f;

    private Vector3 smoothedAimPoint;
    private Vector3 cachedShootDirection;
    private Transform currentAutoAimTarget;
    private readonly List<AimHighlight> currentHighlights = new List<AimHighlight>();

    #endregion

    #region Charge Levels

    [Header("Charge Levels")]
    public ChargeLevel level1;
    public ChargeLevel level2;
    public ChargeLevel level3;

    private float currentCharge;

    #endregion

    #region Kick Settings

    [Header("Kick Settings")]
    public float kickRange = 2f;
    public float kickAngle = 60f;
    public float kickForce = 7f;

    #endregion

    #region Trajectory Visualization

    [Header("Trajectory Visualization")]
    [SerializeField] private LineRenderer trajectoryLine;
    [SerializeField] private int trajectoryPoints = 50;
    [SerializeField] private float timeStep = 0.05f;

    #endregion

    #region Runtime State

    private bool isAiming;
    private bool aimValid;
    private bool kickPressed;

    private Coroutine shootCoroutine;
    private Coroutine kickCoroutine;

    #endregion

    #region Unity Lifecycle

    // Inicializa controles, referencias opcionales y valores iniciales del sistema de apuntado.
    // También busca ITMSController para poder bloquear el combate mientras el modo ITMS está activo.
    private void Awake()
    {
        controls = new PlayerControls();

        // ITMSController bloquea combate mientras el jugador manipula objetos en modo ITMS.
        if (itmsController == null) itmsController = FindFirstObjectByType<ITMSController>();

        if (player != null) animator = player.GetComponent<Animator>();

        cachedShootDirection = transform.forward;

        smoothedAimPoint = transform.position + transform.forward * 5f;
    }

    // Activa el mapa de controles del jugador y registra las acciones de combate.
    private void OnEnable()
    {
        controls.Player.Enable();

        // Vincula las acciones de input con sus callbacks de combate.
        controls.Player.Shoot.started += OnShootStarted;
        controls.Player.Shoot.canceled += OnShootCanceled;
        controls.Player.Kick.performed += OnKickPerformed;
    }

    // Desregistra las acciones de combate y desactiva el mapa de controles del jugador.
    private void OnDisable()
    {
        // Desvincula los callbacks para evitar registros duplicados al reactivar el componente.
        controls.Player.Shoot.started -= OnShootStarted;
        controls.Player.Shoot.canceled -= OnShootCanceled;
        controls.Player.Kick.performed -= OnKickPerformed;

        controls.Player.Disable();
    }

    // Actualiza el flujo principal de combate cada frame.
    // Si ITMS está activo, cancela el apuntado y oculta la trayectoria para evitar acciones incompatibles.
    private void Update()
    {
        if (IsBlockedByITMS())
        {
            ResetAimingState();
            SetTrajectoryVisible(false);
            return;
        }

        HandleAiming();
        HandleCombatInput();
        UpdateTrajectory();
    }

    #endregion


    #region Input Callbacks

    // Inicia el modo de apuntado si el jugador puede hacerlo.
    // También activa BowArmAimController para colocar visualmente el brazo del arco.
    private void OnShootStarted(InputAction.CallbackContext ctx)
    {
        // Permite empezar a apuntar solo desde reposo, en el suelo y fuera de ITMS.
        if (currentState != CombatState.Idle) return;

        if (player == null) return;

        if (!player.isGrounded) return;

        if (IsBlockedByITMS()) return;

        currentState = CombatState.Aiming;

        isAiming = true;
        aimValid = true;
        currentCharge = 0f;

        currentAutoAimTarget = null;

        if (firePoint != null)
        {
            smoothedAimPoint = firePoint.position + firePoint.forward * 5f;
        }
        else
        {
            if (player != null)
            {
                smoothedAimPoint = player.transform.position + player.transform.forward * 5f;
            }
            else
            {
                smoothedAimPoint = transform.position + transform.forward * 5f;
            }
        }

        if (bowArmAim != null)
        {
            // BowArmAimController activa el rig del brazo y apunta inicialmente hacia delante.
            bowArmAim.SetAiming(true);
            bowArmAim.SetUseExternalAimPoint(false);
            bowArmAim.SetAimPoint(smoothedAimPoint);
        }
    }

    // Finaliza el apuntado al soltar el botón de disparo.
    // Si el disparo es válido, guarda la dirección y lanza la corutina de disparo.
    private void OnShootCanceled(InputAction.CallbackContext ctx)
    {
        if (IsBlockedByITMS()) return;

        if (currentState != CombatState.Aiming) return;

        if (!aimValid || player == null || !player.isGrounded)
        {
            currentState = CombatState.Idle;
            return;
        }

        if (shootCoroutine != null) StopCoroutine(shootCoroutine);

        // Se conserva la dirección antes de limpiar el apuntado para mantener el objetivo seleccionado.
        // La dirección se guarda antes de limpiar el apuntado para no perder el autoaim seleccionado.
        cachedShootDirection = GetShootDirection();

        currentState = CombatState.Shooting;
        shootCoroutine = StartCoroutine(FreezeThenShoot());

        isAiming = false;
        aimValid = false;
        currentAutoAimTarget = null;

        if (player != null)
        {
            // PlayerController deja de usar animación/movimiento de apuntado externo.
            player.isAimingExternally = false;
        }

        if (bowArmAim != null) bowArmAim.SetAiming(false);

        SetTrajectoryVisible(false);
        ClearHighlights();
    }

    // Registra la petición de patada.
    // La patada se procesa después dentro del flujo principal para respetar el estado actual.
    private void OnKickPerformed(InputAction.CallbackContext ctx)
    {
        // Permite iniciar la patada desde reposo o mientras se apunta, siempre que el jugador esté en el suelo.
        if (currentState != CombatState.Idle && currentState != CombatState.Aiming) return;

        if (player == null) return;

        if (!player.isGrounded) return;

        if (IsBlockedByITMS()) return;

        kickPressed = true;
    }

    #endregion


    #region Main Combat Flow

    // Mantiene activo el apuntado mientras el jugador está en el suelo.
    // Marca PlayerController.isAimingExternally para que el movimiento y la animación cambien al modo apuntado.
    private void HandleAiming()
    {
        if (IsBlockedByITMS()) return;

        if (player == null) return;

        if (currentState == CombatState.Aiming)
        {
            if (player.isGrounded)
            {
                isAiming = true;
                player.isAimingExternally = true;

                AimHighlight[] allHighlights = FindObjectsOfType<AimHighlight>();
                foreach (AimHighlight h in allHighlights)
                {
                    h.SetHighlightState(AimHighlight.HighlightState.Normal);
                }

                RotateTowardsMouse();
                UpdateCharge();
            }
            else
            {
                isAiming = false;
                player.isAimingExternally = false;

                AimHighlight[] allHighlights = FindObjectsOfType<AimHighlight>();
                foreach (AimHighlight h in allHighlights)
                {
                    h.SetHighlightState(AimHighlight.HighlightState.Off);
                }
            }
        }
        else
        {
            isAiming = false;
            player.isAimingExternally = false;

            AimHighlight[] allHighlights = FindObjectsOfType<AimHighlight>();
            foreach (AimHighlight h in allHighlights)
            {
                h.SetHighlightState(AimHighlight.HighlightState.Off);
            }
        }
    }

    // Procesa la patada pendiente y cancela estados incompatibles si el jugador deja de estar en el suelo.
    private void HandleCombatInput()
    {
        if (IsBlockedByITMS()) return;

        if (player == null) return;

        if (!player.isGrounded)
        {
            kickPressed = false;

            if (currentState == CombatState.Aiming) ResetAimingState();

            return;
        }

        if (kickPressed && (currentState == CombatState.Idle || currentState == CombatState.Aiming))
        {
            PerformKick();
            kickPressed = false;
        }
    }

    #endregion

    #region Charge Logic

    // Incrementa la carga del disparo y la limita al tiempo máximo del tercer nivel.
    private void UpdateCharge()
    {
        currentCharge += Time.deltaTime;

        if (currentCharge > level3.chargeTime) currentCharge = level3.chargeTime;
    }

    // Devuelve el nivel de carga alcanzado según el tiempo acumulado.
    private ChargeLevel GetCurrentChargeLevel()
    {
        if (currentCharge >= level3.chargeTime) return level3;

        if (currentCharge >= level2.chargeTime) return level2;

        return level1;
    }

    #endregion

    #region Shooting

    // Bloquea temporalmente el movimiento, instancia la bala y le aplica los datos del nivel de carga.
    // Se comunica con Bullet para definir distancia, multiplicador de velocidad y stun de nivel 3.
    private IEnumerator FreezeThenShoot()
    {
        if (bulletPrefab == null)
        {
            currentState = CombatState.Idle;
            shootCoroutine = null;
            yield break;
        }

        if (firePoint == null)
        {
            currentState = CombatState.Idle;
            shootCoroutine = null;
            yield break;
        }

        if (player == null)
        {
            currentState = CombatState.Idle;
            shootCoroutine = null;
            yield break;
        }

        player.canMove = false;
        player.isAimingExternally = false;

        yield return new WaitForSeconds(shootDelay);

        ChargeLevel chosenLevel = GetCurrentChargeLevel();
        Vector3 shootDirection = cachedShootDirection;

        GameObject bulletInstance = Instantiate(
            bulletPrefab,
            firePoint.position,
            Quaternion.LookRotation(shootDirection)
        );

        Bullet bullet = bulletInstance.GetComponent<Bullet>();
        if (bullet != null)
        {
            // Bullet usa estos datos para decidir cuánto avanza, a qué velocidad y si aplica stun cargado.
            bullet.maxDistance = chosenLevel.distance;
            bullet.speed *= chosenLevel.velocityMultiplier;

            if (currentCharge >= level3.chargeTime) bullet.isLevel3Shot = true;
            else
            {
                bullet.isLevel3Shot = false;
            }
        }

        currentCharge = 0f;

        yield return new WaitForSeconds(postShootDelay);

        if (player != null) player.canMove = true;

        currentState = CombatState.Idle;
        shootCoroutine = null;
    }

    // Calcula la dirección final del disparo.
    // Si hay autoaim, solo dispara hacia el objetivo cuando el jugador ya está orientado dentro de la tolerancia.
    private Vector3 GetShootDirection()
    {
        if (firePoint == null) return transform.forward;

        Vector3 forwardDirection = firePoint.forward;

        // Con autoaim activo, solo se corrige la dirección si el jugador mira prácticamente al objetivo.
        if (currentAutoAimTarget != null)
        {
            Transform aimPoint = currentAutoAimTarget.Find("AimPoint");
            Vector3 targetPosition;

            if (aimPoint != null) targetPosition = aimPoint.position;
            else
            {
                targetPosition = currentAutoAimTarget.position;
            }

            Vector3 directionToTarget = (targetPosition - firePoint.position).normalized;

            if (directionToTarget.sqrMagnitude > 0.0001f)
            {
                Vector3 flatForward;

                if (player != null)
                {
                    flatForward = player.transform.forward;
                }
                else
                {
                    flatForward = transform.forward;
                }

                flatForward.y = 0f;
                flatForward.Normalize();

                Vector3 flatTargetDirection = targetPosition - transform.position;
                flatTargetDirection.y = 0f;

                if (flatTargetDirection.sqrMagnitude > 0.0001f)
                {
                    flatTargetDirection.Normalize();

                    float angleToTarget = Vector3.Angle(flatForward, flatTargetDirection);

                    // Fuera de la tolerancia, el proyectil continúa en la dirección frontal.
                    if (angleToTarget <= autoAimShootAngleTolerance)
                        return directionToTarget;
                }
            }
        }

        return forwardDirection;
    }

    #endregion

    #region Kick

    // Cancela el apuntado si estaba activo y lanza la rutina de patada.
    // También limpia trayectoria, brazo del arco y resaltados antes de patear.
    private void PerformKick()
    {
        if (IsBlockedByITMS()) return;

        if (player == null) return;

        if (currentState != CombatState.Idle && currentState != CombatState.Aiming) return;

        if (currentState == CombatState.Aiming)
        {
            isAiming = false;
            aimValid = false;
            currentCharge = 0f;
            currentAutoAimTarget = null;
            player.isAimingExternally = false;

            if (bowArmAim != null) bowArmAim.SetAiming(false);

            SetTrajectoryVisible(false);
            ClearHighlights();
        }

        if (kickCoroutine != null) StopCoroutine(kickCoroutine);

        currentState = CombatState.Kicking;
        kickCoroutine = StartCoroutine(KickRoutine());
    }

    // Ejecuta la patada: bloquea movimiento, lanza animación y aplica fuerza a enemigos dentro del cono.
    // Se comunica con EnemyController mediante ReceiveKick().
    private IEnumerator KickRoutine()
    {
        if (player == null)
        {
            currentState = CombatState.Idle;
            kickCoroutine = null;
            yield break;
        }

        player.canMove = false;

        if (animator != null) animator.SetTrigger("Kick");

        yield return new WaitForSeconds(0.25f);

        EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);

        foreach (EnemyController enemy in enemies)
        {
            if (enemy == null) continue;

            Vector3 toEnemy = enemy.transform.position - transform.position;
            toEnemy.y = 0f;

            float distance = toEnemy.magnitude;
            float angle = Vector3.Angle(transform.forward, toEnemy);

            if (distance <= kickRange)
            {
                if (angle <= kickAngle * 0.5f)
                {
                    Debug.Log($"Kick a {enemy.name} | dist={distance} | angle={angle}");

                    Vector3 kickDirection = (enemy.transform.position - transform.position).normalized;
                    kickDirection.y = 0f;
                    // EnemyController recibe la dirección y fuerza para ejecutar su knockback/stun.
                    enemy.ReceiveKick(kickDirection, kickForce);
                }
            }
        }

        yield return new WaitForSeconds(0.35f);

        if (player != null) player.canMove = true;

        currentState = CombatState.Idle;
        kickCoroutine = null;
    }

    #endregion

    #region Aim Rotation and Target Selection

    // Calcula el punto de apuntado desde el ratón, selecciona el objetivo más cercano en pantalla y rota al jugador.
    // También actualiza BowArmAimController y AimHighlight para mostrar foco visual.
    private void RotateTowardsMouse()
    {
        if (IsBlockedByITMS()) return;

        if (mainCamera == null) return;

        if (player == null) return;

        if (Mouse.current == null) return;

        // Utilizar un rayo desde el raton para calcular los colliders de los objetos que reciben autoaim mediante una esfera.
        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        Vector3 targetPoint = Vector3.zero;

        Collider[] hits = Physics.OverlapSphere(
            ray.origin + ray.direction * 10f,
            aimSnapRadius,
            aimTargetLayer
        );

        ClearHighlights();

        foreach (Collider hit in hits)
        {
            if (hit == null) continue;

            AimHighlight highlight = hit.GetComponentInChildren<AimHighlight>();
            if (highlight != null)
            {
                // AimHighlight muestra qué objetivos están dentro del radio de autoaim.
                highlight.SetHighlightState(AimHighlight.HighlightState.Normal);
                currentHighlights.Add(highlight);
            }
        }

        Transform closestTarget = GetClosestTargetToCursor(hits);
        currentAutoAimTarget = closestTarget;

        // Con AutoAim.
        if (closestTarget != null)
        {
            AimHighlight focusedHighlight = closestTarget.GetComponentInChildren<AimHighlight>();
            if (focusedHighlight != null)
            {
                // El objetivo más cercano al cursor recibe el estado visual de foco.
                focusedHighlight.SetHighlightState(AimHighlight.HighlightState.Focused);
            }

            Transform aimPoint = closestTarget.Find("AimPoint");

            if (aimPoint != null)
            {
                targetPoint = aimPoint.position;
            }
            else
            {
                targetPoint = closestTarget.position;
            }

            if (bowArmAim != null)
            {
                // BowArmAimController usa el AimPoint del objetivo para orientar el brazo del arco.
                bowArmAim.SetUseExternalAimPoint(true);
                bowArmAim.SetAimPoint(targetPoint);
            }
        }
        //Sin AutoAim.
        else
        {
            Plane plane = new Plane(Vector3.up, transform.position);

            if (!plane.Raycast(ray, out float distanceToPlane)) return;

            targetPoint = ray.GetPoint(distanceToPlane);

            if (bowArmAim != null) bowArmAim.SetUseExternalAimPoint(false);
        }

        smoothedAimPoint = Vector3.Lerp(smoothedAimPoint, targetPoint, Time.deltaTime * autoAimLerpSpeed);

        Vector3 lookDirection = smoothedAimPoint - transform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            Quaternion smoothRotation = Quaternion.Slerp(
                player.transform.rotation,
                targetRotation,
                Time.deltaTime * aimSmoothSpeed
            );

            // PlayerController aplica esta rotación externa sin pasar por su rotación normal de movimiento.
            player.OverrideRotation(smoothRotation);
        }

        if (bowArmAim != null) bowArmAim.SetAimPoint(smoothedAimPoint);
    }

    // Devuelve el objetivo cuya posición en pantalla está más cerca del cursor.
    private Transform GetClosestTargetToCursor(Collider[] hits)
    {
        if (mainCamera == null) return null;

        if (Mouse.current == null) return null;

        if (hits == null) return null;

        if (hits.Length == 0) return null;

        Transform closestTarget = null;
        float closestDistance = float.MaxValue;
        Vector2 mousePosition = Mouse.current.position.ReadValue();

        foreach (Collider hit in hits)
        {
            if (hit == null) continue;

            Vector3 screenPosition = mainCamera.WorldToScreenPoint(hit.transform.position);
            float distanceToCursor = Vector2.Distance(screenPosition, mousePosition);

            if (distanceToCursor < closestDistance)
            {
                closestDistance = distanceToCursor;
                closestTarget = hit.transform;
            }
        }

        return closestTarget;
    }

    #endregion

    #region Trajectory Visualization

    // Dibuja la línea de trayectoria mientras el jugador apunta.
    // Usa la dirección de disparo y la distancia del nivel de carga actual.
    private void UpdateTrajectory()
    {
        if (currentState != CombatState.Aiming)
        {
            SetTrajectoryVisible(false);
            return;
        }

        if (firePoint == null)
        {
            SetTrajectoryVisible(false);
            return;
        }

        if (trajectoryLine == null)
        {
            SetTrajectoryVisible(false);
            return;
        }

        SetTrajectoryVisible(true);

        Vector3 startPosition = firePoint.position;
        ChargeLevel chosenLevel = GetCurrentChargeLevel();
        Vector3 shootDirection = GetShootDirection();

        trajectoryLine.positionCount = 2;
        trajectoryLine.SetPosition(0, startPosition);
        trajectoryLine.SetPosition(1, startPosition + shootDirection * chosenLevel.distance);
    }

    // Activa o desactiva el LineRenderer de trayectoria si está asignado.
    private void SetTrajectoryVisible(bool visible)
    {
        if (trajectoryLine != null) trajectoryLine.enabled = visible;
    }

    #endregion

    #region Aim Reset and General Utilities

    // Limpia todos los datos temporales del apuntado.
    // También desactiva PlayerController.isAimingExternally y BowArmAimController.
    private void ResetAimingState()
    {
        if (currentState == CombatState.Aiming)
            currentState = CombatState.Idle;

        isAiming = false;
        aimValid = false;
        currentCharge = 0f;
        kickPressed = false;
        currentAutoAimTarget = null;

        if (player != null) player.isAimingExternally = false;

        if (bowArmAim != null) bowArmAim.SetAiming(false);

        ClearHighlights();
    }

    // Apaga todos los AimHighlight registrados durante el apuntado y limpia la lista temporal.
    private void ClearHighlights()
    {
        for (int i = 0; i < currentHighlights.Count; i++)
        {
            if (currentHighlights[i] != null)
                currentHighlights[i].SetHighlightState(AimHighlight.HighlightState.Off);
        }

        currentHighlights.Clear();
    }

    // Indica si ITMS está activo y debe bloquear acciones de combate.
    private bool IsBlockedByITMS()
    {
        if (itmsController == null) return false;

        if (itmsController.IsInITMS) return true;

        return false;
    }

    #endregion
}
