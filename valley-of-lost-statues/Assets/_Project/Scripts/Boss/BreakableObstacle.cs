using UnityEngine;

// Obstáculo que puede romperse, normalmente por el impacto del BoarBoss.
// Al romperse libera su punto de spawn en ObstacleManager, reproduce VFX
// y destruye el objeto para quitarlo de la escena.
public class BreakableObstacle : MonoBehaviour
{
    #region Spawn References

    [HideInInspector] public Transform spawnPoint;
    [HideInInspector] public ObstacleManager manager;

    #endregion

    #region Visual Effects

    [SerializeField] private GameObject vfx_BreakObstacleRocks;

    #endregion

    #region Runtime State

    private bool broken = false;

    #endregion

    #region Unity Lifecycle

    // Busca automáticamente el VFX de rotura si no se ha asignado en el inspector.
    // También lo deja apagado al iniciar para que solo se active cuando el obstáculo se rompa.
    private void Awake()
    {
        if (vfx_BreakObstacleRocks == null)
        {
            Transform vfx = transform.Find("vfx_BreakObstacleRocks");
            if (vfx != null)
                vfx_BreakObstacleRocks = vfx.gameObject;
        }

        if (vfx_BreakObstacleRocks != null)
            vfx_BreakObstacleRocks.SetActive(false);
    }

    #endregion

    #region Break Logic

    // Rompe el obstáculo una sola vez.
    // Devuelve true si se ha roto correctamente y false si ya estaba roto.
    public bool Break()
    {
        if (broken)
            return false;

        broken = true;

        // Libera el punto usado por este obstáculo para que ObstacleManager pueda reutilizarlo.
        if (manager != null && spawnPoint != null)
            manager.FreePosition(spawnPoint);

        if (vfx_BreakObstacleRocks != null)
        {
            // El VFX se separa del obstáculo para que pueda seguir reproduciéndose tras destruir el objeto.
            vfx_BreakObstacleRocks.transform.SetParent(null);
            vfx_BreakObstacleRocks.SetActive(true);

            ParticleSystem ps = vfx_BreakObstacleRocks.GetComponent<ParticleSystem>();
            if (ps != null)
                ps.Play();

            Destroy(vfx_BreakObstacleRocks, 3f);
        }

        Destroy(gameObject);

        return true;
    }

    #endregion
}