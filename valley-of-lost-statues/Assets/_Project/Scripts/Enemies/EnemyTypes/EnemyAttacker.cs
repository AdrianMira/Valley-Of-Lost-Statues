using UnityEngine;
using UnityEngine.VFX;

// Comportamiento específico del rol Attacker.
// Este rol alterna entre reposo y ataque, puede entrar en modo agresivo
// y usa VFX de velocidad/agresividad mientras persigue al jugador.
public class EnemyAttacker
{
    #region References

    private EnemyController enemy;

    #endregion

    #region State

    private enum AttackerState
    {
        Idle,
        Attacking
    }

    private AttackerState state = AttackerState.Idle;

    #endregion

    #region Constructor

    // Guarda la referencia al EnemyController que contiene los datos compartidos del enemigo.
    public EnemyAttacker(EnemyController enemy)
    {
        this.enemy = enemy;
    }

    #endregion

    #region Main Flow

    // Ejecuta la lógica del atacante en cada actualización del EnemyController.
    // Decide cuándo pasar de reposo a ataque y actualiza el modo agresivo.
    public void Tick()
    {
        if (enemy.player == null || enemy.targetCrystal == null) return;

        float playerDist = Vector3.Distance(enemy.transform.position, enemy.player.position);

        switch (state)
        {
            case AttackerState.Idle:
                IdleBehavior();

                if (playerDist < enemy.attackerAttackRange || enemy.IsProvoked())
                    state = AttackerState.Attacking;
                break;

            case AttackerState.Attacking:
                // La lógica del ataque real vive en EnemyController para compartirla con otros roles.
                enemy.AttackBehavior();

                if (!enemy.IsInAttackState())
                {
                    if (playerDist >= enemy.attackerAttackRange && !enemy.IsProvoked())
                        state = AttackerState.Idle;
                }
                break;
        }

        UpdateAggressiveMode(playerDist);
    }

    #endregion

    #region Hit Reaction

    // Cuando recibe daño, el atacante se provoca y fuerza el cambio al estado de ataque.
    public void OnReceiveHit()
    {
        if (!enemy.IsAlive) return;

        enemy.SetProvoked(enemy.attackerProvokedDuration);
        state = AttackerState.Attacking;
    }

    #endregion

    #region State Reset

    // Restaura el estado del rol cuando EnemyController cambia roles, respawnea o reinicia estados.
    public void ResetState()
    {
        state = AttackerState.Idle;
        StopAggressiveVFX();
    }

    #endregion

    #region Idle Behaviour

    // Mantiene al atacante cerca del cristal cuando está lejos.
    // Si ya está dentro de su zona de reposo, mira hacia el jugador.
    private void IdleBehavior()
    {
        enemy.SetBlocking(false);
        enemy.SetIdle(true);

        if (Vector3.Distance(enemy.transform.position, enemy.targetCrystal.position) > enemy.attackerIdleDistance)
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

    #region Aggressive Mode

    // Ajusta velocidad y VFX según la cercanía del jugador o si el enemigo está provocado.
    private void UpdateAggressiveMode(float playerDist)
    {
        float finalSpeedMultiplier = 1f;

        bool isAggressive = enemy.IsProvoked() || playerDist <= enemy.aggressiveDistance;
        bool isActuallyAttacking = enemy.IsInAttackState();

        if (isAggressive)
            finalSpeedMultiplier = enemy.aggressiveSpeedMultiplier;

        // El VFX agresivo solo se muestra si está agresivo pero no está en plena animación de ataque.
        if (isAggressive && !isActuallyAttacking)
            StartAggressiveVFX();
        else
            StopAggressiveVFX();

        enemy.SetCurrentSpeedMultiplier(finalSpeedMultiplier);
    }

    // Instancia el VFX agresivo en el punto del pie configurado en EnemyController.
    private void StartAggressiveVFX()
    {
        if (enemy.footPoint == null) return;
        if (enemy.aggressiveVFXPrefab == null) return;
        if (enemy.currentAggressiveVFX != null) return;

        enemy.currentAggressiveVFX = Object.Instantiate(
            enemy.aggressiveVFXPrefab,
            enemy.footPoint.position,
            Quaternion.identity,
            enemy.footPoint
        );

        enemy.currentAggressiveVFX.Play();
    }

    // Detiene y destruye suavemente el VFX agresivo activo.
    private void StopAggressiveVFX()
    {
        if (enemy.currentAggressiveVFX == null) return;

        enemy.currentAggressiveVFX.Stop();
        Object.Destroy(enemy.currentAggressiveVFX.gameObject, 1f);
        enemy.currentAggressiveVFX = null;
    }

    #endregion
}