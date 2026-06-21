using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Controla la máquina de estados del jefe jabalí.
// Gestiona detección del jugador, preparación de carga, impactos, stuns,
// cambio de fase, muerte por purificación, VFX, knockback y reinicio tras muerte del jugador.
public class BoarBoss : MonoBehaviour
{
    #region Boss State

    public enum BossState
    {
        Idle,
        Detecting,
        ChargingPrep,
        Charging,
        ImpactObject,
        ImpactPlayer,
        Pause,
        Stun,
        StunSpecial,
        Dead
    }

    #endregion

    #region References

    [Header("References")]
    public Transform player;
    public Renderer targetRenderer;
    private Rigidbody rb;
    public string colorProperty = "_LightColor";

    #endregion

    #region Detection and Movement Settings

    [Header("Detection & Movement")]
    public float detectionRadius = 10f;
    public float rotateSpeed = 100f;
    public float closeTurnDistance = 5f;
    public float maxCloseRotateSpeed = 500f;
    public float closeRotateMultiplier = 2.5f;
    public float chargeSpeed = 10f;

    #endregion

    #region Charging Prep Settings

    [Header("Charging Prep")]
    public float chargingPrepBaseTime = 1.5f;
    public float chargingPrepMinTime = 0.1f;
    public float closeDistanceThreshold = 3f;

    #endregion

    #region Charging Re-Evaluation Settings

    [Header("Charging Re-Evaluation")]
    public bool enableReevaluation = false;
    public float maxReevalDistance = 2f;
    public float reevaluationTurnSpeed = 6f;

    #endregion

    #region Impact Timing Settings

    [Header("Impact Animation Timings")]
    public float impactObjectDuration = 0.7f;
    public float impactPlayerDuration = 0.5f;

    #endregion

    #region Pause Settings

    [Header("Pause Settings")]
    public float pauseDuration = 1f;

    #endregion

    #region Stun Settings

    [Header("Normal Stun Settings")]
    public float stunDuration = 2f;

    [Header("Black Stun Settings")]
    public float specialStunDuration = 8f;
    public int phase1HitsToSpecialStun = 2;
    public int phase2HitsToSpecialStun = 3;

    #endregion

    #region Phase Settings

    [Header("Phase Change")]
    [Range(0f, 100f)] public float phase2CrystalThreshold = 60f;

    #endregion

    #region Knockback Settings

    [Header("Knockback Settings")]
    public float knockbackDistance = 3f;
    public float knockbackHeight = 0.5f;
    public float knockbackTime = 0.2f;

    #endregion

    #region Death Dissolve Settings

    [Header("Death Dissolve")]
    public float deathDuration = 1.2f;
    public float aliveCutoff = 26f;
    public float deadCutoff = -3.5f;

    private readonly System.Collections.Generic.List<Material> dissolveMaterials = new System.Collections.Generic.List<Material>();
    private static readonly int CutoffID = Shader.PropertyToID("_Cutoff");
    private bool isDying = false;

    #endregion

    #region Debug and Runtime State

    [Header("Debug")]
    [SerializeField] private BossState currentState = BossState.Idle;
    [SerializeField] private int obstaclesHit = 0;
    [SerializeField] private bool phase2Active = false;
    [SerializeField] private float currentCrystalPercent = 0f;
    [SerializeField] private GameObject vfx_BossAttack;
    [SerializeField] private GameObject vfx_BossRocks;

    private Animator animator;
    private Material runtimeMaterial;
    private Color originalColor;
    private Vector3 targetPosition;
    private float stateTimer = 0f;
    private bool fightStarted = false;
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private BossState pendingStunState = BossState.Stun;
    private ParticleSystem rocksPS;

    public BossState CurrentState => currentState;

    #endregion

    #region Unity Lifecycle

