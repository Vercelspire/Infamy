using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float crouchSpeed = 2.5f;
    private float currentSpeed;

    [Header("Crouch")]
    [SerializeField] float standingHeight = 2f;
    [SerializeField] float crouchHeight = 1f;
    [SerializeField] KeyCode crouchKey = KeyCode.C;
    private bool isCrouching = false;

    [Header("Jump / Gravity")]
    [Tooltip("Jump height in meters")][SerializeField] float jumpHeight = 1.5f;
    [Tooltip("Gravity (negative value, e.g. -9.81)")][SerializeField] float gravity = -9.81f;

    [Header("Ground Check")]
    [SerializeField] float groundCheckDistance = 0.2f;
    [SerializeField] LayerMask groundMask = ~0;
    [Tooltip("Vertical offset applied when snapping to ground (use half-height of model)")]
    [SerializeField] float groundOffset = 0f;

    float verticalVelocity = 0f;
    bool isGrounded = false;
    float halfHeight = 0.5f;
    [Header("Crouch Settings")]
    [SerializeField] float uncrouchGroundGrace = 0.5f;
    float uncrouchTimer = 0f;
    private bool isFrozen = false;
    private CharacterController c;

    void Start()
    {
        // get or add CharacterController component
        c = GetComponent<CharacterController>();
        if (c == null)
        {
            c = gameObject.AddComponent<CharacterController>();
            c.radius = 0.5f;
            c.height = standingHeight;
            c.center = new Vector3(0, standingHeight / 2f, 0);
        }

        halfHeight = c.height / 2f;
        currentSpeed = moveSpeed;
    }

    void Update()
    {
        if (!isFrozen)
        {
            HandleCrouch();
            HandleMovement();
        }
    }

    void HandleCrouch()
    {
        // toggle crouch
        if (Input.GetKeyDown(crouchKey))
        {
            isCrouching = !isCrouching;

            if (isCrouching)
            {
                // lower height and shift controller down so feet remain grounded
                float heightDiffDown = c.height - crouchHeight;
                c.height = crouchHeight;
                c.center = new Vector3(0, crouchHeight / 2f, 0);
                if (heightDiffDown > 0f)
                {
                    c.Move(Vector3.down * (heightDiffDown / 2f));
                }
                currentSpeed = crouchSpeed;
                halfHeight = crouchHeight / 2f;
            }
            else
            {
                // check if there's room to stand
                if (CanStandUp())
                {
                    // restore standing height and shift controller up half the height difference
                    float heightDiffUp = standingHeight - c.height;
                    c.height = standingHeight;
                    c.center = new Vector3(0, standingHeight / 2f, 0);
                    if (heightDiffUp > 0f)
                    {
                        // make the controller centered at the transform
                        c.height = standingHeight;
                        c.center = Vector3.zero;
                        transform.position += Vector3.up * (standingHeight / 2f);
                    }
                    // start grace period to avoid immediate gravity pull
                    verticalVelocity = 0f;
                    uncrouchTimer = uncrouchGroundGrace;

                    currentSpeed = moveSpeed;
                    halfHeight = standingHeight / 2f;
                    Debug.Log("standing up");
                }
                else
                {
                    Debug.Log("no room to stand");
                    // can't stand up, stay crouched
                    isCrouching = true;
                }
            }
        }
    }

    bool CanStandUp()
    {
        // raycast upward to check if there's room to stand
        float extraHeight = standingHeight - crouchHeight;
        Vector3 origin = transform.position + Vector3.up * crouchHeight;

        return !Physics.Raycast(origin, Vector3.up, extraHeight, groundMask);
    }

    void HandleMovement()
    {
        // use CharacterController's built-in ground check
        isGrounded = c.isGrounded;

        // keep vertical velocity stable while grounded to avoid micro-bounces
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = 0f;
        }

        // Jump (can't jump while crouching)
        if (Input.GetButtonDown("Jump") && isGrounded && !isCrouching)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            isGrounded = false; // avoid immediate re-grounding
        }

        // horizontal movement
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 horizontal = (transform.right * x + transform.forward * z) * currentSpeed;

        // apply gravity, but suppress briefly after uncrouching to avoid instant sink
        if (uncrouchTimer > 0f)
        {
            uncrouchTimer -= Time.deltaTime;
            verticalVelocity = 0f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 velocity = horizontal + Vector3.up * verticalVelocity;

        // move using CharacterController (handles collisions automatically)
        c.Move(velocity * Time.deltaTime);
    }

    public void FreezePlayer()
    {
        isFrozen = true;
        Debug.Log("Player has been frozen!");
    }

    public void UnfreezePlayer()
    {
        isFrozen = false;
    }

    public bool IsCrouching()
    {
        return isCrouching;
    }

    public bool IsFrozen()
    {
        return isFrozen;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 origin = transform.position + Vector3.up * (halfHeight + 0.05f);
        Gizmos.DrawLine(origin, origin + Vector3.down * (groundCheckDistance + halfHeight + 0.05f));
    }
}