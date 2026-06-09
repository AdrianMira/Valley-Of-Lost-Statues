using UnityEngine;
using UnityEngine.AI;
using UnityEngine.VFX;
using System.Collections;
using System.Collections.Generic;

// Controla el comportamiento completo de un enemigo.
// Incluye vida, roles, navegación, combate, daño, patadas, máscara, respawn,
// muerte permanente, shaders, separación entre enemigos y helpers públicos.
public class EnemyController : MonoBehaviour
{
    #region Debug

    [Header("Debug")]
    public int currentHealth;
    public int CurrentHealth => health;

    #endregion

    #region Stats and Health

    [Header("Stats")]
    public int maxHealth = 3;
    public float moveSpeed = 5f;
    public float detectionRange = 22f;

    protected int health;
    public bool IsAlive => health > 0 && !isPermanentlyDead;

    #endregion

    #region References

    [Header("References")]
    public Transform player;
    public Transform targetCrystal;
    public RoleManager roleManager;
    public Renderer enemyRenderer;
    public Animator animator;

    private CharacterController playerCC;

    #endregion

    #region NavMesh

    [Header("NavMesh")]
    public NavMeshAgent agent;
    public int baseAvoidancePriority = 45;
    public float baseStoppingDistance = 0.5f;

    #endregion

    #region Combat Settings and State

    [Header("Combat")]
    public Transform attackVFX;
    public float hitRange = 3.75f;
    public float hitDuration = 0.5f;
    public float attackWindUp = 0.7f;
    public float attackRecovery = 0.2f;

    [Header("Attack Cooldown")]
    public float attackCooldown = 0.2f;

    [Header("Kick / Stun")]
    public float kickDistance = 1.5f;
    public float kickDuration = 0.15f;
    public float kickStunDuration = 0.6f;

    [Header("Player Knockback")]
    public float playerKnockbackDistance = 3f;
    public float playerKnockbackHeight = 0.75f;
    public float playerKnockbackDuration = 0.2f;

    private enum AttackState
    {
        None,
        WindUp,
        Hit,
        Recovery
    }

    private AttackState attackState = AttackState.None;

    private Coroutine knockbackRoutine;

    private bool canBeHit = true;
    private bool isAttacking = false;
    private bool isBeingKicked = false;
    private bool isKickStunned = false;

    private float attackTimer = 0f;
    private float attackCooldownTimer = 0f;

    #endregion

    #region Respawn and Mask

    [Header("Respawn / Mask")]
    public float respawnTime = 5f;
    public float leaveMaskDuration = 1.2f;
    public bool isPermanentlyDead = false;

    private Vector3 spawnPosition;
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    private bool isRespawning = false;
    private bool isInMask = false;
    private bool isLeavingMask = false;

    #endregion

    #region Death

    [Header("Death")]
    public float deathDuration = 1.2f;

    private bool isDying = false;

    #endregion

    #region Shader and Materials

    [Header("Shader Materials")]
    private Material bodyMaterial;
    private readonly List<Material> atlasMaterials = new List<Material>();

    [Header("Enemy Shader")]
    public float aliveCutoff = 26f;
    public float deadCutoff = -3.5f;

    [Header("Role Color")]
    public float roleColorLerpDuration = 0.4f;

    [Header("Death Dissolve")]
    private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
    private static readonly int CutoffID = Shader.PropertyToID("_Cutoff");
    private static readonly int LightForceID = Shader.PropertyToID("_LightForce");

    private Coroutine roleColorRoutine;
    #endregion

    #region Separation and Roles

    [Header("Separation")]
    public float separationDistance = 2.5f;
    public float separationStrength = 3f;

    [Header("Role")]
    public EnemyRole currentRole;

    private EnemyStandard standardBehaviour;
    private EnemyAttacker attackerBehaviour;
    private EnemyDefender defenderBehaviour;

    private float provokedTimer = 0f;

    private float baseMoveSpeed;
    private float baseAttackWindup;
    private float baseRespawnTime;

    #endregion

    #region Standard Role Settings

    [Header("Standard Settings")]
    public float standardAttackRange = 10f;
    public float standardIdleDistance = 30f;
    public float standardProvokedDuration = 3f;

