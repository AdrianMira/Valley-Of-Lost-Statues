using UnityEngine;
using System.Collections;

// Controla la purificación del cristal del boss.
// Aumenta o reduce el porcentaje según si el jugador está dentro del área,
// acelera la purificación cuando el boss está en stun especial
// y lanza la secuencia final al completarse.
[RequireComponent(typeof(SphereCollider))]
public class BossCrystalPurification : MonoBehaviour
{
    #region Purification Settings

    [Header("Purification Settings")]
    [Tooltip("Tiempo total base para llegar al 100%")]
    public float purificationTime = 16f;

    [Tooltip("Cuánto baja por segundo cuando el jugador sale del área")]
    public float decaySpeed = 2f;

    [Tooltip("Multiplicador de velocidad cuando el boss está negro")]
    public float stunnedPurificationMultiplier = 2f;

    [Range(0f, 100f)] public float purificationPercent = 0f;
    public bool isPurified = false;
    public float finalMenuDelay = 10.5f;

    #endregion

    #region Trigger Settings

    [Header("Trigger")]
    public float triggerRadius = 4.3f;

    #endregion

    #region Visual Effects

    [Header("VFX")]
    public GameObject vfxContainer;

    private Coroutine stopVFXRoutine;

    #endregion

    #region References

    [Header("References")]
    public Transform player;
    public BoarBoss boss;
    public Interactor interactor;
    public PostPurificationSequence postPurificationSequence;
    public FinalGameMenu finalGameMenu;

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

    private float baseChargeSpeed;
    private bool playerInside = false;
    private Coroutine purificationRoutine;
    private Renderer rend;

    #endregion

    #region Unity Lifecycle

    // Inicializa la purificación, busca referencias necesarias, configura el trigger
    // y arranca la rutina que controla el progreso del cristal.
    private void Start()
    {
        purificationPercent = 0f;
        isPurified = false;
        baseChargeSpeed = 100f / purificationTime;

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
                player = p.transform;
        }

        if (interactor == null)
            interactor = GetComponent<Interactor>();

        rend = GetComponent<Renderer>();

        SphereCollider col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = triggerRadius;

        UpdateCrystalFill();

        if (purificationRoutine == null)
            purificationRoutine = StartCoroutine(PurificationRoutine());

