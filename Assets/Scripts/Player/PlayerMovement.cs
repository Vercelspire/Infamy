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
    [Tooltip("Jump height in meters")]
    [SerializeField] float jumpHeight = 1.5f;
    [Tooltip("Gravity (negative value, e.g. -9.81)")]
    [SerializeField] float gravity = -9.81f;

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
    private PlayerHealth playerHealth;

    void Awake()
    {
        c = GetComponent<CharacterController>();
        if (c == null)
        {
            c = gameObject.AddComponent<CharacterController>();
        }

        c.radius = 0.5f;
        c.height = standingHeight;
        c.center = new Vector3(0, standingHeight / 2f, 0);

        halfHeight = c.height / 2f;
        currentSpeed = moveSpeed;

        playerHealth = GetComponent<PlayerHealth>();
    }

    void Update()
    {
        if (playerHealth != null && playerHealth.IsDead())
        {
            isFrozen = true;
            return;
        }

        if (isFrozen)
        {
            return;
        }

        HandleCrouch();
        HandleMovement();
    }

    void HandleCrouch()
    {
        if (Input.GetKeyDown(crouchKey))
        {
            isCrouching = !isCrouching;

            if (isCrouching)
            {
                float heightDiff = c.height - crouchHeight;
                c.height = crouchHeight;
                c.center = new Vector3(0, crouchHeight / 2f, 0);
                if (heightDiff > 0f)
                {
                    c.Move(Vector3.down * (heightDiff / 2f));
                }
                currentSpeed = crouchSpeed;
                halfHeight = crouchHeight / 2f;
            }
            else
            {
                if (CanStandUp())
                {
                    float heightDiff = standingHeight - c.height;
                    c.height = standingHeight;
                    c.center = new Vector3(0, standingHeight / 2f, 0);
                    if (heightDiff > 0f)
                    {
                        c.Move(Vector3.up * (heightDiff / 2f));
                    }

                    verticalVelocity = 0f;
                    uncrouchTimer = uncrouchGroundGrace;
                    currentSpeed = moveSpeed;
                    halfHeight = standingHeight / 2f;
                    Debug.Log("Standing up");
                }
                else
                {
                    Debug.Log("No room to stand");
                    isCrouching = true;
                }
            }
        }
    }

    bool CanStandUp()
    {
        float extraHeight = standingHeight - crouchHeight;
        Vector3 origin = transform.position + Vector3.up * crouchHeight;
        return !Physics.Raycast(origin, Vector3.up, extraHeight, groundMask);
    }

    void HandleMovement()
    {
        if (c == null) return;

        isGrounded = c.isGrounded;
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = 0f;
        }

        if (Input.GetButtonDown("Jump") && isGrounded && !isCrouching)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            isGrounded = false;
        }

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 horizontal = (transform.right * x + transform.forward * z) * currentSpeed;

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
        c.Move(velocity * Time.deltaTime);
    }

    // UPDATED: When frozen, LOAD GAME OVER SCENE
    public void FreezePlayer()
    {
        isFrozen = true;
        Debug.Log("Player has been frozen! Loading Game Over scene...");

        // Call GameManager to load Game Over scene
        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }

    public void UnfreezePlayer()
    {
        isFrozen = false;
    }

    public bool IsCrouching() => isCrouching;
    public bool IsFrozen() => isFrozen;

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 origin = transform.position + Vector3.up * (halfHeight + 0.05f);
        Gizmos.DrawLine(origin, origin + Vector3.down * (groundCheckDistance + halfHeight + 0.05f));
    }
}