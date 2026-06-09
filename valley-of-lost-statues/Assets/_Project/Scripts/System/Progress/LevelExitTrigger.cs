using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Trigger de salida de nivel.
// Cuando el jugador entra, inicia una animación/movimiento de salida,
// carga la siguiente escena en segundo plano y la activa cuando se cumplen las condiciones.
public class LevelExitTrigger : MonoBehaviour
{
    #region Transition Settings

    [Header("Transition")]
    [SerializeField] private float minimumWalkTime = 2.5f;

    #endregion

    #region Runtime State

    private bool activated = false;

    #endregion

    #region Trigger Detection

    // Detecta la entrada del jugador en el trigger de salida.
    // Solo se activa una vez para evitar lanzar varias cargas de escena.
    private void OnTriggerEnter(Collider other)
    {
        if (activated) return;

        PlayerController player = other.GetComponent<PlayerController>();

        if (player != null)
        {
            activated = true;
            StartCoroutine(Transition(player));
        }
    }

    #endregion

    #region Scene Transition

    // Carga la siguiente escena de forma asíncrona.
    // El jugador camina durante un tiempo mínimo antes de permitir el cambio real de escena.
    private IEnumerator Transition(PlayerController player)
    {
        int nextScene = SceneManager.GetActiveScene().buildIndex + 1;

        if (nextScene >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogWarning("No hay más escenas en Build Settings.");
            yield break;
        }

        // Activa en PlayerController el comportamiento visual de salida del nivel.
        player.StartLevelExitWalk();

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(nextScene);
        loadOperation.allowSceneActivation = false;

        float timer = 0f;

        while (timer < minimumWalkTime)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        // Unity deja la carga asíncrona en 0.9 hasta que allowSceneActivation pasa a true.
        while (loadOperation.progress < 0.9f)
        {
            yield return null;
        }

        loadOperation.allowSceneActivation = true;
    }

    #endregion
}