        if (postPurificationSequence == null)
            postPurificationSequence = FindFirstObjectByType<PostPurificationSequence>();
    }

    #endregion

    #region Trigger Detection

    // Detecta cuándo el jugador entra en el área de purificación.
    // Mientras el cristal no esté purificado, activa los VFX y permite cargar progreso.
    private void OnTriggerEnter(Collider other)
    {
        if (isPurified) return;

        if (other.CompareTag("Player"))
        {
            playerInside = true;
            ActivateVFX();
        }
    }

    // Detecta cuándo el jugador sale del área de purificación.
    // Al salir, la rutina seguirá activa pero empezará a aplicar decadencia.
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            DeactivateVFX();
        }
    }

    #endregion

    #region Purification Flow

    // Controla el avance o retroceso del porcentaje de purificación.
    // También informa al BoarBoss del progreso para activar su fase 2 cuando corresponda.
    private IEnumerator PurificationRoutine()
    {
        while (!isPurified)
        {
            if (playerInside)
            {
                float speed = baseChargeSpeed;

                // Durante el stun especial del boss, el cristal se purifica más rápido.
                if (boss != null && boss.IsInSpecialStun())
                    speed *= stunnedPurificationMultiplier;

                purificationPercent += speed * Time.deltaTime;
            }
            else
            {
                purificationPercent -= decaySpeed * Time.deltaTime;
            }

            purificationPercent = Mathf.Clamp(purificationPercent, 0f, 100f);

            // El boss usa este progreso para activar su fase 2 cuando supera el umbral configurado.
            if (boss != null)
                boss.SetCrystalProgress(purificationPercent);

            UpdateCrystalFill();

            if (purificationPercent >= 100f)
            {
                CompletePurification();
                purificationRoutine = null;
                yield break;
            }

            yield return null;
        }

        purificationRoutine = null;
    }

    // Finaliza la purificación del cristal.
    // Actualiza visuals, avisa al Interactor, al boss, a la secuencia posterior y programa el menú final.
    private void CompletePurification()
    {
        isPurified = true;
        purificationPercent = 100f;
        UpdateCrystalFill();
        DeactivateVFX();

        StartEnvironmentTransition();

        // Lanza la expansión visual de purificación gestionada por Interactor.
        if (interactor != null)
            interactor.StartPurification();

        // Avisa al BoarBoss para que detenga combate e inicie su muerte visual.
        if (boss != null)
            boss.OnCrystalPurified();

        // Reproduce la secuencia de cámara y bloqueo posterior a la purificación.
        if (postPurificationSequence != null)
            postPurificationSequence.PlaySequence();

        // El menú final se muestra con retraso para dejar terminar la secuencia visual.
        StartCoroutine(ShowFinalMenuAfterDelay());

        Debug.Log("Cristal del boss purificado al 100%");
    }

    #endregion

    #region Environment Transition

    // Reinicia la transición del entorno si ya había una activa y empieza una nueva.
    private void StartEnvironmentTransition()
    {
        if (environmentTransitionRoutine != null)
            StopCoroutine(environmentTransitionRoutine);

        environmentTransitionRoutine = StartCoroutine(ChangeEnvironmentGradually());
    }

    // Cambia gradualmente el fog y el skybox hacia los valores de purificación final.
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

        // Preparar el Skybox para modificarlo sin tocar el material original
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
                    "El material asignado como Skybox no tiene las propiedades Sky Tint y Ground."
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

            // Cambiar Sky Tint y Ground lentamente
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

    #region Final Menu

    // Espera el tiempo configurado tras la purificación y muestra el menú final si existe.
    private IEnumerator ShowFinalMenuAfterDelay()
    {
        yield return new WaitForSeconds(finalMenuDelay);

        if (finalGameMenu != null)
            finalGameMenu.ShowFinalGameMenu();
    }

    #endregion

    #region Crystal Visual Fill

    // Convierte el porcentaje de purificación en el valor _Fill usado por el material del cristal.
    private void UpdateCrystalFill()
    {
        float fillMin = 13.1f;
        float fillMax = -13.1f;
        float fill = fillMin + (purificationPercent / 100f) * (fillMax - fillMin);

        if (rend != null && rend.material != null)
        {
            rend.material.SetFloat("_Fill", fill);
        }
    }

    #endregion

    #region Reset

    // Restaura el cristal cuando el jugador muere.
    // Detiene la rutina actual, reinicia progreso, apaga VFX y vuelve a notificar progreso cero al boss.
    public void ResetCrystalAfterPlayerDeath()
    {
        if (purificationRoutine != null)
        {
            StopCoroutine(purificationRoutine);
            purificationRoutine = null;
        }

        playerInside = false;
        isPurified = false;
        purificationPercent = 0f;

        DeactivateVFX();
        UpdateCrystalFill();

        if (boss != null)
            boss.SetCrystalProgress(0f);

        purificationRoutine = StartCoroutine(PurificationRoutine());
    }
    #endregion

    #region VFX Control

    // Activa el contenedor de VFX y reproduce todos sus sistemas de partículas.
    // Si había una rutina de apagado en marcha, la cancela para evitar cortes visuales.
    private void ActivateVFX()
    {
        if (vfxContainer == null)
            return;

        if (stopVFXRoutine != null)
        {
            StopCoroutine(stopVFXRoutine);
            stopVFXRoutine = null;
        }

        if (!vfxContainer.activeSelf)
            vfxContainer.SetActive(true);

        ParticleSystem[] particles =
            vfxContainer.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem ps in particles)
        {
            ps.Play();
        }
    }

    // Inicia el apagado suave de los VFX del cristal.
    private void DeactivateVFX()
    {
        if (vfxContainer == null)
            return;

        if (stopVFXRoutine != null)
            StopCoroutine(stopVFXRoutine);

        stopVFXRoutine = StartCoroutine(StopVFXSmooth());
    }

    // Detiene la emisión de partículas y espera a que terminen antes de ocultar el contenedor.
    private IEnumerator StopVFXSmooth()
    {
        ParticleSystem[] particles =
            vfxContainer.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem ps in particles)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        bool anyAlive = true;

        while (anyAlive)
        {
            anyAlive = false;

            foreach (ParticleSystem ps in particles)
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
}