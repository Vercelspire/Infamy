using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class GuardAI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform flashlightTransform; // child object representing flashlight

    [Header("Detection Settings")]
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float detectionAngle = 45f; // half-angle of cone (90° total)
    [SerializeField] private float captureDistance = 1.5f;
    [SerializeField] private LayerMask obstacleLayer;

    [Header("Movement Settings")]
    [SerializeField] private float patrolSpeed = 3f;
    [SerializeField] private float chaseSpeed = 6f;
    [SerializeField] private Transform[] patrolPoints;

    [Header("Search Settings")]
    [SerializeField] private float searchDuration = 5f;
    [SerializeField] private float searchRadius = 5f;

    [Header("Audio")]
    [SerializeField] private AudioClip detectionSound;
    [SerializeField] private AudioClip captureSound;

    // state machine
    public enum GuardState { Patrol, Detect, Chase, Search, Capture }
    private GuardState currentState = GuardState.Patrol;

    // components
    private NavMeshAgent agent;
    private AudioSource audioSource;

    // patrol variables
    private int currentPatrolIndex = 0;

    // chase/search variables
    private Vector3 lastKnownPlayerPosition;
    private float searchTimer = 0f;
    private bool hasLineOfSight = false;
    private float timeWithoutSight = 0f;
    private float losePlayerTime = 5f; // time before returning to patrol

    // capture variables
    private bool hasTriggeredGameOver = false;

    void Start()
    {
        // get navmesh agent component
        agent = GetComponent<NavMeshAgent>();
        audioSource = GetComponent<AudioSource>();

        // add components if missing
        if (agent == null)
        {
            agent = gameObject.AddComponent<NavMeshAgent>();
        }

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // find player if not assigned
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }

        // setup initial patrol destination
        if (patrolPoints.Length > 0)
        {
            agent.SetDestination(patrolPoints[0].position);
        }

        // set patrol speed
        agent.speed = patrolSpeed;
    }

    void Update()
    {

    }
    // visualization for debugging in scene view
    void DrawDetectionCone()
    {
        if (player == null) return;

        // draw detection range line
        Debug.DrawLine(transform.position, transform.position + transform.forward * detectionRange, Color.yellow);

        // draw cone edges
        Vector3 leftBoundary = Quaternion.Euler(0, -detectionAngle, 0) * transform.forward * detectionRange;
        Vector3 rightBoundary = Quaternion.Euler(0, detectionAngle, 0) * transform.forward * detectionRange;

        Debug.DrawLine(transform.position, transform.position + leftBoundary, Color.yellow);
        Debug.DrawLine(transform.position, transform.position + rightBoundary, Color.yellow);

        // draw line to player if detected
        if (hasLineOfSight)
        {
            Debug.DrawLine(transform.position + Vector3.up, player.position + Vector3.up, Color.red);
        }
    }

    void OnDrawGizmosSelected()
    {
        // draw detection cone in editor
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);

        Vector3 forward = transform.forward * detectionRange;
        Vector3 left = Quaternion.Euler(0, -detectionAngle, 0) * forward;
        Vector3 right = Quaternion.Euler(0, detectionAngle, 0) * forward;

        Gizmos.DrawLine(transform.position, transform.position + left);
        Gizmos.DrawLine(transform.position, transform.position + right);

        // draw capture range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, captureDistance);

        // draw patrol points and paths
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] != null)
                {
                    // draw waypoint sphere
                    Gizmos.DrawWireSphere(patrolPoints[i].position, 0.5f);

                    // draw line to next point
                    int nextIndex = (i + 1) % patrolPoints.Length;
                    if (patrolPoints[nextIndex] != null)
                    {
                        Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[nextIndex].position);
                    }
                }
            }
        }
    }
}