    #endregion

    #region Attacker Role Settings

    [Header("Attacker Settings")]
    public float attackerAttackRange = 10f;
    public float attackerIdleDistance = 30f;
    public float attackerProvokedDuration = 3f;
    public float aggressiveDistance = 7f;
    public float aggressiveSpeedMultiplier = 1.35f;
    public float attackerWindupMultiplier = 0.8f;
    public float attackerRespawnMultiplier = 1.5f;

    [Header("Attacker VFX")]
    public Transform footPoint;
    public VisualEffect aggressiveVFXPrefab;
    public VisualEffect currentAggressiveVFX;

    #endregion

    #region Defender Role Settings

    [Header("Defender Settings")]
    public float defenderAttackRange = 4f;
    public float blockDistance = 1.5f;
    public float crystalRange = 4f;

    #endregion

    #region Unity Lifecycle

    // Inicializa vida, posiciones base, referencias, comportamientos de rol, NavMesh y materiales del enemigo.
    // También guarda valores base para poder restaurarlos al cambiar de rol o al reaparecer.
    protected virtual void Awake()
    {
        health = maxHealth;
        spawnPosition = transform.position;

        initialPosition = transform.position;
        initialRotation = transform.rotation;

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (agent == null)
            Debug.LogError(name + " NO TIENE NAVMESH AGENT EN ESTE OBJETO");

        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;

        if (player != null)
            playerCC = player.GetComponent<CharacterController>();

        if (roleManager == null)
            roleManager = FindFirstObjectByType<RoleManager>();

        if (targetCrystal == null)
        {
            targetCrystal = transform.parent != null
                ? transform.parent
                : roleManager != null && roleManager.crystals.Length > 0
                    ? roleManager.crystals[0]
                    : null;
        }

        if (enemyRenderer == null)
            enemyRenderer = GetComponentInChildren<Renderer>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (attackVFX == null)
        {
            Transform vfx = transform.Find("vfx_attack");

            if (vfx != null)
            {
                attackVFX = vfx;
                attackVFX.gameObject.SetActive(false);
            }
            else
            {
                Debug.LogWarning($"{name} no tiene 'vfx_attack'");
            }
        }

        standardBehaviour = new EnemyStandard(this);
        attackerBehaviour = new EnemyAttacker(this);
        defenderBehaviour = new EnemyDefender(this);

        baseMoveSpeed = moveSpeed;
        baseAttackWindup = attackWindUp;
        baseRespawnTime = respawnTime;

        ConfigureAgent();
        SetupShaderMaterials();
        ApplyRoleModifiers();
        ResetRoleState();
    }

    // Actualiza el estado principal del enemigo cada frame.
    // Si el enemigo no puede actuar, sale antes de ejecutar la máquina de estados y la separación.
    protected virtual void Update()
    {
        currentHealth = health;

        // Estos estados bloquean la IA para evitar que el enemigo actúe mientras muere, respawnea o está stuneado.
        if (!IsAlive || roleManager == null || isRespawning || isInMask || isLeavingMask || isKickStunned)
            return;

        if (attackCooldownTimer > 0f)
            attackCooldownTimer -= Time.deltaTime;

        if (provokedTimer > 0f)
            provokedTimer -= Time.deltaTime;

        if (!isBeingKicked)
        {
            RunFSM();
            ApplySeparation();
        }

        UpdateAnimation();
    }

    #endregion

    #region Animation

    // Sincroniza la velocidad del NavMeshAgent con el parámetro Speed del Animator.
    protected virtual void UpdateAnimation()
    {
        if (animator == null || agent == null)
            return;

        float speed = agent.velocity.magnitude;
        animator.SetFloat("Speed", speed);
    }

    #endregion

    #region Finite State Machine

    // Ejecuta la lógica correspondiente al rol actual del enemigo.
    // Cada rol delega su comportamiento en una clase específica.
    private void RunFSM()
    {
        switch (currentRole)
        {
            case EnemyRole.Standard:
                standardBehaviour.Tick();
                break;

            case EnemyRole.Attacker:
                attackerBehaviour.Tick();
                break;

            case EnemyRole.Defender:
                defenderBehaviour.Tick();
                break;
        }
    }