    // Inicializa referencias, materiales runtime, Rigidbody, VFX, posición inicial y materiales de dissolve.
    // También deja los VFX apagados para que solo se activen durante los estados correspondientes.
    private void Awake()
    {
        animator = GetComponent<Animator>();

        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();

        if (targetRenderer != null)
        {
            runtimeMaterial = targetRenderer.material;

            if (runtimeMaterial.HasProperty(colorProperty))
                originalColor = runtimeMaterial.GetColor(colorProperty);
        }

        rb = GetComponent<Rigidbody>();

        if (rb != null)
            rb.isKinematic = true;

        if (vfx_BossAttack == null)
        {
            Transform vfx = transform.Find("vfx_BossAttack");
            if (vfx != null)
                vfx_BossAttack = vfx.gameObject;
        }

        if (vfx_BossRocks == null)
        {
            Transform vfx = transform.Find("vfx_BossRocks");
            if (vfx != null)
                vfx_BossRocks = vfx.gameObject;
        }

        if (vfx_BossAttack != null)
            vfx_BossAttack.SetActive(false);

        if (vfx_BossRocks != null)
        {
            rocksPS = vfx_BossRocks.GetComponent<ParticleSystem>();
            if (rocksPS != null)
                rocksPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        initialPosition = transform.position;
        initialRotation = transform.rotation;

        // Prepara los materiales que luego usará BossDeathDissolveRoutine().
        SetupDissolveMaterials();
    }

    // Busca al jugador si no está asignado y restaura el color inicial del jefe.
    private void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
                player = p.transform;
        }

