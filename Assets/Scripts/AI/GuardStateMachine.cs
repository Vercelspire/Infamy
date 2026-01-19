using System.Collections;
using UnityEngine;

/// <summary>
/// Guard State Machine - Manages all AI states and transitions
/// States: Patrol -> Detect -> Chase -> Capture
///         Any state can go to Search if player is lost
/// </summary>
public enum GuardState { Patrol, Detect, Chase, Search, Capture }

public class GuardStateMachine : MonoBehaviour
{
    private GuardAI ai; // Calls Guard AI script, I guess "inject"
    public GuardState CurrentState { get; private set; } = GuardState.Patrol;

    [Header("State Timers")]
    [SerializeField] private float detectDuration = 0.8f; // timings
    [SerializeField] private float searchDuration = 8f; // timings
    [SerializeField] private float losePlayerTime = 3f; // timings

    // More variables
    private float stateTimer = 0f;
    private float timeWithoutSight = 0f;
    private bool detectCoroutineRunning = false;
    private bool hasTriggeredCapture = false;

    public void Initialize(GuardAI guardAI)
    {
        ai = guardAI;
        ChangeState(GuardState.Patrol);
    }

    // Effiecently updates States
    public void UpdateState()
    {
        stateTimer += Time.deltaTime;

        // Track time without line of sight during chase
        if (CurrentState == GuardState.Chase)
        {
            if (!ai.Detection.HasLineOfSight)
                timeWithoutSight += Time.deltaTime;
            else
                timeWithoutSight = 0f;
        }

        // Execute current state behavior
        switch (CurrentState)
        {
            case GuardState.Patrol:
                UpdatePatrol();
                break;
            case GuardState.Detect:
                UpdateDetect();
                break;
            case GuardState.Chase:
                UpdateChase();
                break;
            case GuardState.Search:
                UpdateSearch();
                break;
            case GuardState.Capture:
                UpdateCapture();
                break;
        }

        // Check for state transitions based on detection
        CheckTransitions();
    }

    void CheckTransitions()
    {
        float distToPlayer = Vector3.Distance(transform.position, ai.Player.position);

        // Capture transition - highest priority
        if (ai.Detection.IsInCaptureRange && CurrentState != GuardState.Capture)
        {
            ChangeState(GuardState.Capture);
            return;
        }

        // If currently in Capture and player moved out of capture range, go back to Chase
        if (CurrentState == GuardState.Capture && !ai.Detection.IsInCaptureRange)
        {
            ChangeState(GuardState.Chase);
            return;
        }

        // Detection transitions
        if (ai.Detection.HasLineOfSight)
        {
            if (CurrentState == GuardState.Patrol)
            {
                ChangeState(GuardState.Detect);
            }
            else if (CurrentState == GuardState.Search)
            {
                ChangeState(GuardState.Chase);
            }
        }

        // Lost player - transition to search
        if (CurrentState == GuardState.Chase && timeWithoutSight >= losePlayerTime)
        {
            ChangeState(GuardState.Search);
        }
    }

    // We update Patrol
    void UpdatePatrol()
    {
        ai.Movement.Patrol();
    }

    void UpdateDetect()
    {
        // Stop and look at player
        ai.Agent.isStopped = true;

        // Auto-transition to chase after detect duration
        if (!detectCoroutineRunning)
        {
            detectCoroutineRunning = true;
            StartCoroutine(TransitionToChase());
        }
    }

    // We transition to chase
    IEnumerator TransitionToChase()
    {
        yield return new WaitForSeconds(detectDuration);
        if (CurrentState == GuardState.Detect)
            ChangeState(GuardState.Chase);
    }

    // Updates the Chase
    void UpdateChase()
    {
        if (ai.Detection.HasLineOfSight)
        {
            // Direct chase based off prediction
            Vector3 targetPos = ai.MDP.GetBestChaseTarget();
            ai.Movement.ChaseTarget(targetPos);
        }
        else
        {
            // Move to last known position
            ai.Movement.MoveToLastKnown();
        }
    }

