using UnityEngine;

// Objetivo que puede ser golpeado por una bala.
// Bullet llama a Hit() cuando impacta contra este objeto,
// y TargetPuzzle consulta isHit para saber si el objetivo ya fue alcanzado.
public class Target : MonoBehaviour
{
    #region Color Settings

    // Color del objetivo antes de ser golpeado.
    public Color initialColor = Color.white;
    // Color aplicado cuando el objetivo recibe un impacto y no se destruye.
    public Color hitColor = Color.red;

    #endregion

    #region Visual Effects

    [Header("VFX")]
    public ParticleSystem highlightVFX; // loop hasta ser golpeado
    public ParticleSystem hitVFX;       // efecto al golpear

    #endregion

    #region Runtime State

    [HideInInspector]
    // TargetPuzzle usa este estado para comprobar si todos los objetivos han sido golpeados.
    public bool isHit = false;

    // Si está activo, el objetivo se desactiva al recibir el impacto.
    public bool destroyOnHit = false;

    private Renderer rend;

    #endregion

    #region Unity Lifecycle

    // Prepara el renderer con una instancia propia del material y aplica el color inicial.
    // También asegura que el objetivo tenga un Rigidbody cinemático para poder recibir colisiones.
    private void Awake()
    {
        rend = GetComponent<Renderer>();

        if (rend != null)
        {
            // Se instancia el material para que el cambio de color solo afecte a este objetivo.
            rend.material = new Material(rend.material);
            rend.material.color = initialColor;
        }

        if (GetComponent<Rigidbody>() == null)
        {
            // Rigidbody cinemático para participar en colisiones sin ser afectado por físicas.
            Rigidbody rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
        }
    }

    // Activa el VFX de resaltado mientras el objetivo todavía no ha sido golpeado.
    private void Start()
    {
        if (highlightVFX != null)
        {
            // El resaltado queda en loop hasta que Hit() lo detiene.
            // Se reactiva el resaltado inicial del objetivo.
            highlightVFX.loop = true;
            highlightVFX.Play();
        }
    }

    // Detecta impactos físicos de objetos con tag Bullet.
    // Si el objetivo no estaba golpeado, ejecuta la lógica de Hit().
    private void OnCollisionEnter(Collision collision)
    {
        // Evita procesar varias veces el mismo objetivo después del primer impacto.
        if (!isHit && collision.gameObject.CompareTag("Bullet"))
        {
            // Log de depuración para confirmar qué objetivo recibió la bala.
            Debug.Log($"{gameObject.name} le dio la bala");
            Hit();
        }
    }

    #endregion

    #region Hit Logic

    // Marca el objetivo como golpeado y reproduce su feedback visual.
    // Bullet llama a este método al impactar y TargetPuzzle puede leer isHit después.
    public void Hit()
    {
        // A partir de este momento TargetPuzzle puede considerar este objetivo como completado.
        isHit = true;

        if (highlightVFX != null)
        {
            // Se corta el resaltado porque el objetivo ya fue alcanzado.
            highlightVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (destroyOnHit)
        {
            if (hitVFX != null)
            {
                // El VFX se desacopla para que pueda terminar aunque el objetivo se desactive.
                hitVFX.transform.SetParent(null);
                hitVFX.Play();
                Destroy(hitVFX.gameObject, 2f);
            }

            // Se desactiva el objetivo en vez de destruirlo para poder reutilizarlo si fuese necesario.
            gameObject.SetActive(false);
        }
        else
        {
            if (hitVFX != null)
                hitVFX.Play();

            // Si no se destruye, el cambio de color funciona como feedback permanente del impacto.
            if (rend != null)
                rend.material.color = hitColor;
        }
    }

    #endregion

    #region Reset Logic

    // Devuelve el objetivo a su estado inicial.
    // TargetPuzzle llama a este método cuando necesita reiniciar el puzzle.
    public void ResetTarget()
    {
        // El objetivo vuelve a estar disponible para puzzles que puedan reiniciarse.
        isHit = false;

        if (rend != null)
            rend.material.color = initialColor;

        if (highlightVFX != null)
        {
            highlightVFX.loop = true;
            highlightVFX.Play();
        }

        if (hitVFX != null)
        {
            hitVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    #endregion
}