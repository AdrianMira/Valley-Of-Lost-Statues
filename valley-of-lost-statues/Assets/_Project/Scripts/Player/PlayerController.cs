using UnityEngine;
using UnityEngine.VFX;
using UnityEngine.InputSystem;
using System.Collections;
using Cinemachine;

// Controlador principal del jugador.
// Gestiona movimiento, salto, vida, daño, KO, respawn, transición entre niveles,
// VFX de pisadas, viñeta de pantalla, animaciones y conexión con otros sistemas.
public class PlayerController : MonoBehaviour
{
    #region Movement Settings

    [Header("Basic Movement")]
    public float moveSpeed = 6f;
    public float rotationSmooth = 0.12f;
 
    [Header("Air Control")]
    [Range(0f, 1f)] public float airControlPercent = 0.65f;

    [Header("Momentum & Friction")]
    public float acceleration = 15f;
    public float deceleration = 12f;

    #endregion

    #region Jump Settings

    [Header("Jump Settings")]
    public float jumpForce = 5.5f;
    public float gravity = -20f;
    public float jumpBufferTime = 0.15f;
    public float coyoteTime = 0.12f;

    [Header("Better Jump Feel")]
    [Range(0.5f, 2f)] public float upwardGravityMultiplier = 1.0f;
    [Range(1f, 3f)] public float jumpCutGravityMultiplier = 2.0f;
    [Range(1f, 5f)] public float fallGravityMultiplier = 2.5f;

    #endregion

    #region Health, Damage and Respawn

    [Header("Health")]
    public int maxHealth = 3;
    public int currentHealth;
    public bool isKO = false;

    [Header("Respawn")]
    public float respawnDelay = 2f;
    public float respawnVignetteOpenDelay = 0.3f;
    private bool isRespawning = false;

    public float timeWithoutDamageToRegen = 5f;
    private float lastDamageTime;

    private RoleManager roleManager;

    [Header("Hit invulnerability")]
    private bool invulnerable;
    public float invulTime = 0.4f;

    #endregion

    #region Screen Shader and Vignette

    [Header("Screen Shader")]
    public Material screenShaderMaterial;
    public float vignetteLerpSpeed = 3f;
    private float currentVignettePower = 10f;
    private float targetVignettePower = 10f;
    private float currentVignetteIntensity;
    private float targetVignetteIntensity;

    #endregion

    #region Combat and Level Transition

    [Header("Combat Settings")]
    public float aimSpeedMultiplier = 0.5f;

    [Header("Level Transition")]
    public bool isLevelTransitioning = false;
    public float transitionWalkSpeed = 3f;
    public bool startSceneWithOpeningVignette = true;

    #endregion

    #region Runtime State

    [HideInInspector] public bool isGrounded;
    [HideInInspector] public bool canMove = true;
    [HideInInspector] public bool isAimingExternally = false;
    [HideInInspector] public bool isOnSteepSlope;

    public Animator animator;

    #endregion

    #region VFX Settings

    [Header("VFX")]
    public Transform footPoint;
    public VisualEffect footVFXPrefab;
    private VisualEffect currentVFX;

    #endregion

    #region Component References

    private PlayerControls controls;
    private CharacterController characterController;
    private ITMSController itmsController;

    #endregion

    #region Movement Runtime Data

    private Vector2 moveInput;
    private Vector3 velocity;
    private Vector3 currentHorizontalVelocity;

    public Vector3 GetHorizontalVelocity() => currentHorizontalVelocity;

    #endregion

    #region Jump Runtime Data

    private float jumpBufferCounter;
    private float coyoteTimeCounter;
    private bool jumpPressed;

    #endregion

    #region Camera Runtime Data

    private CinemachineVirtualCamera currentVirtualCamera;

    #endregion

    #region Unity Lifecycle

