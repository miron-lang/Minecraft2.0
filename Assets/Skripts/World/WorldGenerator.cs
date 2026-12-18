using System.Collections.Generic;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.LightTransport;

public class WorldGenerator : MonoBehaviour
{
    [Header("World size")]
    public int xSize;// Рамземер мира по x
    public int zSize;// Рамземер мира по z

    [Header("Lakes, rivers and oceans")]
    public int waterLevelY = 2;

    [Header("Chunks")]
    //public Chunk[,] chunks;
    public int seed = 12345;
    public int size = 16;
    public int chunksX = 4;
    public int chunksZ = 4;

    private struct BlockChange
    {
        public BlockType type;
        public Quaternion rotation;
    }
    readonly Dictionary<Vector2Int, Dictionary<Vector3Int, BlockChange>> changes = new Dictionary<Vector2Int, Dictionary<Vector3Int, BlockChange>>();
    readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();

    [SerializeField] Transform player;
    [SerializeField, Min(1)] int loadRadius = 2;

    private float biomeOffsetX;
    private float biomeOffsetZ;
    private float heightOffsetX;
    private float heightOffsetZ;


    private void Awake()
    {
        xSize = chunksX * Chunk.size;
        zSize = chunksZ * Chunk.size;

        transform.position = new Vector3(-xSize/2, 0, -zSize/2);
    }

    void Start()
    {
        GenerateWorld();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F8)) GenerateWorld();

        if (player == null) return;

        Vector2Int playerChunk = GetPlayerChunk();

        for (int radius = 0; radius <= loadRadius; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != radius) continue;

                    int x = playerChunk.x + dx;
                    int z = playerChunk.y + dz;

                    if (GetChunk(x, z) != null) continue;

                    GenerateChunks(x, z);

                    GetChunk(x, z).BuildMesh();

                    GetChunk(x - 1, z)?.BuildMesh();
                    GetChunk(x, z -1)?.BuildMesh();
                    GetChunk(x, z + 1)?.BuildMesh();
                    GetChunk(x + 1, z)?.BuildMesh();
                    
                    return;
                }
            }
        }
    }

    public void RememberBlockChange(Vector2Int chunkPosition, Vector3Int cell, BlockType type, Quaternion rotation)
    {
        if (!changes.TryGetValue(chunkPosition, out var chunkChanges))
        {
            chunkChanges = new Dictionary<Vector3Int, BlockChange>();
            changes.Add(chunkPosition, chunkChanges);
        }

        chunkChanges[cell] = new BlockChange
        {
            type = type,
            rotation = rotation
        };
    }

    void ApplyBlockChanges(int chunkX, int chunkZ, Chunk chunk)
    {
        Vector2Int key = new Vector2Int(chunkX, chunkZ);

        if (!changes.TryGetValue(key, out var chunkChanges)) return;

        foreach (var entry in chunkChanges)
        {
            Vector3Int cell = entry.Key;
            BlockChange change = entry.Value;

            chunk.SetBlock(cell.x, cell.y, cell.y, change.type, change.rotation);
        }
    }

    void GenerateChunks(int chunkX, int chunkZ)
    {
        Vector2Int key = new Vector2Int(chunkX, chunkZ);

        if (chunks.ContainsKey(key)) return;

        GameObject chunkObject = new GameObject($"Chunk_{chunkX}_{chunkZ}");
        int blockLayer = LayerMask.NameToLayer("block");
        if (blockLayer >= 0) chunkObject.layer = blockLayer;
        chunkObject.transform.SetParent(transform, false);

        chunkObject.transform.localPosition = new Vector3(chunkX * Chunk.size, 0, chunkZ * Chunk.size);

        Chunk chunk = chunkObject.AddComponent<Chunk>();
        chunks.Add(key, chunk);

        Random.State previusState = Random.state;
        int chunkSeed = unchecked(seed^(chunkX * 7385603)^(chunkZ * 3985143));

        try
        {
            Random.InitState(chunkSeed);

            chunk.GenerateData(chunkX, chunkZ, heightOffsetX, heightOffsetZ, biomeOffsetX, biomeOffsetZ, waterLevelY);
            ApplyBlockChanges(chunkX, chunkZ, chunk);
        }
        finally
        {
            Random.state = previusState;
        }
    }

    public Chunk GetChunk(int x, int z)
    {
        //if (chunks == null || x < 0 || z < 0 || x >= chunks.GetLength(0) || z >= chunks.GetLength(1)) return null;

        Vector2Int key = new Vector2Int(x, z);
        chunks.TryGetValue(key, out Chunk chunk);

        return chunk;
    }

    public bool TryFindCell(Vector3 worldPoint, out Chunk chunk, out Vector3Int cell)
    {
        Vector3 localPoint = transform.InverseTransformPoint(worldPoint);
        Vector3Int worldCell = Vector3Int.FloorToInt(localPoint + Vector3.one * 0.5f);
        int chunkX = Mathf.FloorToInt((float) worldCell.x / Chunk.size);
        int chunkZ = Mathf.FloorToInt((float)worldCell.z / Chunk.size);

        chunk = GetChunk(chunkX, chunkZ);
        cell = new Vector3Int(worldCell.x - chunkX * Chunk.size, worldCell.y, worldCell.z - chunkX * Chunk.size);

        return chunk != null && cell.y >= Chunk.minY && cell.y <= Chunk.maxY;
    }

    public void GenerateWorld()
    {
        foreach (Chunk chunk in chunks.Values)
        {
            if (chunk != null)
            {
                chunk.gameObject.SetActive(false);
                Destroy(chunk.gameObject);
            }
        }

        chunks.Clear();

        System.Random random = new System.Random(seed);

        biomeOffsetX = random.Next(1000, 10001);
        biomeOffsetZ = random.Next(1000, 10001);
        heightOffsetX = random.Next(1000, 10001);
        heightOffsetZ = random.Next(1000, 10001);

        //blockHight = new int[xSize, zSize];
        //isBlockDesert = new bool[xSize, zSize];
        //chunks = new Chunk[chunksX, chunksZ];

        //for (int x = 0; x < chunksX; x++)// Генераыя по x
        //{
        //    for (int z = 0; z < chunksZ; z++)// На каждый x по 16 блоков по оси z
        //    {
        //        GenerateChunks(x, z);
        //    }
        //}
        //foreach (Chunk chunk in chunks.Values)
        //{
        //    chunk.BuildMesh();
        //}

        if (player == null)
        {
            Debug.LogError("Нету игрока");
            return;
        }

        Vector2Int playerChunk = GetPlayerChunk();

        GenerateChunks(playerChunk.x, playerChunk.y);
        GetChunk(playerChunk.x, playerChunk.y).BuildMesh();
    }

    Vector2Int GetPlayerChunk()
    {
        Vector3 position = transform.InverseTransformPoint(player.position);

        return new Vector2Int(Mathf.FloorToInt((position.x + 0.5f) / Chunk.size), Mathf.FloorToInt((position.z + 0.5f) / Chunk.size));
    }
}