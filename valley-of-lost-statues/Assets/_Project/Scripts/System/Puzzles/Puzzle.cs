using UnityEngine;

// Clase base para todos los puzzles del juego.
// Define el estado común de completado y obliga a cada puzzle concreto
// a implementar su propia lógica de comprobación.
public abstract class Puzzle : MonoBehaviour
{
    #region Completion State

    // Indica si el puzzle ya ha sido completado.
    // PuzzleManager lo consulta para evitar comprobar puzzles ya terminados.
    public bool IsCompleted { get; protected set; }

    #endregion

    #region Completion Check

    // Método obligatorio para cada puzzle concreto.
    // Cada clase hija define aquí sus propias condiciones de finalización.
    public abstract void CheckCompletion();

    #endregion

    #region Completion Control

    // Marca el puzzle como completado solo si todavía no lo estaba.
    // Las clases hijas lo llaman cuando se cumplen sus condiciones.
    protected void CompletePuzzle()
    {
        if (!IsCompleted)
        {
            IsCompleted = true;
        }
    }

    #endregion
}