    // Inicializa controles, CharacterController, vida, referencias principales y shader de pantalla.
    // También prepara la viñeta inicial y busca sistemas externos como ITMSController y RoleManager.
    private void Awake()
    {
        controls = new PlayerControls();

        characterController = GetComponent<CharacterController>();

        if (characterController == null)
        {
            Debug.LogWarning("Falta CharacterController.");
        }

        currentHealth = maxHealth;

        // ITMSController bloquea acciones del jugador cuando entra en modo manipulación.
        if (itmsController == null)
        {
            itmsController = FindFirstObjectByType<ITMSController>();
        }

        if (screenShaderMaterial == null)
        {
            Debug.LogWarning("Falta FullScreen Material");
        }

        if (screenShaderMaterial != null)
        {
            // Configura el estado inicial de la viñeta según cómo debe comenzar la escena.
            if (startSceneWithOpeningVignette)
            {
                currentVignettePower = 0f;
                targetVignettePower = 0f;

                currentVignetteIntensity = 100f;
                targetVignetteIntensity = 100f;

                screenShaderMaterial.SetFloat("_VignettePower", currentVignettePower);
                screenShaderMaterial.SetFloat("_VignetteIntensity", currentVignetteIntensity);

                StartCoroutine(OpenVignetteRoutine());
            }
            else
            {
                // Valores de la viñeta por default.
                currentVignettePower = 10f;
                targetVignettePower = 10f;

                currentVignetteIntensity = 17f;
                targetVignetteIntensity = 17f;

                screenShaderMaterial.SetFloat("_VignettePower", currentVignettePower);
                screenShaderMaterial.SetFloat("_VignetteIntensity", currentVignetteIntensity);
            }

        }
        
        // RoleManager se resetea cuando el jugador muere para restaurar enemigos y roles.
        if (roleManager == null)
        {
            roleManager = FindFirstObjectByType<RoleManager>();
        }
    }

    // Activa el mapa de controles del jugador y registra la acción de salto.
    private void OnEnable()
    {
        controls.Player.Enable();
        controls.Player.Jump.performed += OnJump;
    }

    // Desregistra la acción de salto y desactiva los controles del jugador.
    private void OnDisable()
    {
        controls.Player.Jump.performed -= OnJump;
        controls.Player.Disable();
    }

    // Bucle principal del jugador.
    // Actualiza movimiento, salto, VFX, regeneración de vida, animaciones y viñeta de pantalla.
    private void Update()
    {
        // Envía la posición del jugador a shaders globales que dependan de ella.
        Shader.SetGlobalVector("_Player", transform.position);

        // Durante una transición de nivel, el jugador camina automáticamente.
        if (isLevelTransitioning)
        {
            HandleTransitionAutoWalk();
        }
        else
        {
            HandleMovement();
            HandleJump();
        }

        HandleVFX();
        HandleHealthRegen();

        float speed = GetHorizontalVelocity().magnitude;

        // Sincroniza parámetros básicos del Animator con el estado físico actual.
        if (animator != null)
        {
            animator.SetFloat("Speed", speed);
            animator.SetBool("IsGrounded", isGrounded);
            animator.SetBool("IsJumping", !isGrounded && velocity.y > 0.1f);
            animator.SetBool("IsFalling", !isGrounded && velocity.y < -0.1f);
            animator.SetBool("IsLanding", isGrounded && velocity.y <= 0f);
        }

        // Suaviza la viñeta hasta los valores objetivo configurados por vida, respawn o transición.
        if (screenShaderMaterial != null)
        {
            currentVignettePower = Mathf.Lerp(
                currentVignettePower,
                targetVignettePower,
                vignetteLerpSpeed * Time.deltaTime
            );

            screenShaderMaterial.SetFloat("_VignettePower", currentVignettePower);

            currentVignetteIntensity = Mathf.Lerp(
                currentVignetteIntensity,
                targetVignetteIntensity,
                vignetteLerpSpeed * Time.deltaTime
            );

            screenShaderMaterial.SetFloat("_VignetteIntensity", currentVignetteIntensity);
        }

        UpdateAimingAnimation();
    }

    #endregion

    #region Input Callbacks

    // Marca que se ha pulsado salto.
    // El salto real se procesa en HandleJump para respetar jump buffer y coyote time.
    private void OnJump(InputAction.CallbackContext ctx)
    {
        jumpPressed = true;
    }

    #endregion

    #region Movement

