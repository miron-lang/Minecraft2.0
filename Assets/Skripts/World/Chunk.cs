using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine;

public enum BlockType
{
    Air, Stone, Deepslate, Water, Dirt, GrassBlock, Sand, Gravel, Bedrock, SandStone, Tuff, Andesite, Granite, Diorite, Netherrack, EndStone, Basalt, Blackstone, SoulSand, SoulSoil, Lava, Terracotta, RedSand, RedSandstone, SnowBlock, Ice, PackedIce, Clay, Mud, CoarseDirt, Podzol, MossBlock, Mycelium, RootedDirt, DripstoneBlock, Calcite, SmoothBasalt, PowderSnow, BlueIce, PaleMossBlock, Sculk, CrimsonNylium, WarpedNylium, CoalOre, IronOre, CopperOre, DeepslateIronOre, DeepslateCopperOre, DeepslateRedstoneOre, RedstoneOre, GoldOre, DeepslateGoldOre, LapisOre, DeepslateLapisOre, DeepslateDimandOre, DiamondOre, DeepslateCoalOre, EmeraldOre, DeepslateEmeraldOre, NetherQuartzOre, NetherGoldOre, AncientDebris, OakLeaves, OakLog, SpruceLeaves, SpruceLog, BirchLeaves, BirchLog, JungleLeaves, JungleLog, DarkOakLeaves, DarkOakLog, AcaciaLeaves, AcaciaLog, MangroveLeaves, MangroveLog, MangroveRoots, MuddyMangroveRoots, CherryLeaves, CherryLog, PaleOakLeaves, PaleOakLog, AzaleaLeaves, FloweringAzaleaLeaves, MushroomStem, BrownMushroomBlock, RedMushroomBlock, NetherWartBlock, WarpedWartBlock, CrimsonStem, WarpedStem, Shroomlight, Pumpkin, Melon, BeeNest, CreakingHeart, MagmaBlock, Obsidian, Glowstone, AmethystBlock, BuddingAmethyst, BoneBlock, TubeCoralBlock, BrainCoralBlock, BubbleCoralBlock, FireCoralBlock, HornCoralBlock, DeadTubeCoralBlock, DeadBrainCoralBlock, DeadBubbleCoralBlock, DeadFireCoralBlock, DeadHornCoralBlock, Sponge, WetSponge, SculkCatalyst, Cobblestone, MossyCobblestone, StoneBricks, MossyStoneBricks, CrackedStoneBricks, ChiseledStoneBricks, OakPlanks, SprucePlanks, BirchPlanks, JunglePlanks, DarkOakPlanks, AcaciaPlanks, MangrovePlanks, CherryPlanks, PaleOakPlanks, OakWood, SpruceWood, BirchWood, JungleWood, DarkOakWood, AcaciaWood, MangroveWood, CherryWood, PaleOakWood, NetherBricks, RedNetherBricks, CrackedNetherBricks, ChiseledNetherBricks, PolishedBlackstone, PolishedBlackstoneBricks, CrackedPolishedBlackstoneBricks, ChiseledPolishedBlackstone, GildedBlackstone, CryingObsidian, Prismarine, PrismarineBricks, DarkPrismarine, SeaLantern, PurpurBlock, PurpurPillar, EndStoneBricks, TuffBricks, ChiseledTuff, ChiseledTuffBricks, PolishedTuff, CobbledDeepslate, DeepslateBricks, CrackedDeepslateBricks, DeepslateTiles, CrackedDeepslateTiles, ChiseledDeepslate, PolishedDeepslate, ReinforcedDeepslate, PackedMud, MudBricks, ChiseledSandstone, CutSandstone, SmoothSandstone, ChiseledRedSandstone, CutRedSandstone, SmoothRedSandstone, InfestedStone, InfestedDeepslate, InfestedCobblestone, InfestedStoneBricks, InfestedMossyStoneBricks, InfestedCrackedStoneBricks, InfestedChiseledStoneBricks, SuspiciousSand, SuspiciousGravel, Bricks, SmoothStone, Glass, WhiteWool, HayBlock, Bookshelf, CraftingTable, Furnace, BlastFurnace, Smoker, Barrel, CartographyTable, FletchingTable, SmithingTable, Loom, Spawner, TrialSpawner, Vault, Dispenser, Piston, StickyPiston, Tnt, RedstoneLamp, Target, NoteBlock, Jukebox, RawIronBlock, RawCopperBlock, RawGoldBlock, IronBlock, CopperBlock, GoldBlock, CoalBlock, LapisBlock, RedstoneBlock, EmeraldBlock, DiamondBlock, CopperGrate, CopperBulb, ChiseledCopper, CutCopper, ExposedCopper, ExposedCopperGrate, ExposedCopperBulb, ExposedChiseledCopper, ExposedCutCopper, WeatheredCopper, WeatheredCopperGrate, WeatheredCopperBulb, WeatheredChiseledCopper, WeatheredCutCopper, OxidizedCopper, OxidizedCopperGrate, OxidizedCopperBulb, OxidizedChiseledCopper, OxidizedCutCopper, BambooBlock, BambooMosaic, BambooPlanks, Beacon, Beehive, BlackConcrete, BlackConcretePowder, BlackGlazedTerracotta, BlackShulkerBox, BlackStainedGlass, BlackTerracotta, BlackWool, BlueConcrete, BlueConcretePowder, BlueGlazedTerracotta, BlueShulkerBox, BlueStainedGlass, BlueTerracotta, BlueWool, BrownConcrete, BrownConcretePowder, BrownGlazedTerracotta, BrownShulkerBox, BrownStainedGlass, BrownTerracotta, BrownWool, CarvedPumpkin, ChiseledBookshelf, ChiseledQuartzBlock, ChiseledResinBricks, Crafter, CrimsonHyphae, CrimsonPlanks, CyanConcrete, CyanConcretePowder, CyanGlazedTerracotta, CyanShulkerBox, CyanStainedGlass, CyanTerracotta, CyanWool, DriedKelpBlock, Dropper, GrayConcrete, GrayConcretePowder, GrayGlazedTerracotta, GrayShulkerBox, GrayStainedGlass, GrayTerracotta, GrayWool, GreenConcrete, GreenConcretePowder, GreenGlazedTerracotta, GreenShulkerBox, GreenStainedGlass, GreenTerracotta, GreenWool, HoneyBlock, HoneycombBlock, JackOLantern, LightBlueConcrete, LightBlueConcretePowder, LightBlueGlazedTerracotta, LightBlueShulkerBox, LightBlueStainedGlass, LightBlueTerracotta, LightBlueWool, LightGrayConcrete, LightGrayConcretePowder, LightGrayGlazedTerracotta, LightGrayShulkerBox, LightGrayStainedGlass, LightGrayTerracotta, LightGrayWool, LimeConcrete, LimeConcretePowder, LimeGlazedTerracotta, LimeShulkerBox, LimeStainedGlass, LimeTerracotta, LimeWool, Lodestone, MagentaConcrete, MagentaConcretePowder, MagentaGlazedTerracotta, MagentaShulkerBox, MagentaStainedGlass, MagentaTerracotta, MagentaWool, NetheriteBlock, Observer, OchreFroglight, OrangeConcrete, OrangeConcretePowder, OrangeGlazedTerracotta, OrangeShulkerBox, OrangeStainedGlass, OrangeTerracotta, OrangeWool, PearlescentFroglight, PinkConcrete, PinkConcretePowder, PinkGlazedTerracotta, PinkShulkerBox, PinkStainedGlass, PinkTerracotta, PinkWool, PolishedAndesite, PolishedBasalt, PolishedDiorite, PolishedGranite, PurpleConcrete, PurpleConcretePowder, PurpleGlazedTerracotta, PurpleShulkerBox, PurpleStainedGlass, PurpleTerracotta, PurpleWool, QuartzBlock, QuartzBricks, QuartzPillar, RedConcrete, RedConcretePowder, RedGlazedTerracotta, RedShulkerBox, RedStainedGlass, RedTerracotta, RedWool, ResinBlock, ResinBricks, RespawnAnchor, ShulkerBox, SlimeBlock, SmoothQuartz, StrippedAcaciaLog, StrippedAcaciaWood, StrippedBambooBlock, StrippedBirchLog, StrippedBirchWood, StrippedCherryLog, StrippedCherryWood, StrippedCrimsonHyphae, StrippedCrimsonStem, StrippedDarkOakLog, StrippedDarkOakWood, StrippedJungleLog, StrippedJungleWood, StrippedMangroveLog, StrippedMangroveWood, StrippedOakLog, StrippedOakWood, StrippedPaleOakLog, StrippedPaleOakWood, StrippedSpruceLog, StrippedSpruceWood, StrippedWarpedHyphae, StrippedWarpedStem, TintedGlass, VerdantFroglight, WarpedHyphae, WarpedPlanks, WaxedChiseledCopper, WaxedCopperBlock, WaxedCopperBulb, WaxedCopperGrate, WaxedCutCopper, WaxedExposedChiseledCopper, WaxedExposedCopper, WaxedExposedCopperBulb, WaxedExposedCopperGrate, WaxedExposedCutCopper, WaxedOxidizedChiseledCopper, WaxedOxidizedCopper, WaxedOxidizedCopperBulb, WaxedOxidizedCopperGrate, WaxedOxidizedCutCopper, WaxedWeatheredChiseledCopper, WaxedWeatheredCopper, WaxedWeatheredCopperBulb, WaxedWeatheredCopperGrate, WaxedWeatheredCutCopper, WhiteConcrete, WhiteConcretePowder, WhiteGlazedTerracotta, WhiteShulkerBox, WhiteStainedGlass, WhiteTerracotta, YellowConcrete, YellowConcretePowder, YellowGlazedTerracotta, YellowShulkerBox, YellowStainedGlass, YellowTerracotta, YellowWool, BubbleColumn, FrostedIce, EndGateway, CommandBlock, ChainCommandBlock, RepeatingCommandBlock, StructureBlock, Jigsaw, TestBlock, TestInstanceBlock
}