    #endregion

    #region Combat Settings and State

    // Gestiona el ciclo completo de ataque contra el jugador.
    // Usa estados internos para separar preparación, golpe y recuperación.
    public void AttackBehavior()
    {
        if (!IsAlive || player == null)
            return;

        if (animator != null)
            animator.SetBool("isBlocking", false);

        float dist = Vector3.Distance(transform.position, player.position);

        if (dist <= hitRange && attackState == AttackState.None && attackCooldownTimer <= 0f)
            StartAttack();

        switch (attackState)
        {
            case AttackState.WindUp:
                attackTimer -= Time.deltaTime;
                LookAt(player.position);

                if (attackTimer <= 0f)
                {
                    attackState = AttackState.Hit;
                    attackTimer = hitDuration;

                    if (animator != null && isAttacking)
                        animator.SetTrigger("Hit");

                    if (animator != null)
                        animator.SetBool("IsHitting", true);

                    if (attackVFX != null)
                        attackVFX.gameObject.SetActive(true);

                    // El golpe solo daña y empuja al jugador en el momento exacto de la fase Hit.
                    TryKnockbackPlayer();
                }
                return;

            case AttackState.Hit:
                attackTimer -= Time.deltaTime;
                LookAt(player.position);

                if (attackTimer <= 0f)
                {
                    attackState = AttackState.Recovery;
                    attackTimer = attackRecovery;

                    if (attackVFX != null)
                        attackVFX.gameObject.SetActive(false);
                }
                return;

            case AttackState.Recovery:
                attackTimer -= Time.deltaTime;
                LookAt(player.position);

                if (attackTimer <= 0f)
                    FinishAttack();

                return;
        }

        if (dist > hitRange && !isAttacking)
        {
            MoveTowards(player.position);
            LookAt(player.position);
        }
    }

    // Inicia la preparación del ataque, detiene el NavMeshAgent y lanza la animación WindUp.
    private void StartAttack()
    {
        isAttacking = true;
        attackState = AttackState.WindUp;
        attackTimer = attackWindUp;

        if (IsAgentValid())
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.ResetPath();
        }

