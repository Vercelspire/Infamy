using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Diagnostic script to check if guards are set up correctly
/// Attach this to a guard to see what's wrong
/// </summary>
public class GuardDiagnostic : MonoBehaviour
{
    [Header("Run Diagnostic")]
    [SerializeField] private bool runOnStart = true;
    [SerializeField] private KeyCode diagnosticKey = KeyCode.D;

    void Start()
    {
        if (runOnStart)
        {
            RunDiagnostic();
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(diagnosticKey))
        {
            RunDiagnostic();
        }
    }

    public void RunDiagnostic()
    {
        Debug.Log($"========== DIAGNOSTIC FOR {gameObject.name} ==========");

        // Check components
        CheckComponent<GuardAI>("GuardAI");
        CheckComponent<GuardStateMachine>("GuardStateMachine");
        CheckComponent<GuardDetection>("GuardDetection");
        CheckComponent<GuardMovement>("GuardMovement");
        CheckComponent<GuardMDP>("GuardMDP");
        CheckComponent<GuardHealth>("GuardHealth");

        NavMeshAgent agent = CheckComponent<NavMeshAgent>("NavMeshAgent");
        if (agent != null)
        {
            Debug.Log($"  ✓ NavMeshAgent Speed: {agent.speed}");
            Debug.Log($"  ✓ NavMeshAgent Is On NavMesh: {agent.isOnNavMesh}");
            Debug.Log($"  ✓ NavMeshAgent Is Stopped: {agent.isStopped}");
            Debug.Log($"  ✓ NavMeshAgent Has Path: {agent.hasPath}");
            if (agent.hasPath)
            {
                Debug.Log($"  ✓ NavMeshAgent Remaining Distance: {agent.remainingDistance}");
            }
        }

        CheckComponent<AudioSource>("AudioSource");
        CheckComponent<Collider>("Collider");

        // Check patrol points
        Transform patrolContainer = transform.Find($"{gameObject.name}_PatrolPoints");
        if (patrolContainer != null)
        {
            int patrolCount = patrolContainer.childCount;
            Debug.Log($"  ✓ Patrol Points Container Found: {patrolCount} points");
            for (int i = 0; i < patrolCount; i++)
            {
                Transform point = patrolContainer.GetChild(i);
                Debug.Log($"    - {point.name} at {point.position}");
            }
        }
        else
        {
            Debug.LogError($"  ✗ NO PATROL POINTS CONTAINER FOUND!");
        }

        // Check player reference
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            Debug.Log($"  ✓ Player Found: {player.name}");
            Debug.Log($"    Distance to player: {Vector3.Distance(transform.position, player.transform.position):F2}m");
        }
        else
        {
            Debug.LogError($"  ✗ PLAYER NOT FOUND! Make sure player has 'Player' tag.");
        }

        // Check AI state
        GuardStateMachine stateMachine = GetComponent<GuardStateMachine>();
        if (stateMachine != null)
        {
            Debug.Log($"  ✓ Current State: {stateMachine.CurrentState}");
        }

        // Check detection
        GuardDetection detection = GetComponent<GuardDetection>();
        if (detection != null)
        {
            Debug.Log($"  ✓ Has Line of Sight: {detection.HasLineOfSight}");
            Debug.Log($"  ✓ Last Known Position: {detection.LastKnownPosition}");
        }

        // Check movement
        GuardMovement movement = GetComponent<GuardMovement>();
        if (movement != null)
        {
            // Movement component exists
            Debug.Log($"  ✓ GuardMovement component active");
        }

        Debug.Log($"========== END DIAGNOSTIC ==========");
    }

    T CheckComponent<T>(string name) where T : Component
    {
        T component = GetComponent<T>();
        if (component != null)
        {
            Debug.Log($"  ✓ {name}: Found");
            return component;
        }
        else
        {
            Debug.LogError($"  ✗ {name}: MISSING!");
            return null;
        }
    }
}