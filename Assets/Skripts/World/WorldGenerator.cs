using System.Collections.Generic;
using UnityEngine;

public class WorldGenerator : MonoBehaviour
{
    [Header("World size")]
    public int xSize;// Рамземер мира по x
    public int zSize;// Рамземер мира по z

    [Header("Lakes, rivers and oceans")]
    public int waterLevelY = 2;

    [Header("Chunks")]
    //public Chunk[,] chunks;
    readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();
    public int seed = 12345;
    public int size = 16;
    public int chunksX = 4;
    public int chunksZ = 4;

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

    void GenerateChunks(int chunkX, int chunkZ)
    {
        Vector2Int key = new Vector2Int(chunksX, chunksZ);

        if (chunks.ContainsKey(key)) return;

        GameObject chunkObject = new GameObject($"Chunk_{chunkX}_{chunkZ}");
        int blockLayer = LayerMask.NameToLayer("block");
        if (blockLayer >= 0) chunkObject.layer = blockLayer;
        chunkObject.transform.SetParent(transform, false);

        chunkObject.transform.localPosition = new Vector3(chunkX * Chunk.size, 0, chunkZ * Chunk.size);

        Chunk chunk = chunkObject.AddComponent<Chunk>();
        chunks.Add(key, chunk);

        Random.State previusState = Random.state;
        int chunkSeed = unchecked(seed^(chunksX * 7385603)^(chunksZ * 3985143));

        try
        {
            Random.InitState(chunkSeed);

            chunk.GenerateData(chunkX, chunkZ, heightOffsetX, heightOffsetZ, biomeOffsetX, biomeOffsetZ, waterLevelY);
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
        cell = new Vector3Int(worldCell.x - chunksX * Chunk.size, worldCell.y, worldCell.z - chunksX * Chunk.size);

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

        for (int x = 0; x < chunksX; x++)// Генераыя по x
        {
            for (int z = 0; z < chunksZ; z++)// На каждый x по 16 блоков по оси z
            {
                GenerateChunks(x, z);
            }
        }
        foreach (Chunk chunk in chunks.Values)
        {
            chunk.BuildMesh();
        }
    }

    void SetBlock(GameObject block, int x, int y, int z, Transform parent = null)// Ставить блок(как /setBlock в маине)
    {
        Vector3 position = new Vector3(x, y, z);

        Instantiate(block, position, Quaternion.identity, parent == null ? transform : parent);// Ставица блок
    }
}