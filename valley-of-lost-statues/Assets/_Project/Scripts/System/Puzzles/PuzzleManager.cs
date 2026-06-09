using System.Collections.Generic;
using UnityEngine;

// Gestiona un conjunto de puzzles de la escena.
// Revisa los puzzles pendientes y delega en cada clase hija de Puzzle
// su propia lógica de comprobación de finalización.
public class PuzzleManager : MonoBehaviour
{
    #region Puzzle List

    // Lista de puzzles que el manager debe comprobar.
    // Cada elemento debe heredar de Puzzle e implementar CheckCompletion().
    public List<Puzzle> puzzles;

    #endregion

    #region Unity Lifecycle

    // Recorre todos los puzzles registrados cada frame.
    // Solo llama a CheckCompletion() mientras el puzzle no esté completado.
    private void Update()
    {
        foreach (var puzzle in puzzles)
        {
            // IsCompleted viene de la clase base Puzzle.
            if (!puzzle.IsCompleted)
            {
                // Cada puzzle concreto decide internamente si ya cumple sus condiciones.
                puzzle.CheckCompletion();
            }
        }
    }

    #endregion
}
