using UnityEngine;
using UnityEngine.AI;
using static UnityEngine.UIElements.UxmlAttributeDescription;

/// <summary>
/// Guard Movement System - Handles all navigation and movement behaviors
/// Integrates with NavMesh for pathfinding
/// </summary>
public class GuardMovement : MonoBehaviour
{
    private GuardAI ai;

    [Header("Movement Speeds")]
    [SerializeField] private float patrolSpeed = 3.5f; // Patrol Speed
    [SerializeField] private float chaseSpeed = 7f; // Chase Speed
    [SerializeField] private float searchSpeed = 4.5f; // Search Speed

    [Header("Patrol Settings")]
    [SerializeField] private Transform[] patrolPoints;  // List of Patrol Points
    [SerializeField] private float waypointReachDistance = 1f; 
    [SerializeField] private float patrolWaitTime = 1.5f;

    [Header("Search Settings")]
    [SerializeField] private float searchRadius = 8f; // Search Aura Radius
    [SerializeField] private int searchPointsToCheck = 5;

    // More Variables

    private int currentPatrolIndex = 0;
    private float patrolWaitTimer = 0f;
    private bool isWaitingAtWaypoint = false;
    private int searchAttempts = 0;

    public void Initialize(GuardAI guardAI)
    {
        ai = guardAI;
        Debug.Log($"{guardAI.gameObject.name}: GuardMovement initialized");
    }

    public void StartPatrol()
    {
        SetSpeed(patrolSpeed);
        ai.Agent.isStopped = false;

        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            Debug.Log($"{ai.gameObject.name}: Starting patrol with {patrolPoints.Length} points");
            GoToPatrolPoint(currentPatrolIndex);
        }
        else
        {
            Debug.LogWarning($"{ai.gameObject.name}: No patrol points assigned! Guard will not move.");
        }
    }

    // Chase
    public void StartChase()
    {
        SetSpeed(chaseSpeed);
        ai.Agent.isStopped = false;
    }

    // Search
    public void StartSearch()
    {
        SetSpeed(searchSpeed);
        ai.Agent.isStopped = false;
        searchAttempts = 0;
    }

    // Patrol
    public void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            // No patrol points -> just idle
            return;
        }

        // Check if waiting at waypoint
        if (isWaitingAtWaypoint)
        {
            patrolWaitTimer += Time.deltaTime;
            if (patrolWaitTimer >= patrolWaitTime)
            {
                isWaitingAtWaypoint = false;
                MoveToNextPatrolPoint();
            }
            return;
        }

        // Check if reached current waypoint
        if (!ai.Agent.pathPending && ai.Agent.remainingDistance <= waypointReachDistance)
        {
            // Start waiting at this waypoint
            isWaitingAtWaypoint = true;
            patrolWaitTimer = 0f;
        }
    }

    // Moves to next Patrol point
    void MoveToNextPatrolPoint()
    {
        currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
        GoToPatrolPoint(currentPatrolIndex);
    }

    // We set Guard to go to that Patrol Point
    void GoToPatrolPoint(int index)
    {
        if (patrolPoints[index] != null && ai.Agent.isOnNavMesh)
        {
            ai.Agent.SetDestination(patrolPoints[index].position);
            Debug.Log($"{ai.gameObject.name}: Moving to patrol point {index} at {patrolPoints[index].position}");
        }
        else
        {
            if (!ai.Agent.isOnNavMesh)
                Debug.LogError($"{ai.gameObject.name}: Cannot set destination - not on NavMesh!");
            else
                Debug.LogError($"{ai.gameObject.name}: Patrol point {index} is null!");
        }
    }

    // We chase Target
    public void ChaseTarget(Vector3 targetPosition)
    {
        if (!ai.Agent.isOnNavMesh) return;

        // Update destination every frame for responsive chase
        if (ai.Agent.destination != targetPosition)
        {
            ai.Agent.SetDestination(targetPosition);
        }
    }

    // We move to last unknown
    public void MoveToLastKnown()
    {
        if (!ai.Agent.isOnNavMesh) return;

        Vector3 lastKnown = ai.Detection.LastKnownPosition;
        if (ai.Agent.destination != lastKnown)
        {
            ai.Agent.SetDestination(lastKnown);
        }
    }

    // We search the area/Maze
    public void SearchArea()
    {
        if (!ai.Agent.isOnNavMesh) return;

        // Move to new search point when reaching current one
        if (!ai.Agent.pathPending && ai.Agent.remainingDistance <= 1f)
        {
            searchAttempts++;

            if (searchAttempts >= searchPointsToCheck)
            {
                // Searched enough, let state machine handle transition
                return;
            }

            Vector3 searchPoint = GetSearchPoint();
            ai.Agent.SetDestination(searchPoint);
        }
    }

    Vector3 GetSearchPoint()
    {
        // Use MDP prediction for smarter search
        Vector3 predictedPos = ai.MDP.PredictPlayerPosition();
        Vector3 randomOffset = Random.insideUnitSphere * searchRadius;
        randomOffset.y = 0;

        Vector3 searchTarget = predictedPos + randomOffset;

        // Sample NavMesh to ensure valid position
        NavMeshHit hit;
        if (NavMesh.SamplePosition(searchTarget, out hit, searchRadius, NavMesh.AllAreas))
        {
            return hit.position;
        }

        // Fallback to last known position
        return ai.Detection.LastKnownPosition;
    }

    // We set speed of the AI
    void SetSpeed(float speed)
    {
        if (ai.Agent != null)
            ai.Agent.speed = speed;
    }

    // We set Patrol Points
    public void SetPatrolPoints(Transform[] points)
    {
        patrolPoints = points;
        currentPatrolIndex = 0;

        // Debugging basically if / else

        /*
            if (ai != null)
                use ai.gameObject.name
            else
                use "Guard"
        */
        Debug.Log($"{(ai != null ? ai.gameObject.name : "Guard")}: Set {points.Length} patrol points");

        // Log first patrol point position
        if (points.Length > 0)
        {
            Debug.Log($"  First patrol point at: {points[0].position}");
        }
    }


    // Debugging
    public void DrawGizmos()
    {
        // Draw patrol path
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] != null)
                {
                    Gizmos.DrawWireSphere(patrolPoints[i].position, 0.5f);

                    int nextIndex = (i + 1) % patrolPoints.Length;
                    if (patrolPoints[nextIndex] != null)
                    {
                        Gizmos.DrawLine(patrolPoints[i].position, patrolPoints[nextIndex].position);
                    }
                }
            }

            // Highlight current patrol target
            if (currentPatrolIndex < patrolPoints.Length && patrolPoints[currentPatrolIndex] != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(patrolPoints[currentPatrolIndex].position, 0.7f);
            }
        }

        // Draw current path
        if (ai != null && ai.Agent != null && ai.Agent.hasPath)
        {
            Gizmos.color = Color.blue;
            Vector3[] path = ai.Agent.path.corners;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Gizmos.DrawLine(path[i], path[i + 1]);
            }
        }
    }
}