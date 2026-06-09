using UnityEngine;

// Comportamiento específico del rol Standard.
// Este rol combina defensa básica del cristal con ataque al jugador
// cuando entra en rango o cuando el enemigo está provocado.
public class EnemyStandard
{
    #region References

    private EnemyController enemy;

    #endregion

    #region State

    private enum StandardState
    {
        Idle,
        Blocking,
        Attacking
    }

    private StandardState state = StandardState.Idle;
    private float blockSideSmooth = 0f;

    #endregion

    #region Constructor

    // Guarda la referencia al EnemyController que contiene los datos compartidos del enemigo.
    public EnemyStandard(EnemyController enemy)
    {
        this.enemy = enemy;
    }

    #endregion

    #region Main Flow

    // Ejecuta la lógica del rol Standard en cada actualización del EnemyController.
    // Cambia entre reposo, bloqueo y ataque según la distancia al jugador.
    public void Tick()
    {
        if (enemy.player == null || enemy.targetCrystal == null) return;

        float playerDist = Vector3.Distance(enemy.transform.position, enemy.player.position);

        switch (state)
        {
            case StandardState.Idle:
                IdleBehavior();

                if (playerDist <= enemy.standardAttackRange || enemy.IsProvoked())
                    state = StandardState.Attacking;
                else if (playerDist <= enemy.detectionRange)
                    state = StandardState.Blocking;
                break;

            case StandardState.Blocking:
                BlockBehavior();

                if (playerDist <= enemy.standardAttackRange || enemy.IsProvoked())
                    state = StandardState.Attacking;
                else if (playerDist > enemy.detectionRange)
                    state = StandardState.Idle;
                break;

            case StandardState.Attacking:
                // La lógica de ataque está centralizada en EnemyController para compartirla con otros roles.
                enemy.AttackBehavior();

                if (!enemy.IsInAttackState())
                {
                    if (playerDist > enemy.standardAttackRange && !enemy.IsProvoked())
                        state = StandardState.Idle;
                }
                break;
        }
    }

    #endregion

    #region Hit Reaction

    // Al recibir daño, el enemigo se provoca y pasa directamente a atacar.
    public void OnReceiveHit()
    {
        if (!enemy.IsAlive) return;

        enemy.SetProvoked(enemy.standardProvokedDuration);
        state = StandardState.Attacking;
    }

    #endregion

    #region State Reset

    // Restaura el estado interno cuando EnemyController reinicia roles, respawnea o cambia estados.
    public void ResetState()
    {
        state = StandardState.Idle;
        blockSideSmooth = 0f;
    }

    #endregion

    #region Idle Behaviour

    // En reposo, vuelve hacia el cristal si está demasiado lejos.
    // Si ya está dentro de su zona de reposo, mira hacia el jugador.
    private void IdleBehavior()
    {
        enemy.SetBlocking(false);
        enemy.SetIdle(true);

        if (Vector3.Distance(enemy.transform.position, enemy.targetCrystal.position) > enemy.standardIdleDistance)
        {
            enemy.MoveTowards(enemy.targetCrystal.position);
            enemy.LookAt(enemy.targetCrystal.position);
        }
        else
        {
            enemy.LookAt(enemy.player.position);
        }
    }

    #endregion

    #region Block Behaviour

    // Se coloca entre el cristal y el jugador para bloquear el acceso.
    // También actualiza el valor lateral usado por el Animator para animar el bloqueo en movimiento.
    private void BlockBehavior()
    {
        if (enemy.agent == null || enemy.player == null || enemy.targetCrystal == null) return;

        enemy.SetIdle(false);

        Vector3 crystalToPlayer = enemy.player.position - enemy.targetCrystal.position;
        Vector3 blockPos = enemy.targetCrystal.position + 0.3f * crystalToPlayer;

        enemy.MoveTowards(blockPos);
        enemy.LookAt(enemy.player.position);
        enemy.SetBlocking(true);

        Vector3 velocity = enemy.agent.velocity;
        float side = Vector3.Dot(velocity.normalized, enemy.transform.right);

        if (velocity.magnitude < 0.1f)
            side = 0f;

        blockSideSmooth = Mathf.Lerp(blockSideSmooth, side, Time.deltaTime * 6f);
        enemy.SetBlockSide(blockSideSmooth);
    }

    #endregion
}