public class Chunk : MonoBehaviour
{
    public const int size = 16;

    public const int minY = -10;
    public const int maxY = 31;

    public const int height = (maxY - minY) + 1;

    private BlockType[,,] blocks = new BlockType[size, height, size];
    private Quaternion[,,] blockRotations = new Quaternion[size, height, size];

    private Mesh generatedMesh;

    private Mesh waterMesh;
    private MeshFilter waterFilter;
    private MeshRenderer waterRenderer;

    int chunkIndexX;
    int chunkIndexZ;

    WorldGenerator world;

    public void UpdateNeighborsMesh(Vector3Int cell)
    {
        BuildMesh();
        if (cell.x == size - 1) world.GetChunk(chunkIndexX + 1, chunkIndexZ)?.BuildMesh();
        if (cell.z == 0) world.GetChunk(chunkIndexX, chunkIndexZ - 1)?.BuildMesh();
        if (cell.x == 0) world.GetChunk(chunkIndexX - 1, chunkIndexZ)?.BuildMesh();
        if (cell.z == size - 1) world.GetChunk(chunkIndexX, chunkIndexZ + 1)?.BuildMesh();
    }

    public void BuildWaterMesh(BlockCatalog catalog)
    {
        BlockCatalog.Template template = catalog.GetTemplate(BlockType.Water);// Мы получяем гиаметрию, uv и матерялы текущего блока

        if (template == null)
        {
            return;
        }

        if (waterFilter == null)
        {
            GameObject waterObject = new GameObject("Water");
            waterObject.transform.SetParent(transform, false);

            waterFilter = waterObject.AddComponent<MeshFilter>();
            waterRenderer = waterObject.AddComponent<MeshRenderer>();

            waterRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        var triangles = new List<int>();
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();

        for (int x = 0; x < size; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int z = 0; z < size; z++)
                {
                    if (GetBlock(x, y, z) != BlockType.Water) continue;

                    foreach (BlockCatalog.Face face in template.faces)
                    {
                        if (face.direction != Vector3Int.zero)
                        {
                            Vector3Int neighborCell = new Vector3Int(x, y, z) + face.direction;
                            BlockType neighbor = GetBlockWithNeighbors(neighborCell.x, neighborCell.y, neighborCell.z);

                            if (neighbor == BlockType.Water) continue;
                            if (IsSolid(neighbor))
                            {
                                // У твёрдого соседа пытаемся получить шаблон.
                                BlockCatalog.Template neighborTemplate = catalog.GetTemplate(neighbor);
                                // Полностью закрытая соседним кубом грань не должна попадать в меш.

                                if (neighborTemplate != null && neighborTemplate.occludes)
                                    continue;// Переходим к следующему элементу ближайшего цикла.
                            }
                        }

                        int firstVertex = vertices.Count;
                        Vector3 center = new Vector3(x, y, z);

                        // Перебираем готовые вершины группы префаба.
                        foreach (Vector3 vertex in face.vertices)
                            vertices.Add(center + vertex);// Переносим вершины из центра префаба в клетку блока.

                        // Копируем UV целиком, сохраняя их соответствие вершинам.
                        uv.AddRange(face.uv);
                        // Перебираем индексы исходных треугольников группы.
                        foreach (int index in face.triangles)
                            triangles.Add(firstVertex + index);// Сдвигаем индексы на начало добавленных вершин и записываем в нужный подмеш.
                    }
                }
            }
        }
        waterFilter.sharedMesh = null;

