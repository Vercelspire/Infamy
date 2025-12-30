using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 5f;

    [Header("Jump / Gravity")]
    [Tooltip("Jump height in meters")] [SerializeField] float jumpHeight = 1.5f;
    [Tooltip("Gravity (negative value, e.g. -9.81)")] [SerializeField] float gravity = -9.81f;

    [Header("Ground Check")]
    [SerializeField] float groundCheckDistance = 0.2f;
    [SerializeField] LayerMask groundMask = ~0;
    [Tooltip("Vertical offset applied when snapping to ground (use half-height of model)")]
    [SerializeField] float groundOffset = 0f;

    float verticalVelocity = 0f;
    bool isGrounded = false;
    float halfHeight = 0.5f;

    void Start()
    {
        Collider c = GetComponent<Collider>();
        if (c != null)
        {
            halfHeight = c.bounds.extents.y;
        }
    }

    void Update()
    {
        HandleMovement();
    }

    void HandleMovement()
    {
        // floor check - cast from the object's center down to check if ground is within halfHeight + buffer
        Vector3 origin = transform.position;
        RaycastHit hit;
        float rayMax = halfHeight + groundCheckDistance;
        isGrounded = Physics.Raycast(origin, Vector3.down, out hit, rayMax, groundMask);

        // keep vertical velocity stable while grounded to avoid micro-bounces
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = 0f;
        }

        // Jump
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            isGrounded = false; // avoid immediate re-grounding
        }

        // horizontal movement
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 horizontal = (transform.right * x + transform.forward * z) * moveSpeed;

        // always apply gravity
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontal + Vector3.up * verticalVelocity;
        transform.position += velocity * Time.deltaTime;

        // snap to ground only when above the ground by a small threshold
        if (isGrounded && verticalVelocity <= 0f && hit.collider != null)
        {
            float targetY = hit.point.y + halfHeight + groundOffset;
            float diff = transform.position.y - targetY;
            if (diff > 0.01f)
            {
                Vector3 p = transform.position;
                p.y = targetY;
                transform.position = p;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 origin = transform.position + Vector3.up * (halfHeight + 0.05f);
        Gizmos.DrawLine(origin, origin + Vector3.down * (groundCheckDistance + halfHeight + 0.05f));
    }
}
