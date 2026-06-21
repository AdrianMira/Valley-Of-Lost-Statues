using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Gestiona la aparición y reposición de obstáculos rompibles en el combate del boss.
// Controla posiciones ocupadas, posiciones bloqueadas temporalmente, seguridad cerca del jugador/boss,
// animación de aparición y limpieza completa al morir el jugador.
public class ObstacleManager : MonoBehaviour
{
    #region Obstacle Settings

    [Header("Obstacle Settings")]
    public GameObject obstaclePrefab;
    public List<Transform> spawnPositions;
    private HashSet<Transform> occupiedPositions = new HashSet<Transform>();

    public int maxObstacles = 5;
    public int minObstacles = 2;

    #endregion

    #region Spawn Behaviour Settings

    [Header("Spawn Behaviour")]
    public float respawnCheckInterval = 3f;
    public float spawnDelay = 0.6f;
    public int maxSpawnPerWave = 2;

    #endregion

    #region Spawn Rate Settings

    [Header("Spawn Rates")]
    public float fastRespawnInterval = 2f; // cuando faltan obstáculos.
    public float slowRespawnInterval = 6f; // cuando está entre min y max.

    #endregion

    #region Spawn Animation Settings

    [Header("Spawn Animation")]
    public float spawnYOffset = 1.5f; // cuanto debajo del suelo aparece.
    public float riseDuration = 0.4f; // tiempo que tarda en subir.

    #endregion

    #region Spawn Safety Settings

    [Header("Spawn Safety")]
    public Transform player;
    public Transform boss;
    public float playerNoSpawnRadius = 6f;
    public float bossNoSpawnRadius = 8f;

    #endregion

    #region Respawn Control

    [Header("Respawn Control")]
    private Dictionary<Transform, float> blockedPositions = new Dictionary<Transform, float>();
    public float respawnBlockTime = 4f;

    #endregion

    #region Spawn VFX

    [Header("Spawn VFX")]
    public GameObject spawnLoopFXPrefab;

    #endregion

    #region Runtime State

    private List<GameObject> activeObstacles = new List<GameObject>();
    private float timer;
    private bool spawning = false;

    #endregion

    #region Unity Lifecycle

    // Revisa periódicamente si faltan obstáculos y lanza nuevas oleadas cuando corresponde.
    // Si hay menos que el mínimo, usa el intervalo rápido; si no, usa el intervalo lento.
    void Update()
    {
        activeObstacles.RemoveAll(o => o == null);

        int currentCount = activeObstacles.Count;

        float interval = slowRespawnInterval;

        if (currentCount < minObstacles)
            interval = fastRespawnInterval;

        timer += Time.deltaTime;

        if (timer >= interval && !spawning)
        {
            timer = 0f;
            CheckSpawn(currentCount);
        }
    }

    #endregion

    #region Spawn Flow

    // Decide cuántos obstáculos deben aparecer según la cantidad actual.
    // Si hay menos que el mínimo, intenta recuperar más rápido sin superar el máximo.
    void CheckSpawn(int currentCount)
    {
        if (currentCount >= maxObstacles)
            return;

        int amount = 1;

        if (currentCount < minObstacles)
            amount = Mathf.Min(2, maxObstacles - currentCount);

        StartCoroutine(SpawnWave(amount));
    }

    // Genera una oleada de obstáculos en posiciones disponibles.
    // Respeta el máximo por oleada antes de aplicar el retraso configurado.
    IEnumerator SpawnWave(int amount)
    {
        spawning = true;

        List<Transform> availablePositions = GetAvailablePositions();

        for (int i = 0; i < amount; i++)
        {
            if (availablePositions.Count == 0) break;

            int index = Random.Range(0, availablePositions.Count);
            Transform pos = availablePositions[index];
            availablePositions.RemoveAt(index);

            SpawnObstacle(pos);

            if ((i + 1) % maxSpawnPerWave == 0)
                yield return new WaitForSeconds(spawnDelay);
        }

        spawning = false;
    }

    // Instancia un obstáculo en el punto indicado si la posición no está ocupada
    // y no está demasiado cerca del jugador o del boss.
    void SpawnObstacle(Transform spawnPoint)
    {
        if (occupiedPositions.Contains(spawnPoint))
            return;

        if (boss != null && Vector3.Distance(spawnPoint.position, boss.position) < bossNoSpawnRadius)
            return;

        if (player != null && Vector3.Distance(spawnPoint.position, player.position) < playerNoSpawnRadius)
            return;

        occupiedPositions.Add(spawnPoint);

        float randomY = Random.Range(0f, 360f);
        Quaternion rot = Quaternion.Euler(0, randomY, 0);

        Vector3 finalPos = spawnPoint.position;
        Vector3 startPos = finalPos - Vector3.up * spawnYOffset;

        GameObject newObs = Instantiate(obstaclePrefab, startPos, rot);
        activeObstacles.Add(newObs);

        BreakableObstacle bo = newObs.GetComponent<BreakableObstacle>();

        if (bo != null)
        {
            // BreakableObstacle usará estos datos para liberar la posición al romperse.
            bo.spawnPoint = spawnPoint;
            bo.manager = this;
        }

        StartCoroutine(RiseObstacle(newObs, startPos, finalPos));
    }

