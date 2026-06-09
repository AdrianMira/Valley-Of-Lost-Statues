using UnityEngine;
using System.Linq;

// Comportamiento específico del rol Defender.
// Este rol protege el cristal, se coloca entre el jugador y el objetivo,
// bloquea cuando el jugador se acerca y ataca si entra en rango.
public class EnemyDefender
{
    #region References

    private EnemyController enemy;

    #endregion

    #region State

    private enum DefenderState
    {
        Idle,
        Blocking,
        Attacking
    }

    private DefenderState state = DefenderState.Idle;
    private float blockSideSmooth = 0f;

    #endregion

    #region Constructor

    // Guarda la referencia al EnemyController que contiene los datos compartidos del enemigo.
    public EnemyDefender(EnemyController enemy)
    {
        this.enemy = enemy;
    }

    #endregion

    #region Main Flow

    // Ejecuta la lógica del defensor en cada actualización del EnemyController.
    // Cambia entre ir al cristal, bloquear al jugador y atacar según distancias.
    public void Tick()
    {
        if (enemy.player == null || enemy.targetCrystal == null) return;

        float playerToCrystalDist = Vector3.Distance(enemy.player.position, enemy.targetCrystal.position);
        float playerDist = Vector3.Distance(enemy.transform.position, enemy.player.position);

        switch (state)
        {
            case DefenderState.Idle:
                IdleBehavior();

                if (playerToCrystalDist <= enemy.crystalRange)
                    state = DefenderState.Blocking;
                break;

            case DefenderState.Blocking:
                BlockBehavior();

                if (playerDist <= enemy.hitRange)
                    state = DefenderState.Attacking;
                else if (playerToCrystalDist > enemy.crystalRange)
                    state = DefenderState.Idle;
                break;

            case DefenderState.Attacking:
                // La lógica de ataque se comparte en EnemyController para mantener el mismo sistema de combate.
                enemy.AttackBehavior();

                if (!enemy.IsInAttackState())
                {
                    if (playerDist <= enemy.detectionRange)
                        state = DefenderState.Blocking;
                    else if (playerDist > enemy.detectionRange && playerToCrystalDist > enemy.crystalRange)
                        state = DefenderState.Idle;
                }
                break;
        }
    }

    #endregion

    #region Hit Reaction

    // Si recibe daño y sigue vivo, fuerza el estado de bloqueo para volver a proteger el cristal.
    public void OnReceiveHit()
    {
        if (!enemy.IsAlive) return;

        state = DefenderState.Blocking;
    }

    #endregion

    #region State Reset

    // Restaura el estado del defensor cuando EnemyController reinicia roles, respawnea o cambia estados.
    public void ResetState()
    {
        state = DefenderState.Idle;
        blockSideSmooth = 0f;
    }

    #endregion

    #region Idle Behaviour

    // En reposo, el defensor vuelve hacia el cristal y desactiva animaciones de bloqueo.
    private void IdleBehavior()
    {
        enemy.SetIdle(true);
        enemy.SetBlocking(false);
        enemy.SetBlockSide(0f);

        enemy.MoveTowards(enemy.targetCrystal.position);
        enemy.LookAt(enemy.targetCrystal.position);
    }

    #endregion

    #region Block Behaviour

    // Calcula una posición defensiva entre el cristal y el jugador.
    // Si hay varios defensores, los reparte lateralmente para cubrir mejor el acceso.
    private void BlockBehavior()
    {
        if (enemy.agent == null || enemy.player == null || enemy.targetCrystal == null) return;

        enemy.SetIdle(false);

        Vector3 crystalToPlayer = enemy.player.position - enemy.targetCrystal.position;

        // Busca todos los defensores vivos que protegen el mismo cristal.
        var defenders = enemy.roleManager.spawnedEnemies
            .Where(e => e != null &&
                        e.IsAlive &&
                        e.currentRole == EnemyRole.Defender &&
                        e.targetCrystal == enemy.targetCrystal)
            .ToArray();

        Vector3 blockPos;

        if (defenders.Length <= 1)
        {
            // Con un solo defensor, se coloca directamente en la línea cristal-jugador.
            blockPos = enemy.targetCrystal.position + 0.5f * crystalToPlayer;
        }
        else
        {
            // Con varios defensores, se colocan más cerca del cristal y se abren lateralmente.
            blockPos = enemy.targetCrystal.position + 0.3f * crystalToPlayer;

            int index = System.Array.IndexOf(defenders, enemy);
            float spread = 1.3f;
            Vector3 rightDir = Vector3.Cross(crystalToPlayer.normalized, Vector3.up);

            blockPos += rightDir * ((index - (defenders.Length - 1) * 0.5f) * spread);
        }

        enemy.MoveTowards(blockPos);
        enemy.LookAt(enemy.player.position);
        enemy.SetBlocking(true);

        Vector3 velocity = enemy.agent.velocity;
        float side = Vector3.Dot(velocity.normalized, enemy.transform.right);

        if (velocity.magnitude < 0.1f)
            side = 0f;

        // Suaviza el valor lateral usado por el Animator para animar el bloqueo en movimiento.
        blockSideSmooth = Mathf.Lerp(blockSideSmooth, side, Time.deltaTime * 6f);
        enemy.SetBlockSide(blockSideSmooth);
    }

    #endregion
}