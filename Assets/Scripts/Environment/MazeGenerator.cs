using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.AI;

// generates a procedural maze using depth-first search algorithm
public class MazeGenerator : MonoBehaviour
{
    // maze dimensions
    public int width = 10; // width in cells
    public int height = 10; // height in cells
    public float wallSize = 1f; // size of each cell in world units

    // tracks which cells have been visited during generation
    private bool[,] visited;

    // optional array of wall prefabs for variety
    public GameObject[] wallPrefabs;

    // list to store all wall GameObjects so we can destroy them when carving paths
    private List<GameObject> walls;

    // coroutine reference for maze generation
    private Coroutine generationCoroutine;

    [Header("Wall Settings")]
    [SerializeField] private float wallHeight = 2f; // height of maze walls
    [SerializeField] private Material wallMaterial; // optional custom wall material
    [SerializeField] private Color wallColor = Color.gray; // wall color if no material

    [Header("Floor Settings")]
    [SerializeField] private bool generateFloor = true; // whether to create floor
    [SerializeField] private Material floorMaterial; // optional custom floor material
    [SerializeField] private Color floorColor = new Color(0.6f, 0.6f, 0.6f); // floor color
    [SerializeField] private float floorThickness = 0.2f; // thickness of floor

    [Header("Roof Settings")]
    [SerializeField] private bool generateRoof = true; // whether to create roof
    [SerializeField] private Material roofMaterial; // optional custom roof material
    [SerializeField] private Color roofColor = new Color(0.3f, 0.3f, 0.3f); // roof color
    [SerializeField] private float roofThickness = 0.2f; // thickness of roof
    [SerializeField] private float roofAlpha = 0.5f; // roof transparency (0-1)

    // references to generated objects
    private GameObject roof;
    private GameObject floor;
    private GameObject startMarker; // green cube at entrance
    private GameObject endMarker; // red cube at exit

    // NEW: Generation completion tracking
    public bool IsGenerationComplete { get; private set; } = false;
    public bool IsNavMeshReady { get; private set; } = false;

    // Event that fires when maze is ready for spawning
    public System.Action OnMazeReady;

    void Start()
    {
        // begin maze generation when scene starts
        GenerateMaze();
    }

    void Update()
    {
        // press E to regenerate maze (useful for testing)
        if (Input.GetKeyDown(KeyCode.E))
        {
            ClearMaze(); // clear existing maze
            GenerateMaze(); // generate new maze
        }
    }

    // initializes and starts maze generation
    void GenerateMaze()
    {
        // Reset completion flags
        IsGenerationComplete = false;
        IsNavMeshReady = false;

        // initialize visited array - all values default to false (unvisited)
        visited = new bool[width, height];

        // initialize empty list to store wall game objects
        walls = new List<GameObject>();

        // create floor FIRST (before walls, before NavMesh)
        if (generateFloor)
        {
            CreateFloor();
        }

        // create initial grid of walls (4 walls per cell)
        CreateGrid();

        // start coroutine to carve paths through maze
        generationCoroutine = StartCoroutine(Generate(0, 0));
    }

    // creates the floor plane at exact size of maze
    void CreateFloor()
    {
        // create cube primitive for floor
        floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "MazeFloor"; // name for organization

        // calculate floor dimensions to cover entire maze
        float floorWidth = width * wallSize;
        float floorDepth = height * wallSize;

        // position floor at center of maze, slightly below ground level
        floor.transform.position = new Vector3(
            (width - 1) * wallSize / 2f, // center X
            -floorThickness / 2f, // below ground
            (height - 1) * wallSize / 2f // center Z
        );

        // scale floor to cover entire maze
        floor.transform.localScale = new Vector3(floorWidth, floorThickness, floorDepth);
        floor.transform.parent = transform; // parent to maze generator
        floor.isStatic = true; // mark static for performance
        floor.tag = "Floor"; // tag for identification

        // apply material to floor
        Renderer renderer = floor.GetComponent<Renderer>();
        if (floorMaterial != null)
        {
            renderer.material = floorMaterial; // use custom material if provided
        }
        else
        {
            // create default material
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = floorColor;
            renderer.material = mat;
        }
    }

    // creates the roof plane at exact size of maze (called after NavMesh bake)
    void CreateRoof()
    {
        // create cube primitive for roof
        roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.name = "MazeRoof"; // name for organization

        // calculate roof dimensions to cover entire maze
        float roofWidth = width * wallSize;
        float roofDepth = height * wallSize;

        // position roof at top of walls
        roof.transform.position = new Vector3(
            (width - 1) * wallSize / 2f, // center X
            wallHeight + roofThickness / 2f, // above walls
            (height - 1) * wallSize / 2f // center Z
        );

        // scale roof to cover entire maze
        roof.transform.localScale = new Vector3(roofWidth, roofThickness, roofDepth);
        roof.transform.parent = transform; // parent to maze generator
        roof.tag = "Roof"; // tag for identification

        // apply material to roof
        Renderer renderer = roof.GetComponent<Renderer>();
        if (roofMaterial != null)
        {
            renderer.material = roofMaterial; // use custom material if provided
        }
        else
        {
            // create default material
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = roofColor;
            renderer.material = mat;
        }

        // make roof transparent
        MakeRoofTransparent(renderer.material);

        // remove collider from roof so player doesn't bump into it
        Collider roofCollider = roof.GetComponent<Collider>();
        if (roofCollider != null)
        {
            Destroy(roofCollider);
        }
    }

