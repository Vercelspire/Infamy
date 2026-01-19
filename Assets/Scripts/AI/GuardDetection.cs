using UnityEngine;

/// <summary>
/// Guard Detection System - Handles vision cone, line of sight, and player detection
/// Uses multiple detection zones for more realistic AI
/// </summary>
public class GuardDetection : MonoBehaviour
{
    private GuardAI ai;

    [Header("Detection Zones")]
    [SerializeField] private float alertRange = 12f;      // Can see player here
    [SerializeField] private float chaseRange = 15f;      // Will continue chasing
    [SerializeField] private float captureDistance = 1.8f; // Close enough to capture

    [Header("Vision Cone")]
    [SerializeField] private float detectionAngle = 60f;   // Half-angle (120° total)
    [SerializeField] private float peripheralAngle = 90f;  // Wider peripheral vision

    [Header("Detection Settings")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float detectionHeight = 1f;
    [SerializeField] private float updateRate = 0.1f;      // Update 10 times per second

    // Detection state
    public bool HasLineOfSight { get; private set; } // Whether we are line of sight (lplr)
    public bool IsInCaptureRange { get; private set; } // Whether lplr is in capture range
    public Vector3 LastKnownPosition { get; private set; } // Prediction based off lplr position
    public float TimeSinceLastSeen { get; private set; } 

    private float nextUpdateTime = 0f; 
    private float distanceToPlayer;

    public void Initialize(GuardAI guardAI)
    {
        ai = guardAI;
        LastKnownPosition = transform.position;
    }

    public void UpdateDetection()
    {
        if (ai.Player == null) return;

        // Update at fixed rate for performance
        if (Time.time < nextUpdateTime) return;
        nextUpdateTime = Time.time + updateRate;

        distanceToPlayer = Vector3.Distance(transform.position, ai.Player.position);

        // Check capture range first (most important)
        IsInCaptureRange = distanceToPlayer <= captureDistance;

        // Check line of sight
        bool hadLineOfSight = HasLineOfSight;
        HasLineOfSight = CheckLineOfSight();

        // Update last known position
        if (HasLineOfSight)
        {
            LastKnownPosition = ai.Player.position;
            TimeSinceLastSeen = 0f;
        }
        else
        {
            TimeSinceLastSeen += updateRate;
        }

        // Debug info
        if (HasLineOfSight && !hadLineOfSight)
        {
            Debug.Log($"{gameObject.name}: Player spotted at {distanceToPlayer:F1}m!");
        }
    }

    bool CheckLineOfSight()
    {
        // Distance check first (cheapest)
        if (distanceToPlayer > chaseRange)
            return false;

        Vector3 directionToPlayer = (ai.Player.position - transform.position).normalized;
        Vector3 eyePosition = transform.position + Vector3.up * detectionHeight;

        // Angle check - use different angles based on distance
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);
        float maxAngle = distanceToPlayer < alertRange * 0.5f ? peripheralAngle : detectionAngle;

        if (angleToPlayer > maxAngle)
            return false;

        // Raycast for obstacles
        RaycastHit hit;
        Vector3 targetPosition = ai.Player.position + Vector3.up * detectionHeight;
        Vector3 rayDirection = (targetPosition - eyePosition).normalized;
        float rayDistance = Vector3.Distance(eyePosition, targetPosition);

        if (Physics.Raycast(eyePosition, rayDirection, out hit, rayDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            // Check if we hit the player or something else
            if (hit.transform == ai.Player || hit.transform.IsChildOf(ai.Player))
            {
                return true;
            }
            // If we hit something else, no line of sight
            return false;
        }

        // No obstacles, we can see player
        return true;
    }

    public float GetDistanceToPlayer()
    {
        return distanceToPlayer;
    }

    public void DrawGizmos()
    {
        if (ai == null || ai.Player == null) return;

        // Draw detection ranges
        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, alertRange);

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, chaseRange);

        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, captureDistance);

        // Draw vision cone
        Vector3 forward = transform.forward * alertRange;
        Vector3 leftBoundary = Quaternion.Euler(0, -detectionAngle, 0) * forward;
        Vector3 rightBoundary = Quaternion.Euler(0, detectionAngle, 0) * forward;

        Gizmos.color = HasLineOfSight ? Color.red : Color.yellow;
        Gizmos.DrawLine(transform.position, transform.position + forward);
        Gizmos.DrawLine(transform.position, transform.position + leftBoundary);
        Gizmos.DrawLine(transform.position, transform.position + rightBoundary);

        // Draw line to player if detected
        if (HasLineOfSight)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position + Vector3.up, ai.Player.position + Vector3.up);
        }

        // Draw last known position
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(LastKnownPosition, 0.5f);
    }
}