using UnityEngine;
using System.Collections.Generic;

// Receptor de rayos de luz.
// LightRayEmitter notifica cuándo este receptor empieza o deja de recibir luz,
// y LightRayPuzzle consulta IsHitByRay para activar o desactivar su lógica.
public class LightRayReceiver : MonoBehaviour
{
    #region Runtime State

    // Emisores que están iluminando actualmente este receptor.
    // HashSet evita duplicados si un mismo LightRayEmitter notifica más de una vez.
    private HashSet<LightRayEmitter> emitters = new HashSet<LightRayEmitter>();

    #endregion

    #region Public State

    // Indica si al menos un emisor de luz está golpeando este receptor.
    // LightRayPuzzle usa este valor para saber si debe activar el puzzle.
    public bool IsHitByRay => emitters.Count > 0;

    #endregion

    #region Ray Events

    // Registra el emisor que está iluminando este receptor.
    // LightRayEmitter llama a este método cuando su rayo impacta aquí.
    public void OnHitByRay(LightRayEmitter emitter)
    {
        // Se guarda la referencia del emisor para que IsHitByRay se mantenga true mientras haya luz.
        emitters.Add(emitter);
    }

    // Limpia el estado de iluminación cuando el rayo deja de alcanzar el receptor.
    // LightRayEmitter llama a este método cuando el receptor ya no aparece en sus impactos del frame.
    public void OnRayExit()
    {
        // Se limpia todo el estado porque cada emisor gestiona cuándo entra y sale su propio rayo.
        emitters.Clear(); // porque ahora cada emisor gestiona su propio estado
    }

    #endregion
}