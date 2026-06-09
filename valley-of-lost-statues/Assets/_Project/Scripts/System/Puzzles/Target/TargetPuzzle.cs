using UnityEngine;
using UnityEngine.Events;

// Puzzle basado en una lista de objetivos golpeables.
// Bullet marca cada Target como golpeado llamando a Target.Hit(),
// y este puzzle se activa cuando todos los objetivos asignados tienen isHit en true.
public class TargetPuzzle : Puzzle
{
    #region Target Requirements

    // Objetivos que deben estar golpeados para activar el puzzle.
    // Cada Target cambia isHit a true cuando Bullet impacta contra él.
    public Target[] targets;

    #endregion

    #region Puzzle Events

    // Evento lanzado cuando todos los objetivos han sido golpeados.
    // Puede conectarse a puertas, plataformas, VFX u otros sistemas desde el inspector.
    public UnityEvent onPuzzleActivated;

    #endregion

    #region Runtime State

    private bool isActive = false;

    #endregion

    #region Unity Lifecycle

    // Comprueba continuamente si todos los objetivos requeridos han sido golpeados.
    private void Update()
    {
        CheckCompletion();
    }

    #endregion

    #region Puzzle Logic

    // Implementa la comprobación definida por la clase base Puzzle.
    // Si todos los Target existen y están golpeados, activa el puzzle una sola vez.
    public override void CheckCompletion()
    {

        // Sin objetivos asignados no hay condición de puzzle que comprobar.
        if (targets == null || targets.Length == 0) return;

        // Cada Target expone isHit para indicar si ya recibió un impacto de Bullet.
        foreach (var t in targets)
        {
            if (t == null || !t.isHit)
                return; // todavía no todas golpeadas
        }

        if (!isActive)
        {
            // isActive evita lanzar el evento de activación varias veces.
            isActive = true;
            // Los UnityEvent permiten conectar este puzzle con elementos de escena desde el inspector.
            onPuzzleActivated?.Invoke();
        }
    }

    #endregion

    #region Reset Logic

    // Restaura todos los objetivos asociados y permite que el puzzle pueda activarse de nuevo.
    // Usa Target.ResetTarget() para devolver cada objetivo a su estado inicial.
    public void ResetPuzzle()
    {
        foreach (var t in targets)
            // Target se encarga de restaurar color, VFX y estado isHit.
            t?.ResetTarget();

        // Permite que el puzzle vuelva a lanzar onPuzzleActivated si se completa otra vez.
        isActive = false;
    }

    #endregion
}
