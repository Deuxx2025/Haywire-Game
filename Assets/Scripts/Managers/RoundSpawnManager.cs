using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoundSpawnManager : MonoBehaviour
{
    [Header("Setup")]
    public RoundSettings roundSettings;
    public Transform player;
    [Tooltip("The same MapBounds box the camera uses.")]
    public BoxCollider2D mapBounds;

    [Header("Spawn Settings")]
    [Min(0.1f)] public float spawnInterval = 3f;
    [Min(1)] public int maxAliveEnemies = 10;
    [Min(0f)] public float interRoundDelay = 3f;
    [SerializeField] Transform patrolContainer;

    [Header("Spawn Position")]
    [Tooltip("The solid floor (Ground layer). Only the highest floor in each column counts, so nothing spawns under raised walkways or slopes.")]
    public LayerMask groundLayers;
    [Tooltip("One-way platforms (Platform layer). Only platforms above the floor count.")]
    public LayerMask platformLayers;
    [Tooltip("How far past the edge of the screen enemies appear.")]
    public float screenMargin = 1.5f;
    [Tooltip("How far beyond the screen edge they can spawn. Bigger = more platforms to pick from, but a longer walk.")]
    public float maxSpawnDistance = 12f;
    [Tooltip("Keeps spawns away from the map's outer walls. Make it at least as thick as your walls.")]
    public float edgePadding = 2f;
    [Tooltip("Ground enemies spawn this high above the surface and drop onto it.")]
    public float spawnClearance = 1f;
    [Tooltip("Flying enemies spawn this high above the surface.")]
    public float flyingSpawnHeight = 2.5f;

    [Header("Core Bot adaptation")]
    [Tooltip("Extra HP every enemy gets per Core Bot that escaped.")]
    public int hpPerEscape = 1;
    [Tooltip("Extra damage every enemy gets per Core Bot that escaped.")]
    public int damagePerEscape = 1;

    [Header("Shop")]
    public RoundShop shop;

    [Header("Game end")]
    public GameEndManager gameEnd;

    [Header("Runtime (read only)")]
    public int coreBotEscapes;
    public int escapesThisRound;

    [Header("Runtime")]
    public int currentRound = 1;
    public int enemiesSpawnedThisRound = 0;

    private int targetCount;
    private readonly List<GameObject> activeEnemies = new();
    private readonly List<float> surfaceTops = new();
    private Coroutine roundRoutine;

    public int EnemiesLeft =>
    Mathf.Max(0, targetCount - enemiesSpawnedThisRound) + ActiveEnemyCount();

    void Start()
    {
        if (roundSettings == null || player == null)
        {
            Debug.LogError(
                "RoundSpawnManager needs Round Settings and Player assigned."
            );
            enabled = false;
            return;
        }

        if (mapBounds == null)
        {
            Debug.LogWarning(
                "RoundSpawnManager has no Map Bounds assigned. " +
                "Enemies will spawn beside the screen at the player's height."
            );
        }
        else
        {
            if (groundLayers.value == 0)
            {
                Debug.LogError(
                    "RoundSpawnManager: Ground Layers is not set, so enemies fall back to spawning " +
                    "at the player's height. Set it to your Ground layer."
                );
            }

            if (platformLayers.value == 0)
            {
                Debug.LogWarning(
                    "RoundSpawnManager: Platform Layers is not set, so enemies won't spawn on platforms."
                );
            }
        }

        roundRoutine = StartCoroutine(RunRounds());
    }

    void OnEnable()
    {
        Enemy.Escaped += OnEnemyEscaped;
    }

    // Escaped is static, so stop listening when the scene ends (otherwise a reload listens twice)
    void OnDisable()
    {
        Enemy.Escaped -= OnEnemyEscaped;
    }

    void OnEnemyEscaped(Enemy enemy)
    {
        escapesThisRound++;
    }

    IEnumerator RunRounds()
    {
        while (true)
        {
            RoundSettings.RoundConfig config =
                roundSettings.GetRoundConfig(currentRound);

            if (config == null)
            {
                Debug.LogError(
                    $"No settings configured for round {currentRound}. " +
                    "Check that your RoundSettings asset contains rounds 1-30."
                );
                yield break;
            }

            targetCount = roundSettings.GetEnemyCount(currentRound);
            coreBotEscapes += escapesThisRound;
            escapesThisRound = 0;
            enemiesSpawnedThisRound = 0;

            Debug.Log($"Starting Round {currentRound}: {targetCount} enemies.");

            while (enemiesSpawnedThisRound < targetCount)
            {
                CleanEnemyList();

                // Wait if the arena already has enough enemies alive.
                while (ActiveEnemyCount() >= maxAliveEnemies)
                {
                    yield return null;
                    CleanEnemyList();
                }

                int spawned = SpawnEnemy(config, targetCount - enemiesSpawnedThisRound);

                if (spawned == 0)
                    yield break;

                enemiesSpawnedThisRound += spawned;

                if (enemiesSpawnedThisRound < targetCount)
                    yield return new WaitForSeconds(spawnInterval);
            }

            // Finish the round only after every spawned enemy is defeated.
            while (ActiveEnemyCount() > 0)
            {
                CleanEnemyList();
                yield return null;
            }

            Debug.Log($"Round {currentRound} complete!");

            if (gameEnd != null)
                gameEnd.OnRoundComplete(currentRound);

            if (shop != null)
                yield return shop.Run();

            yield return new WaitForSeconds(interRoundDelay);

            float difference = player.GetComponent<MeowlMovement>().maxHp - player.GetComponent<MeowlMovement>().hp;
            player.GetComponent<MeowlMovement>().Heal(difference * 0.5f);

            currentRound++;
        }
    }

    int SpawnEnemy(RoundSettings.RoundConfig config, int remaining)
    {
        EnemyData selectedData = ChooseEnemy(config);

        if (selectedData == null || selectedData.prefab == null)
        {
            Debug.LogError(
                $"No valid enemy with a positive spawn weight for round " +
                $"{currentRound}. Check the Enemy Weights list."
            );
            return 0;
        }

        Camera cam = Camera.main;

        if (cam == null)
        {
            Debug.LogError("RoundSpawnManager could not find Main Camera.");
            return 0;
        }

        Vector3 spawnPosition = GetSpawnPosition(cam, selectedData.flies);
        int count = Mathf.Min(selectedData.groupSize, remaining);

        for (int i = 0; i < count; i++)
        {
            // Spread the group sideways around the spawn point, every other one slightly higher
            float offsetX = (i - (count - 1) * 0.5f) * selectedData.groupSpacing;
            float offsetY = (i % 2 == 0) ? 0f : 0.6f;

            if (!SpawnOne(selectedData, spawnPosition + new Vector3(offsetX, offsetY, 0f)))
                return i;
        }

        Debug.Log($"Spawned {count}x {selectedData.enemyName} in Round {currentRound}.");
        return count;
    }

    bool SpawnOne(EnemyData data, Vector3 position)
    {
        GameObject instance = Instantiate(data.prefab, position, Quaternion.identity);
        Enemy enemy = instance.GetComponent<Enemy>();

        if (enemy == null)
        {
            Debug.LogError($"{data.enemyName} prefab has no Enemy component.");
            Destroy(instance);
            return false;
        }

        enemy.Initialize(data, player);
        enemy.powerScale(currentRound);
        enemy.AddBonus(coreBotEscapes * hpPerEscape, coreBotEscapes * damagePerEscape);
        activeEnemies.Add(instance);

        SteeringAgent agent = instance.GetComponentInChildren<SteeringAgent>();
        if (agent != null && data.usesPatrolNodes)
        {
            agent.SetNodes(patrolContainer);
        }

        return true;
    }

    // Picks a spot just off-screen (left or right of the camera view, inside the map),
    // then drops a ray from the top of the map to find a floor or platform to stand on.
    Vector3 GetSpawnPosition(Camera cam, bool flying)
    {
        float halfW = cam.orthographicSize * cam.aspect;
        float camX = cam.transform.position.x;

        if (mapBounds != null)
        {
            Bounds bounds = mapBounds.bounds;

            float minX = bounds.min.x + edgePadding;
            float maxX = bounds.max.x - edgePadding;

            // Two off-screen strips (left and right of the camera view), clipped to the map.
            // When the camera is at one end of the map, that side's strip is empty.
            float leftEnd = Mathf.Min(maxX, camX - halfW - screenMargin);
            float leftStart = Mathf.Max(minX, leftEnd - maxSpawnDistance);
            float rightStart = Mathf.Max(minX, camX + halfW + screenMargin);
            float rightEnd = Mathf.Min(maxX, rightStart + maxSpawnDistance);

            bool leftOk = leftEnd - leftStart > 0.5f;
            bool rightOk = rightEnd - rightStart > 0.5f;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                float x;

                if (leftOk || rightOk)
                {
                    bool useLeft = leftOk && (!rightOk || Random.value < 0.5f);
                    x = useLeft
                        ? Random.Range(leftStart, leftEnd)
                        : Random.Range(rightStart, rightEnd);
                }
                else
                {
                    // The map is smaller than the screen: anywhere inside it
                    x = Random.Range(minX, maxX);
                }

                if (TryGetSurfaceY(x, bounds, out float surfaceY))
                {
                    // Green line in the Scene view: from the top of the map down to the chosen surface
                    Debug.DrawLine(new Vector3(x, bounds.max.y, 0f), new Vector3(x, surfaceY, 0f), Color.green, 3f);

                    float height = flying ? flyingSpawnHeight : spawnClearance;
                    return new Vector3(x, surfaceY + height, 0f);
                }
            }

            Debug.LogWarning(
                "RoundSpawnManager found no floor or platform to spawn on. " +
                "Check Ground Layers, Platform Layers and Edge Padding."
            );
        }

        // Fallback: just beside the screen at the player's height
        float side = Random.value < 0.5f ? -1f : 1f;
        return new Vector3(camX + side * (halfW + screenMargin), player.position.y, 0f);
    }

    // Looks straight down at x. The spawn surface is the highest floor in that column,
    // or any platform above it, chosen at random.
    bool TryGetSurfaceY(float x, Bounds bounds, out float surfaceY)
    {
        surfaceTops.Clear();

        // Start slightly inside the map so the top face of the ceiling can't be hit
        Vector2 origin = new Vector2(x, bounds.max.y - 0.5f);
        float distance = bounds.size.y;

        // Floor: only the HIGHEST upward-facing surface counts. Anything lower in the same
        // column is underneath it (the space under a raised walkway or slope).
        // A fraction of 0 means the ray started inside that collider (the ceiling), so skip it.
        float groundY = float.NegativeInfinity;

        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, Vector2.down, distance, groundLayers))
        {
            if (hit.fraction > 0f && hit.normal.y > 0.5f && hit.point.y > groundY)
                groundY = hit.point.y;
        }

        if (float.IsNegativeInfinity(groundY))
        {
            surfaceY = 0f;
            return false;      // a gap in the map at this x
        }

        surfaceTops.Add(groundY);

        // Platforms: only ones above the floor
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, Vector2.down, distance, platformLayers))
        {
            if (hit.fraction > 0f && hit.normal.y > 0.5f && hit.point.y > groundY + 0.5f)
                surfaceTops.Add(hit.point.y);
        }

        surfaceY = surfaceTops[Random.Range(0, surfaceTops.Count)];
        return true;
    }

    EnemyData ChooseEnemy(RoundSettings.RoundConfig config)
    {
        int totalWeight = 0;

        foreach (RoundSettings.EnemyWeight entry in config.enemyWeights)
        {
            if (entry.enemyData != null &&
                entry.enemyData.prefab != null &&
                entry.weight > 0)
            {
                totalWeight += entry.weight;
            }
        }

        if (totalWeight <= 0)
            return null;

        int roll = Random.Range(0, totalWeight);

        foreach (RoundSettings.EnemyWeight entry in config.enemyWeights)
        {
            if (entry.enemyData == null ||
                entry.enemyData.prefab == null ||
                entry.weight <= 0)
            {
                continue;
            }

            roll -= entry.weight;

            if (roll < 0)
                return entry.enemyData;
        }

        return null;
    }

    void CleanEnemyList()
    {
        activeEnemies.RemoveAll(
            enemy => enemy == null || !enemy.activeInHierarchy
        );
    }

    int ActiveEnemyCount()
    {
        int count = 0;

        foreach (GameObject enemy in activeEnemies)
        {
            if (enemy != null && enemy.activeInHierarchy)
                count++;
        }

        return count;
    }

    public void StopRounds()
    {
        StopAllCoroutines();
    }

    public void SkipToAfterRound(int round)
    {
        StopAllCoroutines();

        foreach (GameObject enemyObject in activeEnemies)
        {
            if (enemyObject == null) continue;

            Enemy enemy = enemyObject.GetComponent<Enemy>();
            if (enemy != null) enemy.Die(false);
            else Destroy(enemyObject);
        }
        activeEnemies.Clear();

        if (gameEnd != null)
            gameEnd.OnRoundComplete(round);

        currentRound = round + 1;
        StartCoroutine(RunRounds());
    }
}