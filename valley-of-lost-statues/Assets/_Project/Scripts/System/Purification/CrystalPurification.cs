using UnityEngine;
using System.Collections;

/// <summary>
/// Controla la purificación progresiva de un cristal.
/// Gestiona la carga mientras el jugador permanece dentro del área, la pérdida de progreso al salir,
/// los VFX, la eliminación de enemigos y la transición visual del entorno al completarse.
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class CrystalPurification : MonoBehaviour
{
    #region Purification Settings

    public float purificationTime = 10f;
    public float decaySpeed = 1f;

    [Range(0, 100)] public float purificationPercent = 0f;

    #endregion

    #region Purification State

    [Header("State")]
    public bool isPurified = false;

    #endregion

    #region References

    [Header("References")]
    public Transform player;
    public RoleManager roleManager;
    public Interactor interactor;
    public PostPurificationSequence postPurificationSequence;

    #endregion

    #region Visual Effects

    [Header("VFX")]
    public GameObject vfxContainer; // objeto vacío con todos los VFX dentro

    #endregion

    #region Environment Transition Settings

    [Header("Environment al purificar")]
    [Min(0f)] public float purifiedFogStartDistance = 10f;
    [Min(0f)] public float purifiedFogEndDistance = 60f;
    public Color purifiedFogColor = Color.white;
    [Min(0.01f)] public float environmentTransitionDuration = 4f;

    #endregion

    #region Skybox Transition Settings

    [Header("Skybox al purificar")]
    public Material skyboxMaterial;
    public Color purifiedSkyTint = Color.white;
    public Color purifiedGroundColor = Color.gray;

    #endregion

    #region Runtime State

    private Coroutine environmentTransitionRoutine;
    private Material runtimeSkyboxMaterial;

    private float chargeSpeed;
    private bool playerInside = false;
    private Coroutine purificationRoutine;
    private Coroutine stopVFXRoutine;

    private Renderer rend;

    #endregion

    #region Unity Lifecycle

    /// <summary>
    /// Inicializa el estado de purificación, busca referencias faltantes,
    /// configura el trigger del cristal y deja los VFX apagados al comenzar.
    /// </summary>
    private void Start()
    {
        purificationPercent = 0f;
        isPurified = false;

        chargeSpeed = 100f / purificationTime;

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (roleManager == null)
            roleManager = GetComponent<RoleManager>();

        if (interactor == null)
            interactor = GetComponent<Interactor>();

        rend = GetComponent<Renderer>();

        SphereCollider col = GetComponent<SphereCollider>();
        if (col == null)
            col = gameObject.AddComponent<SphereCollider>();

        col.isTrigger = true;
        col.radius = 4.3f;

        if (postPurificationSequence == null)
            postPurificationSequence = FindFirstObjectByType<PostPurificationSequence>();

        if (vfxContainer != null)
            vfxContainer.SetActive(false);
    }

    #endregion

    #region Trigger Detection

    /// <summary>
    /// Detecta la entrada del jugador en el área del cristal,
    /// activa los VFX e inicia la rutina de purificación si no estaba en marcha.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (isPurified) return;

        if (other.CompareTag("Player"))
        {
            playerInside = true;

            ActivateVFX();

            if (purificationRoutine == null)
                purificationRoutine = StartCoroutine(PurificationRoutine());
        }
    }

    /// <summary>
    /// Detecta la salida del jugador del área del cristal,
    /// desactiva los VFX suavemente y mantiene la rutina para aplicar decadencia.
    /// </summary>
    private void OnTriggerExit(Collider other)
    {
        if (isPurified) return;

        if (other.CompareTag("Player"))
        {
            playerInside = false;

            DeactivateVFX();

            if (purificationRoutine == null)
                purificationRoutine = StartCoroutine(PurificationRoutine());
        }
    }

    #endregion

    #region Purification Flow

    /// <summary>
    /// Incrementa o reduce el porcentaje de purificación según si el jugador está dentro del área.
    /// Actualiza el relleno visual del cristal y completa la purificación al llegar al cien por cien.
    /// </summary>
    private IEnumerator PurificationRoutine()
    {
        while (!isPurified)
        {
            if (playerInside)
                purificationPercent += chargeSpeed * Time.deltaTime;
            else
                purificationPercent -= decaySpeed * Time.deltaTime;

            purificationPercent = Mathf.Clamp(purificationPercent, 0f, 100f);

            UpdateCrystalFill();

            if (purificationPercent >= 100f)
            {
                CompletePurification();
                break;
            }

            yield return null;
        }

        purificationRoutine = null;
    }

    /// <summary>
    /// Marca el cristal como purificado, detiene efectos, inicia la transición ambiental,
    /// elimina enemigos y lanza las acciones posteriores de purificación.
    /// </summary>
    private void CompletePurification()
    {
        isPurified = true;
        purificationPercent = 100f;

        DeactivateVFX();

        StartEnvironmentTransition();

        Debug.Log("Cristal purificado — eliminando enemigos");

        KillAllEnemies();

        if (roleManager != null)
            roleManager.enabled = false;

        if (interactor != null)
            interactor.StartPurification();

        if (postPurificationSequence != null)
            postPurificationSequence.PlaySequence();
    }

    #endregion

    #region VFX Control

    /// <summary>
    /// Activa el contenedor de VFX y reproduce todos sus sistemas de partículas.
    /// Si había una rutina de apagado pendiente, se cancela para evitar cortes visuales.
    /// </summary>
    private void ActivateVFX()
    {
        if (vfxContainer == null) return;

        if (stopVFXRoutine != null)
        {
            StopCoroutine(stopVFXRoutine);
            stopVFXRoutine = null;
        }

        if (!vfxContainer.activeSelf)
            vfxContainer.SetActive(true);

        ParticleSystem[] particles = vfxContainer.GetComponentsInChildren<ParticleSystem>(true);

        foreach (var ps in particles)
        {
            ps.Play();
        }
    }

    /// <summary>
    /// Inicia el apagado suave de los VFX del cristal.
    /// </summary>
    private void DeactivateVFX()
    {
        if (vfxContainer == null) return;

        if (stopVFXRoutine != null)
            StopCoroutine(stopVFXRoutine);

        stopVFXRoutine = StartCoroutine(StopVFXSmooth());
    }

    /// <summary>
    /// Detiene la emisión de partículas y espera a que terminen las que siguen vivas
    /// antes de desactivar el contenedor completo.
    /// </summary>
    private IEnumerator StopVFXSmooth()
    {
        ParticleSystem[] particles = vfxContainer.GetComponentsInChildren<ParticleSystem>(true);

        foreach (var ps in particles)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        bool anyAlive = true;

        while (anyAlive)
        {
            anyAlive = false;

            foreach (var ps in particles)
            {
                if (ps != null && ps.IsAlive(true))
                {
                    anyAlive = true;
                    break;
                }
            }

            yield return null;
        }

        if (vfxContainer != null)
            vfxContainer.SetActive(false);

        stopVFXRoutine = null;
    }

    #endregion

    #region Enemy Cleanup

    /// <summary>
    /// Elimina todos los enemigos generados por el RoleManager que todavía no estén muertos permanentemente.
    /// </summary>
    private void KillAllEnemies()
    {
        if (roleManager == null || roleManager.spawnedEnemies == null)
            return;

        foreach (var enemy in roleManager.spawnedEnemies)
        {
            if (enemy != null && !enemy.isPermanentlyDead)
                enemy.Die();
        }
    }

    #endregion

    #region Crystal Visual Fill

    /// <summary>
    /// Convierte el porcentaje de purificación en el valor de relleno usado por el material del cristal.
    /// </summary>
    private void UpdateCrystalFill()
    {
        float fillMin = 1.124f;
        float fillMax = -1.06f;

        float fill = fillMin + (purificationPercent / 100f) * (fillMax - fillMin);

        if (rend != null && rend.material != null)
        {
            rend.material.SetFloat("_Fill", fill);
        }
    }

    #endregion

    #region Environment Transition

    /// <summary>
    /// Reinicia la transición ambiental si ya había una activa y comienza una nueva.
    /// </summary>
    private void StartEnvironmentTransition()
    {
        if (environmentTransitionRoutine != null)
            StopCoroutine(environmentTransitionRoutine);

        environmentTransitionRoutine = StartCoroutine(ChangeEnvironmentGradually());
    }

    /// <summary>
    /// Interpola gradualmente los valores de fog y, si es posible,
    /// los colores del skybox hasta alcanzar el aspecto purificado.
    /// </summary>
    private IEnumerator ChangeEnvironmentGradually()
    {
        // Fog del Environment en modo Linear
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;

        float initialFogStart = RenderSettings.fogStartDistance;
        float initialFogEnd = RenderSettings.fogEndDistance;
        Color initialFogColor = RenderSettings.fogColor;

        float targetFogStart = purifiedFogStartDistance;
        float targetFogEnd = Mathf.Max(
            purifiedFogEndDistance,
            purifiedFogStartDistance + 0.01f
        );

        // Preparar una copia runtime del Skybox para no modificar el material original
        bool canAnimateSkybox = false;
        Color initialSkyTint = Color.white;
        Color initialGroundColor = Color.gray;

        if (skyboxMaterial != null)
        {
            if (runtimeSkyboxMaterial == null)
            {
                runtimeSkyboxMaterial = new Material(skyboxMaterial);
                RenderSettings.skybox = runtimeSkyboxMaterial;
            }

            if (runtimeSkyboxMaterial.HasProperty("_SkyTint") &&
                runtimeSkyboxMaterial.HasProperty("_GroundColor"))
            {
                initialSkyTint = runtimeSkyboxMaterial.GetColor("_SkyTint");
                initialGroundColor = runtimeSkyboxMaterial.GetColor("_GroundColor");
                canAnimateSkybox = true;
            }
            else
            {
                Debug.LogWarning(
                    "El material asignado no tiene las propiedades Sky Tint y Ground."
                );
            }
        }
        else
        {
            Debug.LogWarning(
                "No has asignado ningún material en Skybox Material."
            );
        }

        float elapsedTime = 0f;

        while (elapsedTime < environmentTransitionDuration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / environmentTransitionDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            // Cambiar fog lentamente
            RenderSettings.fogStartDistance = Mathf.Lerp(
                initialFogStart,
                targetFogStart,
                t
            );

            RenderSettings.fogEndDistance = Mathf.Lerp(
                initialFogEnd,
                targetFogEnd,
                t
            );

            RenderSettings.fogColor = Color.Lerp(
                initialFogColor,
                purifiedFogColor,
                t
            );

            // Cambiar colores del skybox lentamente
            if (canAnimateSkybox)
            {
                runtimeSkyboxMaterial.SetColor(
                    "_SkyTint",
                    Color.Lerp(initialSkyTint, purifiedSkyTint, t)
                );

                runtimeSkyboxMaterial.SetColor(
                    "_GroundColor",
                    Color.Lerp(initialGroundColor, purifiedGroundColor, t)
                );
            }

            yield return null;
        }

        // Asegurar los valores finales exactos
        RenderSettings.fogStartDistance = targetFogStart;
        RenderSettings.fogEndDistance = targetFogEnd;
        RenderSettings.fogColor = purifiedFogColor;

        if (canAnimateSkybox)
        {
            runtimeSkyboxMaterial.SetColor("_SkyTint", purifiedSkyTint);
            runtimeSkyboxMaterial.SetColor("_GroundColor", purifiedGroundColor);

            DynamicGI.UpdateEnvironment();
        }

        environmentTransitionRoutine = null;
    }


    #endregion
}