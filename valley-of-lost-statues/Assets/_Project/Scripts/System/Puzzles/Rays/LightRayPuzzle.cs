using UnityEngine;
using UnityEngine.Events;

// Puzzle basado en un receptor de rayo de luz.
// LightRayEmitter actualiza el estado de LightRayReceiver,
// y este puzzle activa o desactiva eventos según si el receptor recibe luz.
public class LightRayPuzzle : Puzzle
{
    #region References and Events

    // Receptor que determina si el puzzle está siendo alcanzado por un rayo.
    // LightRayEmitter notifica a este receptor cuando lo ilumina.
    public LightRayReceiver receiver;

    // Evento lanzado cuando el receptor empieza a recibir luz.
    // Puede conectarse a puertas, plataformas, VFX u otros sistemas de la escena.
    public UnityEvent onPuzzleActivated;

    // Evento lanzado cuando el receptor deja de recibir luz después de haber estado activo.
    public UnityEvent onPuzzleDeactivated;

    #endregion

    #region Runtime State

    private bool isActive = false;

    #endregion

    #region Unity Lifecycle

    // Comprueba continuamente el estado del receptor para actualizar el puzzle.
    private void Update()
    {
        CheckCompletion();
    }

    #endregion

    #region Puzzle Logic

    // Implementa la comprobación definida por la clase base Puzzle.
    // Activa el puzzle cuando el receptor recibe luz y lanza desactivación cuando deja de recibirla.
    public override void CheckCompletion()
    {
        // Sin receptor asignado no hay estado de luz que comprobar.
        if (receiver == null) return;

        // IsHitByRay viene de LightRayReceiver y depende de los emisores que lo estén iluminando.
        if (receiver.IsHitByRay && !isActive)
        {
            isActive = true;
            // Los UnityEvent permiten conectar este puzzle con elementos de escena desde el inspector.
            onPuzzleActivated?.Invoke();
            // CompletePuzzle marca IsCompleted en la clase base Puzzle.
            CompletePuzzle();
        }
        else if (!receiver.IsHitByRay && isActive)
        {
            isActive = false;
            // Permite revertir elementos conectados si el receptor deja de estar iluminado.
            onPuzzleDeactivated?.Invoke();
        }
    }

    #endregion
}
