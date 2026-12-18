using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class Building : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] Camera firstCamera;// Камера от первого лица
    [SerializeField] Camera secondCamera;// Камера от третьего лица
    [SerializeField] Movement cameraSkript;

    [Header("Hotbar")]
    [SerializeField] Inventory hotBar;// Хотбар игрока

    [Header("Building")]
    public float placeMaxDistance = 4f;// Дальность установки блока
    private int placeMask;

    void Awake()
    {
        if (hotBar == null)
            hotBar = FindFirstObjectByType<Inventory>();// Берём хотбар из сцены

        placeMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");// Луч проходит сквозь игрока
    }

    void LateUpdate()
    {
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)// Правоя кнопка миши нажата
            PlaceBlock();

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)// Левоя кнопка миши нажата
        {
            BrokeBlock();
        }
    }

    static Quaternion GetPlacementRotation(BlockType type, Vector3Int face, Vector3 viewDiraction)
    {
        string name = type.ToString();
        bool axisBlock = 
            name.EndsWith("Log", System.StringComparison.Ordinal) ||
            name.EndsWith("Stem", System.StringComparison.Ordinal) ||
            type == BlockType.Basalt ||
            type == BlockType.PolishedBasalt ||
            type == BlockType.QuartzPillar ||
            type == BlockType.PurpurPillar ||
            type == BlockType.BoneBlock ||
            type == BlockType.HayBlock ||
            type == BlockType.BambooBlock ||
            type == BlockType.StrippedBambooBlock;

        if (axisBlock)
        {
            if (face.x != 0)
            {
                return Quaternion.Euler(0f, 0f, 90f);
            }
            if (face.z != 0)
            {
                return Quaternion.Euler(90f, 0f, 0f);
            }
            return Quaternion.identity;
        }

        Vector3 facing = -viewDiraction;
        facing.y = 0f;

        if (facing.sqrMagnitude < 0.001f)
        {
            return Quaternion.identity;
        }

        float yaw = Mathf.Round(Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg / 90f) * 90f;

        return Quaternion.Euler(0f, yaw, 0f);
    }

void PlaceBlock()// Ставим выбранный блок
    {
        if (hotBar == null || hotBar.currentItem == null || !TryHit(out RaycastHit hit))
            return;

        Chunk hitChunk = hit.collider.GetComponent<Chunk>();

        if (hitChunk == null) return;

        WorldGenerator world = hitChunk.GetComponentInParent<WorldGenerator>();

        if (world == null || world == null) return;

        if (hotBar.currentSlot == null || !hotBar.currentSlot.TryGetComponent(out HotBarSlot slot) || !slot.TryFindBlockType(out BlockType currentBlock)) return;

        Vector3 outsidePoint = hit.point + hit.normal * 0.01f;

        if (!world.TryFindCell(outsidePoint, out Chunk chunk, out Vector3Int cell)) return;

        BlockType block = chunk.GetBlock(cell.x, cell.y, cell.z);

        if (block != BlockType.Air && block != BlockType.Water) return;

        Physics.SyncTransforms();

        Vector3 blockCenter = chunk.transform.TransformPoint(new Vector3(cell.x, cell.y, cell.z));

        if (Physics.CheckBox(blockCenter, Vector3.one * 0.499f, chunk.transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore)) return;

        Vector3Int face = Vector3Int.RoundToInt(chunk.transform.InverseTransformDirection(hit.normal));
        Vector3 viewDiraction = chunk.transform.InverseTransformDirection(cameraSkript.transform.forward);
        Quaternion quaternon = GetPlacementRotation(currentBlock, face, viewDiraction);

        chunk.SetPlayerBlock(cell.x, cell.y, cell.z, currentBlock, quaternon);

        chunk.UpdateNeighborsMesh(cell);
    }

    void BrokeBlock()// Ломаем блок под прицелом
    {
        if (!TryHit(out RaycastHit hit)) return;
        Chunk chunk = hit.collider.GetComponent<Chunk>();

        if (chunk == null) return;

        Vector3 insidePoint = hit.point - hit.normal * 0.01f;
        Vector3 localPoint = chunk.transform.InverseTransformPoint(insidePoint);
        Vector3Int cell = Vector3Int.FloorToInt(localPoint + Vector3.one * 0.5f);
        BlockType block = chunk.GetBlock(cell.x, cell.y, cell.z);

        if (block == BlockType.Air || block == BlockType.Water || block == BlockType.Bedrock) return;

        chunk.SetPlayerBlock(cell.x, cell.y, cell.z, BlockType.Air);

        WorldGenerator world = chunk.GetComponentInParent<WorldGenerator>();

        chunk.UpdateNeighborsMesh(cell);
    }

    bool TryHit(out RaycastHit hit)// Куда смотрит игрок
    {
        hit = default;
        if (cameraSkript == null)
            return false;

        Camera activeCamera = cameraSkript.isFirstFace ? firstCamera : secondCamera;
        if (activeCamera == null)
            return false;

        Physics.SyncTransforms();
        Ray ray = activeCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        Vector3 eyes = firstCamera != null ? firstCamera.transform.position : ray.origin;
        float rayLength = Vector3.Distance(ray.origin, eyes) + placeMaxDistance;
        float closest = float.PositiveInfinity;
        foreach (RaycastHit target in Physics.RaycastAll(ray, rayLength, placeMask, QueryTriggerInteraction.Ignore))
        {
            if (target.distance < closest && !target.collider.transform.IsChildOf(cameraSkript.transform))
            {
                hit = target;// Ближайший блок под прицелом
                closest = target.distance;
            }
        }

        return hit.collider != null && (hit.point - eyes).sqrMagnitude <= placeMaxDistance * placeMaxDistance;
    }
}