    // configures material to be transparent
    void MakeRoofTransparent(Material mat)
    {
        // set rendering mode to transparent
        mat.SetFloat("_Mode", 3);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;

        // apply alpha value to color
        Color c = mat.color;
        c.a = roofAlpha; // set transparency
        mat.color = c;
    }

    // creates initial grid of walls (4 walls per cell)
    void CreateGrid()
    {
        // loop through each cell in the grid
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // calculate center position of this cell
                Vector3 cellCenter = new Vector3(x * wallSize, 0, y * wallSize);

                // create 4 walls around this cell

                // north wall (+Z direction)
                CreateWall(cellCenter + new Vector3(0, 0, wallSize * 0.5f),
                           new Vector3(wallSize, wallHeight, 0.1f));

                // south wall (-Z direction)
                CreateWall(cellCenter + new Vector3(0, 0, -wallSize * 0.5f),
                           new Vector3(wallSize, wallHeight, 0.1f));

                // east wall (+X direction)
                CreateWall(cellCenter + new Vector3(wallSize * 0.5f, 0, 0),
                           new Vector3(0.1f, wallHeight, wallSize));

                // west wall (-X direction)
                CreateWall(cellCenter + new Vector3(-wallSize * 0.5f, 0, 0),
                           new Vector3(0.1f, wallHeight, wallSize));
            }
        }
    }

    // creates a single wall at specified position and scale
    void CreateWall(Vector3 position, Vector3 scale)
    {
        GameObject wall;

        // use random prefab from array if available
        if (wallPrefabs != null && wallPrefabs.Length > 0)
        {
            wall = Instantiate(wallPrefabs[Random.Range(0, wallPrefabs.Length)]);
        }
        else
        {
            // create default cube wall
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        }

        // position wall - offset up by half height so base sits on ground
        wall.transform.position = position + Vector3.up * (wallHeight / 2f);
        wall.transform.localScale = new Vector3(scale.x, wallHeight, scale.z);
        wall.transform.parent = transform; // parent to maze generator

        // apply material to wall
        Renderer renderer = wall.GetComponent<Renderer>();
        if (wallMaterial != null)
        {
            renderer.material = wallMaterial; // use custom material if provided
        }
        else
        {
            // create default material
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = wallColor;
            renderer.material = mat;
        }

        // mark wall as static for performance
        wall.isStatic = true;
        wall.tag = "Wall"; // tag for identification

        // add wall to list so we can remove it later when carving paths
        walls.Add(wall);
    }

    // recursive depth-first search to carve paths through maze
    IEnumerator Generate(int x, int y)
    {
        // on first call (at start position), create entrance, exit, and markers
        if (x == 0 && y == 0)
        {
            CreateEntranceAndExit(); // remove walls to create entry/exit points
            CreateStartAndEndMarkers(); // create visual markers
        }

        // mark current cell as visited
        visited[x, y] = true;

        // get list of unvisited neighboring cells
        List<Vector2Int> neighbors = GetUnvisitedNeighbors(x, y);

        // while there are unvisited neighbors
        while (neighbors.Count > 0)
        {
            // pick random neighbor
            Vector2Int neighbor = neighbors[Random.Range(0, neighbors.Count)];

            // if neighbor hasn't been visited yet
            if (!visited[neighbor.x, neighbor.y])
            {
                // remove wall between current cell and neighbor
                RemoveWallBetween(x, y, neighbor.x, neighbor.y);

                // wait briefly to visualize generation (optional) - REDUCED for faster generation
                yield return new WaitForSeconds(0.001f);

                // recursively generate from neighbor cell
                yield return StartCoroutine(Generate(neighbor.x, neighbor.y));
            }

            // refresh neighbor list
            neighbors = GetUnvisitedNeighbors(x, y);
        }

        // when back at start cell (0,0), maze generation is complete
        if (x == 0 && y == 0)
        {
            IsGenerationComplete = true;
            Debug.Log("Maze generation complete! Baking NavMesh...");

            yield return new WaitForSeconds(0.2f); // small delay
            BakeNavMesh(); // bake navigation mesh
            yield return new WaitForSeconds(0.5f); // wait for NavMesh to be ready

            IsNavMeshReady = true;
            Debug.Log("NavMesh baked! Maze is ready for spawning.");

            // create roof if enabled
            if (generateRoof)
            {
                CreateRoof();
            }

            // Notify listeners that maze is ready
            OnMazeReady?.Invoke();
        }
    }

    // bakes Unity NavMesh for AI pathfinding
    void BakeNavMesh()
    {
        // get NavMeshSurface component
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface != null)
        {
            surface.BuildNavMesh(); // build navigation mesh
            Debug.Log("NavMesh build started");
        }
        else
        {
            Debug.LogError("NavMeshSurface component missing!");
        }
    }

    // returns list of unvisited neighboring cells (up, down, left, right)
    List<Vector2Int> GetUnvisitedNeighbors(int x, int y)
    {
        List<Vector2Int> neighbors = new List<Vector2Int>();

        // check north (+Y)
        if (y + 1 < height && !visited[x, y + 1]) neighbors.Add(new Vector2Int(x, y + 1));

        // check south (-Y)
        if (y - 1 >= 0 && !visited[x, y - 1]) neighbors.Add(new Vector2Int(x, y - 1));

        // check east (+X)
        if (x + 1 < width && !visited[x + 1, y]) neighbors.Add(new Vector2Int(x + 1, y));

        // check west (-X)
        if (x - 1 >= 0 && !visited[x - 1, y]) neighbors.Add(new Vector2Int(x - 1, y));

        return neighbors;
    }

    // removes wall between two adjacent cells to create path
    void RemoveWallBetween(int x1, int y1, int x2, int y2)
    {
        // calculate midpoint between two cells in world space
        float midX = (x1 + x2) / 2f * wallSize;
        float midZ = (y1 + y2) / 2f * wallSize;
        Vector3 midpoint = new Vector3(midX, wallHeight / 2f, midZ);

        // find walls at this midpoint position
        List<GameObject> toRemove = new List<GameObject>();

        foreach (GameObject wall in walls)
        {
            // if wall is very close to midpoint, mark for removal
            if (wall != null && Vector3.Distance(wall.transform.position, midpoint) < 0.1f)
            {
                toRemove.Add(wall);
            }
        }

        // remove marked walls
        foreach (GameObject wall in toRemove)
        {
            walls.Remove(wall); // remove from list
            Destroy(wall); // destroy game object
        }
    }

    // clears entire maze (walls, markers, floor, roof)
    void ClearMaze()
    {
        // Reset flags
        IsGenerationComplete = false;
        IsNavMeshReady = false;

        // stop generation coroutine if running
        if (generationCoroutine != null)
        {
            StopCoroutine(generationCoroutine);
        }

        // destroy all walls
        foreach (GameObject wall in walls)
        {
            if (wall != null) Destroy(wall);
        }

        walls.Clear(); // clear wall list

        // destroy markers and floor/roof
        if (startMarker != null) Destroy(startMarker);
        if (endMarker != null) Destroy(endMarker);
        if (roof != null) Destroy(roof);
        if (floor != null) Destroy(floor);
    }

    // creates entrance and exit by removing walls
    void CreateEntranceAndExit()
    {
        // remove wall at entrance (west side of cell 0,0)
        RemoveWallAtPosition(new Vector3(-wallSize * 0.5f, wallHeight / 2f, 0));

        // remove wall at exit (east side of last cell)
        RemoveWallAtPosition(new Vector3(
            (width - 1) * wallSize + wallSize * 0.5f,
            wallHeight / 2f,
            (height - 1) * wallSize
        ));
    }

    // removes wall at specific position
    void RemoveWallAtPosition(Vector3 position)
    {
        List<GameObject> toRemove = new List<GameObject>();

        // find walls near this position
        foreach (GameObject wall in walls)
        {
            if (wall != null && Vector3.Distance(wall.transform.position, position) < 0.2f)
            {
                toRemove.Add(wall);
            }
        }

        // remove found walls
        foreach (GameObject wall in toRemove)
        {
            walls.Remove(wall);
            Destroy(wall);
        }
    }

    // creates visual markers at start (green) and end (red) positions
    void CreateStartAndEndMarkers()
    {
        // create start marker at entrance (much lower, near floor)
        startMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        startMarker.transform.position = new Vector3(0, 0.2f, 0); // LOWERED from wallHeight/4f
        startMarker.transform.localScale = Vector3.one * wallSize * 0.5f; // half cell size
        startMarker.GetComponent<Renderer>().material.color = Color.green; // green color
        startMarker.transform.parent = transform; // parent to maze
        Destroy(startMarker.GetComponent<Collider>()); // remove collider so it doesn't block movement

        // create end marker at exit (much lower, near floor)
        endMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        endMarker.transform.position = new Vector3((width - 1) * wallSize, 0.2f, (height - 1) * wallSize); // LOWERED
        endMarker.transform.localScale = Vector3.one * wallSize * 0.5f; // half cell size
        endMarker.GetComponent<Renderer>().material.color = Color.red; // red color
        endMarker.transform.parent = transform; // parent to maze
        Destroy(endMarker.GetComponent<Collider>()); // remove collider

        // add LARGE trigger zone to end marker for escape detection
        BoxCollider trigger = endMarker.AddComponent<BoxCollider>();
        trigger.isTrigger = true; // make it a trigger
        trigger.size = new Vector3(2f, wallHeight, 2f); // large trigger zone
        endMarker.AddComponent<EscapeZone>(); // add escape zone script
    }
}