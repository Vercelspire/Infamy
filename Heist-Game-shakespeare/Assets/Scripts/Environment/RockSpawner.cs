using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RockSpawner : MonoBehaviour
{

    // Rock prefab spawn
    [Header("Rock Prefab")]
    [SerializeField] private GameObject Rocks;

    // spawn settings
    [Header("Spawn Settings")]
    [SerializeField] private float spawnHeight = 1f;
    [SerializeField] private int maxSpawnAttempts = 50;
    [SerializeField] private int numberOfRocks = 7;

    private List<GameObject> spawnedRocks = new List<GameObject>();

    // we call maze gen
    private MazeGenerator mazeGenerator;
    void Start()
    {

        // we get maze gen fr
        mazeGenerator = GetComponent<MazeGenerator>();

        if (mazeGenerator == null)
        {
            Debug.LogError("RockSpawner requires MazeGenerator component on the same GameObject!");
            return;
        }

        StartCoroutine(SpawnDelay());
    }

    IEnumerator SpawnDelay()
    {
        yield return new WaitForSeconds(0.5f);
        SpawnRocks();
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

    void SpawnRocks()
    {
        for (int i = 0; i < numberOfRocks; i++)
        {
            Vector3 pos = FindValidSpawnPosition();
            if (pos != Vector3.zero)
            {
                // instantiate Rock at valid position
                GameObject Rock = Instantiate(Rocks, pos, Quaternion.identity);
                Rock.transform.parent = transform;
                spawnedRocks.Add(Rock);
            }
        }
    }
}