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

        // find a valid position in the maze
        Vector3 spawnPosition = FindValidSpawnPosition();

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
}