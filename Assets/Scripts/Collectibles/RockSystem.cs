using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RockSystem : MonoBehaviour
{
    [Header("Throw Settings")]
    [SerializeField] private KeyCode aimKey = KeyCode.Mouse1;
    [SerializeField] private KeyCode throwKey = KeyCode.Mouse0;
    [SerializeField] private float throwForce = 15f;
    [SerializeField] private float throwCooldown = 0.5f;

    [Header("Hand Position")]
    [SerializeField] private Vector3 handOffset = new Vector3(0.5f, -0.3f, 0.5f);
    [SerializeField] private float maxThrowDistance = 100f;

    [Header("Trajectory Settings")]
    [SerializeField] private int trajectoryResolution = 30;
    [SerializeField] private float trajectoryMaxTime = 3f;
    [SerializeField] private Color trajectoryColor = Color.yellow;
    [SerializeField] private float trajectoryWidth = 0.1f;

    [Header("Projectile Settings")]
    [SerializeField] private float projectileSize = 0.5f;
    [SerializeField] private Color projectileColor = new Color(0.3f, 0.3f, 0.3f);

    private Transform player;
    private Camera playerCamera;
    private Hotbar hotbar; // Reference to Hotbar to check selected item
    private float lastThrowTime = 0f;
    private LineRenderer trajectoryLine;
    private Vector3 currentTargetPoint;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerCamera = playerObj.GetComponentInChildren<Camera>();
            Debug.Log("RockSystem: Found Player");
        }
        else
        {
            Debug.LogWarning("RockSystem: Player not found!");
        }

        // Find Hotbar
        hotbar = FindObjectOfType<Hotbar>();
        if (hotbar == null)
        {
            Debug.LogWarning("RockSystem: Hotbar not found! Rock throwing will not work properly.");
        }
        else
        {
            Debug.Log("RockSystem: Found Hotbar");
        }

        CreateTrajectoryLine();
    }

    void Update()
    {
        if (player == null || GameManager.Instance == null || hotbar == null) return;

        int rocksHeld = GameManager.Instance.GetRocksHeld();

        // we check if rocks are actually selected in hotbar
        bool rocksSelected = hotbar.IsItemSelected("rock");
        bool isAiming = Input.GetKey(aimKey);

        // checks to show the trajectory
        if (isAiming && rocksHeld > 0 && rocksSelected)
        {
            UpdateAimTarget();
            UpdateTrajectoryLine();
            trajectoryLine.enabled = true;
        }
        else
        {
            trajectoryLine.enabled = false;
        }

        // we throw rock ONLY when aiming AND have rocks AND rocks are selected
        if (Input.GetKeyDown(throwKey) && isAiming && rocksHeld > 0 && rocksSelected && Time.time >= lastThrowTime + throwCooldown)
        {
            ThrowRock();
        }
    }

    // create
    void CreateTrajectoryLine()
    {
        GameObject trajectoryObj = new GameObject("TrajectoryLine");
        trajectoryObj.transform.parent = transform;

        trajectoryLine = trajectoryObj.AddComponent<LineRenderer>();
        trajectoryLine.material = new Material(Shader.Find("Sprites/Default"));
        trajectoryLine.startColor = trajectoryColor;
        trajectoryLine.endColor = trajectoryColor;
        trajectoryLine.startWidth = trajectoryWidth;
        trajectoryLine.endWidth = trajectoryWidth;
        trajectoryLine.positionCount = trajectoryResolution;
        trajectoryLine.enabled = false;
        trajectoryLine.useWorldSpace = true;
    }

    void UpdateAimTarget()
    {
        if (playerCamera == null) return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, maxThrowDistance))
        {
            currentTargetPoint = hit.point;
        }
        else
        {
            currentTargetPoint = ray.origin + ray.direction * maxThrowDistance;
        }
    }


    // we updatethe trajectory line, this is better than last project
    void UpdateTrajectoryLine()
    {
        if (playerCamera == null) return;

        Vector3 handPos = playerCamera.transform.position +
                         playerCamera.transform.right * handOffset.x +
                         playerCamera.transform.up * handOffset.y +
                         playerCamera.transform.forward * handOffset.z;

        Vector3 direction = (currentTargetPoint - handPos).normalized;
        Vector3 velocity = direction * throwForce;

        int actualPoints = 0;
        for (int i = 0; i < trajectoryResolution; i++)
        {
            float t = (trajectoryMaxTime / trajectoryResolution) * i;
            Vector3 point = handPos + velocity * t + 0.5f * Physics.gravity * t * t;

            trajectoryLine.SetPosition(i, point);
            actualPoints = i + 1;

            if (i > 0)
            {
                Vector3 lastPoint = trajectoryLine.GetPosition(i - 1);

                if (Physics.SphereCast(lastPoint, 0.1f, (point - lastPoint).normalized,
                    out RaycastHit hit, Vector3.Distance(lastPoint, point)))
                {
                    if (!hit.collider.CompareTag("Player"))
                    {
                        trajectoryLine.SetPosition(i, hit.point);
                        actualPoints = i + 1;
                        break;
                    }
                }
            }
        }

        trajectoryLine.positionCount = actualPoints;
    }

    void ThrowRock()
    {
        // we create rock by throwing
        if (GameManager.Instance == null || playerCamera == null) return;

        GameManager.Instance.UseRock();
        lastThrowTime = Time.time;

        Vector3 handPos = playerCamera.transform.position +
                         playerCamera.transform.right * handOffset.x +
                         playerCamera.transform.up * handOffset.y +
                         playerCamera.transform.forward * handOffset.z;

        Vector3 direction = (currentTargetPoint - handPos).normalized;

        // turns rock into ball
        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.transform.position = handPos;
        projectile.transform.localScale = Vector3.one * projectileSize;
        projectile.tag = "RockProjectile";
        projectile.name = "Rock_Projectile";

        Renderer renderer = projectile.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = projectileColor;
        renderer.material = mat;

        Rigidbody rb = projectile.AddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.mass = 0.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.AddForce(direction * throwForce, ForceMode.Impulse);

        projectile.AddComponent<RockProjectile>();

        // destorys rock
        Destroy(projectile, 5f);

        Debug.Log($"RockSystem: Threw rock! Remaining: {GameManager.Instance.GetRocksHeld()}");
    }
}


// rock projectile
public class RockProjectile : MonoBehaviour
{
    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Guard"))
        {

            // subtract guard health when we throw rocks
            GuardHealth health = collision.gameObject.GetComponent<GuardHealth>();

            if (health == null)
            {
                // we call guard health
                health = collision.gameObject.AddComponent<GuardHealth>();
            }

            health.TakeDamage(1);
            Debug.Log("Rock hit guard!");

            Destroy(gameObject);
        }
        else
        {
            Destroy(gameObject, 0.5f);
        }
    }
}