        if (waterMesh != null) Destroy(waterMesh);
        waterMesh = new Mesh();

        waterMesh.name = $"{name}_water";

        waterMesh.indexFormat = IndexFormat.UInt32;

        waterMesh.SetVertices(vertices);// Перебираем списки треугольников всех материалов.

        waterMesh.SetTriangles(triangles, 0);
        waterMesh.SetUVs(0, uv);// Назначаем треугольники подмешу с тем же номером, что у материала.

        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();

        waterFilter.sharedMesh = waterMesh;
        waterRenderer.sharedMaterial = template.faces[0].material;

        waterRenderer.enabled = vertices.Count > 0;

    }

    public void BuildMesh()
    {
        BlockCatalog catalog = Resources.Load<BlockCatalog>("BlockCatalog");

        if (catalog == null)
        {
            Debug.LogError("Не найден кототлог блоков, нажми на tools/block/rebuild catalog");
            return;
        }

        var triangles = new List<List<int>>();
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var materials = new List<Material>();
        var materialIndices = new Dictionary<Material, int>();
        //Vector3Int[] directions = { Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down, Vector3Int.forward, Vector3Int.back };

        for (int x = 0; x < size; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int z = 0; z < size; z++)
                {
                    BlockType block = GetBlock(x, y, z);
                    Quaternion rotation = GetBlockRotation(x, y, z);

                    if (IsSolid(block))
                    {
                        BlockCatalog.Template template = catalog.GetTemplate(block);// Мы получяем гиаметрию, uv и матерялы текущего блока

                        if (template == null)
                        {
                            continue;
                        }

                        foreach (BlockCatalog.Face face in template.faces)
                        {
                            if (face.direction != Vector3Int.zero)
                            {
                                Vector3Int rotatedDiraction = Vector3Int.RoundToInt(rotation * (Vector3)face.direction);
                                Vector3Int neighborCell = new Vector3Int(x, y, z) + rotatedDiraction;
                                BlockType neighbor = GetBlockWithNeighbors(neighborCell.x, neighborCell.y, neighborCell.z);
                                // У твёрдого соседа пытаемся получить шаблон.
                                BlockCatalog.Template neighborTemplate = IsSolid(neighbor)
                                    // Для воздуха и воды используем null.
                                    ? catalog.GetTemplate(neighbor) : null;
                                // Полностью закрытая соседним кубом грань не должна попадать в меш.
                                if (neighborTemplate != null && neighborTemplate.occludes)
                                    continue;// Переходим к следующему элементу ближайшего цикла.
                            }

                            // Проверяем, создавали ли уже подмеш для этого материала.
                            if (!materialIndices.TryGetValue(face.material, out int submesh))
                            {
                                // Номер нового подмеша равен количеству уже добавленных материалов.
                                submesh = materials.Count;
                                // Запоминаем номер подмеша для данного материала.
                                materialIndices.Add(face.material, submesh);
                                // Добавляем материал в список renderer.
                                materials.Add(face.material);
                                // Создаём для материала отдельный список треугольников.
                                triangles.Add(new List<int>());
                            }

                            // Запоминаем начало новых вершин внутри общего списка.
                            int firstVertex = vertices.Count;
                            // Центр текущего блока относительно чанка.
                            Vector3 center = new Vector3(x, y, z);
                            // Перебираем готовые вершины группы префаба.
                            foreach (Vector3 vertex in face.vertices)
                                vertices.Add(center + rotation * vertex);// Переносим вершины из центра префаба в клетку блока.

                            // Копируем UV целиком, сохраняя их соответствие вершинам.
                            uv.AddRange(face.uv);
                            // Перебираем индексы исходных треугольников группы.
                            foreach (int index in face.triangles)
                                triangles[submesh].Add(firstVertex + index);// Сдвигаем индексы на начало добавленных вершин и записываем в нужный подмеш.
                        }
                    }
                }
            }
        }

        MeshFilter filter = GetComponent<MeshFilter>();

        if (filter == null)
        {
            filter = gameObject.AddComponent<MeshFilter>();
        }

        MeshRenderer renderer = GetComponent<MeshRenderer>();

        if (renderer == null)
        {
            renderer = gameObject.AddComponent<MeshRenderer>();
        }

        MeshCollider collider = GetComponent<MeshCollider>();

        if (collider == null)
        {
            collider = gameObject.AddComponent<MeshCollider>();
        }


        collider.sharedMesh = null;
        filter.sharedMesh = null;

        if (generatedMesh != null) Destroy(generatedMesh);
        generatedMesh = new Mesh();

        generatedMesh.name = $"{name}_mesh";

        generatedMesh.indexFormat = IndexFormat.UInt32;

        generatedMesh.SetVertices(vertices);
        generatedMesh.subMeshCount = triangles.Count;
        // Перебираем списки треугольников всех материалов.
        for (int i = 0; i < triangles.Count; i++)
            generatedMesh.SetTriangles(triangles[i], i); generatedMesh.SetUVs(0, uv);// Назначаем треугольники подмешу с тем же номером, что у материала.

        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();

        filter.sharedMesh = generatedMesh;
        renderer.sharedMaterials = materials.ToArray();
        if (vertices.Count > 0)
        collider.sharedMesh = generatedMesh;

        BuildWaterMesh(catalog);
    }

    BlockType GetBlockWithNeighbors(int x, int y, int z)
    {
        if (y < minY || y > maxY) return BlockType.Air;

        if (x >= 0 && x < size && z >= 0 && z < size) return GetBlock(x, y, z);

        int offsetX = Mathf.FloorToInt((float) x / size);
        int offsetZ = Mathf.FloorToInt((float) z / size);

        Chunk neighbor = world.GetChunk(chunkIndexX + offsetX, chunkIndexZ + offsetZ);

        if (neighbor == null) return BlockType.Air;

        int localX = x - offsetX * size;
        int localZ = z - offsetZ * size;

        return neighbor.GetBlock(localX, y, localZ);
    }

    void OnDestroy()
    {
        if (generatedMesh != null) Destroy(generatedMesh);
        if (waterMesh != null) Destroy(waterMesh);
    }

    private void AddFace(Vector3 blockCenter, Vector3Int diraction, List<Vector3> vertices, List<int> triangles, List<Vector2> uv, BlockType block)
    {
        Vector3 normal = diraction;
        Vector3 faceCenter = blockCenter + normal * 0.5f;
        Vector3 horizontal = diraction.y != 0 ? Vector3.right : Vector3.up;
        Vector3 vertical = Vector3.Cross(normal, horizontal);
        horizontal *= 0.5f;
        vertical *= 0.5f;
        int firstVertex = vertices.Count;

        // Четыре угла гранив локальнх координатх чанков
        vertices.Add(faceCenter - horizontal - vertical);
        vertices.Add(faceCenter + horizontal - vertical);
        vertices.Add(faceCenter + horizontal + vertical);
        vertices.Add(faceCenter - horizontal + vertical);

        // Два треуголника оброзуют кводрат
        triangles.Add(firstVertex);
        triangles.Add(firstVertex + 1);
        triangles.Add(firstVertex + 2);
        triangles.Add(firstVertex);
        triangles.Add(firstVertex + 2);
        triangles.Add(firstVertex + 3);

        uv.Add(new Vector3(0, 0));
        uv.Add(new Vector3(1, 0));
        uv.Add(new Vector3(1, 1));
        uv.Add(new Vector3(0, 1));

        //Vector2Int tile = GetTextureTile(block, diraction);

        //float tileSize = 0.25f;

        //float left = tile.x * tileSize;
        //float bottom = tile.y * tileSize;
        //float top = bottom + tileSize;
        //float right = left + tileSize;

        //uv.Add(new Vector3(left, bottom));
        //uv.Add(new Vector3(right, bottom));
        //uv.Add(new Vector3(right, top));
        //uv.Add(new Vector3(left, top));
    }

    bool IsSolid(BlockType block)
    {
        return block != BlockType.Air && block != BlockType.Water && block != BlockType.Lava;
    }

    public void SetBlock(int x, int y, int z, BlockType type, Quaternion rotation = default)
    {
        if (x < 0 || x >= size || y < minY || y > maxY || z < 0 || z >= size)
        {
            Debug.LogError($"Блок за гроницами чянка: {x}, {y}, {z}", this);
            return;
        }

        int arrayY = y - minY;

        blocks[x, arrayY, z] = type;
        blockRotations[x, arrayY, z] = type == BlockType.Air || rotation.Equals(default(Quaternion)) ? Quaternion.identity : rotation.normalized;
    }

    public void SetPlayerBlock(int x, int y, int z, BlockType type, Quaternion rotation = default)
    {
        if (x < 0 || x >= size || y < minY || y > maxY || z < 0 || z >= size)
        {
            Debug.LogError($"Блок за гроницами чянка: {x}, {y}, {z}", this);
            return;
        }

        SetBlock(x, y, z, type, rotation);

        world.RememberBlockChange(new Vector2Int(chunkIndexX, chunkIndexZ), new Vector3Int(x, y, z), GetBlock(x, y, z), GetBlockRotation(x, y, z));
    }

    public BlockType GetBlock(int x, int y, int z)
    {
        if (x < 0 || x >= size || y < minY || y > maxY || z < 0 || z >= size) return BlockType.Air;

        int arrayY = y - minY;

        return blocks[x, arrayY, z];
    }

    public Quaternion GetBlockRotation(int x, int y, int z)
    {
        if (x < 0 || x >= size || y < minY || y > maxY || z < 0 || z >= size) return Quaternion.identity;

        Quaternion rotation = blockRotations[x, y - minY, z];

        return rotation.Equals(default(Quaternion)) ? Quaternion.identity : rotation;
    }

    public void GenerateData(int chunkX, int chunkZ, float heightOffsetX, float heightOffsetZ, float biomeOffsetX, float biomeOffsetZ, int waterLevel)
    {
        chunkIndexX = chunkX;
        chunkIndexZ = chunkZ;

        world = GetComponentInParent<WorldGenerator>();

        blocks = new BlockType[size, height, size];
        blockRotations = new Quaternion[size, height, size];

        int[,] heights = new int[size, size];
        bool[,] desert = new bool[size, size];

        for (int localX = 0; localX < size; localX++)
        {
            for (int localZ = 0; localZ < size; localZ++)
            {
                int x = chunkX * size + localX;
                int z = chunkZ * size + localZ;

                //float noise = Mathf.PerlinNoise(x * 0.12f, z * 0.12f);// Шум для высоты
                float biomeNoise = Mathf.PerlinNoise(x * 0.025f + biomeOffsetX, z * 0.025f + biomeOffsetZ);// Шум для биомов

                float plainsNoice = Mathf.PerlinNoise(x * 0.05f + heightOffsetX, z * 0.05f + heightOffsetZ);// Шум для высоту полей
                float duneNoice = Mathf.PerlinNoise(x * 0.035f + 300f + heightOffsetX, z * 0.09f + 500f + heightOffsetZ);// Щум для высоты пустыни

                float plainsHeight = Mathf.Clamp01(plainsNoice) * 6f;// Просчитывоние высоты в полянах
                float desetHeight = Mathf.Clamp01(duneNoice) * 8f;// Просчитывоние высоты в пустыни

                float blend = Mathf.InverseLerp(0.5f, 0.65f, biomeNoise);// Высота в биоме пустыни

                int heightBlocks = Mathf.RoundToInt(Mathf.Lerp(plainsHeight, desetHeight, blend));// Прасчитывоние высоты блоков

                bool isDesert = biomeNoise > 0.5f;// Проверка биома

                bool isUnderWater = heightBlocks < waterLevel;
                BlockType surface = (isDesert || isUnderWater) ? BlockType.Sand : BlockType.GrassBlock;// Настройки зависимые от биома
                BlockType underGround = isDesert ? BlockType.SandStone : BlockType.Dirt;// Настройки зависимые от биома

                heights[localX, localZ] = heightBlocks;
                desert[localX, localZ] = isDesert;

                SetBlock(localX, heightBlocks, localZ, surface);// Начяло ставление блоков
                SetBlock(localX, heightBlocks - 1, localZ, underGround);
                SetBlock(localX, heightBlocks - 2, localZ, underGround);
                SetBlock(localX, heightBlocks - 3, localZ, BlockType.Stone);
                SetBlock(localX, heightBlocks - 4, localZ, BlockType.Stone);
                SetBlock(localX, heightBlocks - 5, localZ, Random.Range(0, 4) == 3 ? BlockType.Andesite : BlockType.Stone);
                SetBlock(localX, heightBlocks - 6, localZ, Random.Range(0, 3) == 2 ? BlockType.Tuff : BlockType.Deepslate);
                SetBlock(localX, heightBlocks - 7, localZ, BlockType.Deepslate);
                SetBlock(localX, heightBlocks - 8, localZ, BlockType.Deepslate);
                SetBlock(localX, heightBlocks - 9, localZ, BlockType.Deepslate);// Канец ставление блоков

                for (int y = minY; y <= heightBlocks - 10; y++)
                {
                    SetBlock(localX, y, localZ, BlockType.Bedrock);
                }



                //for (int y = heightBlocks - 10; y < minY; y--)// Цыкл для бедрока
                //{
                //    SetBlock(localX, heightBlocks - y, localZ, BlockType.Bedrock);
                //}

                for (int y = heightBlocks + 1; y <= waterLevel; y++)
                {
                    SetBlock(localX, y, localZ, BlockType.Water);
                }
            }

        }
        GenerateTrees(heights, desert, waterLevel);
    }

    //private Vector2Int GetTextureTile(BlockType block, Vector3Int diraction)
    //{
    //    switch (block)
    //    {
    //        case BlockType.GrassBlock:
    //            if (diraction == Vector3Int.up)
    //            {
    //                return new Vector2Int(1, 0);
    //            }
    //            if (diraction == Vector3Int.down)
    //            {
    //                return new Vector2Int(0, 0);
    //            }
    //            return new Vector2Int(2, 0);

    //        case BlockType.Dirt:
    //            return new Vector2Int(0, 0);

    //        case BlockType.Sand:
    //            return new Vector2Int(0, 1);

    //        case BlockType.OakLog:
    //            if (diraction == Vector3Int.down || diraction == Vector3Int.up)
    //            {
    //                return new Vector2Int(2, 1);
    //            }
    //            return new Vector2Int(1, 1);

    //        case BlockType.OakLeaves:
    //            return new Vector2Int(2, 2);

    //        default:
    //            return new Vector2Int(3, 0);
    //    }
    //}

    void SpawnNormalTree(int x, int groundY, int z, int treeHeight)
    {

        for (int y = 1; y <= treeHeight; y++)
        {
            SetBlock(x, groundY + y, z, BlockType.OakLog);// Ставица брёвна
        }

        int crownY = groundY + treeHeight + 1;

        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                if (dx == 0 && dz == 0) SetBlock(x, crownY, z, BlockType.OakLog);
                else SetBlock(x + dx, crownY, z + dz, BlockType.OakLeaves);// Ставица листва
            }
        }

        SetBlock(x, crownY + 1, z, BlockType.OakLeaves);// Верхнея Листва начяло
        SetBlock(x + 1, crownY + 1, z, BlockType.OakLeaves);
        SetBlock(x, crownY + 1, z + 1, BlockType.OakLeaves);
        SetBlock(x - 1, crownY + 1, z, BlockType.OakLeaves);
        SetBlock(x, crownY + 1, z - 1, BlockType.OakLeaves);// Верхнея Листва канец
    }
    void GenerateTrees(int[,] heights, bool[,] desert, int waterLevel)
    {
        for (int areaX = 0; areaX + 5 <= size; areaX += 5)
        {
            for (int areaZ = 0; areaZ + 5 <= size; areaZ += 5)
            {
                int x = areaX + Random.Range(1, 4);// X для дерва
                int z = areaZ + Random.Range(1, 4);// Z для дерева

                int groundY = heights[x, z];

                if (!desert[x, z] && groundY >= waterLevel)
                {
                    int treeHeight = Random.Range(2, 4);
                    bool hasSpace = true;

                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            if (heights[x + dx, z + dz] >= groundY + treeHeight + 2)
                            {
                                hasSpace = false;
                            }
    ;
                        }
                    }


                    if (hasSpace) SpawnNormalTree(x, groundY, z, treeHeight);// Дерева спвница
                }
            }
        }
    }
}