    #endregion

    #region Spawn Animation

    // Anima el obstáculo subiendo desde debajo del suelo hasta su posición final.
    // También reproduce un VFX temporal de aparición mientras dura la subida.
    IEnumerator RiseObstacle(GameObject obj, Vector3 start, Vector3 end)
    {
        GameObject spawnVFX = null;

        if (spawnLoopFXPrefab != null)
        {
            Vector3 vfxPos = end + Vector3.up * 0.3f;
            spawnVFX = Instantiate(
                spawnLoopFXPrefab,
                vfxPos,
                Quaternion.Euler(-90f, 0f, 0f)
            );
        }

        float t = 0f;

        float shakeStrength = 0.2f;
        float riseAndShakeDuration = riseDuration;

        while (t < riseAndShakeDuration)
        {
            if (obj == null)
            {
                if (spawnVFX != null)
                    Destroy(spawnVFX);

                yield break;
            }

            t += Time.deltaTime;
            float progress = t / riseAndShakeDuration;
            float smooth = Mathf.SmoothStep(0, 1, progress);

            Vector3 pos = Vector3.Lerp(start, end, smooth);

            // Pequeña vibración lateral para dar sensación de aparición desde el suelo.
            pos.x += Random.Range(-shakeStrength, shakeStrength);
            pos.z += Random.Range(-shakeStrength, shakeStrength);

            obj.transform.position = pos;

            yield return null;
        }

        if (obj == null)
        {
            if (spawnVFX != null)
                Destroy(spawnVFX);

            yield break;
        }

        obj.transform.position = end;

        if (spawnVFX != null)
        {
            ParticleSystem ps = spawnVFX.GetComponent<ParticleSystem>();

            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);

                // esperar a que mueran las partículas
                yield return new WaitForSeconds(ps.main.startLifetime.constantMax);
            }

            Destroy(spawnVFX);
        }

    }

    #endregion

    #region Position Selection

    // Devuelve las posiciones válidas para crear nuevos obstáculos.
    // Excluye posiciones ocupadas, bloqueadas temporalmente o demasiado cercanas al jugador/boss.
    List<Transform> GetAvailablePositions()
    {
        List<Transform> available = new List<Transform>();

        foreach (Transform t in spawnPositions)
        {
            if (occupiedPositions.Contains(t))
                continue;

            if (blockedPositions.ContainsKey(t))
            {
                if (Time.time < blockedPositions[t])
                    continue;
            }

            if (boss != null && Vector3.Distance(t.position, boss.position) < bossNoSpawnRadius)
                continue;

            if (player != null && Vector3.Distance(t.position, player.position) < playerNoSpawnRadius)
                continue;

            available.Add(t);
        }

        return available;
    }

    // Libera una posición cuando su obstáculo se rompe.
    // También la bloquea durante un tiempo para evitar que reaparezca inmediatamente otro obstáculo ahí.
    public void FreePosition(Transform pos)
    {
        if (occupiedPositions.Contains(pos))
            occupiedPositions.Remove(pos);

        blockedPositions[pos] = Time.time + respawnBlockTime;
    }

    #endregion

    #region Editor Gizmos

    // Dibuja radios de bloqueo del jugador y del boss, además del estado visual de cada punto de spawn.
    private void OnDrawGizmos()
    {
        // --- BOSS AREA ---
        if (boss != null)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.15f);
            Gizmos.DrawSphere(boss.position, bossNoSpawnRadius);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(boss.position, bossNoSpawnRadius);
        }

        // --- PLAYER AREA ---
        if (player != null)
        {
            Gizmos.color = new Color(0f, 0f, 1f, 0.15f);
            Gizmos.DrawSphere(player.position, playerNoSpawnRadius);

            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(player.position, playerNoSpawnRadius);
        }

        // --- SPAWN POINTS ---
        if (spawnPositions == null) return;

        foreach (Transform t in spawnPositions)
        {
            if (t == null) continue;

            bool blocked = false;

            // Boss bloquea
            if (boss != null && Vector3.Distance(t.position, boss.position) < bossNoSpawnRadius)
                blocked = true;

            // Player bloquea
            if (player != null && Vector3.Distance(t.position, player.position) < playerNoSpawnRadius)
                blocked = true;

            // Color según estado
            Gizmos.color = blocked ? Color.red : Color.green;

            Gizmos.DrawSphere(t.position, 0.3f);
        }
    }

    #endregion

    #region Reset

    // Limpia todos los obstáculos activos y reinicia el sistema tras la muerte del jugador.
    // Se eliminan ocupaciones, bloqueos temporales, oleadas en curso y temporizador.
    public void ResetObstaclesAfterPlayerDeath()
    {
        StopAllCoroutines();

        for (int i = activeObstacles.Count - 1; i >= 0; i--)
        {
            if (activeObstacles[i] != null)
                Destroy(activeObstacles[i]);
        }

        activeObstacles.Clear();
        occupiedPositions.Clear();
        blockedPositions.Clear();

        spawning = false;
        timer = 0f;
    }

    #endregion
}