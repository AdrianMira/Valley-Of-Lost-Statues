using UnityEngine;

// Gestiona el checkpoint activo del jugador.
// Guarda posición y rotación del último checkpoint activado para que otros scripts
// puedan consultar dónde debe reaparecer el jugador.
public class CheckpointManager : MonoBehaviour
{
    #region Singleton

    public static CheckpointManager Instance;

    #endregion

    #region Checkpoint Data

    private Vector3 checkpointPosition;
    private Quaternion checkpointRotation;
    private bool hasCheckpoint = false;

    #endregion

    #region Unity Lifecycle

    // Registra esta instancia como acceso global para que los checkpoints puedan comunicar su activación.
    private void Awake()
    {
        Instance = this;
    }

    #endregion

    #region Checkpoint Control

    // Guarda la posición y rotación del checkpoint recibido.
    // Se llama desde Checkpoint cuando el jugador entra en su trigger.
    public void SetCheckpoint(Transform checkpoint)
    {
        checkpointPosition = checkpoint.position;
        checkpointRotation = checkpoint.rotation;
        hasCheckpoint = true;

        Debug.Log("Checkpoint actualizado: " + checkpoint.name);
    }

    #endregion

    #region Checkpoint Queries

    // Indica si ya existe un checkpoint válido guardado.
    public bool HasCheckpoint()
    {
        return hasCheckpoint;
    }

    // Devuelve la posición del checkpoint activo.
    public Vector3 GetCheckpointPosition()
    {
        return checkpointPosition;
    }

    // Devuelve la rotación del checkpoint activo.
    public Quaternion GetCheckpointRotation()
    {
        return checkpointRotation;
    }

    #endregion
}