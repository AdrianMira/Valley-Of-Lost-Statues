using UnityEngine;

// Punto de control que guarda la posición de respawn del jugador.
// Se activa una sola vez cuando detecta al PlayerController entrando en su trigger.
public class Checkpoint : MonoBehaviour
{
    #region Runtime State

    private bool activated = false;

    #endregion

    #region Trigger Detection

    // Detecta la entrada de un objeto en el trigger.
    // Si el objeto tiene PlayerController, registra este checkpoint en CheckpointManager.
    private void OnTriggerEnter(Collider other)
    {
        if (activated) return;

        PlayerController player = other.GetComponent<PlayerController>();

        if (player != null)
        {
            activated = true;

            if (CheckpointManager.Instance != null)
            {
                // CheckpointManager guarda este transform como nuevo punto de respawn.
                CheckpointManager.Instance.SetCheckpoint(transform);
            }
        }
    }

    #endregion
}