        RestoreOriginalColor();
    }

    // Ejecuta la máquina de estados del jefe cada frame.
    // Si el jefe está muerto, solo mantiene actualizado el Animator.
    private void Update()
    {
        if (currentState == BossState.Dead)
        {
            UpdateAnimator();
            return;
        }

        switch (currentState)
        {
            case BossState.Idle:
                IdleBehavior();
                break;
            case BossState.Detecting:
                DetectingBehavior();
                break;
            case BossState.ChargingPrep:
                ChargingPrepBehavior();
                break;
            case BossState.Charging:
                ChargingBehavior();
                break;
            case BossState.ImpactObject:
                ImpactObjectBehavior();
                break;
            case BossState.ImpactPlayer:
                ImpactPlayerBehavior();
                break;
            case BossState.Pause:
                PauseBehavior();
                break;
            case BossState.Stun:
                StunBehavior();
                break;
            case BossState.StunSpecial:
                StunSpecialBehavior();
                break;
        }

        UpdateAnimator();
    }

    #endregion

    #region Animation

    // Sincroniza el estado actual y el giro hacia el jugador con el Animator.
    private void UpdateAnimator()
    {
        if (animator == null)
            return;

        animator.SetInteger("State", (int)currentState);

        float turnValue = 0f;

        if (currentState == BossState.Detecting && player != null)
        {
            Vector3 dirToPlayer = player.position - transform.position;
            dirToPlayer.y = 0f;

            if (dirToPlayer.sqrMagnitude > 0.001f)
            {
                Vector3 localDir = transform.InverseTransformDirection(dirToPlayer.normalized);
                turnValue = Mathf.Clamp(localDir.x, -1f, 1f);
            }
        }

        // Turn se usa para que la animación refleje hacia qué lado está rotando durante la detección.
        animator.SetFloat("Turn", turnValue);
    }

    #endregion

    #region State Behaviours

    // Estado de reposo.
    // Espera a que el jugador entre en el radio de detección para iniciar el combate.
    private void IdleBehavior()
    {
        if (player == null) return;

        if (Vector3.Distance(transform.position, player.position) <= detectionRadius)
        {
            fightStarted = true;
            ChangeState(BossState.Detecting, Color.yellow);
        }
    }

    // Gira hacia el jugador hasta estar alineado y después pasa a preparar la carga.
    private void DetectingBehavior()
    {
        if (player == null) return;

        Vector3 dir = player.position - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude <= 0.001f)
            return;

        Quaternion targetRot = Quaternion.LookRotation(dir.normalized);

        float distanceToPlayer = dir.magnitude;

        float closeness = 1f - Mathf.Clamp(distanceToPlayer / closeTurnDistance, 0f, 1f);

        float currentRotateSpeed = Mathf.Lerp(
            rotateSpeed,
            maxCloseRotateSpeed,
            closeness
        );

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRot,
            currentRotateSpeed * Time.deltaTime
        );

        if (Quaternion.Angle(transform.rotation, targetRot) < 5f)
            ChangeState(BossState.ChargingPrep, Color.blue);
    }

    // Mantiene al jefe mirando al jugador y calcula cuánto tarda en iniciar la carga.
    // Cuanto más cerca esté el jugador, menor será el tiempo de preparación.
    private void ChargingPrepBehavior()
    {
        if (player == null) return;

        Vector3 lookDir = player.position - transform.position;
        lookDir.y = 0f;

        if (lookDir.sqrMagnitude > 0.001f)
            transform.forward = lookDir.normalized;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer <= closeDistanceThreshold)
        {
            targetPosition = player.position;
            ChangeState(BossState.Charging, Color.red);
            return;
        }

        float normalizedDistance = Mathf.Clamp(distanceToPlayer / detectionRadius, 0f, 1f);
        // La preparación se escala según distancia: cerca carga antes, lejos tarda más.
        float prepTime = Mathf.Lerp(chargingPrepMinTime, chargingPrepBaseTime, normalizedDistance);

        stateTimer += Time.deltaTime;
        if (stateTimer >= prepTime)
        {
            targetPosition = player.position;
            ChangeState(BossState.Charging, Color.red);
        }
    }

    // Mueve al jefe hacia la posición objetivo de carga.
    // Opcionalmente reevalúa la posición del jugador durante la carga si la fase lo permite.
    private void ChargingBehavior()
    {
        if (player == null) return;

        if (enableReevaluation)
        {
            Vector3 toPlayerFromTarget = player.position - targetPosition;
            toPlayerFromTarget.y = 0f;

            // Si el jugador se aleja demasiado del punto fijado, se actualiza el destino de la carga.
            if (toPlayerFromTarget.magnitude > maxReevalDistance)
                targetPosition = player.position;

            Vector3 lookDir = targetPosition - transform.position;
            lookDir.y = 0f;

            if (lookDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRot,
                    reevaluationTurnSpeed * Time.deltaTime
                );
            }
        }

        Vector3 dir = targetPosition - transform.position;
        dir.y = 0f;

        float distance = dir.magnitude;

        if (distance > 0.5f)
        {
            if (rb != null && !rb.isKinematic)
                rb.MovePosition(rb.position + dir.normalized * chargeSpeed * Time.deltaTime);
            else
                transform.position += dir.normalized * chargeSpeed * Time.deltaTime;
        }
        else
        {
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            if (vfx_BossAttack != null)
                vfx_BossAttack.SetActive(false);

            if (rocksPS != null)
                rocksPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            ChangeState(BossState.ImpactPlayer, Color.white);
        }
    }

    // Gestiona el tiempo de impacto contra un obstáculo rompible.
    // Al terminar decide si entra en stun normal o stun especial.
    private void ImpactObjectBehavior()
    {
        stateTimer += Time.deltaTime;

        if (stateTimer >= impactObjectDuration)
        {
            if (rocksPS != null)
                rocksPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            if (pendingStunState == BossState.StunSpecial)
                ChangeState(BossState.StunSpecial, Color.black);
            else
                ChangeState(BossState.Stun, Color.green);
        }
    }

    // Gestiona el impacto contra el jugador y mantiene el VFX de ataque durante la duración configurada.
    private void ImpactPlayerBehavior()
    {
        if (vfx_BossAttack != null && !vfx_BossAttack.activeSelf)
            vfx_BossAttack.SetActive(true);

        stateTimer += Time.deltaTime;

        if (stateTimer >= impactPlayerDuration)
        {
            if (vfx_BossAttack != null)
                vfx_BossAttack.SetActive(false);

            EnterPause();
        }
    }

    // Pausa breve después de impactar al jugador antes de volver a detectar o quedar en reposo.
    private void PauseBehavior()
    {
        stateTimer += Time.deltaTime;

        if (stateTimer >= pauseDuration)
        {
            if (fightStarted)
                ChangeState(BossState.Detecting, Color.yellow);
            else
                ChangeState(BossState.Idle, originalColor);
        }
    }

    // Stun normal tras romper un obstáculo sin alcanzar todavía el umbral de stun especial.
    private void StunBehavior()
    {
        stateTimer += Time.deltaTime;

        if (stateTimer >= stunDuration)
        {
            if (fightStarted)
                ChangeState(BossState.Detecting, Color.yellow);
            else
                ChangeState(BossState.Idle, originalColor);
        }
    }

    // Stun especial más largo.
    // Al terminar restaura el color original antes de volver al flujo de combate.
    private void StunSpecialBehavior()
    {
        stateTimer += Time.deltaTime;

        if (stateTimer >= specialStunDuration)
        {
            RestoreOriginalColor();

            if (fightStarted)
                ChangeState(BossState.Detecting, Color.yellow);
            else
                ChangeState(BossState.Idle, originalColor);
        }
    }

    #endregion

    #region Collision Handling

    // Procesa colisiones durante la carga.
    // Puede golpear al jugador o romper obstáculos para acumular progreso hacia el stun especial.
    private void OnCollisionEnter(Collision collision)
    {
        if (currentState == BossState.Dead)
            return;

        if (collision.gameObject.CompareTag("Player"))
        {
            if (currentState != BossState.Charging)
                return;

            // Daño directo al PlayerController al impactar durante la carga.
            if (collision.gameObject.TryGetComponent(out PlayerController playerController))
            {
                playerController.ReceiveDamage(2);
            }

            if (collision.gameObject.TryGetComponent(out CharacterController cc))
            {
                Vector3 knockDir = (collision.transform.position - transform.position).normalized;
                knockDir.y = knockbackHeight;
                StartCoroutine(KnockbackPlayer(cc, knockDir));
            }

            if (vfx_BossAttack != null)
                vfx_BossAttack.SetActive(false);

            if (rocksPS != null)
                rocksPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            ChangeState(BossState.ImpactPlayer, Color.white);
            return;
        }

        if (currentState != BossState.Charging)
            return;

        BreakableObstacle obstacle = collision.transform.GetComponentInParent<BreakableObstacle>();
        if (obstacle == null)
            return;

        if (!obstacle.Break())
            return;

        obstaclesHit++;

        // El número de obstáculos necesarios cambia entre fase 1 y fase 2.
        int hitsNeeded = GetCurrentHitsNeededForSpecialStun();

        if (obstaclesHit >= hitsNeeded)
        {
            obstaclesHit = 0;
            pendingStunState = BossState.StunSpecial;
        }
        else
        {
            pendingStunState = BossState.Stun;
        }

        if (rocksPS != null)
        {
            rocksPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            rocksPS.Play();
        }

        ChangeState(BossState.ImpactObject, Color.white);
    }

    #endregion

    #region Public State Helpers

    // Indica si el jefe está actualmente en stun especial.
    public bool IsInSpecialStun()
    {
        return currentState == BossState.StunSpecial;
    }

    // Indica si el jefe ya está en estado muerto.
    public bool IsDead()
    {
        return currentState == BossState.Dead;
    }

    #endregion

    #region Phase and Purification

    // Recibe el progreso del cristal y activa la fase 2 al superar el umbral configurado.
    public void SetCrystalProgress(float percent)
    {
        currentCrystalPercent = Mathf.Clamp(percent, 0f, 100f);

        // La fase 2 se activa cuando el progreso del cristal supera el umbral configurado.
        if (!phase2Active && currentCrystalPercent >= phase2CrystalThreshold)
            ActivatePhase2();
    }

    // Se llama cuando el cristal del jefe queda purificado.
    // Detiene combate, apaga VFX, oculta trails, cambia a Dead e inicia el dissolve.
    public void OnCrystalPurified()
    {
        if (isDying)
            return;

        obstaclesHit = 0;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        if (vfx_BossAttack != null)
            vfx_BossAttack.SetActive(false);

        if (rocksPS != null)
            rocksPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        // Se recorren hijos incluso inactivos para apagar trails del modelo antes de morir.
        Transform[] allChildren = GetComponentsInChildren<Transform>(true);

        foreach (Transform child in allChildren)
        {
            if (child.name == "TrailL" || child.name == "TrailR")
                child.gameObject.SetActive(false);
        }

        ChangeState(BossState.Dead, Color.black);

        StartCoroutine(BossDeathDissolveRoutine());
    }

    // Activa la fase 2 y permite que la carga pueda reevaluar la posición del jugador.
    private void ActivatePhase2()
    {
        phase2Active = true;
        enableReevaluation = true;
    }

    // Devuelve cuántos impactos contra obstáculos necesita el jefe para entrar en stun especial según la fase.
    private int GetCurrentHitsNeededForSpecialStun()
    {
        return phase2Active ? phase2HitsToSpecialStun : phase1HitsToSpecialStun;
    }

    #endregion

    #region State Changes and Visual Color

    // Apaga VFX activos y entra en el estado de pausa posterior al impacto.
    private void EnterPause()
    {
        if (vfx_BossAttack != null)
            vfx_BossAttack.SetActive(false);

        if (rocksPS != null)
            rocksPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        ChangeState(BossState.Pause, Color.white);
    }

    // Cambia el estado del jefe, reinicia el temporizador, aplica color visual y ajusta el Rigidbody.
    // El Rigidbody solo deja de ser cinemático durante la carga.
    private void ChangeState(BossState newState, Color stateColor)
    {
        currentState = newState;
        stateTimer = 0f;
        SetColor(stateColor);

        if (rb != null)
        {
            if (newState == BossState.Charging)
            {
                rb.isKinematic = false;
            }
            else
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }

                rb.isKinematic = true;
            }
        }

        UpdateAnimator();
    }

    // Cambia el color runtime del material si existe la propiedad configurada.
    private void SetColor(Color c)
    {
        if (runtimeMaterial != null && runtimeMaterial.HasProperty(colorProperty))
            runtimeMaterial.SetColor(colorProperty, c);
    }

    // Restaura el color original guardado al inicio.
    private void RestoreOriginalColor()
    {
        if (runtimeMaterial != null && runtimeMaterial.HasProperty(colorProperty))
            runtimeMaterial.SetColor(colorProperty, originalColor);
    }

    #endregion

    #region Player Knockback

    // Empuja al jugador durante un tiempo corto usando su CharacterController.
    private IEnumerator KnockbackPlayer(CharacterController cc, Vector3 direction)
    {
        float timer = 0f;
        float speed = knockbackDistance / knockbackTime;

        while (timer < knockbackTime)
        {
            if (cc != null)
                cc.Move(direction * speed * Time.deltaTime);

            timer += Time.deltaTime;
            yield return null;
        }
    }

    #endregion

    #region Death Dissolve

    // Busca todos los materiales del jefe que soportan cutoff para poder animar el dissolve de muerte.
    private void SetupDissolveMaterials()
    {
        dissolveMaterials.Clear();

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer rend in renderers)
        {
            if (rend == null) continue;
            if (rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer) continue;

            Material[] mats = rend.materials;

            for (int i = 0; i < mats.Length; i++)
            {
                Material mat = mats[i];

                if (mat == null) continue;

                if (mat.HasProperty(CutoffID) && !dissolveMaterials.Contains(mat))
                {
                    dissolveMaterials.Add(mat);
                    mat.SetFloat(CutoffID, aliveCutoff);
                }
            }
        }
    }

    // Interpola el cutoff de todos los materiales registrados hasta disolver visualmente al jefe.
    private IEnumerator BossDeathDissolveRoutine()
    {
        isDying = true;

        float elapsed = 0f;

        while (elapsed < deathDuration)
        {
            float t = elapsed / deathDuration;
            float cutoff = Mathf.Lerp(aliveCutoff, deadCutoff, t);

            for (int i = 0; i < dissolveMaterials.Count; i++)
            {
                if (dissolveMaterials[i] != null)
                    dissolveMaterials[i].SetFloat(CutoffID, cutoff);
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        for (int i = 0; i < dissolveMaterials.Count; i++)
        {
            if (dissolveMaterials[i] != null)
                dissolveMaterials[i].SetFloat(CutoffID, deadCutoff);
        }

        Destroy(gameObject, 2f);
    }

    #endregion

    #region Reset

    // Restaura el jefe a su estado inicial cuando el jugador muere.
    // Reinicia estado, posición, fase, VFX, Animator, color y dissolve.
    public void ResetBossAfterPlayerDeath()
    {
        StopAllCoroutines();

        currentState = BossState.Idle;
        obstaclesHit = 0;
        phase2Active = false;
        currentCrystalPercent = 0f;
        stateTimer = 0f;
        fightStarted = false;
        pendingStunState = BossState.Stun;

        transform.position = initialPosition;
        transform.rotation = initialRotation;

        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.isKinematic = true;
        }

        if (vfx_BossAttack != null)
            vfx_BossAttack.SetActive(false);

        if (rocksPS != null)
            rocksPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        RestoreOriginalColor();

        // Si tienes dissolve shader en el boss
        if (dissolveMaterials != null)
        {
            for (int i = 0; i < dissolveMaterials.Count; i++)
            {
                if (dissolveMaterials[i] != null)
                    dissolveMaterials[i].SetFloat(CutoffID, aliveCutoff);
            }
        }

        UpdateAnimator();
    }

    #endregion
}