    // Gestiona movimiento libre, rotación, pendientes, gravedad y estado de suelo.
    // CombatController puede reducir la velocidad mediante isAimingExternally cuando el jugador apunta.
    private void HandleMovement()
    {
        if (!canMove)
        {
            // Si el movimiento está bloqueado, se limpia cualquier input y velocidad horizontal.
            moveInput = Vector2.zero;
            currentHorizontalVelocity = Vector3.zero;
        }
        else
        {
            // Lee el input de movimiento y lo convierte a dirección 3D en el plano XZ.
            moveInput = controls.Player.Movement.ReadValue<Vector2>();
            Vector3 inputDir = new Vector3(moveInput.x, 0f, moveInput.y);

            // En aire se reduce el control horizontal según airControlPercent.
            float controlFactor;

            if (isGrounded)
            {
                controlFactor = 1f;
            }
            else
            {
                controlFactor = airControlPercent;
            }

            Vector3 targetHorizontalVelocity = inputDir * moveSpeed * controlFactor;

            // Al apuntar, la velocidad se reduce para permitir movimiento más preciso.
            float speedModifier;

            if (isAimingExternally)
            {
                speedModifier = aimSpeedMultiplier;
            }
            else
            {
                speedModifier = 1f;
            }

            targetHorizontalVelocity *= speedModifier;

            // Aplica aceleración si hay input y deceleración si no lo hay.
            if (inputDir.magnitude > 0.01f)
            {
                currentHorizontalVelocity = Vector3.Lerp(currentHorizontalVelocity, targetHorizontalVelocity, acceleration * Time.deltaTime);
            }
            else
            {
                currentHorizontalVelocity = Vector3.Lerp(currentHorizontalVelocity, Vector3.zero, deceleration * Time.deltaTime);
            }

            // Si no se está apuntando, el jugador rota hacia su dirección de movimiento.
            if (!isAimingExternally)
            {
                Vector3 lookDir = currentHorizontalVelocity;

                if (lookDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(lookDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSmooth);
                }
            }
        }

        // Detecta el suelo mediante raycast para calcular si la pendiente supera el límite.
        RaycastHit hit;
        bool onGround = Physics.Raycast(transform.position, Vector3.down, out hit, characterController.height / 2 + 0.3f);

        float slopeAngle;

        if (onGround)
        {
            slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
        }
        else
        {
            slopeAngle = 0f;
        }

        isOnSteepSlope = onGround && slopeAngle > characterController.slopeLimit;

        Vector3 horizontalMove = currentHorizontalVelocity;

        // Si la pendiente es demasiado inclinada, añade deslizamiento hacia abajo.
        if (onGround && slopeAngle > characterController.slopeLimit)
        {
            Vector3 slideDir = Vector3.ProjectOnPlane(Vector3.down, hit.normal).normalized;
            float slideSpeed = Mathf.Lerp(0f, 10f, (slopeAngle - characterController.slopeLimit) / 45f) * 2;
            horizontalMove += slideDir * slideSpeed;
        }

        characterController.Move(horizontalMove * Time.deltaTime);

        ApplyBetterGravity();
        characterController.Move(new Vector3(0, velocity.y, 0) * Time.deltaTime);

        isGrounded = characterController.isGrounded;

        // Mantiene al CharacterController pegado al suelo cuando está grounded.
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        // Actualiza el contador de coyote time para permitir saltar poco después de dejar el suelo.
        if (isGrounded)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }
    }

    // Movimiento automático usado durante una transición de nivel.
    // LevelExitTrigger llama a StartLevelExitWalk(), y desde ahí este método mueve al jugador hacia delante.
    private void HandleTransitionAutoWalk()
    {
        Vector3 forwardMove = transform.forward * transitionWalkSpeed;

        characterController.Move(forwardMove * Time.deltaTime);

        ApplyBetterGravity();
        characterController.Move(new Vector3(0, velocity.y, 0) * Time.deltaTime);

        isGrounded = characterController.isGrounded;

    // Resetear velocidad vertical para que no siga aumentando por frame
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        currentHorizontalVelocity = forwardMove;

        // Fuerza parámetros de animación coherentes con la caminata automática.
        if (animator != null)
        {
            animator.SetFloat("Speed", transitionWalkSpeed);
            animator.SetBool("IsAiming", false);
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
        }
    }

    // Procesa el salto usando jump buffer y coyote time.
    // Evita saltar cuando el movimiento está bloqueado o cuando la pendiente es demasiado inclinada.
    private void HandleJump()
    {
        if (!canMove)
        {
            jumpPressed = false;
            jumpBufferCounter = 0f;
            return;
        }

        // Si se pulsó salto, se guarda durante un pequeño margen de tiempo.
        if (jumpPressed)
        {
            jumpBufferCounter = jumpBufferTime;
            jumpPressed = false;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        // Ejecuta el salto si el buffer y el coyote time siguen activos.
        if (jumpBufferCounter > 0 && coyoteTimeCounter > 0 && !isOnSteepSlope)
        {
            velocity.y = Mathf.Sqrt(jumpForce * -2f * gravity);
            jumpBufferCounter = 0;
            coyoteTimeCounter = 0;
        }
    }

    // Aplica gravedad variable para mejorar la sensación del salto.
    // Diferencia subida normal, corte de salto y caída acelerada.
    private void ApplyBetterGravity()
    {
        // Si el personaje sube, diferencia entre salta largo y uno corto.
        if (velocity.y > 0)
        {
            if (!controls.Player.Jump.IsPressed())
            {
                velocity.y += gravity * jumpCutGravityMultiplier * Time.deltaTime;
            }
            else
            {
                velocity.y += gravity * upwardGravityMultiplier * Time.deltaTime;
            }
        }
        // si el personaje baja.
        else if (velocity.y < 0)
        {
            velocity.y += gravity * fallGravityMultiplier * Time.deltaTime;
        }
        else
        {
            velocity.y += gravity * Time.deltaTime;
        }
    }

    // Permite que otros sistemas fuercen la rotación del jugador si puede moverse.
    // CombatController lo usa durante el apuntado para orientar al jugador hacia el objetivo.
    public void OverrideRotation(Quaternion newRot)
    {
        if (!canMove)
        {
            return;
        }

        transform.rotation = newRot;
    }

    #endregion

    #region Animation

    // Actualiza los parámetros de animación específicos del modo de apuntado.
    // Cuando isAimingExternally está activo, convierte el input a dirección local para animaciones direccionales.
    private void UpdateAimingAnimation()
    {
        if (animator == null)
        {
            return;
        }

        if (!canMove)
        {
            animator.SetBool("IsAiming", false);
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
            return;
        }

        animator.SetBool("IsAiming", isAimingExternally);

        if (!isAimingExternally)
        {
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
            return;
        }

        Vector3 inputDir = new Vector3(moveInput.x, 0f, moveInput.y);
        Vector3 localDir = transform.InverseTransformDirection(inputDir);

        animator.SetFloat("MoveX", localDir.x);
        animator.SetFloat("MoveY", localDir.z);
    }

    #endregion

    #region Level Transition and Vignette

    // Inicia la salida de nivel.
    // Bloquea input, limpia estados de movimiento, detiene VFX y cierra la viñeta antes del cambio de escena.
    public void StartLevelExitWalk()
    {
        isLevelTransitioning = true;

        canMove = false;
        controls.Player.Disable();

        moveInput = Vector2.zero;
        jumpPressed = false;
        jumpBufferCounter = 0f;
        isAimingExternally = false;

        StopCurrentVFX();

        targetVignettePower = 0f;
        targetVignetteIntensity = 100f;
        vignetteLerpSpeed = 1.5f;

        if (animator != null)
        {
            animator.SetBool("IsAiming", false);
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
        }
    }

    // Abre la viñeta después de cargar o reaparecer en una escena.
    public void OpenVignetteAfterLevelLoad()
    {
        targetVignettePower = 10f;
        targetVignetteIntensity = 17f;
        vignetteLerpSpeed = 1.5f;
    }

    // Aplica un pequeño retraso inicial antes de abrir la viñeta al empezar la escena.
    private IEnumerator OpenVignetteRoutine()
    {
        yield return new WaitForSeconds(0.2f);
        OpenVignetteAfterLevelLoad();
    }

    #endregion

    #region Collision and Damage

    // Detecta entrada en zonas especiales.
    // Si el jugador entra en agua, se desengancha la cámara y se fuerza el KO.
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Water"))
        {
            DetachCurrentCamera();
            EnterKO();
        }
    }

    // Aplica daño al jugador si no está invulnerable, en KO, respawneando o en transición.
    // También fuerza la salida de ITMS y actualiza feedback visual.
    public void ReceiveDamage(int dmg)
    {
        if (isKO || invulnerable || isLevelTransitioning || isRespawning)
        {
            return;
        }

        // Si recibe daño dentro de ITMS, se fuerza la salida para devolver control normal al jugador.
        if (itmsController != null && itmsController.IsInITMS)
        {
            itmsController.ForceExitITMS();
        }

        RecordDamage();

        currentHealth -= dmg;

        UpdateScreenShader();

        StartCoroutine(Invul());

        if (animator != null)
        {
            animator.SetTrigger("TakeDamage");
        }

        if (currentHealth <= 0)
        {
            EnterKO();
        }
    }

    // Activa invulnerabilidad temporal tras recibir daño.
    private IEnumerator Invul()
    {
        invulnerable = true;
        yield return new WaitForSeconds(invulTime);
        invulnerable = false;
    }

    // Guarda el momento del último daño para controlar la regeneración de vida.
    private void RecordDamage()
    {
        lastDamageTime = Time.time;
        UpdateScreenShader();
    }

    // Ajusta los valores objetivo del shader de pantalla según la vida actual.
    // Update interpola hacia estos valores para evitar cambios bruscos en la viñeta.
    private void UpdateScreenShader()
    {
        if (screenShaderMaterial == null)
        {
            return;
        }

        if (isLevelTransitioning)
        {
            return;
        }

        if (currentHealth >= 3)
        {
            targetVignettePower = 10f;
            targetVignetteIntensity = 17f;
            vignetteLerpSpeed = 5f;
        }
        else if (currentHealth == 2)
        {
            targetVignettePower = 3.5f;
            targetVignetteIntensity = 25f;
            vignetteLerpSpeed = 5f;
        }
        else if (currentHealth == 1)
        {
            targetVignettePower = 2.5f;
            targetVignetteIntensity = 40f;
            vignetteLerpSpeed = 3f;
        }
        else
        {
            targetVignettePower = 0f;
            targetVignetteIntensity = 100f;
            vignetteLerpSpeed = 1.5f;
        }
    }

    // Regenera vida si ha pasado suficiente tiempo sin recibir daño.
    public void HandleHealthRegen()
    {
        if (isKO || currentHealth >= maxHealth || isLevelTransitioning || isRespawning)
        {
            return;
        }

        if (Time.time > lastDamageTime + timeWithoutDamageToRegen)
        {
            currentHealth++;
            lastDamageTime = Time.time;

            UpdateScreenShader();
        }
    }

    #endregion

    #region KO and Respawn

    // Entra en estado KO.
    // Bloquea control, detiene movimiento y VFX, cierra la viñeta y lanza la rutina de respawn.
    private void EnterKO()
    {
        if (isKO || isRespawning)
        {
            return;
        }

        isKO = true;
        isRespawning = true;
        canMove = false;

        controls.Player.Disable();

        velocity = Vector3.zero;
        currentHorizontalVelocity = Vector3.zero;

        StopCurrentVFX();

        if (screenShaderMaterial != null)
        {
            targetVignettePower = 0f;
            targetVignetteIntensity = 100f;
            vignetteLerpSpeed = 1.5f;
        }

        if (animator != null)
        {
            animator.ResetTrigger("Respawn");
            animator.SetTrigger("Die");
        }

        Debug.Log("PLAYER KO");

        StartCoroutine(RespawnRoutine());
    }

    // Gestiona el respawn completo del jugador.
    // Recoloca en el checkpoint, resetea sistemas relacionados y devuelve el control al jugador.
    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        CharacterController cc = characterController;

        // Se desactiva temporalmente para poder recolocar el transform sin conflicto.
        if (cc != null)
        {
            cc.enabled = false;
        }

        // CheckpointManager proporciona la posición y rotación del último checkpoint activado.
        if (CheckpointManager.Instance != null && CheckpointManager.Instance.HasCheckpoint())
        {
            transform.position = CheckpointManager.Instance.GetCheckpointPosition();
            transform.rotation = CheckpointManager.Instance.GetCheckpointRotation();
        }
        else
        {
            Debug.LogWarning("No hay checkpoint asignado. El jugador reaparecerá donde murió.");
        }

        // Resetea sistemas externos que deben volver a su estado inicial tras la muerte.
        // Resetea enemigos normales y reasigna roles tras la muerte del jugador.
        if (roleManager != null)
        {
            roleManager.ResetEnemiesAfterPlayerDeath();
        }

        BoarBoss boss = FindFirstObjectByType<BoarBoss>();

        // Resetea el boss si existe en la escena actual.
        if (boss != null)
        {
            boss.ResetBossAfterPlayerDeath();
        }

        BossCrystalPurification bossCrystal = FindFirstObjectByType<BossCrystalPurification>();

        // Resetea el cristal del boss y su progreso de purificación.
        if (bossCrystal != null)
        {
            bossCrystal.ResetCrystalAfterPlayerDeath();
        }

        ObstacleManager obstacleManager = FindFirstObjectByType<ObstacleManager>();

        // Limpia obstáculos generados durante el combate del boss.
        if (obstacleManager != null)
        {
            obstacleManager.ResetObstaclesAfterPlayerDeath();
        }

        ReattachCurrentCamera();

        if (cc != null)
        {
            cc.enabled = true;
        }

        // Limpia estados físicos y de input para que el jugador reaparezca estable.
        velocity = Vector3.zero;
        currentHorizontalVelocity = Vector3.zero;
        moveInput = Vector2.zero;
        jumpPressed = false;
        jumpBufferCounter = 0f;
        coyoteTimeCounter = 0f;

        currentHealth = maxHealth;
        lastDamageTime = Time.time;

        yield return new WaitForSeconds(respawnVignetteOpenDelay);

        isKO = false;
        isRespawning = false;

        if (animator != null)
        {
            animator.ResetTrigger("Die");
            animator.ResetTrigger("Respawn");
            animator.SetTrigger("Respawn");

            animator.SetFloat("Speed", 0f);
            animator.SetBool("IsAiming", false);
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
        }

        OpenVignetteAfterLevelLoad();

        UnlockMovement();

        Debug.Log("PLAYER RESPAWN");
    }

    #endregion

    #region VFX

    // Activa o detiene el VFX de pisadas según movimiento, suelo, apuntado, ITMS y transición.
    private void HandleVFX()
    {
        bool isMoving = currentHorizontalVelocity.magnitude > 0.1f;
        bool blockVFX = (itmsController != null && itmsController.IsInITMS) || !isGrounded;

        if (isMoving && !isAimingExternally && !blockVFX && canMove && !isLevelTransitioning)
        {
            StartCurrentVFX();
        }
        else
        {
            StopCurrentVFX();
        }
    }

    // Instancia y reproduce el VFX de pisadas si no hay uno activo.
    // ITMSController también puede llamar a este método al salir del modo ITMS.
    public void StartCurrentVFX()
    {
        if (currentVFX == null && footVFXPrefab != null && footPoint != null)
        {
            currentVFX = Instantiate(footVFXPrefab, footPoint.position, Quaternion.identity, footPoint);
            currentVFX.Play();
        }
    }

    // Detiene el VFX actual y destruye su GameObject tras un pequeño margen.
    // ITMSController y otros estados de bloqueo lo usan para cortar las pisadas.
    public void StopCurrentVFX()
    {
        if (currentVFX != null)
        {
            currentVFX.Stop();
            Destroy(currentVFX.gameObject, 2f);
            currentVFX = null;
        }
    }

    #endregion

    #region Movement Lock

    // Bloquea completamente el movimiento y limpia input, velocidad horizontal, apuntado y VFX.
    // PostPurificationSequence lo usa para impedir movimiento durante la cinemática posterior.
    public void LockMovement()
    {
        canMove = false;

        controls.Player.Disable();

        moveInput = Vector2.zero;
        currentHorizontalVelocity = Vector3.zero;
        jumpPressed = false;
        jumpBufferCounter = 0f;
        isAimingExternally = false;

        StopCurrentVFX();

        if (animator != null)
        {
            animator.SetBool("IsAiming", false);
            animator.SetFloat("Speed", 0f);
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
        }
    }

    // Devuelve el control al jugador si no hay una transición de nivel activa.
    // PostPurificationSequence lo usa al terminar su secuencia.
    public void UnlockMovement()
    {
        if (isLevelTransitioning)
        {
            return;
        }

        canMove = true;
        controls.Player.Enable();
    }

    #endregion

    #region Camera

    // Desengancha la cámara virtual activa del jugador.
    // Se usa antes del KO para evitar que la cámara siga caídas o teletransportes.
    private void DetachCurrentCamera()
    {
        CinemachineBrain brain = Camera.main.GetComponent<CinemachineBrain>();

        if (brain != null && brain.ActiveVirtualCamera != null)
        {
            // Guarda la cámara virtual activa para poder reengancharla después del respawn.
            currentVirtualCamera = brain.ActiveVirtualCamera as CinemachineVirtualCamera;

            if (currentVirtualCamera != null)
            {
                currentVirtualCamera.Follow = null;
                currentVirtualCamera.LookAt = null;
            }
        }
    }

    // Vuelve a enganchar la cámara virtual al jugador después del respawn.
    private void ReattachCurrentCamera()
    {
        if (currentVirtualCamera != null)
        {
            currentVirtualCamera.Follow = transform;
            currentVirtualCamera.LookAt = transform;
        }
    }

    #endregion
}
