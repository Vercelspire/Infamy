using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 5f;


    [Header("Jump / Gravity")]
    [Tooltip("Jump height in meters")] [SerializeField] float jumpHeight = 1.5f;
    [Tooltip("Gravity (negative value, e.g. -9.81)")] [SerializeField] float gravity = -9.81f;

    [Header("Ground Check (unused with CharacterController)")]
    [SerializeField] float groundCheckDistance = 0.2f;
    [SerializeField] LayerMask groundMask = ~0;
    [Tooltip("Vertical offset applied when snapping to ground (use half-height of model)")]
    [SerializeField] float groundOffset = 0f;

    float verticalVelocity = 0f;
    float halfHeight = 0.5f;
    CharacterController cc;
    Rigidbody rb;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        Collider c = GetComponent<Collider>();
        if (c != null)
        {
            halfHeight = c.bounds.extents.y;
        }

        // If a Rigidbody exists on this GameObject, freeze rotation to avoid
        // physics-driven spinning while using the CharacterController.
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints.FreezeRotation;
        }
    }

    void Update()
    {
        HandleMovement();
    }

    void HandleMovement()
    {
        // input
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 horizontal = (transform.right * x + transform.forward * z) * moveSpeed;

        // hadling
        if (cc.isGrounded && verticalVelocity < 0f)
        {
            // keep grounded
            verticalVelocity = -1f;
        }

        // Jump
        if (Input.GetButtonDown("Jump") && cc.isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        // gravity
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontal + Vector3.up * verticalVelocity;

        // Move the CharacterController fur ceolissions
        cc.Move(velocity * Time.deltaTime);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 origin = transform.position + Vector3.up * (halfHeight + 0.05f);
        Gizmos.DrawLine(origin, origin + Vector3.down * (groundCheckDistance + halfHeight + 0.05f));
    }
}