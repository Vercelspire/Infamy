using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.AI;


// mainly pasted from old maze gen
public class MazeGenerator : MonoBehaviour
{
    // width
    public int width = 10;

    // height
    public int height = 10;
    public float wallSize = 1f;

    public Material wallMaterial;

    // track cells
    // prevents revisiting
    private bool[,] visited;
    public GameObject[] wallPrefabs;

    // list to store all wall GameObjects so destroy them when carving
    private List<GameObject> walls;

    private Coroutine generationCoroutine;

    [Header("Wall Settings")]
    [SerializeField] private float wallHeight = 2f;
    [SerializeField] private Material wallMaterial;
    [SerializeField] private Color wallColor = Color.gray;

    [Header("Floor Settings")]
    [SerializeField] private bool generateFloor = true;
    [SerializeField] private Material floorMaterial;
    [SerializeField] private Color floorColor = new Color(0.6f, 0.6f, 0.6f);
    [SerializeField] private float floorThickness = 0.2f;

    [Header("Roof Settings")]
    [SerializeField] private bool generateRoof = true;
    [SerializeField] private Material roofMaterial;
    [SerializeField] private Color roofColor = new Color(0.3f, 0.3f, 0.3f);
    [SerializeField] private float roofThickness = 0.2f;
    [SerializeField] private float roofAlpha = 0.5f;

    private GameObject roof;
    private GameObject floor;

    // entrance + exit
    private GameObject startMarker;
    private GameObject endMarker;