        if (animator != null)
        {
            animator.SetBool("IsAttacking", true);
            animator.SetBool("isBlocking", false);
            animator.SetTrigger("WindUp");
        }
    }

    // Finaliza el ataque, apaga VFX, reinicia flags de animación y reactiva el movimiento del agente.
    private void FinishAttack()
    {
        attackState = AttackState.None;
        isAttacking = false;
        attackTimer = 0f;
        attackCooldownTimer = attackCooldown;

        if (animator != null)
        {
            animator.SetBool("IsHitting", false);
            animator.SetBool("IsAttacking", false);
        }

        if (attackVFX != null)
            attackVFX.gameObject.SetActive(false);

        if (IsAgentValid())
            agent.isStopped = false;
    }

    #endregion

    #region Damage, Hit and Kick

    // Recibe un impacto normal de bala si el enemigo está vivo y no está en cooldown de daño.
    public void ReceiveHit()
    {
        if (!IsAlive || !canBeHit)
            return;

        TakeDamage(1);

        if (IsAlive)
            OnReceiveHitByRole();

        StartCoroutine(HitCooldown());
    }

    // Resta vida al enemigo y lo envía a la máscara cuando su salud llega a cero.
    public virtual void TakeDamage(int dmg)
    {
        if (!IsAlive)
            return;

        health -= dmg;

        Debug.Log($"{name} TAKE DAMAGE → Health REAL: {health} | Inspector: {currentHealth}");

        if (health <= 0)
            EnterMask();
    }

    // Pequeño cooldown para evitar recibir varios impactos consecutivos en el mismo instante.
    private IEnumerator HitCooldown()
    {
        canBeHit = false;
        yield return new WaitForSeconds(0.1f);
        canBeHit = true;
    }

    // Aplica stun por disparo cargado.
    // Cancela combate y movimiento, reproduce la animación de impacto y bloquea temporalmente la IA.
    public void ReceiveChargeStun()
    {
        if (!IsAlive) return;
        if (isKickStunned) return;

        isKickStunned = true;

        CancelCombatAndMovement();

        if (animator != null)
        {
            animator.ResetTrigger("WindUp");
            animator.ResetTrigger("Hit");

            animator.SetBool("IsAttacking", false);
            animator.SetBool("IsHitting", false);
            animator.SetBool("isBlocking", false);

            animator.SetTrigger("KickHit");
        }

        StartCoroutine(ChargeStunRoutine());
    }

    // Mantiene el stun durante el tiempo configurado y después reactiva el NavMeshAgent.
    private IEnumerator ChargeStunRoutine()
    {
        yield return new WaitForSeconds(kickStunDuration);

        isKickStunned = false;

        if (IsAgentValid())
        {
            agent.isStopped = false;
            agent.ResetPath();
        }
    }

    // Recibe una patada del jugador, cancela cualquier acción actual y aplica knockback con stun.
    public void ReceiveKick(Vector3 direction, float force)
    {
        Debug.Log($"{name} HA RECIBIDO PATADA");

        if (!IsAlive)
            return;

        if (isBeingKicked)
            return;

        float distance = Mathf.Min(force, kickDistance);

        if (knockbackRoutine != null)
        {
            StopCoroutine(knockbackRoutine);
            knockbackRoutine = null;
        }

        isBeingKicked = true;
        isKickStunned = true;

        CancelCombatAndMovement();

        if (animator != null)
        {
            animator.ResetTrigger("WindUp");
            animator.ResetTrigger("Hit");

            animator.SetBool("IsAttacking", false);
            animator.SetBool("IsHitting", false);
            animator.SetBool("isBlocking", false);

            animator.SetTrigger("KickHit");
        }

        knockbackRoutine = StartCoroutine(Knockback(direction, distance, kickDuration));

        if (IsAlive)
            OnReceiveHitByRole();
    }

    // Desactiva temporalmente el NavMeshAgent para mover al enemigo manualmente durante el knockback.
    private IEnumerator Knockback(Vector3 direction, float distance, float duration)
    {
        Vector3 flatDir = direction.normalized;
        flatDir.y = 0f;

        Vector3 startPos = transform.position;
        Vector3 targetPos = startPos + flatDir * distance;

        bool hadAgent = agent != null;
        bool agentWasEnabled = hadAgent && agent.enabled;

        if (agentWasEnabled)
            agent.enabled = false;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(startPos, targetPos, smoothT);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = targetPos;

        yield return null;

        if (hadAgent)
        {
            agent.enabled = true;
            agent.Warp(transform.position);
            agent.isStopped = false;
            agent.ResetPath();
        }

        isBeingKicked = false;
        knockbackRoutine = null;

        StartCoroutine(KickStunAfterKnockback());
    }

    // Mantiene el stun después del desplazamiento de la patada antes de devolver el control al agente.
    private IEnumerator KickStunAfterKnockback()
    {
        yield return new WaitForSeconds(kickStunDuration);

        isKickStunned = false;

        if (IsAgentValid())
        {
            agent.isStopped = false;
            agent.ResetPath();
        }
    }

    #endregion

    #region Player Knockback

    // Comprueba si el jugador sigue dentro del rango de golpe y, si lo está, aplica daño y knockback.
    protected void TryKnockbackPlayer()
    {
        if (player == null || playerCC == null)
            return;

        float dist = Vector3.Distance(transform.position, player.position);

        if (dist > hitRange + 0.5f)
            return;

        Vector3 dir = transform.forward;
        dir.y = playerKnockbackHeight;

        PlayerController pc = player.GetComponent<PlayerController>();

        if (pc != null)
            pc.ReceiveDamage(1);

        StartCoroutine(KnockbackPlayer(dir));
    }

    // Empuja al jugador durante un intervalo corto usando su CharacterController.
    private IEnumerator KnockbackPlayer(Vector3 direction)
    {
        float timer = 0f;

        while (timer < playerKnockbackDuration)
        {
            if (playerCC != null)
                playerCC.Move(direction * (playerKnockbackDistance / playerKnockbackDuration) * Time.deltaTime);

            timer += Time.deltaTime;
            yield return null;
        }
    }

    #endregion

    #region Movement and Rotation

    // Rota al enemigo en horizontal para mirar hacia una posición objetivo.
    public void LookAt(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0;

        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    // Envía al NavMeshAgent hacia una posición objetivo si el enemigo puede moverse.
    public void MoveTowards(Vector3 target)
    {
        if (isBeingKicked)
            return;

        if (!IsAgentValid())
            return;

        agent.SetDestination(target);
    }

    #endregion

    #region Mask and Respawn

    // Entra en el estado de máscara al quedarse sin vida.
    // Cancela combate, detiene el agente, reinicia estado de rol y programa el respawn.
    private void EnterMask()
    {
        CancelCombatAndMovement();

        health = 0;
        isRespawning = true;
        isInMask = true;
        isLeavingMask = false;

        if (agent != null && agent.isActiveAndEnabled)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        if (animator != null)
        {
            animator.SetBool("InMask", false);
            animator.SetTrigger("EnterMask");
        }

        if (currentAggressiveVFX != null)
        {
            currentAggressiveVFX.Stop();
            Destroy(currentAggressiveVFX.gameObject, 1f);
            currentAggressiveVFX = null;
        }

        spawnPosition = transform.position;

        ResetRoleState();

        // Al entrar en máscara cambia el número de enemigos activos, así que se recalculan roles.
        roleManager?.AssignRoles();

        StartCoroutine(RespawnRoutine());
    }

    // Espera el tiempo de respawn, reproduce la salida de máscara y finalmente revive al enemigo.
    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnTime);

        if (animator != null)
        {
            animator.SetBool("InMask", false);
            animator.SetTrigger("LeaveMask");
        }

        isInMask = false;
        isLeavingMask = true;

        yield return new WaitForSeconds(leaveMaskDuration);

        Respawn();
    }

    // Restaura vida, agente, rol, color y estado general del enemigo tras salir de la máscara.
    public void Respawn()
    {
        if (isPermanentlyDead)
            return;

        Debug.Log("SE HA REVIVIDO");

        transform.position = spawnPosition;
        health = maxHealth;

        isRespawning = false;
        isInMask = false;
        isLeavingMask = false;

        if (agent != null)
        {
            agent.enabled = true;
            ConfigureAgent();
            ApplyRoleModifiers();

            agent.isStopped = false;
            agent.Warp(transform.position);
            agent.ResetPath();
        }

        ResetRoleState();

        roleManager?.AssignRoles();

        UpdateRoleColor();
    }

    // Se llama desde RoleManager cuando el jugador muere.
    // Devuelve al enemigo a su posición inicial y reinicia todos los estados temporales.
    public void ResetEnemyAfterPlayerDeath()
    {
        StopAllCoroutines();

        health = maxHealth;
        currentHealth = health;

        isPermanentlyDead = false;
        isDying = false;
        isRespawning = false;
        isInMask = false;
        isLeavingMask = false;
        isKickStunned = false;
        isBeingKicked = false;
        isAttacking = false;
        canBeHit = true;

        attackState = AttackState.None;
        attackTimer = 0f;
        attackCooldownTimer = 0f;
        provokedTimer = 0f;

        transform.position = initialPosition;
        transform.rotation = initialRotation;
        spawnPosition = initialPosition;

        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(initialPosition);
            ConfigureAgent();
            ApplyRoleModifiers();
            agent.isStopped = false;
            agent.ResetPath();
        }

        if (attackVFX != null)
            attackVFX.gameObject.SetActive(false);

        if (currentAggressiveVFX != null)
        {
            currentAggressiveVFX.Stop();
            Destroy(currentAggressiveVFX.gameObject, 1f);
            currentAggressiveVFX = null;
        }

        SetBodyCutoff(aliveCutoff);
        SetAtlasCutoff(aliveCutoff);

        ResetRoleState();

        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }
    }

    #endregion

    #region Death

    // Inicia la muerte permanente del enemigo si no estaba ya muriendo o muerto.
    public void Die()
    {
        if (isPermanentlyDead || isDying)
            return;

        StartCoroutine(DieRoutine());
    }

    // Ejecuta la muerte permanente: cancela IA, desactiva aim highlight, reproduce animación y dissolve.
    private IEnumerator DieRoutine()
    {
        isDying = true;
        isPermanentlyDead = true;
        health = 0;
        isRespawning = false;

        CancelCombatAndMovement();

        AimHighlight aimHighlight = GetComponent<AimHighlight>();

        if (aimHighlight != null)
            aimHighlight.DisablePermanently();

        if (currentAggressiveVFX != null)
        {
            currentAggressiveVFX.Stop();
            Destroy(currentAggressiveVFX.gameObject);
            currentAggressiveVFX = null;
        }

        if (agent != null && agent.isActiveAndEnabled)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        if (animator != null)
        {
            animator.ResetTrigger("WindUp");
            animator.ResetTrigger("Hit");
            animator.ResetTrigger("EnterMask");
            animator.ResetTrigger("LeaveMask");

            animator.SetBool("IsAttacking", false);
            animator.SetBool("IsHitting", false);
            animator.SetBool("isBlocking", false);

            animator.SetTrigger("Die");
        }

        // El dissolve visual de muerte se controla desde los materiales configurados en SetupShaderMaterials().
        StartCoroutine(DeathShaderRoutine());

        yield return new WaitForSeconds(deathDuration);

        if (agent != null)
            agent.enabled = false;

        Destroy(gameObject, 2f);
    }

    #endregion

    #region Shader and Materials / MATERIALS

    // Busca los materiales del cuerpo y atlas que usan las propiedades del shader del enemigo.
    // Ignora partículas, líneas, trails y clones de outline para no modificar materiales incorrectos.
    private void SetupShaderMaterials()
    {
        bodyMaterial = null;
        atlasMaterials.Clear();

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer rend in renderers)
        {
            if (rend == null) continue;
            if (rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer) continue;
            if (rend.gameObject.name.Contains("_OutlineClone")) continue;

            Material[] mats = rend.materials;

            for (int i = 0; i < mats.Length; i++)
            {
                Material mat = mats[i];
                if (mat == null) continue;

                bool hasCutoff = mat.HasProperty(CutoffID);
                bool isBody = mat.HasProperty(BaseColorID) && mat.HasProperty(LightForceID);

                if (isBody && bodyMaterial == null)
                {
                    bodyMaterial = mat;
                    bodyMaterial.SetFloat(CutoffID, aliveCutoff);
                    continue;
                }

                if (hasCutoff && !atlasMaterials.Contains(mat))
                {
                    atlasMaterials.Add(mat);
                    mat.SetFloat(CutoffID, aliveCutoff);
                }
            }
        }
    }

    // Calcula el color visual del enemigo según su rol actual y lanza una interpolación suave.
    private void UpdateRoleColor()
    {
        if (!IsAlive)
            return;

        Color targetColor = currentRole switch
        {
            EnemyRole.Standard => Color.HSVToRGB(344f / 360f, 1f, 0.45f),
            EnemyRole.Attacker => Color.HSVToRGB(0f / 360f, 1f, 0.75f),
            EnemyRole.Defender => Color.HSVToRGB(45f / 360f, 1f, 1f),
            _ => Color.white
        };

        targetColor.a = 1f;

        if (roleColorRoutine != null)
            StopCoroutine(roleColorRoutine);

        roleColorRoutine = StartCoroutine(RoleColorLerpRoutine(targetColor));
    }

    // Interpola el color principal del cuerpo hacia el color del rol manteniendo el cutoff activo.
    private IEnumerator RoleColorLerpRoutine(Color targetColor)
    {
        if (bodyMaterial == null)
            yield break;

        Color startColor = bodyMaterial.GetColor(BaseColorID);

        float elapsed = 0f;

        while (elapsed < roleColorLerpDuration)
        {
            float t = elapsed / roleColorLerpDuration;

            bodyMaterial.SetColor(BaseColorID, Color.Lerp(startColor, targetColor, t));
            bodyMaterial.SetFloat(CutoffID, aliveCutoff);

            SetAtlasCutoff(aliveCutoff);

            elapsed += Time.deltaTime;
            yield return null;
        }

        bodyMaterial.SetColor(BaseColorID, targetColor);
        bodyMaterial.SetFloat(CutoffID, aliveCutoff);

        SetAtlasCutoff(aliveCutoff);

        roleColorRoutine = null;
    }

    // Anima el cutoff del shader desde estado vivo hasta estado disuelto durante la muerte.
    private IEnumerator DeathShaderRoutine()
    {
        if (roleColorRoutine != null)
        {
            StopCoroutine(roleColorRoutine);
            roleColorRoutine = null;
        }

        float elapsed = 0f;

        while (elapsed < deathDuration)
        {
            float t = elapsed / deathDuration;
            float cutoff = Mathf.Lerp(aliveCutoff, deadCutoff, t);

            if (bodyMaterial != null)
                bodyMaterial.SetFloat(CutoffID, cutoff);

            SetAtlasCutoff(cutoff);

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (bodyMaterial != null)
            bodyMaterial.SetFloat(CutoffID, deadCutoff);

        SetAtlasCutoff(deadCutoff);
    }

    // Aplica el mismo cutoff a todos los materiales atlas registrados.
    private void SetAtlasCutoff(float cutoff)
    {
        for (int i = 0; i < atlasMaterials.Count; i++)
        {
            if (atlasMaterials[i] != null)
                atlasMaterials[i].SetFloat(CutoffID, cutoff);
        }
    }

    // Aplica el cutoff al material principal del cuerpo si existe.
    private void SetBodyCutoff(float cutoff)
    {
        if (bodyMaterial != null)
            bodyMaterial.SetFloat(CutoffID, cutoff);
    }

    #endregion

    #region Role Management

    // Cambia el rol del enemigo y refresca modificadores, estado, agente y color.
    public void SetRole(EnemyRole role)
    {
        currentRole = role;

        Debug.Log($"{name} ahora tiene rol: {currentRole}");

        ApplyRoleModifiers();
        ResetRoleState();
        ConfigureAgent();
        // El color ayuda a identificar visualmente el rol asignado por RoleManager.
        UpdateRoleColor();
    }

    // Restaura los valores base y aplica modificaciones específicas según el rol actual.
    private void ApplyRoleModifiers()
    {
        moveSpeed = baseMoveSpeed;
        attackWindUp = baseAttackWindup;
        respawnTime = baseRespawnTime;

        switch (currentRole)
        {
            case EnemyRole.Standard:
                break;

            case EnemyRole.Attacker:
                moveSpeed = baseMoveSpeed * 0.85f;
                attackWindUp = baseAttackWindup * attackerWindupMultiplier;
                respawnTime = baseRespawnTime * attackerRespawnMultiplier;
                break;

            case EnemyRole.Defender:
                break;
        }

        if (agent != null)
            agent.speed = moveSpeed;
    }

    // Limpia estados temporales de los comportamientos de rol, ataque, bloqueo y VFX agresivo.
    public void ResetRoleState()
    {
        standardBehaviour?.ResetState();
        attackerBehaviour?.ResetState();
        defenderBehaviour?.ResetState();

        attackState = AttackState.None;
        attackTimer = 0f;
        isAttacking = false;
        attackCooldownTimer = 0f;
        provokedTimer = 0f;

        if (IsAgentValid())
            agent.isStopped = false;

        if (attackVFX != null && attackVFX.gameObject.activeSelf)
            attackVFX.gameObject.SetActive(false);

        if (animator != null)
        {
            animator.SetBool("IsHitting", false);
            animator.SetBool("isBlocking", false);
            animator.SetFloat("BlockSide", 0f);
        }

        if (currentAggressiveVFX != null && currentRole != EnemyRole.Attacker)
        {
            currentAggressiveVFX.Stop();
            Destroy(currentAggressiveVFX.gameObject, 1f);
            currentAggressiveVFX = null;
        }
    }

    // Notifica el impacto al comportamiento correspondiente al rol actual.
    private void OnReceiveHitByRole()
    {
        switch (currentRole)
        {
            case EnemyRole.Standard:
                standardBehaviour.OnReceiveHit();
                break;

            case EnemyRole.Attacker:
                attackerBehaviour.OnReceiveHit();
                break;

            case EnemyRole.Defender:
                defenderBehaviour.OnReceiveHit();
                break;
        }
    }

    #endregion

    #region Separation

    // Aplica una fuerza de separación para evitar que enemigos vivos se amontonen entre sí.
    protected virtual void ApplySeparation()
    {
        if (!IsAgentValid() || roleManager == null)
            return;

        Vector3 separationForce = Vector3.zero;

        foreach (var other in roleManager.spawnedEnemies)
        {
            if (other == null || other == this || !other.IsAlive)
                continue;

            Vector3 toOther = transform.position - other.transform.position;
            float distance = toOther.magnitude;

            if (distance < separationDistance && distance > 0.001f)
                separationForce += toOther.normalized * (separationDistance - distance) * separationStrength;
        }

        if (separationForce.sqrMagnitude > 0.01f)
            agent.Move(separationForce * Time.deltaTime);
    }

    #endregion

    #region Agent Configuration

    // Configura parámetros base del NavMeshAgent usados por todos los roles.
    protected virtual void ConfigureAgent()
    {
        if (agent == null)
            return;

        agent.speed = moveSpeed;
        agent.stoppingDistance = baseStoppingDistance;
        agent.avoidancePriority = baseAvoidancePriority;
        agent.acceleration = 8f;
        agent.angularSpeed = 720f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
    }

    #endregion

    #region Public Helpers

    // Indica si el enemigo está en estado provocado.
    public bool IsProvoked()
    {
        return provokedTimer > 0f;
    }

    // Activa o refresca el estado provocado durante el tiempo indicado.
    public void SetProvoked(float duration)
    {
        provokedTimer = duration;
    }

    // Devuelve si el enemigo está dentro de cualquier fase del ataque.
    public bool IsInAttackState()
    {
        return attackState != AttackState.None;
    }

    // Helper para marcar idle desde comportamientos de rol si se vuelve a usar el parámetro de Animator.
    public void SetIdle(bool value)
    {
        if (animator != null)
        {
            // animator.SetBool("IsIdle", value);
        }
    }

    // Helper usado por roles para activar o desactivar el bloqueo en el Animator.
    public void SetBlocking(bool value)
    {
        if (animator != null)
            animator.SetBool("isBlocking", value);
    }

    // Helper usado por roles para indicar el lado de bloqueo en el Animator.
    public void SetBlockSide(float value)
    {
        if (animator != null)
            animator.SetFloat("BlockSide", value);
    }

    // Modifica temporalmente la velocidad del agente a partir de la velocidad base del rol.
    public void SetCurrentSpeedMultiplier(float multiplier)
    {
        if (agent != null)
            agent.speed = moveSpeed * multiplier;
    }

    #endregion

    #region Utilities

    // private bool CanReceiveKick()
    // {
    //     return IsAlive && !isBeingKicked;
    // }

    // Comprueba que el NavMeshAgent existe y está activo antes de usarlo.
    protected bool IsAgentValid()
    {
        return agent != null && agent.isActiveAndEnabled;
    }

    // Cancela rutinas de knockback, estados de ataque, VFX y movimiento del NavMeshAgent.
    // Se usa en muerte, máscara, stun y patada para cortar cualquier acción en curso.
    private void CancelCombatAndMovement()
    {
        if (knockbackRoutine != null)
        {
            StopCoroutine(knockbackRoutine);
            knockbackRoutine = null;
        }

        attackState = AttackState.None;
        isAttacking = false;
        attackTimer = 0f;
        //provokedTimer = 0f;
        attackCooldownTimer = 0f;

        if (attackVFX != null)
            attackVFX.gameObject.SetActive(false);

        if (animator != null)
        {
            animator.ResetTrigger("WindUp");
            animator.ResetTrigger("Hit");

            animator.SetBool("IsHitting", false);
            animator.SetBool("isBlocking", false);
            animator.SetBool("IsAttacking", false);
        }

        if (agent != null && agent.isActiveAndEnabled)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }
    }

    #endregion
}