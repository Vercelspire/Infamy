using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyScript : MonoBehaviour
{
    public enum State { Patrolling, Chasing }
    public State currentState = State.Patrolling;

    [Header("Movement")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float turnSpeed = 120f;

    [Header("Sight")]
    public float sightRange = 5f;
    [Range(0, 360)] public float fieldOfView = 60f;
    [Tooltip("Multiplier applied to sightRange for forward-facing (FOV) raycasts")] public float forwardRangeMultiplier = 2f;
    [Tooltip("Multiplier applied to sightRange for short 360-degree proximity raycasts")] public float surroundRangeMultiplier = 0.25f;
    [Tooltip("Number of samples for the full 360 gizmo rays")] public int surroundSamples = 12;

    Transform playerTransform;
    NavMeshAgent agent;
    [Header("Debug")]
    public bool logMissingPlayerTag = true;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;
        else if (logMissingPlayerTag) Debug.LogWarning("EnemyScript: no GameObject with tag 'Player' found.");

        agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.updateRotation = false; // we handle rotation manually
        }
    }

    void Update()
    {
        switch (currentState)
        {
            case State.Patrolling:
                Patrol();
                if (CanSeePlayer())
                {
                    currentState = State.Chasing;
                }
                break;

            case State.Chasing:
                Chase();
                if (!CanSeePlayer())
                {
                    currentState = State.Patrolling;
                }
                break;
        }
    }

    void Patrol()
    {
        transform.Translate(Vector3.forward * patrolSpeed * Time.deltaTime);

        // turn away from obstacles
        Vector3 origin = transform.position + Vector3.up * 0.5f;
        RaycastHit hit;
        if (Physics.Raycast(origin, transform.forward, out hit, 1f))
        {
            float randomTurn = Random.Range(-110f, 110f);
            transform.Rotate(0f, randomTurn, 0f);
        }
    }

    void Chase()
    {
        if (playerTransform == null) return;
        // If a NavMeshAgent is present, use it for pathfinding (avoids obstacles)
        if (agent != null)
        {
            agent.speed = chaseSpeed;
            agent.SetDestination(playerTransform.position);
            // rotate toward movement direction for visuals
            Vector3 desiredVel = agent.desiredVelocity;
            if (desiredVel.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(new Vector3(desiredVel.x, 0f, desiredVel.z));
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }
            return;
        }

        // fallback: simple direct movement (may clip through obstacles)
        Vector3 direction = (playerTransform.position - transform.position).normalized;
        Quaternion targetRot = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.z));
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        transform.Translate(Vector3.forward * chaseSpeed * Time.deltaTime);
    }

    bool CanSeePlayer()
    {
        if (playerTransform == null) return false;

        Vector3 directionToPlayer = playerTransform.position - transform.position;
        float distanceToPlayer = directionToPlayer.magnitude;
        float forwardRange = sightRange * forwardRangeMultiplier;
        float surroundRange = sightRange * surroundRangeMultiplier;

        // quick 360-degree short-range detection (player very close)
        if (distanceToPlayer <= surroundRange)
        {
            Vector3 originClose = transform.position + Vector3.up * 1.0f;
            RaycastHit hitClose;
            // direct ray toward player (reliable close detect)
            if (Physics.Raycast(originClose, directionToPlayer.normalized, out hitClose, distanceToPlayer))
            {
                GameObject hitRoot = hitClose.collider.gameObject.transform.root.gameObject;
                if (hitRoot.CompareTag("Player") || hitClose.collider.gameObject.CompareTag("Player")) return true;
            }

            // additional 360-degree short rays for detection (and to visualize nearby probes)
            for (int i = 0; i < surroundSamples; i++)
            {
                float angle = (360f * i) / surroundSamples;
                Quaternion rot = Quaternion.AngleAxis(angle, transform.up);
                Vector3 dir = rot * transform.forward;
                if (Physics.Raycast(originClose, dir, out hitClose, surroundRange))
                {
                    GameObject hitRoot2 = hitClose.collider.gameObject.transform.root.gameObject;
                    if (hitRoot2.CompareTag("Player") || hitClose.collider.gameObject.CompareTag("Player")) return true;
                }
            }

            return false;
        }

        // if player is beyond the forward-facing effective range, they cannot be seen by FOV rays
        if (distanceToPlayer > forwardRange) return false;

        // field of view
        float halfFOV = fieldOfView * 0.5f;
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);
        if (angleToPlayer > halfFOV) return false;

        // raycasts
        RaycastHit hit;
        // raise ray origin to roughly head height to avoid hitting low obstacles
        Vector3 origin = transform.position + Vector3.up * 1.0f;
        // limit raycast distance to actual player distance (avoid hitting farther objects)
        if (Physics.Raycast(origin, directionToPlayer.normalized, out hit, distanceToPlayer))
        {
            // some player hierarchies may have colliders on child objects - compare tags on root
            GameObject hitRoot = hit.collider.gameObject.transform.root.gameObject;
            if (hitRoot.CompareTag("Player") || hit.collider.gameObject.CompareTag("Player"))
            {
                return true;
            }
            return false;
        }

        return false;
    }
     // me draw rays
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 origin = transform.position + Vector3.up * 0.5f;
        Gizmos.DrawWireSphere(origin, 0.05f);

        // draw FOV cone edges using forwardRange
        float forwardRange = sightRange * forwardRangeMultiplier;
        Quaternion leftRotation = Quaternion.AngleAxis(-fieldOfView * 0.5f, transform.up);
        Quaternion rightRotation = Quaternion.AngleAxis(fieldOfView * 0.5f, transform.up);
        Vector3 leftDir = leftRotation * transform.forward;
        Vector3 rightDir = rightRotation * transform.forward;

        Gizmos.color = Color.green;
        Gizmos.DrawRay(origin, leftDir.normalized * forwardRange);
        Gizmos.DrawRay(origin, rightDir.normalized * forwardRange);

        // draw FOV sample rays
        int samples = 6;
        for (int i = 0; i <= samples; i++)
        {
            float t = (float)i / samples;
            float angle = Mathf.Lerp(-fieldOfView * 0.5f, fieldOfView * 0.5f, t);
            Quaternion rot = Quaternion.AngleAxis(angle, transform.up);
            Vector3 dir = rot * transform.forward;
            Gizmos.color = Color.Lerp(Color.green, Color.red, t);
            Gizmos.DrawRay(origin, dir.normalized * forwardRange);
        }

        // draw short 360-degree surround rays using surroundRange
        float surroundRange = sightRange * surroundRangeMultiplier;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(origin, surroundRange);
        for (int i = 0; i < surroundSamples; i++)
        {
            float a = (360f * i) / surroundSamples;
            Quaternion r = Quaternion.AngleAxis(a, transform.up);
            Vector3 d = r * transform.forward;
            Gizmos.DrawRay(origin, d.normalized * surroundRange);
        }
    }
}