    void Start()
    {
        // starts maze gen
        GenerateMaze();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            ClearMaze();
            GenerateMaze();
        }
    }

    void GenerateMaze()
    {
        // values default to unvisited
        visited = new bool[width, height];

        // list to store walls
        walls = new List<GameObject>();

        // CREATE FLOOR FIRST (before walls, before NavMesh)
        if (generateFloor)
        {
            CreateFloor();
        }

        CreateGrid();

        // start gen via (0, 0)
        // coroutine to visualize generation 
        generationCoroutine = StartCoroutine(Generate(0, 0));
    }

    // Creates the floor - exact size of maze
    void CreateFloor()
    {
        floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "MazeFloor";

        // calculate exact floor dimensions to cover entire maze
        float floorWidth = width * wallSize;
        float floorDepth = height * wallSize;

        // position floor at center of maze, below walls
        floor.transform.position = new Vector3(
            (width - 1) * wallSize / 2f,  // Center X
            -floorThickness / 2f,           // Below ground level
            (height - 1) * wallSize / 2f   // Center Z
        );

        // scale to exact maze size
        floor.transform.localScale = new Vector3(floorWidth, floorThickness, floorDepth);
        floor.transform.parent = transform;
        floor.isStatic = true;
        floor.tag = "Floor";

        // apply floor material
        Renderer renderer = floor.GetComponent<Renderer>();
        if (floorMaterial != null)
        {
            renderer.material = floorMaterial;
        }
        else
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = floorColor;
            renderer.material = mat;
        }
    }

    // repeats floor basically except we change the y pos
    // creates the roof which is exact size of maze after we bake navmesh
    void CreateRoof()
    {
        roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.name = "MazeRoof";

        // calculate exact roof dimensions to match maze
        float roofWidth = width * wallSize;
        float roofDepth = height * wallSize;

        // pos roof at center of maze, above walls
        roof.transform.position = new Vector3(
            (width - 1) * wallSize / 2f,   // Center X
            wallHeight + roofThickness / 2f, // Above walls
            (height - 1) * wallSize / 2f   // Center Z
        );

        // scale to exact maze size
        roof.transform.localScale = new Vector3(roofWidth, roofThickness, roofDepth);
        roof.transform.parent = transform;
        roof.isStatic = false;
        roof.tag = "Roof";

        // apply roof material
        Renderer renderer = roof.GetComponent<Renderer>();
        if (roofMaterial != null)
        {
            renderer.material = roofMaterial;
        }
        else
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = roofColor;
            renderer.material = mat;
        }

        // makes roof semi-transparent
        MakeRoofTransparent(renderer.material);

        // remove roof collider
        Collider roofCollider = roof.GetComponent<Collider>();
        if (roofCollider != null)
        {
            Destroy(roofCollider);
        }

        Debug.Log($"Roof created: {roofWidth} x {roofDepth} (covering {width}x{height} maze)");
    }

    void MakeRoofTransparent(Material mat)
    {
        // set material to transparent mode
        mat.SetFloat("_Mode", 3);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;

        // apply alpha
        Color colorWithAlpha = mat.color;
        colorWithAlpha.a = roofAlpha;
        mat.color = colorWithAlpha;
    }

    // Creates grid (4 walls)
    void CreateGrid()
    {
        // loop x-coordinate
        for (int x = 0; x < width; x++)
        {
            // loop y-coordinate
            for (int y = 0; y < height; y++)
            {
                Vector3 cellCenter = new Vector3(x * wallSize, 0, y * wallSize);

                // Create North 
                CreateWall(cellCenter + new Vector3(0, 0, wallSize * 0.5f),
                          new Vector3(wallSize, wallSize, 0.1f));

                // Create South 
                CreateWall(cellCenter + new Vector3(0, 0, -wallSize * 0.5f),
                          new Vector3(wallSize, wallSize, 0.1f));

                // Create East  
                CreateWall(cellCenter + new Vector3(wallSize * 0.5f, 0, 0),
                          new Vector3(0.1f, wallSize, wallSize));

                // Create West  
                CreateWall(cellCenter + new Vector3(-wallSize * 0.5f, 0, 0),
                          new Vector3(0.1f, wallSize, wallSize));
            }
        }
    }

    void CreateWall(Vector3 position, Vector3 scale)
    {
<<<<<<< HEAD
        // Create cube GameObject
        GameObject wall = Instantiate(wallPrefabs[Random.Range(0, wallPrefabs.Length)]);
        wall.transform.position = position;
        wall.transform.localScale = scale;
=======
        // create cube GameObject
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        // adjust position to account for wall height
        wall.transform.position = position + Vector3.up * (wallHeight / 2f);
        // keep original scale but adjust height
        wall.transform.localScale = new Vector3(scale.x, wallHeight, scale.z);
>>>>>>> fe95b8aa (Added maze gen + Guard AI etc)
        wall.transform.parent = transform;
        Renderer renderer = wall.GetComponent<Renderer>();
        renderer.sharedMaterial = wallMaterial;

        // apply custom material or color
        Renderer renderer = wall.GetComponent<Renderer>();
        if (wallMaterial != null)
        {
            renderer.material = wallMaterial;
        }
        else
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = wallColor;
            renderer.material = mat;
        }

        // Walls must be static for NavMesh to avoid them
        wall.isStatic = true;
        wall.tag = "Wall";

        walls.Add(wall);
    }

    IEnumerator Generate(int x, int y)
    {
        // Create entrance/exit FIRST (only once at start)
        if (x == 0 && y == 0)
        {
            CreateEntranceAndExit();
            CreateStartAndEndMarkers();
        }

        // prevents dupes
        visited[x, y] = true;

        // gets neighboring cells that we not visit
        List<Vector2Int> neighbors = GetUnvisitedNeighbors(x, y);

        // looping while this cell has unvisited neighbors
        while (neighbors.Count > 0)
        {
            // Pick random neighbor from list
            int randIndex = Random.Range(0, neighbors.Count);
            Vector2Int neighbor = neighbors[randIndex];

            // visit/not visit check
            if (!visited[neighbor.x, neighbor.y])
            {
                // remove wall between current cell and chosen neighbor
                RemoveWallBetween(x, y, neighbor.x, neighbor.y);
                yield return new WaitForSeconds(0.01f);

                // recursively visit neighbor cell
                yield return StartCoroutine(Generate(neighbor.x, neighbor.y));
            }

            // recheck neighbors
            neighbors = GetUnvisitedNeighbors(x, y);
        }

        // bake NavMesh FIRST, then create roof
        if (x == 0 && y == 0)
        {
            // Wait for walls to settle
            yield return new WaitForSeconds(0.1f);

            // bake navmesh
            // (on floor, avoiding walls)
            BakeNavMesh();

            // wait till navmesh done
            yield return new WaitForSeconds(0.1f);

            // create roof so no interfere
            if (generateRoof)
            {
                CreateRoof();
            }
        }
    }

    // bakes navmesh on floor so avoid wall
    void BakeNavMesh()
    {
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface != null)
        {
            surface.BuildNavMesh();
            Debug.Log("NavMesh baked successfully on floor!");
        }
        else
        {
            Debug.LogError("NavMeshSurface component missing! Add it to MazeGenerator.");
        }
    }

    // returns list of all neighboring cells -> haven't visited
    List<Vector2Int> GetUnvisitedNeighbors(int x, int y)
    {
        // store valid neighbors
        List<Vector2Int> neighbors = new List<Vector2Int>();

        // check North neighbor (y + 1)
        if (y + 1 < height && !visited[x, y + 1])
            neighbors.Add(new Vector2Int(x, y + 1));

        // check South neighbor (y - 1)
        if (y - 1 >= 0 && !visited[x, y - 1])
            neighbors.Add(new Vector2Int(x, y - 1));

        // check East neighbor (x + 1)
        if (x + 1 < width && !visited[x + 1, y])
            neighbors.Add(new Vector2Int(x + 1, y));

        // check West neighbor (x - 1)
        if (x - 1 >= 0 && !visited[x - 1, y])
            neighbors.Add(new Vector2Int(x - 1, y));

        // return the list
        // can be empty if all visited
        return neighbors;
    }

    // Removes the wall(s) between two adjacent cells to create a passage
    void RemoveWallBetween(int x1, int y1, int x2, int y2)
    {
        // Calc midpoint position between two cells
        // location shared walls are located
        float midX = (x1 + x2) / 2f * wallSize;
        float midY = (y1 + y2) / 2f * wallSize;
        Vector3 midpoint = new Vector3(midX, wallHeight / 2f, midY);

        // We make a list to store walls we might wanna remove
        // ->  because duplicate walls in this location
        // -> (cell creates own walls ->  shared walls exist twice)
        List<GameObject> wallsToRemove = new List<GameObject>();

        // Loop existing walls
        foreach (GameObject wall in walls)
        {
            // if wall exist
            if (wall != null)
            {
                float distance = Vector3.Distance(wall.transform.position, midpoint);

                // dist check
                if (distance < 0.1f)
                {
                    wallsToRemove.Add(wall);
                }
            }
        }

        // Remove all walls we found at this location
        foreach (GameObject wall in wallsToRemove)
        {
            // Remove from our tracking list
            walls.Remove(wall);

            // Destroy the GameObject from the scene
            Destroy(wall);
        }
    }

    void ClearMaze()
    {
        // Stops the generation 
        if (generationCoroutine != null)
        {
            StopCoroutine(generationCoroutine);
        }

        // loop wall GameObjects
        foreach (GameObject wall in walls)
        {
            if (wall != null)
            {
                // destroy 
                Destroy(wall);
            }
        }
        walls.Clear();
        // if start marker exists
        if (startMarker != null)
        {
            Destroy(startMarker);
        }

        // destroy end marker 
        if (endMarker != null)
        {
            Destroy(endMarker);
        }

        // destory roof
        if (roof != null)
        {
            Destroy(roof);
        }

        // destory floor
        if (floor != null)
        {
            Destroy(floor);
        }
    }

    // creates openings in the maze boundary for entrance and exit
    void CreateEntranceAndExit()
    {
        // remove entrance wall at start cell (0, 0)
        // remove the west wall so lplr can enter from the left
        Vector3 entrancePos = new Vector3(-wallSize * 0.5f, wallHeight / 2f, 0);
        RemoveWallAtPosition(entrancePos);

        // remove exit wall at end cell (width-1, height-1)
        // remove the east wall so lplr can exit to the right
        Vector3 exitPos = new Vector3((width - 1) * wallSize + wallSize * 0.5f, wallHeight / 2f, (height - 1) * wallSize);
        RemoveWallAtPosition(exitPos);
    }

    void RemoveWallAtPosition(Vector3 position)
    {
        // stores wall to remove
        List<GameObject> wallsToRemove = new List<GameObject>();

        // loop walls
        foreach (GameObject wall in walls)
        {
            // check if wall exist
            if (wall != null)
            {
                float distance = Vector3.Distance(wall.transform.position, position);
                // dist check
                if (distance < 0.2f)
                {
                    // store this as remove wall
                    wallsToRemove.Add(wall);
                }
            }
        }

        // removes wall
        foreach (GameObject wall in wallsToRemove)
        {
            // removes
            walls.Remove(wall);
            Destroy(wall);
        }
        // debug
        Debug.Log($"Removed {wallsToRemove.Count} walls at position {position}");
    }


    // creates the maze end/beginning
    void CreateStartAndEndMarkers()
    {

        startMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        startMarker.transform.position = new Vector3(0, wallHeight / 4f, 0);
        startMarker.transform.localScale = new Vector3(wallSize * 0.5f, wallHeight * 0.5f, wallSize * 0.5f);

        // green = start
        startMarker.GetComponent<Renderer>().material.color = Color.green;
        startMarker.transform.parent = transform;

        endMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        endMarker.transform.position = new Vector3((width - 1) * wallSize, wallHeight / 4f, (height - 1) * wallSize);
        endMarker.transform.localScale = new Vector3(wallSize * 0.5f, wallHeight * 0.5f, wallSize * 0.5f);

        // red = start
        endMarker.GetComponent<Renderer>().material.color = Color.red;
        endMarker.transform.parent = transform;

        Destroy(endMarker.GetComponent<Collider>());
        Destroy(startMarker.GetComponent<Collider>());

        // escape
        BoxCollider trigger = endMarker.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(2f, wallHeight, 2f);
        endMarker.AddComponent<EscapeZone>();
    }
}