using UnityEngine;

public class WorldGenerator : MonoBehaviour
{
    [Header("Desert")]
    public GameObject sandStone;

    [Header("Plains")]
    public GameObject dirt;

    [Header("Evry")]
    public GameObject stone;
    public GameObject deepslate;
    public GameObject bedrock;
    public GameObject andesite;
    public GameObject tuff;
    public GameObject grassBlock;
    public GameObject sand;

    [Header("Trees")]
    public GameObject oakLeave;
    public GameObject oakLog;
    private int[,] blockHight;
    private bool[,] isBlockDesert;

    [Header("World size")]
    public int xSize;// Рамземер мира по x
    public int zSize;// Рамземер мира по z

    [Header("Lakes, rivers and oceans")]
    public int waterLevelY = 2;
    public GameObject water;

    [Header("Chunks")]
    public Chunk[,] chunks;
    public int size = 16;
    public int chunksX = 4;
    public int chunksZ = 4;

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
        GameObject chunkObject = new GameObject($"Chunk_{chunkX}_{chunkZ}");
        int blockLayer = LayerMask.NameToLayer("block");
        if (blockLayer >= 0) chunkObject.layer = blockLayer;
        chunkObject.transform.SetParent(transform, false);

        chunkObject.transform.localPosition = new Vector3(chunkX * Chunk.size, 0, chunkZ * Chunk.size);

        Chunk chunk = chunkObject.AddComponent<Chunk>();
        chunks[chunkX, chunkZ] = chunk;

        chunk.GenerateData(chunkX, chunkZ, heightOffsetX, heightOffsetZ, biomeOffsetX, biomeOffsetZ, waterLevelY);

        //chunk.BuildMesh();
    }

    public Chunk GetChunk(int x, int z)
    {
        if (chunks == null || x < 0 || z < 0 || x >= chunks.GetLength(0) || z >= chunks.GetLength(1)) return null;

        return chunks[x, z];
    }

    public bool TryFindCell(Vector3 worldPoint, out Chunk chunk, out Vector3Int cell)
    {
        chunk = null;
        cell = default;

        foreach (Chunk candidate in GetComponentsInChildren<Chunk>())
        {
            Vector3 localPoint = candidate.transform.InverseTransformPoint(worldPoint);
            Vector3Int localCell = Vector3Int.FloorToInt(localPoint + Vector3.one * 0.5f);

            if (localCell.x < 0 || localCell.x >= Chunk.size || localCell.y < Chunk.minY || localCell.y > Chunk.maxY || localCell.z < 0 || localCell.z >= Chunk.size)
            {
                continue;
            }
            
            chunk = candidate;
            cell = localCell;
            
            return true;
        }

        return false;
    }

    public void GenerateWorld()
    {
        biomeOffsetX = Random.Range(1000f, 10001f);
        biomeOffsetZ = Random.Range(1000f, 10001f);
        heightOffsetX = Random.Range(1000f, 10001f);
        heightOffsetZ = Random.Range(1000f, 10001f);

        blockHight = new int[xSize, zSize];
        isBlockDesert = new bool[xSize, zSize];
        chunks = new Chunk[chunksX, chunksZ];

        for (int x = 0; x < chunksX; x++)// Генераыя по x
        {
            for (int z = 0; z < chunksZ; z++)// На каждый x по 16 блоков по оси z
            {
                GenerateChunks(x, z);
            }
        }
        for (int x = 0; x < chunksX; x++)// Генераыя по x
        {
            for (int z = 0; z < chunksZ; z++)// На каждый x по 16 блоков по оси z
            {
                chunks[x, z].BuildMesh();
            }
        }
    }

    void SetBlock(GameObject block, int x, int y, int z, Transform parent = null)// Ставить блок(как /setBlock в маине)
    {
        Vector3 position = new Vector3(x, y, z);

        Instantiate(block, position, Quaternion.identity, parent == null ? transform : parent);// Ставица блок
    }
}