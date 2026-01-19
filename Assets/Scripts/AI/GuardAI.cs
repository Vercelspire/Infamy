using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Main Guard AI Controller - Orchestrates all AI subsystems
/// This is the central hub that manages detection, movement, state machine, and MDP
/// </summary>
public class GuardAI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform flashlightTransform;
    [SerializeField] private PlayerMovementTracker playerTracker;

    [Header("Audio")]
    [SerializeField] private AudioClip detectionSound;
    [SerializeField] private AudioClip captureSound;

    // AI Subsystems
    private GuardStateMachine stateMachine;
    private GuardDetection detection;
    private GuardMovement movement;
    private GuardMDP mdp;

    // Components
    private NavMeshAgent agent;
    private AudioSource audioSource;
    private GuardHealth health;

    // Public accessors for subsystems
    public GuardStateMachine StateMachine => stateMachine;
    public GuardDetection Detection => detection;
    public GuardMovement Movement => movement;
    public GuardMDP MDP => mdp;
    public Transform Player => player;
    public PlayerMovementTracker PlayerTracker => playerTracker;
    public NavMeshAgent Agent => agent;

    void Awake()
    {
        // Get components
        agent = GetComponent<NavMeshAgent>();
        audioSource = GetComponent<AudioSource>();
        health = GetComponent<GuardHealth>();

        // Add missing components
        if (agent == null)
            agent = gameObject.AddComponent<NavMeshAgent>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        if (health == null)
            health = gameObject.AddComponent<GuardHealth>();

        // Configure agent for better responsiveness
        agent.acceleration = 12f;
        agent.angularSpeed = 180f;
        agent.stoppingDistance = 0.3f;
        agent.autoBraking = true;
    }

    void Start()
    {
        // Find player if not assigned
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
                Debug.Log($"{gameObject.name}: Found player");
            }
            else
            {
                Debug.LogError($"{gameObject.name}: Could not find player! Make sure player has 'Player' tag.");
            }
        }

        // Find player tracker
        if (playerTracker == null)
        {
            playerTracker = FindObjectOfType<PlayerMovementTracker>();
            if (playerTracker != null)
                Debug.Log($"{gameObject.name}: Found PlayerMovementTracker");
        }

        // Verify NavMeshAgent is on NavMesh
        if (agent != null && !agent.isOnNavMesh)
        {
            Debug.LogError($"{gameObject.name}: NavMeshAgent is not on NavMesh! Guard cannot move.");
            return;
        }

        // Initialize AI subsystems
        InitializeSubsystems();

        Debug.Log($"{gameObject.name}: AI systems initialized successfully");
    }

    void InitializeSubsystems()
    {
        // Create and initialize each subsystem
        detection = gameObject.AddComponent<GuardDetection>();
        detection.Initialize(this);

        movement = gameObject.AddComponent<GuardMovement>();
        movement.Initialize(this);

        mdp = gameObject.AddComponent<GuardMDP>();
        mdp.Initialize(this);

        stateMachine = gameObject.AddComponent<GuardStateMachine>();
        stateMachine.Initialize(this);
    }

    void Update()
    {
        if (player == null || health == null || health.IsDead()) return;

        // Verify subsystems initialized
        if (detection == null || mdp == null || stateMachine == null)
        {
            Debug.LogWarning($"{gameObject.name}: AI subsystems not initialized yet");
            return;
        }

        // Update all subsystems
        detection.UpdateDetection();
        mdp.UpdatePredictions();
        stateMachine.UpdateState();
    }

    void LateUpdate()
    {
        if (player == null || health == null || health.IsDead()) return;

        // Verify subsystems initialized
        if (detection == null || stateMachine == null) return;

        // Handle looking at player when detected
        if (detection.HasLineOfSight && stateMachine.CurrentState != GuardState.Patrol)
        {
            Vector3 lookDir = (player.position - transform.position).normalized;
            lookDir.y = 0;
            if (lookDir != Vector3.zero)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
            }
        }
    }

    // Collision-based damage to player (more reliable than triggers)
    void OnCollisionEnter(Collision collision)
    {
        if (health.IsDead()) return;

        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerHealth playerHealth = collision.gameObject.GetComponent<PlayerHealth>();
            if (playerHealth != null && !playerHealth.IsInvincible())
            {
                playerHealth.TakeDamage(1);
                Debug.Log($"{gameObject.name}: Damaged player on collision!");
            }
        }
    }

    void OnCollisionStay(Collision collision)
    {
        // Continuous damage when staying in contact (with invincibility frames handling)
        if (health.IsDead()) return;

        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerHealth playerHealth = collision.gameObject.GetComponent<PlayerHealth>();
            if (playerHealth != null && !playerHealth.IsInvincible())
            {
                playerHealth.TakeDamage(1);
            }
        }
    }

    // Play sound effects
    public void PlayDetectionSound()
    {
        if (detectionSound != null && audioSource != null)
            audioSource.PlayOneShot(detectionSound);
    }

    public void PlayCaptureSound()
    {
        if (captureSound != null && audioSource != null)
            audioSource.PlayOneShot(captureSound);
    }

    // Visualization for debugging
    void OnDrawGizmosSelected()
    {
        if (detection != null)
            detection.DrawGizmos();
        if (movement != null)
            movement.DrawGizmos();
    }

    // Public getters for UI/other systems
    public GuardState GetCurrentState() => stateMachine?.CurrentState ?? GuardState.Patrol;
    public bool HasLineOfSight() => detection?.HasLineOfSight ?? false;
}