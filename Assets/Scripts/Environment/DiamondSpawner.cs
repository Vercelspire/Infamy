using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DiamondSpawner : MonoBehaviour
{
    [Header("Diamond Prefab")]
    [SerializeField] private GameObject diamondPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnHeight = 1f;
    [SerializeField] private int maxSpawnAttempts = 50;

    [Header("Multiple Diamonds")]
    [SerializeField] private int numberOfDiamonds = 7; // how many diamonds to spawn

    [Header("Manual Pickup")]
    [SerializeField] private bool useManualPickup = false; // toggle R key pickup
    [SerializeField] private KeyCode pickupKey = KeyCode.R;
    [SerializeField] private float pickupRange = 2f;

    [Header("UI References")]
    [SerializeField] private UnityEngine.UI.Text diamondCountText;
    [SerializeField] private UnityEngine.UI.Text bagStatusText;

    private List<GameObject> spawnedDiamonds = new List<GameObject>();
    private int diamondsCollected = 0;
    private int maxDiamondsForEscape = 7;
    // reference to maze generator on same gameobject
    private MazeGenerator mazeGenerator;
    public Vector3 rotationAngle;

    void Start()
    {
        // get the maze generator component
        mazeGenerator = GetComponent<MazeGenerator>();

        if (mazeGenerator == null)
        {
            Debug.LogError("DiamondSpawner requires MazeGenerator component on the same GameObject!");
            return;
        }

        // wait for maze to generate, then spawn diamond
        StartCoroutine(WaitAndSpawnDiamond());
    }

    IEnumerator WaitAndSpawnDiamond()
    {
        // wait a bit for maze generation to complete
        yield return new WaitForSeconds(0.5f);

        SpawnDiamond();
    }

    void SpawnDiamond()
    {
        // check if prefab is assigned
        if (diamondPrefab == null)
        {
            Debug.LogError("Diamond Prefab not assigned!");
            return;
        }

        // spawn multiple diamonds
        for (int i = 0; i < numberOfDiamonds; i++)
        {
            // find a valid position in the maze
            Vector3 spawnPosition = FindValidSpawnPosition();

<<<<<<< HEAD
        if (spawnPosition != Vector3.zero)
        {
            // instantiate diamond at valid position
            GameObject diamond = Instantiate(diamondPrefab, spawnPosition, Quaternion.identity);
            diamond.transform.parent = transform;
            diamond.transform.Rotate(rotationAngle * 2 * Time.deltaTime);
            Debug.Log($"Diamond spawned at: {spawnPosition}");
        }
        else
        {
            Debug.LogError("Could not find valid spawn position for diamond!");
=======
            if (spawnPosition != Vector3.zero)
            {
                // instantiate diamond at valid position
                GameObject diamond = Instantiate(diamondPrefab, spawnPosition, Quaternion.identity);
                diamond.transform.parent = transform;

                // if using manual pickup, disable automatic trigger collection
                if (useManualPickup)
                {
                    Diamond diamondScript = diamond.GetComponent<Diamond>();
                    if (diamondScript != null)
                    {
                        Collider col = diamond.GetComponent<Collider>();
                        if (col != null)
                        {
                            col.isTrigger = false; // disable automatic pickup
                        }
                    }
                }

                spawnedDiamonds.Add(diamond);
                Debug.Log($"Diamond {i + 1} spawned at: {spawnPosition}");
            }
            else
            {
                Debug.LogError($"Could not find valid spawn position for diamond {i + 1}!");
            }
>>>>>>> fe95b8aa (Added maze gen + Guard AI etc)
        }
    }

    Vector3 FindValidSpawnPosition()
    {
        // get maze dimensions
        int width = mazeGenerator.width;
        int height = mazeGenerator.height;
        float wallSize = mazeGenerator.wallSize;

        // try random cells until we find a valid one
        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            // pick random cell (avoid edges to prevent spawning in walls)
            int randomX = Random.Range(1, width - 1);
            int randomY = Random.Range(1, height - 1);

            // calculate world position for this cell
            Vector3 cellCenter = new Vector3(randomX * wallSize, spawnHeight, randomY * wallSize);

            // check if this position is valid (not inside a wall)
            if (IsPositionValid(cellCenter))
            {
                return cellCenter;
            }
        }

        // fallback: return center of maze if no valid position found
        return new Vector3((width / 2f) * wallSize, spawnHeight, (height / 2f) * wallSize);
    }

    bool IsPositionValid(Vector3 position)
    {
        // check if there's a wall at this position using overlap sphere
        float checkRadius = 0.3f;
        Collider[] colliders = Physics.OverlapSphere(position, checkRadius);

        // loop through all colliders found
        foreach (Collider col in colliders)
        {
            // if there's a wall here, position is invalid
            if (col.gameObject.CompareTag("Wall") || col.gameObject.isStatic)
            {
                return false;
            }
        }

        // no walls found - position is valid
        return true;
    }

    void Update()
    {
        if (useManualPickup && Input.GetKeyDown(pickupKey))
        {
            TryPickupDiamond();
        }

        UpdateUI();
    }

    void TryPickupDiamond()
    {
        if (diamondsCollected >= maxDiamondsForEscape)
        {
            Debug.Log("Bag is full! Find the exit!");
            return;
        }

        GameObject nearestDiamond = null;
        float nearestDistance = pickupRange;

        // find player
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        foreach (GameObject diamond in spawnedDiamonds)
        {
            if (diamond != null)
            {
                float distance = Vector3.Distance(player.transform.position, diamond.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestDiamond = diamond;
                }
            }
        }

        if (nearestDiamond != null)
        {
            diamondsCollected++;
            spawnedDiamonds.Remove(nearestDiamond);
            Destroy(nearestDiamond);

            Debug.Log($"Diamond collected! Total: {diamondsCollected}/{maxDiamondsForEscape}");

            if (diamondsCollected >= maxDiamondsForEscape)
            {
                Debug.Log("Bag is full! Escape to the exit to win!");
            }
        }
    }

    void UpdateUI()
    {
        if (diamondCountText != null)
        {
            diamondCountText.text = $"Diamonds: {diamondsCollected}/{maxDiamondsForEscape}";
        }

        if (bagStatusText != null)
        {
            if (diamondsCollected >= maxDiamondsForEscape)
            {
                bagStatusText.text = "BAG FULL - ESCAPE!";
                bagStatusText.color = Color.green;
            }
            else
            {
                bagStatusText.text = $"Collect {maxDiamondsForEscape - diamondsCollected} more";
                bagStatusText.color = Color.white;
            }
        }
    }

    public int GetDiamondsCollected() => diamondsCollected;
    public bool CanEscape() => diamondsCollected >= maxDiamondsForEscape;
    public int GetMaxDiamonds() => maxDiamondsForEscape;

}