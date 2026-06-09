using UnityEngine;
using UnityEngine.Events;

// Puzzle basado en puntos de snap.
// Se activa cuando todos los ITMSSnapPoint configurados están ocupados
// y se desactiva si alguno de ellos deja de estarlo.
public class SnapPuzzle : Puzzle
{
    #region Snap Requirements

    [Header("Snap Points que deben estar ocupados")]
    // Puntos de snap que deben estar ocupados para completar el puzzle.
    // ITMSInteractable marca estos puntos como ocupados al encajarse en ellos.
    public ITMSSnapPoint[] snapPoints;

    #endregion

    #region Puzzle Events

    // Evento lanzado cuando todos los puntos de snap requeridos están ocupados.
    // Puede conectarse a puertas, plataformas, VFX u otros sistemas desde el inspector.
    public UnityEvent onPuzzleActivated;
    // Evento lanzado cuando el puzzle estaba activo y algún punto deja de estar ocupado.
    public UnityEvent onPuzzleDeactivated;

    #endregion

    #region Runtime State

    private bool isActive = false;

    #endregion

    #region Unity Lifecycle

    // Comprueba continuamente si los puntos de snap cumplen la condición del puzzle.
    private void Update()
    {
        CheckCompletion();
    }

    #endregion

    #region Puzzle Logic

    // Implementa la comprobación definida por la clase base Puzzle.
    // Revisa todos los ITMSSnapPoint requeridos y activa o desactiva eventos según su ocupación.
    public override void CheckCompletion()
    {
        // Se parte de true y se invalida en cuanto un punto falta o no está ocupado.
        bool allOccupied = true;

        // Cada ITMSSnapPoint indica si algún ITMSInteractable está encajado en él.
        foreach (var snap in snapPoints)
        {
            if (snap == null || !snap.isOccupied)
            {
                allOccupied = false;
                break;
            }
        }

        if (allOccupied && !isActive)
        {
            isActive = true;
            // Los UnityEvent permiten conectar este puzzle con elementos de escena desde el inspector.
            onPuzzleActivated?.Invoke();
            // CompletePuzzle marca IsCompleted en la clase base Puzzle.
            CompletePuzzle();
        }
        else if (!allOccupied && isActive)
        {
            isActive = false;
            // Permite revertir elementos conectados si algún snap deja de estar ocupado.
            onPuzzleDeactivated?.Invoke();
        }
    }

    #endregion
}
