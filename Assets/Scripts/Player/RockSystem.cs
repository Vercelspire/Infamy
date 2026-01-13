using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RockSystem : MonoBehaviour
{
    [Header("Rock Prefab")]
    [SerializeField] private GameObject rockPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private int numberOfRocks = 50;
    [SerializeField] private float spawnHeight = 0.3f;
    [SerializeField] private int maxSpawnAttempts = 100;

    [Header("Pickup Settings")]
    [SerializeField] private float pickupRange = 2f;
    [SerializeField] private KeyCode pickupKey = KeyCode.E;

    [Header("Throw Settings")]
    [SerializeField] private KeyCode throwKey = KeyCode.Mouse0; // left click
    [SerializeField] private float throwForce = 15f;
    [SerializeField] private float throwCooldown = 0.5f;

    [Header("UI")]
    [SerializeField] private UnityEngine.UI.Text rockCountText;

    private MazeGenerator mazeGenerator;
    private Transform player;
    private Camera playerCamera;
    private List<GameObject> rocksInWorld = new List<GameObject>();

    private int rocksHeld = 0;
    private float lastThrowTime = 0f;

    void Start()
    {
        mazeGenerator = GetComponent<MazeGenerator>();

        if (mazeGenerator == null)
        {
            Debug.LogError("RockSystem requires MazeGenerator!");
            return;
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerCamera = playerObj.GetComponentInChildren<Camera>();
        }

        StartCoroutine(WaitAndSpawnRocks());
    }

    void Update()
    {
        if (player == null) return;

        // pickup rocks
        if (Input.GetKeyDown(pickupKey))
        {
            TryPickupRock();
        }

        // throw rocks
        if (Input.GetKeyDown(throwKey) && rocksHeld > 0 && Time.time >= lastThrowTime + throwCooldown)
        {
            ThrowRock();
        }

        UpdateUI();
    }

    IEnumerator WaitAndSpawnRocks()
    {
        yield return new WaitForSeconds(1f);
        SpawnRocks();
    }

    void SpawnRocks()
    {
        int width = mazeGenerator.width;
        int height = mazeGenerator.height;
        float wallSize = mazeGenerator.wallSize;

        for (int i = 0; i < numberOfRocks; i++)
        {
            for (int attempt = 0; attempt < maxSpawnAttempts / numberOfRocks; attempt++)
            {
                int randomX = Random.Range(1, width - 1);
                int randomY = Random.Range(1, height - 1);

                Vector3 position = new Vector3(randomX * wallSize, spawnHeight, randomY * wallSize);

                if (IsPositionValid(position))
                {
                    GameObject rock = CreateRock(position);
                    rocksInWorld.Add(rock);
                    break;
                }
            }
        }

        Debug.Log($"Spawned {rocksInWorld.Count} rocks");
    }

    GameObject CreateRock(Vector3 position)
    {
        GameObject rock;

        if (rockPrefab != null)
        {
            rock = Instantiate(rockPrefab, position, Quaternion.identity);
        }
        else
        {
            rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.transform.position = position;
            rock.transform.localScale = Vector3.one * 0.3f;

            Renderer renderer = rock.GetComponent<Renderer>();
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.5f, 0.5f, 0.5f);
            renderer.material = mat;
        }

        rock.tag = "Rock";
        rock.name = "Rock";
        rock.transform.parent = transform;

        return rock;
    }

    void TryPickupRock()
    {
        GameObject nearestRock = null;
        float nearestDistance = pickupRange;

        foreach (GameObject rock in rocksInWorld)
        {
            if (rock != null)
            {
                float distance = Vector3.Distance(player.position, rock.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestRock = rock;
                }
            }
        }

        if (nearestRock != null)
        {
            rocksHeld++;
            rocksInWorld.Remove(nearestRock);
            Destroy(nearestRock);
            Debug.Log($"Picked up rock! Total: {rocksHeld}");
        }
    }

    void ThrowRock()
    {
        rocksHeld--;
        lastThrowTime = Time.time;

        // create projectile
        Vector3 spawnPos = playerCamera != null ? playerCamera.transform.position : player.position + Vector3.up;
        Vector3 direction = playerCamera != null ? playerCamera.transform.forward : player.forward;

        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.transform.position = spawnPos;
        projectile.transform.localScale = Vector3.one * 0.2f;
        projectile.tag = "RockProjectile";

        Renderer renderer = projectile.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.4f, 0.4f, 0.4f);
        renderer.material = mat;

        Rigidbody rb = projectile.AddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.AddForce(direction * throwForce, ForceMode.Impulse);

        RockProjectile rockScript = projectile.AddComponent<RockProjectile>();

        Destroy(projectile, 5f);

        Debug.Log($"Threw rock! Remaining: {rocksHeld}");
    }

    // we see if pos is valid
    bool IsPositionValid(Vector3 position)
    {
        // we check radius
        float checkRadius = 0.3f;
        Collider[] colliders = Physics.OverlapSphere(position, checkRadius);

        foreach (Collider col in colliders)
        {
            if (col.gameObject.CompareTag("Wall") || col.gameObject.isStatic)
            {
                return false;
            }
        }

        return true;
    }

    // we update ui
    void UpdateUI()
    {
        if (rockCountText != null)
        {
            rockCountText.text = $"Rocks: {rocksHeld}";
        }
    }

    public int GetRocksHeld() => rocksHeld;
}

// rock projectiles
public class RockProjectile : MonoBehaviour
{
    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Guard"))
        {
            GuardHealth health = collision.gameObject.GetComponent<GuardHealth>();
            if (health == null)
            {
                health = collision.gameObject.AddComponent<GuardHealth>();
            }

            health.TakeDamage(1);
            Destroy(gameObject);
        }
    }
}