    // Updates the Search
    void UpdateSearch()
    {
        // Search behavior with MDP-guided positions
        if (stateTimer >= searchDuration)
        {
            ChangeState(GuardState.Patrol);
            return;
        }

        ai.Movement.SearchArea();
    }

    // Updates the Capture
    void UpdateCapture()
    {
        // ai.Agent.isStopped = true;

        if (!hasTriggeredCapture)
        {
            hasTriggeredCapture = true;

            // Triggers Capture sequence
            StartCoroutine(CaptureSequence());
        }
    }

    IEnumerator CaptureSequence()
    {
        ai.PlayCaptureSound();

        // Damage player immediately on capture

        // calls the PlayerHealth script
        PlayerHealth playerHealth = ai.Player.GetComponent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(1);
            Debug.Log($"{gameObject.name}: Captured player! Dealt damage.");


            // If PlayerHealth is 0 (We call the function)
            if (playerHealth.GetCurrentHealth() <= 0)
            {
                // Freeze player
                PlayerMovement playerMovement = ai.Player.GetComponent<PlayerMovement>();
                if (playerMovement != null)
                {
                    playerMovement.FreezePlayer();
                }

                // Waits 1 second
                yield return new WaitForSeconds(1f);

                // Trigger game over screen by calling GameManager
                GameManager gameManager = FindObjectOfType<GameManager>();
                if (gameManager != null)
                {
                    gameManager.GameOver();
                }
            }
            else
            {
                // Player is still alive after capture - transition to appropriate state
                yield return new WaitForSeconds(0.5f); // Brief pause after capture

                if (CurrentState == GuardState.Capture) // Make sure we're still in capture state
                {
                    // Check if we can still see the player
                    if (ai.Detection.HasLineOfSight)
                    {
                        ChangeState(GuardState.Chase);
                    }
                    else
                    {
                        ChangeState(GuardState.Search);
                    }
                }
            }
        }
    }

    // Change States
    public void ChangeState(GuardState newState)
    {
        // Exit current state
        OnStateExit(CurrentState);

        GuardState previousState = CurrentState;
        CurrentState = newState;
        stateTimer = 0f;

        // Enter new state
        OnStateEnter(newState, previousState);

        Debug.Log($"{gameObject.name}: {previousState} -> {newState}");
    }

    // Called when the AI exits a specific state
    void OnStateExit(GuardState state)
    {
        switch (state)
        {
            case GuardState.Detect:
                // Resume navigation when leaving the Detect state
                if (ai.Agent.isOnNavMesh)
                    ai.Agent.isStopped = false;

                // Mark that the Detect coroutine is no longer running
                detectCoroutineRunning = false;
                break;
            case GuardState.Search:
                // Reset the search timer when leaving the Search state
                stateTimer = 0f;
                break;
        }
    }

    // Called when the AI enters a specific state
    // Called when the AI enters a specific state
    void OnStateEnter(GuardState state, GuardState previousState)
    {
        switch (state)
        {
            case GuardState.Patrol:
                // Begin patrolling behavior
                ai.Movement.StartPatrol();
                timeWithoutSight = 0f;
                break;

            case GuardState.Detect:
                ai.PlayDetectionSound();
                break;

            case GuardState.Chase:
                ai.Movement.StartChase();
                break;

            case GuardState.Search:
                ai.Movement.StartSearch();
                stateTimer = 0f;
                break;

            case GuardState.Capture:
                // Temporarily stop AI for 0.5s
                if (ai.Agent.isOnNavMesh)
                {
                    StartCoroutine(TemporaryStop(0.5f));
                }

                // Reset capture trigger flag
                hasTriggeredCapture = false;
                break;
        }
    }
    // Coroutine to stop the AI for a short duration
    private IEnumerator TemporaryStop(float duration)
    {
        ai.Agent.isStopped = true;      // Stop movement
        yield return new WaitForSeconds(duration); // Wait for specified time
        ai.Agent.isStopped = false;     // Resume movement
    }
}