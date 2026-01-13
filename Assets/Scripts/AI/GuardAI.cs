using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class GuardAI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform flashlightTransform; // child object representing flashlight

    // utilize player tracker script
    [SerializeField] private PlayerMovementTracker playerTracker;

    [Header("Detection Settings")]
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float detectionAngle = 45f; // half-angle of cone (90° total)
    [SerializeField] private float captureDistance = 1.5f;
    [SerializeField] private LayerMask obstacleLayer;

    [Header("Movement Settings")]
    [SerializeField] private float patrolSpeed = 3f;
    [SerializeField] private float chaseSpeed = 6f;
    [SerializeField] private Transform[] patrolPoints;


    [Header("MDP Settings")]
    [SerializeField] private float predictionWeight = 0.6f; // how much to trust prediction
    [SerializeField] private float historyWindow = 5f; // seconds of history to use
    [SerializeField] private int predictionSamples = 5;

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
    private Vector3 predictedPlayerPosition;
    private float searchTimer = 0f;
    private bool hasLineOfSight = false;
    private float timeWithoutSight = 0f;
    private float losePlayerTime = 5f;

    // capture variables
    private bool hasTriggeredGameOver = false;

    // detect coroutine control
    private bool detectCoroutineRunning = false;


    // MDP Variables
    private Dictionary<string, float> stateValues = new Dictionary<string, float>();
    private float discountFactor = 0.9f; // Gamma for MDP
    private Vector3 playerVelocity = Vector3.zero;
    private Vector3 lastPlayerPosition;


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

        // find player tracker
        if (playerTracker == null)
        {
            playerTracker = FindObjectOfType<PlayerMovementTracker>();
        }

        // setup initial patrol destination
        if (patrolPoints.Length > 0)
        {
            agent.SetDestination(patrolPoints[0].position);
        }

        // set patrol speed
        agent.speed = patrolSpeed;

        // init player pos for velocity calc
        if (player != null)
        {
            lastPlayerPosition = player.position;
        }

        InitializeMDP();
        ChangeState(GuardState.Patrol);
    }

    void Update()
    {
        // skip if no player found
        if (player == null) return;

        // check if player is detected
        CheckPlayerDetection();

        // predicts by calling checing velocity func
        UpdatePlayerVelocity();

        // update predicted pos for debug + mdp
        predictedPlayerPosition = PredictPlayerPosition();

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
                SearchBehaviorWithMDP();
                break;
            case GuardState.Capture:
                CaptureBehavior();
                break;
        }

        // debug visualization in scene view
        DrawDetectionCone();
    }

    void InitializeMDP()
    {
        // initialize state values for MDP
        stateValues["Patrol"] = 0f;
        stateValues["Detect"] = 5f;
        stateValues["Chase"] = 10f;
        stateValues["Search"] = 3f;
        stateValues["Capture"] = 100f;
    }

    // updated lplr's velocity
    void UpdatePlayerVelocity()
    {
        // if plr doesnt exist we return
        if (player == null) return;

        // basic physics d/t = v
        playerVelocity = (player.position - lastPlayerPosition) / Time.deltaTime;
        lastPlayerPosition = player.position;
    }


    Vector3 PredictPlayerPosition()
    {
        if (playerTracker == null)
        {
            // if no tracker
            return player.position + playerVelocity * 2f;
        }

        // we use movement tracker for sophisticated prediction
        Vector3 trackerPrediction = playerTracker.PredictNextPosition();

        // gets the recent positions for analysis
        List<Vector3> recentPositions = playerTracker.GetRecentPositions(predictionSamples);

        if (recentPositions.Count < 2)
        {
            return player.position;
        }

        // calculates average direction from history
        Vector3 avgDirection = Vector3.zero;
        for (int i = 1; i < recentPositions.Count; i++)
        {
            avgDirection += (recentPositions[i] - recentPositions[i - 1]);
        }
        avgDirection /= (recentPositions.Count - 1);

        // combine current velocity with past patterns
        Vector3 prediction = player.position +
                           (playerVelocity * (1f - predictionWeight) +
                            avgDirection * predictionWeight) * 2f;

        return prediction;
    }

    // KILL ME
    float CalculateStateReward(GuardState state)
    {
        // reward ig, we feed reward for what AI does for us
        float reward = 0f;
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        switch (state)
        {
            case GuardState.Patrol:
                reward = -0.1f; // small negative for time spent patrolling
                break;
            case GuardState.Detect:
                reward = 5f; // spotted player, we give it points
                break;
            case GuardState.Chase:
                reward = 10f - distanceToPlayer * 0.5f; // better when closer
                break;
            case GuardState.Search:
                reward = 2f - distanceToPlayer * 0.2f;
                break;
            case GuardState.Capture:
                reward = 100f; // maximum reward
                break;
        }

        return reward;
    }

    Vector3 SelectBestActionMDP()
    {
        // Here is the MDP Action Selection
        // We got 3 actions chase current, chase predicted, search last known

        Vector3 currentTarget = player.position;
        Vector3 predictedTarget = PredictPlayerPosition();
        Vector3 lastKnownTarget = lastKnownPlayerPosition;

        // calculate expected values for each action
        float currentValue = CalculateActionValue(currentTarget);
        float predictedValue = CalculateActionValue(predictedTarget) * predictionWeight;
        float lastKnownValue = CalculateActionValue(lastKnownTarget) * 0.3f;

        // select action with highest expected value, aids code we get it
        if (predictedValue > currentValue && predictedValue > lastKnownValue)
        {
            return predictedTarget;
        }
        else if (currentValue > lastKnownValue)
        {
            return currentTarget;
        }
        else
        {
            return lastKnownTarget;
        }
    }

    float CalculateActionValue(Vector3 targetPosition)
    {
        // calculate expected value of moving to target position
        float distance = Vector3.Distance(transform.position, targetPosition);
        float distanceToPlayerFromTarget = Vector3.Distance(targetPosition, player.position);

        // walue is higher when target is closer to player and reachable
        float value = 10f / (1f + distanceToPlayerFromTarget) - distance * 0.1f;

        // apply discount factor
        value *= discountFactor;

        return value;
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
                if (Physics.Raycast(transform.position + Vector3.up, directionToPlayer, out hit, detectionRange))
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

            // we sit random destination if patrol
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
        if (!detectCoroutineRunning)
        {
            detectCoroutineRunning = true;
            StartCoroutine(TransitionToChase());
        }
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

    void SearchBehaviorWithMDP()
    {
        // increment search timer
        searchTimer += Time.deltaTime;

        // search around last known position
        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            // we use prediction based off the func
            Vector3 searchTarget = PredictPlayerPosition();
            Vector3 randomOffset = Random.insideUnitSphere * searchRadius;
            randomOffset.y = 0;

            Vector3 searchPoint = searchTarget + randomOffset;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(searchPoint, out hit, searchRadius, NavMesh.AllAreas))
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
    bool IsAgentReady()
    {
        return agent != null && agent.isOnNavMesh;
    }

    IEnumerator TriggerGameOver()
    {
        // wait for 1 sec
        yield return new WaitForSeconds(1f);

        // find and notify gamemanager
        GameManager gameManager = FindObjectOfType<GameManager>();
        if (gameManager != null)
        {
            gameManager.GameOver();
        }
    }

    void ChangeState(GuardState newState)
    {
        // exit current state cleanup
        switch (currentState)
        {
            case GuardState.Detect:
                if (IsAgentReady())
                    agent.isStopped = false;
                detectCoroutineRunning = false;
                break;

            case GuardState.Search:
                searchTimer = 0f;
                break;
        }

        currentState = newState;

        // enter new state
        switch (newState)
        {
            case GuardState.Patrol:
                if (IsAgentReady())
                {
                    agent.speed = patrolSpeed;
                    agent.isStopped = false;

                    if (patrolPoints.Length > 0)
                        agent.SetDestination(patrolPoints[currentPatrolIndex].position);
                }
                timeWithoutSight = 0f;
                break;

            case GuardState.Detect:
                if (detectionSound != null && audioSource != null)
                    audioSource.PlayOneShot(detectionSound);
                break;

            case GuardState.Chase:
                if (IsAgentReady())
                {
                    agent.speed = chaseSpeed;
                    agent.isStopped = false;
                }
                break;

            case GuardState.Search:
                if (IsAgentReady())
                {
                    agent.speed = patrolSpeed;
                    agent.isStopped = false;
                }
                searchTimer = 0f;
                break;

            case GuardState.Capture:
                if (IsAgentReady())
                    agent.isStopped = true;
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

        // draw predicted position
        Debug.DrawLine(player.position, predictedPlayerPosition, Color.cyan);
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
        // draw predicted position in editor
        if (Application.isPlaying && player != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(predictedPlayerPosition, 0.5f);
        }
    }

    // public getters for ui
    public GuardState GetCurrentState() => currentState;
    public bool HasLineOfSight() => hasLineOfSight;
}
