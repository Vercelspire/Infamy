using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Guard Spawner - Updated to work with modular AI system
/// NOW WAITS FOR MAZE COMPLETION before spawning
/// </summary>
public class GuardSpawner : MonoBehaviour
{
    [Header("Guard Prefab")]
    [SerializeField] private GameObject guardPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private int numberOfGuards = 3;
    [SerializeField] private float spawnHeight = 0.5f;
    [SerializeField] private int maxSpawnAttempts = 200; // INCREASED attempts
    [SerializeField] private float minDistanceFromPlayer = 5f;
    [SerializeField] private float minDistanceBetweenGuards = 4f;

    [Header("Guard Appearance")]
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

        // Subscribe to maze ready event
        mazeGenerator.OnMazeReady += OnMazeReadyToSpawn;

        // Also start polling coroutine as backup
        StartCoroutine(WaitForMazeCompletion());
    }

    void OnDestroy()
    {
        // Unsubscribe from event
        if (mazeGenerator != null)
        {
            mazeGenerator.OnMazeReady -= OnMazeReadyToSpawn;
        }
    }

    // Called when maze signals it's ready
    void OnMazeReadyToSpawn()
    {
        Debug.Log("Maze ready signal received! Spawning guards...");
        SpawnGuards();
    }

    // Backup polling method
    IEnumerator WaitForMazeCompletion()
    {
        Debug.Log("Waiting for maze generation and NavMesh baking...");

        // Wait until both generation and NavMesh are complete
        while (!mazeGenerator.IsGenerationComplete || !mazeGenerator.IsNavMeshReady)
        {
            yield return new WaitForSeconds(0.5f);
        }

        // Extra safety delay
        yield return new WaitForSeconds(0.5f);

        // Only spawn if we haven't already (event might have triggered)
        if (spawnedGuards.Count == 0)
        {
            Debug.Log("Maze ready via polling! Spawning guards...");
            SpawnGuards();
        }
    }

    void SpawnGuards()
    {
        Debug.Log($"=== Spawning {numberOfGuards} guards with new AI system ===");

        // Verify NavMesh is actually ready
        NavMeshHit testHit;
        if (!NavMesh.SamplePosition(Vector3.zero, out testHit, 10f, NavMesh.AllAreas))
        {
            Debug.LogError("NavMesh not ready! Waiting longer...");
            StartCoroutine(RetrySpawnAfterDelay(1f));
            return;
        }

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

                    // CRITICAL: Ensure guard is on NavMesh after instantiation
                    NavMeshHit hit;
                    if (NavMesh.SamplePosition(guard.transform.position, out hit, 2f, NavMesh.AllAreas))
                    {
                        guard.transform.position = hit.position;
                        Debug.Log($"Adjusted Guard {i} to NavMesh position: {hit.position}");
                    }

                    // Ensure all AI components exist
                    EnsureAIComponents(guard);
                }
                else
                {
                    Debug.Log($"Creating procedural guard for Guard {i}");
                    guard = CreateProceduralGuard(spawnPos);
                }

                guard.transform.parent = transform;
                guard.name = $"Guard_{i}";
                guard.tag = "Guard";

                // Setup references for AI system
                SetupGuardAI(guard);

                // Setup patrol points
                SetupPatrolPoints(guard);

                spawnedGuards.Add(guard);
                Debug.Log($"✓ Guard {i} spawned successfully at {spawnPos}");
            }
            else
            {
                Debug.LogError($"✗ Failed to find valid spawn position for Guard {i} after {maxSpawnAttempts} attempts");
            }
        }

        Debug.Log($"=== Spawn complete: {spawnedGuards.Count}/{numberOfGuards} guards active ===");
    }

    IEnumerator RetrySpawnAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        SpawnGuards();
    }

    Vector3 FindValidSpawnPosition()
    {
        int width = mazeGenerator.width;
        int height = mazeGenerator.height;
        float wallSize = mazeGenerator.wallSize;

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            // Random cell (avoid edges more)
            int randomX = Random.Range(2, width - 2); // More margin from edges
            int randomY = Random.Range(2, height - 2);

            // World position - use low Y, NavMesh will correct it
            Vector3 cellCenter = new Vector3(randomX * wallSize, 0.1f, randomY * wallSize);

            // Find actual NavMesh position
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(cellCenter, out navHit, 2f, NavMesh.AllAreas))
            {
                Vector3 navMeshPos = navHit.position;

                // Validate this NavMesh position
                if (IsPositionClearOfWalls(navMeshPos) &&
                    IsPositionFarFromPlayer(navMeshPos) &&
                    IsPositionFarFromOtherGuards(navMeshPos))
                {
                    Debug.Log($"Found valid spawn at {navMeshPos} on attempt {attempt + 1}");
                    return navMeshPos; // Return actual NavMesh position
                }
            }
        }

        Debug.LogError($"Could not find valid spawn after {maxSpawnAttempts} attempts!");
        return Vector3.zero;
    }

    bool IsPositionOnNavMesh(Vector3 position)
    {
        // Check if position is on NavMesh with larger sample distance
        NavMeshHit hit;
        if (NavMesh.SamplePosition(position, out hit, 2f, NavMesh.AllAreas))
        {
            // Position should be close to the NavMesh surface
            return Vector3.Distance(position, hit.position) < 1f;
        }
        return false;
    }

    bool IsPositionClearOfWalls(Vector3 position)
    {
        // Check for walls and obstacles
        float checkRadius = 0.5f;
        Collider[] colliders = Physics.OverlapSphere(position, checkRadius);

        foreach (Collider col in colliders)
        {
            if (col.gameObject.CompareTag("Wall") ||
                col.gameObject.CompareTag("Floor") ||
                col.gameObject.isStatic)
            {
                // Skip floor, only reject walls
                if (col.gameObject.CompareTag("Wall"))
                {
                    return false;
                }
            }
        }

        return true;
    }

    bool IsPositionFarFromPlayer(Vector3 position)
    {
        if (player == null) return true;
        return Vector3.Distance(position, player.position) >= minDistanceFromPlayer;
    }

    bool IsPositionFarFromOtherGuards(Vector3 position)
    {
        foreach (GameObject guard in spawnedGuards)
        {
            if (guard != null)
            {
                if (Vector3.Distance(position, guard.transform.position) < minDistanceBetweenGuards)
                    return false;
            }
        }
        return true;
    }

    GameObject CreateProceduralGuard(Vector3 position)
    {
        // Create basic guard model
        GameObject guard = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        guard.transform.position = position;
        guard.transform.localScale = new Vector3(0.8f, 1f, 0.8f);

        // Capsule already has a collider, but ensure it's not a trigger
        Collider col = guard.GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = false; // MUST be solid for collision damage
        }

        // Style as cop
        StyleAsCop(guard);

        // Add AI components
        EnsureAIComponents(guard);

        // Create flashlight
        CreateFlashlight(guard);

        return guard;
    }

    void EnsureAIComponents(GameObject guard)
    {
        // Ensure collider exists (CRITICAL for collision damage)
        Collider col = guard.GetComponent<Collider>();
        if (col == null)
        {
            col = guard.AddComponent<CapsuleCollider>();
            Debug.Log($"Added missing collider to {guard.name}");
        }
        col.isTrigger = false; // MUST be solid

        // NavMeshAgent
        NavMeshAgent agent = guard.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = guard.AddComponent<NavMeshAgent>();
            ConfigureNavMeshAgent(agent);
        }
        else
        {
            // Reconfigure existing agent to ensure correct settings
            ConfigureNavMeshAgent(agent);
        }

        // Main AI controller
        if (guard.GetComponent<GuardAI>() == null)
        {
            guard.AddComponent<GuardAI>();
        }

        // Health system
        if (guard.GetComponent<GuardHealth>() == null)
        {
            guard.AddComponent<GuardHealth>();
        }
    }

    void ConfigureNavMeshAgent(NavMeshAgent agent)
    {
        agent.height = 2f;
        agent.radius = 0.4f;
        agent.speed = 3.5f;
        agent.acceleration = 12f;
        agent.angularSpeed = 180f;
        agent.stoppingDistance = 0.3f;
        agent.autoBraking = true;
    }

    void SetupGuardAI(GameObject guard)
    {
        GuardAI guardAI = guard.GetComponent<GuardAI>();
        if (guardAI == null) return;

        // Use reflection to set private fields
        var playerField = typeof(GuardAI).GetField("player",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var trackerField = typeof(GuardAI).GetField("playerTracker",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (playerField != null && player != null)
            playerField.SetValue(guardAI, player);

        if (trackerField != null && playerTracker != null)
            trackerField.SetValue(guardAI, playerTracker);
    }

    void SetupPatrolPoints(GameObject guard)
    {
        // Create patrol points container
        GameObject patrolContainer = new GameObject($"{guard.name}_PatrolPoints");
        patrolContainer.transform.parent = guard.transform;

        List<Transform> patrolPoints = new List<Transform>();

        int width = mazeGenerator.width;
        int height = mazeGenerator.height;
        float wallSize = mazeGenerator.wallSize;

        // Generate patrol points ON THE NAVMESH
        int attempts = 0;
        while (patrolPoints.Count < patrolPointsPerGuard && attempts < 100)
        {
            attempts++;

            int randomX = Random.Range(2, width - 2); // More margin
            int randomY = Random.Range(2, height - 2);
            Vector3 patrolPos = new Vector3(randomX * wallSize, 0.1f, randomY * wallSize);

            // Sample NavMesh to get actual position
            NavMeshHit hit;
            if (NavMesh.SamplePosition(patrolPos, out hit, 2f, NavMesh.AllAreas))
            {
                GameObject patrolPoint = new GameObject($"PatrolPoint_{patrolPoints.Count}");
                patrolPoint.transform.position = hit.position; // Use NavMesh position
                patrolPoint.transform.parent = patrolContainer.transform;
                patrolPoints.Add(patrolPoint.transform);
            }
        }

        // Fallback: at least guard's starting position
        if (patrolPoints.Count == 0)
        {
            GameObject patrolPoint = new GameObject($"PatrolPoint_0");
            patrolPoint.transform.position = guard.transform.position;
            patrolPoint.transform.parent = patrolContainer.transform;
            patrolPoints.Add(patrolPoint.transform);
            Debug.LogWarning($"{guard.name}: Using fallback patrol point (only 1 point)");
        }

        // Set patrol points on GuardMovement component
        StartCoroutine(AssignPatrolPointsAfterInit(guard, patrolPoints.ToArray()));
    }

    IEnumerator AssignPatrolPointsAfterInit(GameObject guard, Transform[] points)
    {
        // Wait one frame for all components to initialize
        yield return null;

        GuardMovement movement = guard.GetComponent<GuardMovement>();
        if (movement != null)
        {
            movement.SetPatrolPoints(points);
            Debug.Log($"Assigned {points.Length} patrol points to {guard.name}");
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

    void CreateFlashlight(GameObject guard)
    {
        GameObject flashlight = new GameObject("Flashlight");
        flashlight.transform.parent = guard.transform;
        flashlight.transform.localPosition = new Vector3(0, 0.5f, 0.5f);

        Light light = flashlight.AddComponent<Light>();
        light.type = LightType.Spot;
        light.range = 12f;
        light.spotAngle = 50f;
        light.intensity = 2.5f;
        light.color = Color.white;
    }

    public List<GameObject> GetSpawnedGuards()
    {
        return spawnedGuards;
    }
}