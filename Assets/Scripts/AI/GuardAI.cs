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
        ChangeState(GuardState.Patrol);
    }

    void Update()
    {
        // skip if no player found
        if (player == null) return;

        // check if player is detected
        CheckPlayerDetection();

        // execute current state behavior
        switch (currentState)
        {
            case GuardState.Patrol:
                PatrolBehavior();
                break;
            case GuardState.Detect:
                DetectBehavior();
                break;
            case GuardState.Chase:
                ChaseBehavior();
                break;
            case GuardState.Search:
                SearchBehavior();
                break;
            case GuardState.Capture:
                CaptureBehavior();
                break;
        }

        // debug visualization in scene view
        DrawDetectionCone();
    }

    void CheckPlayerDetection()
    {
        // calculate direction and distance to player
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // check if player is within detection range
        if (distanceToPlayer <= detectionRange)
        {
            // check if player is within cone angle
            float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);

            if (angleToPlayer <= detectionAngle)
            {
                // check line of sight with raycast
                RaycastHit hit;
                if (Physics.Raycast(transform.position + Vector3.up, directionToPlayer, out hit, detectionRange, ~obstacleLayer))
                {
                    // check if raycast hit the player
                    if (hit.transform == player)
                    {
                        hasLineOfSight = true;
                        timeWithoutSight = 0f;
                        lastKnownPlayerPosition = player.position;

                        // transition to detect if in patrol
                        if (currentState == GuardState.Patrol)
                        {
                            ChangeState(GuardState.Detect);
                        }
                        // transition to chase if in search
                        else if (currentState == GuardState.Search)
                        {
                            ChangeState(GuardState.Chase);
                        }

                        return;
                    }
                }
            }
        }

        // lost line of sight
        if (hasLineOfSight)
        {
            hasLineOfSight = false;
        }

        // track time without sight during chase
        if (currentState == GuardState.Chase)
        {
            timeWithoutSight += Time.deltaTime;
        }
    }

    void PatrolBehavior()
    {
        // skip if no patrol points
        if (patrolPoints.Length == 0) return;

        // check if reached current waypoint
        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            // move to next patrol point in array
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
            agent.SetDestination(patrolPoints[currentPatrolIndex].position);
        }
    }

    void DetectBehavior()
    {
        // stop moving and "freeze" to alert
        agent.isStopped = true;

        // look at player
        Vector3 lookDirection = (player.position - transform.position).normalized;
        lookDirection.y = 0; // keep on horizontal plane
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection), Time.deltaTime * 5f);

        // automatically transition to chase after brief pause
        StartCoroutine(TransitionToChase());
    }

    IEnumerator TransitionToChase()
    {
        // wait half second before chasing
        yield return new WaitForSeconds(0.5f);
        ChangeState(GuardState.Chase);
    }

    void ChaseBehavior()
    {
        // check if close enough to capture
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer <= captureDistance)
        {
            // close enough - capture player
            ChangeState(GuardState.Capture);
            return;
        }

        // chase the player if we have line of sight
        if (hasLineOfSight)
        {
            // update destination to player's current position
            agent.SetDestination(player.position);
            lastKnownPlayerPosition = player.position;
        }
        else
        {
            // lost sight - go to last known position
            agent.SetDestination(lastKnownPlayerPosition);

            // if lost sight for too long, enter search mode
            if (timeWithoutSight >= losePlayerTime)
            {
                ChangeState(GuardState.Search);
            }
        }
    }

    void SearchBehavior()
    {
        // increment search timer
        searchTimer += Time.deltaTime;

        // search around last known position
        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            // pick random point near last known position
            Vector3 randomPoint = lastKnownPlayerPosition + Random.insideUnitSphere * searchRadius;
            randomPoint.y = transform.position.y; // keep same height

            // find valid navmesh position
            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomPoint, out hit, searchRadius, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }

        // return to patrol after search duration
        if (searchTimer >= searchDuration)
        {
            ChangeState(GuardState.Patrol);
        }
    }

    void CaptureBehavior()
    {
        // stop moving
        agent.isStopped = true;

        // trigger game over only once
        if (!hasTriggeredGameOver)
        {
            hasTriggeredGameOver = true;

            // play capture sound
            if (captureSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(captureSound);
            }

            // freeze player
            PlayerMovement playerMovement = player.GetComponent<PlayerMovement>();
            if (playerMovement != null)
            {
                playerMovement.FreezePlayer();
            }

            // trigger game over after short delay
            StartCoroutine(TriggerGameOver());
        }
    }

    IEnumerator TriggerGameOver()
    {
        // wait for dramatic effect
        yield return new WaitForSeconds(1f);

        // find and notify gamemanager
        GameManager gameManager = FindObjectOfType<GameManager>();
        if (gameManager != null)
        {
            gameManager.GameOver();
        }
        else
        {
            Debug.LogError("GameManager not found!");
        }
    }

    void ChangeState(GuardState newState)
    {
        // exit current state cleanup
        switch (currentState)
        {
            case GuardState.Detect:
                agent.isStopped = false;
                break;
            case GuardState.Search:
                searchTimer = 0f;
                break;
        }

        // enter new state
        currentState = newState;

        // setup new state
        switch (newState)
        {
            case GuardState.Patrol:
                agent.speed = patrolSpeed;
                agent.isStopped = false;
                timeWithoutSight = 0f;
                // go to current patrol point
                if (patrolPoints.Length > 0)
                {
                    agent.SetDestination(patrolPoints[currentPatrolIndex].position);
                }
                break;

            case GuardState.Detect:
                // play detection sound
                if (detectionSound != null && audioSource != null)
                {
                    audioSource.PlayOneShot(detectionSound);
                }
                break;

            case GuardState.Chase:
                agent.speed = chaseSpeed;
                agent.isStopped = false;
                break;

            case GuardState.Search:
                agent.speed = patrolSpeed;
                agent.isStopped = false;
                searchTimer = 0f;
                break;

            case GuardState.Capture:
                break;
        }

        Debug.Log($"Guard state changed to: {newState}");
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

    // public getters for ui
    public GuardState GetCurrentState() => currentState;
    public bool HasLineOfSight() => hasLineOfSight;
}