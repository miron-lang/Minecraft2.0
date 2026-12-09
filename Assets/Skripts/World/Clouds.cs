using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class Clouds : MonoBehaviour
{
    [Header("Clouds")]
    public Transform player;// Игрок
    public Texture2D texture;// Карта облаков
    public Material material;// Матерял облаков
    public bool is3D = true;// Обьёмные облака или плоские
    [Min(0)] public int minHeight = 75;// Высота от
    [Min(0)] public int maxHeight = 125;// Высота до
    [Range(0f, 2f)] public float heightNoise = 1f;// Насколько высота отличается от середины
    [Range(0, 128)] public int chunkDistance = 16;// Чянков облаков от игрока

    [Header("Size")]
    [Min(1)] public int pixelSize = 8;// Размер пикселя облака
    [Min(1)] public int thickness = 4;// Толщина облаков
    public bool randomThickness = true;// Случайная толщина каждого облака
    [Min(1)] public int minThickness = 2;// Толщина от
    [Min(1)] public int maxThickness = 8;// Толщина до
    [Min(1)] public int chunksPerFrame = 2;// Сколько чянков делать за кадр

    [Header("Wind")]
    public Vector2 windDirection = Vector2.right;// Куда летят по X и Z
    [Min(0f)] public float minHeightSpeed = 0.4f;// Скорость нижних облаков
    [Min(0f)] public float maxHeightSpeed = 1.2f;// Скорость верхних облаков

    [Header("Shadows")]
    [Range(0f, 1f)] public float shadowStrength = 0.175f;// Сила облачных теней

    private const int chunkSize = 16;// Пикселей облака в чянке
    private const int layerCount = 5;// Высоты целых облаков
    private readonly Dictionary<Vector3Int, GameObject> chunks = new Dictionary<Vector3Int, GameObject>();
    private readonly Dictionary<Vector3Int, Mesh> meshes = new Dictionary<Vector3Int, Mesh>();
    private readonly Dictionary<Vector3Int, bool> filledChunks = new Dictionary<Vector3Int, bool>();
    private readonly Queue<Vector3Int> pending = new Queue<Vector3Int>();
    private readonly List<Vector3Int> wanted = new List<Vector3Int>();
    private readonly List<Vector3Int> removed = new List<Vector3Int>();
    private readonly List<KeyValuePair<Vector3Int, GameObject>> rebased = new List<KeyValuePair<Vector3Int, GameObject>>();
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector3> normals = new List<Vector3>();
    private readonly List<int> triangles = new List<int>();
    private readonly CloudLayer[] layers = new CloudLayer[layerCount];
    private readonly Vector4[] shadowHeights = new Vector4[layerCount];
    private readonly Vector4[] shadowOffsets = new Vector4[layerCount];
    private int[] cloudMap;
    private float[] cloudThickness;
    private int mapWidth, mapHeight;
    private Texture2DArray shadowLayers;
    private Texture2D lastTexture;
    private Material lastMaterial;
    private int lastPixelSize, lastThickness, lastMinHeight, lastMaxHeight;
    private int lastMinThickness, lastMaxThickness;
    private float lastNoise;
    private bool last3D;
    private bool lastRandomThickness;
    private int lastDistance = -1;
    private float nextPlayerSearch;
    private static readonly int shadowTextureId = Shader.PropertyToID("_CloudShadowLayers");
    private static readonly int shadowSettingsId = Shader.PropertyToID("_CloudShadowSettings");
    private static readonly int shadowMapSizeId = Shader.PropertyToID("_CloudShadowMapSize");
    private static readonly int shadowHeightsId = Shader.PropertyToID("_CloudLayerHeights");
    private static readonly int shadowOffsetsId = Shader.PropertyToID("_CloudLayerOffsets");

    private class CloudLayer
    {
        public Transform root;
        public Vector2 offset;
        public Vector2Int center;
        public bool active;
        public float height;
    }

    public static void EnsureClouds()
    {
        if (!Application.isPlaying || FindFirstObjectByType<Clouds>(FindObjectsInactive.Include) != null) return;
        GameObject prefab = Resources.Load<GameObject>("Clouds");
        if (prefab != null) Instantiate(prefab).name = "Clouds";// Подключаем облака если их ещё нет в сцене
    }

    void OnEnable()
    {
        nextPlayerSearch = 0f;
        ReloadMap();
    }

    void Update()
    {
        if (texture != lastTexture || material != lastMaterial || pixelSize != lastPixelSize || thickness != lastThickness ||
            minHeight != lastMinHeight || maxHeight != lastMaxHeight || heightNoise != lastNoise || is3D != last3D ||
            randomThickness != lastRandomThickness || minThickness != lastMinThickness || maxThickness != lastMaxThickness)
            ReloadMap();
        if (cloudMap == null) return;

        if (player == null && Time.unscaledTime >= nextPlayerSearch)
        {
            Movement movement = FindFirstObjectByType<Movement>();
            if (movement != null) player = movement.transform;
            else if (Camera.main != null) player = Camera.main.transform;
            nextPlayerSearch = Time.unscaledTime + 1f;
        }
        if (player == null) return;

        int distance = Mathf.Clamp(chunkDistance, 0, 128);
        bool refresh = distance != lastDistance;
        float chunkWidth = chunkSize * pixelSize;
        Vector2 wind = windDirection.normalized;
        for (int i = 0; i < layerCount; i++)
        {
            CloudLayer layer = layers[i];
            if (!layer.active) continue;
            float speed = Mathf.Lerp(Mathf.Max(0f, minHeightSpeed), Mathf.Max(minHeightSpeed, maxHeightSpeed),
                Mathf.InverseLerp(minHeight, maxHeight, layer.height));
            layer.offset += wind * speed * Time.deltaTime;
            WrapLayer(i);
            layer.root.position = new Vector3(layer.offset.x, layer.height, layer.offset.y);
            Vector2Int center = new Vector2Int(Mathf.FloorToInt((player.position.x - layer.offset.x) / chunkWidth),
                Mathf.FloorToInt((player.position.z - layer.offset.y) / chunkWidth));
            refresh |= center != layer.center;
            layer.center = center;
            shadowOffsets[i] = new Vector4(layer.offset.x, layer.offset.y, 0f, 0f);
        }
        Shader.SetGlobalTexture(shadowTextureId, shadowLayers);
        Shader.SetGlobalVector(shadowMapSizeId, new Vector4(mapWidth, mapHeight, 1f / mapWidth, 1f / mapHeight));
        Shader.SetGlobalVector(shadowSettingsId, new Vector4(is3D ? (randomThickness ? maxThickness : thickness) : 0f,
            pixelSize, Mathf.Clamp01(shadowStrength), layerCount));
        Shader.SetGlobalVectorArray(shadowHeightsId, shadowHeights);
        Shader.SetGlobalVectorArray(shadowOffsetsId, shadowOffsets);// Тень движется вместе с облаком
        if (refresh || lastDistance < 0) UpdateChunks(distance);
        int budget = Mathf.Max(1, chunksPerFrame);
        while (budget-- > 0 && pending.Count > 0) CreateChunk(pending.Dequeue());
    }

    void ReloadMap()
    {
        Vector2[] offsets = new Vector2[layerCount];
        for (int i = 0; i < layerCount; i++)
            if (layers[i] != null) offsets[i] = layers[i].offset;
        ClearClouds();
        pixelSize = Mathf.Max(1, pixelSize);
        thickness = Mathf.Max(1, thickness);
        minThickness = Mathf.Max(1, minThickness);
        maxThickness = Mathf.Max(minThickness, maxThickness);
        minHeight = Mathf.Max(0, minHeight);
        maxHeight = Mathf.Max(minHeight, maxHeight);
        heightNoise = Mathf.Clamp(heightNoise, 0f, 2f);
        lastTexture = texture;
        lastMaterial = material;
        lastPixelSize = pixelSize;
        lastThickness = thickness;
        lastRandomThickness = randomThickness;
        lastMinThickness = minThickness;
        lastMaxThickness = maxThickness;
        lastMinHeight = minHeight;
        lastMaxHeight = maxHeight;
        lastNoise = heightNoise;
        last3D = is3D;
        if (texture == null || material == null) return;
        if (!texture.isReadable)
        {
            Debug.LogError("Включи Read/Write у текстуры облаков.", this);
            return;
        }
        mapWidth = texture.width;
        mapHeight = texture.height;
        Color32[] pixels = texture.GetPixels32();
        cloudMap = new int[pixels.Length];
        cloudThickness = new float[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
            cloudMap[i] = pixels[i].a > 127 && Mathf.Max(pixels[i].r, Mathf.Max(pixels[i].g, pixels[i].b)) > 127 ? -2 : -1;
        AssignHeights();

        shadowLayers = new Texture2DArray(mapWidth, mapHeight, layerCount, TextureFormat.RGBAFloat, false, true)
        { name = "Cloud shadows", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
        Color[] shadowPixels = new Color[pixels.Length];
        for (int layer = 0; layer < layerCount; layer++)
        {
            bool active = false;
            float layerThickness = 0f;
            for (int i = 0; i < pixels.Length; i++)
            {
                bool filled = cloudMap[i] == layer;
                float size = filled && is3D ? cloudThickness[i] : 0f;
                shadowPixels[i] = filled ? new Color(size, 0f, 0f, 1f) : Color.clear;
                layerThickness = Mathf.Max(layerThickness, size);
                active |= filled;
            }
            shadowLayers.SetPixels(shadowPixels, layer);
            float height = Mathf.Lerp(minHeight, maxHeight, layer / (float)(layerCount - 1));
            Transform root = new GameObject("Cloud layer " + layer).transform;
            root.SetParent(transform, false);
            root.position = new Vector3(offsets[layer].x, height, offsets[layer].y);
            layers[layer] = new CloudLayer { root = root, height = height, active = active, offset = offsets[layer] };// При смене 3D облака продолжают лететь
            shadowHeights[layer] = new Vector4(height, layerThickness, 0f, active ? 1f : 0f);
            shadowOffsets[layer] = new Vector4(offsets[layer].x, offsets[layer].y, 0f, 0f);
        }
        shadowLayers.Apply(false, true);
    }

    void AssignHeights()// Одно целое облако на одной высоте
    {
        var random = new System.Random(12345);
        var sizeRandom = new System.Random(54321);
        int[] queue = new int[cloudMap.Length];
        for (int start = 0; start < cloudMap.Length; start++)
        {
            if (cloudMap[start] != -2) continue;
            double noise = System.Math.Sqrt(-2d * System.Math.Log(1d - random.NextDouble())) * System.Math.Cos(2d * System.Math.PI * random.NextDouble());
            int layer = maxHeight == minHeight ? layerCount / 2 : Mathf.RoundToInt(Mathf.Clamp01(0.5f + (float)noise * heightNoise / 6f) * (layerCount - 1));
            float size = GetThickness(layer / (float)(layerCount - 1), (float)sizeRandom.NextDouble());
            int head = 0, tail = 0;
            cloudMap[start] = layer;
            cloudThickness[start] = size;
            queue[tail++] = start;
            while (head < tail)
            {
                int index = queue[head++];
                int x = index % mapWidth, z = index / mapWidth;
                Visit(Mod(x + 1, mapWidth) + z * mapWidth, layer, size, queue, ref tail);
                Visit(Mod(x - 1, mapWidth) + z * mapWidth, layer, size, queue, ref tail);
                Visit(x + Mod(z + 1, mapHeight) * mapWidth, layer, size, queue, ref tail);
                Visit(x + Mod(z - 1, mapHeight) * mapWidth, layer, size, queue, ref tail);
            }
        }
    }

    float GetThickness(float height, float noise)
    {
        if (!randomThickness) return thickness;
        float size = Mathf.Lerp(maxThickness, minThickness, height);// Выше облака в среднем тоньше
        float offset = (noise * 2f - 1f) * (maxThickness - minThickness) * 0.15f;
        return Mathf.Clamp(size + offset, minThickness, maxThickness);
    }

    void Visit(int index, int layer, float size, int[] queue, ref int tail)
    {
        if (cloudMap[index] != -2) return;
        cloudMap[index] = layer;
        cloudThickness[index] = size;// Всё целое облако одной толщины, даже между чянками
        queue[tail++] = index;
    }

    static int Mod(int value, int size) => (value % size + size) % size;

    void WrapLayer(int index)// Возвращаем координаты без скачка облаков
    {
        CloudLayer layer = layers[index];
        int repeatX = mapWidth / GreatestCommonDivisor(mapWidth, chunkSize) * chunkSize * pixelSize;
        int repeatZ = mapHeight / GreatestCommonDivisor(mapHeight, chunkSize) * chunkSize * pixelSize;
        Vector2 wrapped = new Vector2(Mathf.Repeat(layer.offset.x, repeatX), Mathf.Repeat(layer.offset.y, repeatZ));
        Vector2Int shift = new Vector2Int(Mathf.RoundToInt((layer.offset.x - wrapped.x) / (chunkSize * pixelSize)),
            Mathf.RoundToInt((layer.offset.y - wrapped.y) / (chunkSize * pixelSize)));
        layer.offset = wrapped;
        if (shift == Vector2Int.zero) return;
        removed.Clear();
        rebased.Clear();
        foreach (var chunk in chunks)
            if (chunk.Key.y == index)
            {
                removed.Add(chunk.Key);
                rebased.Add(new KeyValuePair<Vector3Int, GameObject>(chunk.Key + new Vector3Int(shift.x, 0, shift.y), chunk.Value));
            }
        foreach (Vector3Int key in removed) chunks.Remove(key);
        foreach (var chunk in rebased)
        {
            chunks.Add(chunk.Key, chunk.Value);
            chunk.Value.transform.localPosition = new Vector3(chunk.Key.x * chunkSize * pixelSize, 0f, chunk.Key.z * chunkSize * pixelSize);
        }
        lastDistance = -1;
    }

    static int GreatestCommonDivisor(int a, int b)
    {
        while (b != 0) { int remainder = a % b; a = b; b = remainder; }
        return a;
    }

    void UpdateChunks(int distance)
    {
        lastDistance = distance;
        removed.Clear();
        foreach (var chunk in chunks)
        {
            Vector2Int center = layers[chunk.Key.y].center;
            if (Mathf.Abs(chunk.Key.x - center.x) > distance || Mathf.Abs(chunk.Key.z - center.y) > distance) removed.Add(chunk.Key);
        }
        foreach (Vector3Int key in removed) { Destroy(chunks[key]); chunks.Remove(key); }
        pending.Clear();
        wanted.Clear();
        for (int layer = 0; layer < layerCount; layer++)
        {
            if (!layers[layer].active) continue;
            Vector2Int center = layers[layer].center;
            for (int x = center.x - distance; x <= center.x + distance; x++)
                for (int z = center.y - distance; z <= center.y + distance; z++)
                {
                    Vector3Int key = new Vector3Int(x, layer, z);
                    if (!chunks.ContainsKey(key) && HasChunk(key)) wanted.Add(key);
                }
        }
        wanted.Sort((a, b) => DistanceToPlayer(a).CompareTo(DistanceToPlayer(b)));// Сначала ближайшие
        foreach (Vector3Int key in wanted) pending.Enqueue(key);
    }

    float DistanceToPlayer(Vector3Int key)
    {
        float width = chunkSize * pixelSize;
        CloudLayer layer = layers[key.y];
        Vector3 center = new Vector3((key.x + 0.5f) * width + layer.offset.x, layer.height, (key.z + 0.5f) * width + layer.offset.y);
        return (center - player.position).sqrMagnitude;
    }

    Vector3Int ShapeKey(Vector3Int key) => new Vector3Int(Mod(key.x * chunkSize, mapWidth), key.y, Mod(key.z * chunkSize, mapHeight));
    bool HasCloud(int x, int z, int layer) => cloudMap[Mod(z, mapHeight) * mapWidth + Mod(x, mapWidth)] == layer;

    bool HasChunk(Vector3Int key)
    {
        Vector3Int shape = ShapeKey(key);
        if (filledChunks.TryGetValue(shape, out bool filled)) return filled;
        for (int x = 0; x < chunkSize; x++)
            for (int z = 0; z < chunkSize; z++)
                if (HasCloud(shape.x + x, shape.z + z, key.y)) { filledChunks.Add(shape, true); return true; }
        filledChunks.Add(shape, false);
        return false;
    }

    void CreateChunk(Vector3Int key)
    {
        if (chunks.ContainsKey(key)) return;
        Vector3Int shape = ShapeKey(key);
        if (!meshes.TryGetValue(shape, out Mesh mesh))
        {
            vertices.Clear(); normals.Clear(); triangles.Clear();
            for (int x = 0; x < chunkSize; x++)
                for (int z = 0; z < chunkSize; z++)
                {
                    int mapX = shape.x + x, mapZ = shape.z + z;
                    if (!HasCloud(mapX, mapZ, key.y)) continue;
                    Vector3 horizontal = Vector3.right * pixelSize;
                    Vector3 depth = Vector3.forward * pixelSize;
                    float size = cloudThickness[Mod(mapZ, mapHeight) * mapWidth + Mod(mapX, mapWidth)];
                    Vector3 vertical = Vector3.up * (is3D ? size : 0f);
                    Vector3 center = new Vector3((x + 0.5f) * pixelSize, vertical.y * 0.5f, (z + 0.5f) * pixelSize);
                    AddFace(center + vertical * 0.5f, depth, horizontal, Vector3.up);
                    AddFace(center - vertical * 0.5f, horizontal, depth, Vector3.down);
                    if (!is3D) continue;// У плоских облаков только верх и низ
                    if (!HasCloud(mapX + 1, mapZ, key.y)) AddFace(center + horizontal * 0.5f, vertical, depth, Vector3.right);
                    if (!HasCloud(mapX - 1, mapZ, key.y)) AddFace(center - horizontal * 0.5f, depth, vertical, Vector3.left);
                    if (!HasCloud(mapX, mapZ + 1, key.y)) AddFace(center + depth * 0.5f, horizontal, vertical, Vector3.forward);
                    if (!HasCloud(mapX, mapZ - 1, key.y)) AddFace(center - depth * 0.5f, vertical, horizontal, Vector3.back);
                }
            mesh = new Mesh { name = "Cloud mesh " + shape };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            meshes.Add(shape, mesh);// Повторяющиеся чянки используют одну модель
        }
        GameObject chunk = new GameObject("Cloud " + key, typeof(MeshFilter), typeof(MeshRenderer));
        chunk.transform.SetParent(layers[key.y].root, false);
        chunk.transform.localPosition = new Vector3(key.x * chunkSize * pixelSize, 0f, key.z * chunkSize * pixelSize);
        chunk.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = chunk.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;// Слабые тени облаков считаются отдельно
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        chunks.Add(key, chunk);
    }

    void AddFace(Vector3 center, Vector3 horizontal, Vector3 vertical, Vector3 normal)
    {
        int start = vertices.Count;
        vertices.Add(center - horizontal * 0.5f - vertical * 0.5f);
        vertices.Add(center + horizontal * 0.5f - vertical * 0.5f);
        vertices.Add(center + horizontal * 0.5f + vertical * 0.5f);
        vertices.Add(center - horizontal * 0.5f + vertical * 0.5f);
        for (int i = 0; i < 4; i++) normals.Add(normal);
        triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
    }

    void ClearClouds()
    {
        Shader.SetGlobalVector(shadowSettingsId, Vector4.zero);
        Shader.SetGlobalTexture(shadowTextureId, null);
        foreach (Mesh mesh in meshes.Values) if (mesh != null) Destroy(mesh);
        for (int i = 0; i < layerCount; i++)
        {
            if (layers[i]?.root != null) Destroy(layers[i].root.gameObject);
            layers[i] = null;
            shadowHeights[i] = shadowOffsets[i] = Vector4.zero;
        }
        if (shadowLayers != null) Destroy(shadowLayers);
        shadowLayers = null;
        chunks.Clear(); meshes.Clear(); filledChunks.Clear(); pending.Clear(); wanted.Clear(); removed.Clear(); rebased.Clear();
        cloudMap = null;
        cloudThickness = null;
        lastDistance = -1;
    }

    void OnDisable()
    {
        ClearClouds();
    }
}
