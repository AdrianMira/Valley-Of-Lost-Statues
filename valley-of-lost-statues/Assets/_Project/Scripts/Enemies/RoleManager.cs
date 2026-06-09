using UnityEngine;

public class RoleManager : MonoBehaviour
{
    #region Enemy Spawn Settings

    [Header("Enemy Spawn Settings")]
    public GameObject enemyPrefab;
    public int enemyCount = 2;
    public Transform[] crystals;

    public EnemyController[] spawnedEnemies;

    #endregion

    #region Unity Lifecycle

    // Inicializa el sistema de enemigos al arrancar la escena.
    // Si no hay prefab asignado, evita continuar para no provocar errores de instancia.
    private void Start()
    {
        if (enemyPrefab == null)
            return;

        SpawnEnemies();
        AssignRoles();
    }

    #endregion

    #region Enemy Spawn

    // Crea los enemigos iniciales, los guarda en el array spawnedEnemies
    // y les asigna este RoleManager para que puedan comunicarse con él.
    private void SpawnEnemies()
    {
        spawnedEnemies = new EnemyController[enemyCount];

        for (int i = 0; i < enemyCount; i++)
        {
            // Se determina la posición de spawn para cada enemigo
            Vector3 spawnPos = transform.position + new Vector3(i * 2f, 0, 0);
            GameObject enemyGO = Instantiate(enemyPrefab, spawnPos, Quaternion.identity, transform);

            // Cambiar nombre al crearlo
            enemyGO.name = $"Enemy_{i}";

            EnemyController enemy = enemyGO.GetComponent<EnemyController>();
            if (enemy != null)
            {
                enemy.roleManager = this;

                // Se asigna un cristal objetivo si existen
                if (crystals.Length > 0)
                    enemy.targetCrystal = crystals[0];
            }

            spawnedEnemies[i] = enemy;
        }
    }

    #endregion

    #region Enemy Reset

    // Se llama desde PlayerController tras la muerte del jugador.
    // Restaura cada enemigo y vuelve a repartir los roles según los que estén vivos.
    public void ResetEnemiesAfterPlayerDeath()
    {
        foreach (EnemyController enemy in spawnedEnemies)
        {
            if (enemy == null)
                continue;

            enemy.ResetEnemyAfterPlayerDeath();
        }

        AssignRoles();
    }

    #endregion

    #region Role Assignment

    // Recalcula los roles de combate según cuántos enemigos siguen vivos.
    // La prioridad es: un Attacker, hasta dos Defenders y el resto Standard.
    public void AssignRoles()
    {
        int alive = 0;

        // Se cuentan los enemigos vivos
        foreach (var e in spawnedEnemies)
            if (e != null && e.IsAlive)
                alive++;

        // Si solo hay un enemigo vivo, se asigna Standard
        if (alive == 1)
        {
            foreach (var e in spawnedEnemies)
                e?.SetRole(EnemyRole.Standard);
        }
        // Si hay dos enemigos vivos, se asigna Attacker y Defender
        else if (alive == 2)
        {
            bool attackerAssigned = false;
            foreach (var e in spawnedEnemies)
            {
                if (e == null || !e.IsAlive)
                    continue;

                e.SetRole(attackerAssigned ? EnemyRole.Defender : EnemyRole.Attacker);
                attackerAssigned = true;
            }
        }
        // Si hay tres o más enemigos vivos, se asignan roles con prioridad
        else if (alive >= 3)
        {
            bool attackerAssigned = false;
            int defenders = 0;

            foreach (var e in spawnedEnemies)
            {
                if (e == null || !e.IsAlive)
                    continue;

                if (!attackerAssigned)
                {
                    e.SetRole(EnemyRole.Attacker);
                    attackerAssigned = true;
                }
                else if (defenders < 2)
                {
                    e.SetRole(EnemyRole.Defender);
                    defenders++;
                }
                else
                {
                    e.SetRole(EnemyRole.Standard);
                }
            }
        }
    }

    #endregion
}

#region Enemy Role Enum

// Roles posibles que puede tener un enemigo.
// RoleManager los reparte en función de cuántos enemigos estén vivos.
public enum EnemyRole { Standard, Attacker, Defender }

#endregion
