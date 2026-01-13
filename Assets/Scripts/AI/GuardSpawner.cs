using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class GuardSpawner : MonoBehaviour
{
    [Header("Guard Prefab")]
    [SerializeField] private GameObject guardPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private int numberOfGuards = 3;
    [SerializeField] private float spawnHeight = 0.5f;
    [SerializeField] private int maxSpawnAttempts = 100;
    [SerializeField] private float minDistanceFromPlayer = 3f;
    [SerializeField] private float minDistanceBetweenGuards = 3f;

    [Header("Guard Appearance - Cop Style")]
    [SerializeField] private Material copMaterial;
    [SerializeField] private Color copColor = new Color(0.1f, 0.2f, 0.5f);

    [Header("Patrol Points")]
    [SerializeField] private int patrolPointsPerGuard = 4;

    private MazeGenerator mazeGenerator;
    private Transform player;
    private PlayerMovementTracker playerTracker;
    private List<GameObject> spawnedGuards = new List<GameObject>();

    void Start()
    {
        mazeGenerator = GetComponent<MazeGenerator>();

        if (mazeGenerator == null)
        {
            Debug.LogError("GuardSpawner requires MazeGenerator component!");
            return;
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }

        playerTracker = FindObjectOfType<PlayerMovementTracker>();

        StartCoroutine(WaitAndSpawnGuards());
    }

    IEnumerator WaitAndSpawnGuards()
    {
        // Wait for maze generation to complete
        yield return new WaitForSeconds(1f);

        SpawnGuards();
    }

    void SpawnGuards()
    {
        Debug.Log($"=== Attempting to spawn {numberOfGuards} guards ===");

        for (int i = 0; i < numberOfGuards; i++)
        {
            Vector3 spawnPos = FindValidSpawnPosition();

            if (spawnPos != Vector3.zero)
            {
                GameObject guard = null;

                if (guardPrefab != null)
                {
                    Debug.Log($"Using guard prefab for Guard {i}");
                    guard = Instantiate(guardPrefab, spawnPos, Quaternion.identity);

                    // Setup references for prefab
                    GuardAI guardAI = guard.GetComponent<GuardAI>();
                    if (guardAI != null)
                    {
                        SetupGuardReferences(guardAI);
                    }

                    // Ensure NavMeshAgent exists on prefab
                    NavMeshAgent agent = guard.GetComponent<NavMeshAgent>();
                    if (agent == null)
                    {
                        Debug.LogWarning($"Guard prefab missing NavMeshAgent! Adding one...");
                        agent = guard.AddComponent<NavMeshAgent>();
                        ConfigureNavMeshAgent(agent);
                    }
                }
                else
                {
                    Debug.Log($"Creating basic guard for Guard {i}");
                    guard = CreateBasicGuard(spawnPos);
                }

                guard.transform.parent = transform;
                guard.name = $"Guard_{i}";

                // Setup patrol points
                SetupGuardPatrolPoints(guard);

                spawnedGuards.Add(guard);
                Debug.Log($"✓ Guard {i} spawned at {spawnPos}");
            }
            else
            {
                Debug.LogError($"✗ Failed to find valid spawn position for Guard {i}");
            }
        }

        Debug.Log($"=== Spawn complete: {spawnedGuards.Count}/{numberOfGuards} guards spawned ===");
    }

    // FIXED: Use same approach as DiamondSpawner
    Vector3 FindValidSpawnPosition()
    {
        int width = mazeGenerator.width;
        int height = mazeGenerator.height;
        float wallSize = mazeGenerator.wallSize;

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            // Pick random cell (avoid edges)
            int randomX = Random.Range(1, width - 1);
            int randomY = Random.Range(1, height - 1);

            // Calculate world position
            Vector3 cellCenter = new Vector3(randomX * wallSize, spawnHeight, randomY * wallSize);

            // Check if position is valid
            if (IsPositionValid(cellCenter) &&
                IsPositionFarFromPlayer(cellCenter) &&
                IsPositionFarFromOtherGuards(cellCenter))
            {
                Debug.Log($"Found valid position at {cellCenter} on attempt {attempt + 1}");
                return cellCenter;
            }
        }

        Debug.LogError($"Could not find valid spawn position after {maxSpawnAttempts} attempts!");
        return Vector3.zero;
    }

    bool IsPositionValid(Vector3 position)
    {
        // Check for walls using overlap sphere (same as DiamondSpawner)
        float checkRadius = 0.4f;
        Collider[] colliders = Physics.OverlapSphere(position, checkRadius);

        foreach (Collider col in colliders)
        {
            if (col.gameObject.CompareTag("Wall") || col.gameObject.isStatic)
            {
                return false;
            }
        }

        return true;
    }

    bool IsPositionFarFromPlayer(Vector3 position)
    {
        if (player == null) return true;

        float distance = Vector3.Distance(position, player.position);
        return distance >= minDistanceFromPlayer;
    }

    bool IsPositionFarFromOtherGuards(Vector3 position)
    {
        foreach (GameObject guard in spawnedGuards)
        {
            if (guard != null)
            {
                float distance = Vector3.Distance(position, guard.transform.position);
                if (distance < minDistanceBetweenGuards)
                {
                    return false;
                }
            }
        }
        return true;
    }

    GameObject CreateBasicGuard(Vector3 position)
    {
        GameObject guard = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        guard.transform.position = position;
        guard.transform.localScale = new Vector3(0.8f, 1f, 0.8f);

        // Add and configure NavMeshAgent
        NavMeshAgent agent = guard.AddComponent<NavMeshAgent>();
        ConfigureNavMeshAgent(agent);

        // Add GuardAI script
        GuardAI ai = guard.AddComponent<GuardAI>();
        SetupGuardReferences(ai);

        // Create flashlight
        GameObject flashlight = new GameObject("Flashlight");
        flashlight.transform.parent = guard.transform;
        flashlight.transform.localPosition = new Vector3(0, 0.5f, 0.5f);

        Light light = flashlight.AddComponent<Light>();
        light.type = LightType.Spot;
        light.range = 10f;
        light.spotAngle = 45f;
        light.intensity = 2f;
        light.color = Color.white;

        // Style as cop
        StyleAsCop(guard);

        guard.tag = "Guard";
        return guard;
    }

    void ConfigureNavMeshAgent(NavMeshAgent agent)
    {
        agent.height = 2f;
        agent.radius = 0.4f;
        agent.speed = 3f;
        agent.acceleration = 8f;
        agent.angularSpeed = 120f;
        agent.stoppingDistance = 0.5f;
        agent.autoBraking = true;
    }

    void SetupGuardReferences(GuardAI guardAI)
    {
        if (player != null)
        {
            var playerField = typeof(GuardAI).GetField("player",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (playerField != null)
                playerField.SetValue(guardAI, player);
        }

        if (playerTracker != null)
        {
            var trackerField = typeof(GuardAI).GetField("playerTracker",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (trackerField != null)
                trackerField.SetValue(guardAI, playerTracker);
        }
    }

    void SetupGuardPatrolPoints(GameObject guard)
    {
        GuardAI guardAI = guard.GetComponent<GuardAI>();
        if (guardAI == null) return;

        GameObject patrolContainer = new GameObject($"{guard.name}_PatrolPoints");
        patrolContainer.transform.parent = guard.transform;

        List<Transform> patrolPoints = new List<Transform>();

        int width = mazeGenerator.width;
        int height = mazeGenerator.height;
        float wallSize = mazeGenerator.wallSize;

        // Use same approach as DiamondSpawner to find patrol points
        int attempts = 0;
        while (patrolPoints.Count < patrolPointsPerGuard && attempts < 50)
        {
            attempts++;

            int randomX = Random.Range(1, width - 1);
            int randomY = Random.Range(1, height - 1);
            Vector3 patrolPos = new Vector3(randomX * wallSize, spawnHeight, randomY * wallSize);

            if (IsPositionValid(patrolPos))
            {
                GameObject patrolPoint = new GameObject($"PatrolPoint_{patrolPoints.Count}");
                patrolPoint.transform.position = patrolPos;
                patrolPoint.transform.parent = patrolContainer.transform;
                patrolPoints.Add(patrolPoint.transform);
            }
        }

        // Fallback: add at least guard's position
        if (patrolPoints.Count == 0)
        {
            GameObject patrolPoint = new GameObject($"PatrolPoint_0");
            patrolPoint.transform.position = guard.transform.position;
            patrolPoint.transform.parent = patrolContainer.transform;
            patrolPoints.Add(patrolPoint.transform);
        }

        // Set patrol points
        var patrolPointsField = typeof(GuardAI).GetField("patrolPoints",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (patrolPointsField != null && patrolPoints.Count > 0)
        {
            patrolPointsField.SetValue(guardAI, patrolPoints.ToArray());
            Debug.Log($"Set {patrolPoints.Count} patrol points for {guard.name}");
        }
    }

    void StyleAsCop(GameObject guard)
    {
        Renderer renderer = guard.GetComponent<Renderer>();

        if (renderer != null)
        {
            if (copMaterial != null)
            {
                renderer.material = copMaterial;
            }
            else
            {
                Material mat = new Material(Shader.Find("Standard"));
                mat.color = copColor;
                renderer.material = mat;
            }
        }

        // Add cop hat
        GameObject hat = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hat.transform.parent = guard.transform;
        hat.transform.localPosition = new Vector3(0, 1.2f, 0);
        hat.transform.localScale = new Vector3(0.6f, 0.2f, 0.6f);

        Renderer hatRenderer = hat.GetComponent<Renderer>();
        if (hatRenderer != null)
        {
            Material hatMat = new Material(Shader.Find("Standard"));
            hatMat.color = Color.black;
            hatRenderer.material = hatMat;
        }

        Destroy(hat.GetComponent<Collider>());
    }

    public List<GameObject> GetSpawnedGuards()
    {
        return spawnedGuards;
    }
}