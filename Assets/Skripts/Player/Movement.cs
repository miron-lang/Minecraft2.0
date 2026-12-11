using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Movement : MonoBehaviour
{
    [Header("Rigid body")]
    private Rigidbody rb;// Физика игрока
    private Fly fly;
    private BoxCollider bodyBox;// Хитбокс игрока
    private PhysicsMaterial movementMaterial;
    private int bodyId;
    private int blockLayer;
    private Collider[] nearbyBlocks = new Collider[96];
    private readonly Dictionary<int, Vector3Int> blockPositions = new Dictionary<int, Vector3Int>();
    private readonly HashSet<Vector3Int> filledCells = new HashSet<Vector3Int>();// Клетки с целыми блоками

    [Header("Movement settings")]
    [SerializeField] float walkingSpeed = 4.3f;// Скорость ходьбы
    [SerializeField] float runningSpeed = 5.6f;// Скорость бега
    public float WalkingSpeed => walkingSpeed;
    public float RunningSpeed => runningSpeed;
    [SerializeField] float acceleration = 60f;// Разгон игрока
    [Range(0f, 1f)] public float backwardsMultiplayer = 0.8f;// Наскоко медлене ходба/бег назад
    public bool isRunning;
    private Vector2 moveInput;
    private readonly SprintInput sprintInput = new SprintInput();
    [SerializeField, HideInInspector] bool balanceUpdated;

    [Header("Jump settings")]
    [SerializeField] float jumpForce = 5f;// Сила прыжка
    [SerializeField] Transform groundCheck;// Точка под ногами
    [SerializeField] LayerMask groundLayer;// Слой земли
    private BoxCollider groundBox;
    private float jumpBuffer;

    [Header("Crouch settings")]
    [SerializeField] float crouchingSpeed = 1.4f;// Скорость на Shift
    private bool crouchHeld;
    private bool isCrouching;
    private Vector3 standingSize;
    private Vector3 standingCenter;
    private const float CrouchingHeight = 1.5f;// Высота сидя
    private float crouchDistance;
    private const float EdgeInset = 0.02f;// Отступ от края блока
    private Vector3 sneakProbeHalf;
    private static readonly Quaternion DiagonalProbe = Quaternion.Euler(0f, 45f, 0f);
    private int solidLayers;

    [Header("Camera")]
    [SerializeField] Transform head;// Голова игрока
    [SerializeField] float mouseSensitivity = 100f;// Чувствительность мышки
    [SerializeField] GameObject firstFace;// Вид от первого лица
    [SerializeField] GameObject thirdFace;// Вид от третьего лица
    public Camera currentCamera;
    public float cameraPitch;// Наклон камеры
    public bool isFirstFace = true;
    private float yaw;
    private Transform cameraPivot;
    private Vector3 standingPivot;
    private float crouchDrop;
    private Camera thirdCamera;
    private Vector3 thirdCameraHome;
    private float thirdCameraDistance;
    private int cameraMask;

    [Header("Animations")]
    [SerializeField] Animator anim;
    private SwimmingAnimation swimmingAnimation;

    [Header("Swimming")]
    [SerializeField] WorldGenerator world;
    [SerializeField] float swimSpeed = 2.2f;// Скорость в воде
    [SerializeField] float swimSprintSpeed = 5.6f;// Скорость спринта в воде
    [SerializeField] float swimUpSpeed = 3.5f;
    [SerializeField] float swimDownSpeed = 2.5f;
    [SerializeField] float sinkingSpeed = 0.5f;
    [SerializeField] float swimAcceleration = 8f;
    [SerializeField] GameObject underWaterUI;
    private Chunk waterChunk;
    private bool swimUp, swimDown;
    private bool swimColliderActive;

    public bool inWater { get; private set; }
    public bool isSwimming { get; private set; }// Поза плавания токо при спринте

    void OnValidate()
    {
        ApplySavedBalance();
    }

    void ApplySavedBalance()// Обновляем старые скорости и прыжок
    {
        if (balanceUpdated)
            return;

        if (walkingSpeed == 7f) walkingSpeed = 4.3f;
        if (runningSpeed == 12f) runningSpeed = 5.6f;
        if (backwardsMultiplayer == 0.5f) backwardsMultiplayer = 0.8f;
        if (jumpForce == 6f) jumpForce = 5f;
        balanceUpdated = true;
    }

    void Awake()
    {
        currentCamera = firstFace.GetComponent<Camera>();
        ApplySavedBalance();
        rb = GetComponent<Rigidbody>();
        fly = GetComponent<Fly>();
        rb.centerOfMass = Vector3.zero;
        rb.constraints |= RigidbodyConstraints.FreezeRotation;// Чтобы игрок не заваливался
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        bodyBox = GetComponent<BoxCollider>();
        movementMaterial = new PhysicsMaterial("Player sliing")
        {
            staticFriction = 0f,
            dynamicFriction = 0f,
            bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounceCombine = PhysicsMaterialCombine.Minimum
        };
        bodyBox.sharedMaterial = movementMaterial;
        bodyId = bodyBox.GetInstanceID();
        bodyBox.hasModifiableContacts = true;
        blockLayer = LayerMask.GetMask("block");
        standingSize = bodyBox.size;
        standingCenter = bodyBox.center;
        float radius = Mathf.Min(standingSize.x * 0.5f - Mathf.Abs(standingCenter.x),
            standingSize.z * 0.5f - Mathf.Abs(standingCenter.z));
        float extent = Mathf.Max(0.001f, radius - EdgeInset) / Mathf.Sqrt(2f);
        sneakProbeHalf = new Vector3(extent, 0.002f, extent);// Проверка края на Shift
        crouchDistance = Mathf.Max(0f, standingSize.y - CrouchingHeight);
        groundBox = groundCheck.GetComponent<BoxCollider>();
        groundBox.isTrigger = true;// Триггер под ногами
        solidLayers = Physics.AllLayers & ~(1 << gameObject.layer);
        yaw = rb.rotation.eulerAngles.y;
        if (head == null)
            head = transform.Find("Torso/Head");

        cameraPivot = new GameObject("Camera Pivot").transform;// Точка поворота камер
        cameraPivot.SetParent(transform, false);
        standingPivot = transform.InverseTransformPoint(firstFace.transform.parent.position);
        cameraPivot.localPosition = standingPivot;
        firstFace.transform.SetParent(cameraPivot, true);
        thirdFace.transform.SetParent(cameraPivot, true);
        thirdCamera = thirdFace.GetComponent<Camera>();
        thirdCameraHome = thirdFace.transform.localPosition;
        thirdCameraDistance = Vector3.Distance(firstFace.transform.position, thirdFace.transform.position);
        cameraMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (world == null) world = FindFirstObjectByType<WorldGenerator>();
        swimmingAnimation = new SwimmingAnimation(transform);
    }

    void OnEnable()
    {
        if (swimmingAnimation == null) swimmingAnimation = new SwimmingAnimation(transform);
        fly = GetComponent<Fly>();
        if (fly == null) fly = gameObject.AddComponent<Fly>();// Подключаем полёт и в уже открытой сцене
        Crosshair.EnsureCrosshair();
        UnderwaterEffect waterEffect = GetComponent<UnderwaterEffect>();
        if (waterEffect == null) waterEffect = gameObject.AddComponent<UnderwaterEffect>();
        if (underWaterUI != null) waterEffect.overlay = underWaterUI;
        Physics.ContactModifyEvent += CheckBlockContacts;
        Physics.ContactModifyEventCCD += CheckFastBlockContacts;
    }

    void OnDisable()
    {
        Physics.ContactModifyEvent -= CheckBlockContacts;
        Physics.ContactModifyEventCCD -= CheckFastBlockContacts;
        swimmingAnimation?.Reset();
        sprintInput.Reset();
        isSwimming = false;
        isRunning = false;
        if (swimColliderActive && bodyBox != null && rb != null && CanFitBody(standingSize, standingCenter, rb.rotation))
        {
            bodyBox.size = standingSize;
            bodyBox.center = standingCenter;
            swimColliderActive = false;
        }
    }

    public bool IsWaterAt(Vector3 position)
    {
        if (world == null) return false;
        if (waterChunk != null)
        {
            Vector3Int cachedCell = Vector3Int.FloorToInt(waterChunk.transform.InverseTransformPoint(position) + Vector3.one * 0.5f);
            if (cachedCell.x >= 0 && cachedCell.x < Chunk.size && cachedCell.z >= 0 && cachedCell.z < Chunk.size)
                return cachedCell.y >= Chunk.minY && cachedCell.y <= Chunk.maxY && waterChunk.GetBlock(cachedCell.x, cachedCell.y, cachedCell.z) == BlockType.Water;
        }
        if (!world.TryFindCell(position, out Chunk chunk, out Vector3Int cell)) return false;
        waterChunk = chunk;// Не ищем все чянки каждый кадр пока игрок в том же
        return chunk.GetBlock(cell.x, cell.y, cell.z) == BlockType.Water;
    }

    void MoveInWater(Quaternion rotation)
    {
        Vector3 targetVelocity = SwimmingMotion.Velocity(moveInput, rotation, cameraPitch, isSwimming,
            swimUp, swimDown, swimSpeed, swimSprintSpeed, swimUpSpeed, swimDownSpeed, sinkingSpeed);
        rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, targetVelocity, swimAcceleration * Time.fixedDeltaTime);
        jumpBuffer = 0f;
        if (rb.useGravity)
            rb.AddForce(-Physics.gravity, ForceMode.Acceleration);
    }

    void FindNearbyBlocks()// Целые блоки вокруг игрока
    {
        Bounds area = bodyBox.bounds;
        area.Encapsulate(new Bounds(area.center + rb.linearVelocity * Time.fixedDeltaTime, area.size));
        area.Expand(2.2f);// По одному соседнему блоку с каждой стороны
        int count = Physics.OverlapBoxNonAlloc(area.center, area.extents, nearbyBlocks, Quaternion.identity, blockLayer, QueryTriggerInteraction.Ignore);
        while (count == nearbyBlocks.Length)
        {
            System.Array.Resize(ref nearbyBlocks, count * 2);
            count = Physics.OverlapBoxNonAlloc(area.center, area.extents, nearbyBlocks, Quaternion.identity, blockLayer, QueryTriggerInteraction.Ignore);
        }

        blockPositions.Clear();
        filledCells.Clear();
        for (int i = 0; i < count; i++)
        {
            if (!(nearbyBlocks[i] is BoxCollider box) || box.attachedRigidbody != null)
                continue;
            Bounds bounds = box.bounds;
            Vector3Int cell = Vector3Int.RoundToInt(bounds.center);
            if ((bounds.size - Vector3.one).sqrMagnitude > 0.000001f || (bounds.center - (Vector3)cell).sqrMagnitude > 0.000001f)
                continue;
            blockPositions[box.GetInstanceID()] = cell;
            filledCells.Add(cell);
        }
    }

    void CheckBlockContacts(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs)
    {
        SkipInsideFaces(pairs, 1f);
    }

    void CheckFastBlockContacts(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs)
    {
        SkipInsideFaces(pairs, -1f);// При быстром столкновении нормаль обратная
    }

    void SkipInsideFaces(NativeArray<ModifiableContactPair> pairs, float sign)// Пропускаем стыки двух блоков
    {
        foreach (var pair in pairs)
        {
            bool playerFirst = pair.colliderInstanceID == bodyId;
            if (!playerFirst && pair.otherColliderInstanceID != bodyId)
                continue;
            int blockId = playerFirst ? pair.otherColliderInstanceID : pair.colliderInstanceID;
            if (!blockPositions.TryGetValue(blockId, out Vector3Int cell))
                continue;
            float direction = playerFirst ? sign : -sign;
            for (int i = 0; i < pair.contactCount; i++)
            {
                Vector3 normal = pair.GetNormal(i) * direction;
                if (normal.x != 0f && filledCells.Contains(cell + (normal.x > 0f ? Vector3Int.right : Vector3Int.left)))
                    normal.x = 0f;
                if (normal.y != 0f && filledCells.Contains(cell + (normal.y > 0f ? Vector3Int.up : Vector3Int.down)))
                    normal.y = 0f;
                if (normal.z != 0f && filledCells.Contains(cell + (normal.z > 0f ? Vector3Int.forward : Vector3Int.back)))
                    normal.z = 0f;
                if (normal.sqrMagnitude < 0.0001f)
                    pair.IgnoreContact(i);
                else if (normal.sqrMagnitude < 0.99999f)
                    pair.SetNormal(i, normal.normalized * direction);// Вдоль стены игрок скользит вниз
            }
        }
    }

    void Update()
    {
        swimmingAnimation?.Restore();// Возвращяем позу до обычного аниматора

        moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        moveInput = Vector2.ClampMagnitude(moveInput, 1f);// Та же скорость по диагонали
        var keyboard = Keyboard.current;
        bool flying = fly != null && fly.isActiveAndEnabled && fly.isFlying;
        swimUp = Input.GetKey(KeyCode.Space) || (keyboard != null && keyboard.spaceKey.isPressed);
        swimDown = Input.GetKey(KeyCode.LeftShift) || (keyboard != null && keyboard.leftShiftKey.isPressed);
        crouchHeld = !flying && !inWater && swimDown;
        bool sprintHeld = Input.GetKey(KeyCode.LeftControl) || (keyboard != null && keyboard.leftCtrlKey.isPressed);
        isRunning = sprintInput.Read(moveInput.y > 0.1f, sprintHeld, !flying && !crouchHeld && !isCrouching, Time.unscaledTime);
        isSwimming = inWater && isRunning && (isSwimming || IsWaterAt(firstFace.transform.position));

        if (flying || (fly != null && fly.SpaceConsumedThisFrame))
            jumpBuffer = 0f;
        else if (Input.GetKeyDown(KeyCode.Space) || (keyboard != null && keyboard.spaceKey.wasPressedThisFrame))// Если пробел нажат
            jumpBuffer = 0.12f;// Время на прыжок перед приземлением

        float sensitivity = mouseSensitivity / 100f;
        yaw += Input.GetAxis("Mouse X") * sensitivity;
        cameraPitch = Mathf.Clamp(cameraPitch - Input.GetAxis("Mouse Y") * sensitivity, -89f, 89f);

        if (Input.GetKeyDown(KeyCode.F5))// Смена камеры
        {
            isFirstFace = !isFirstFace;
            firstFace.SetActive(isFirstFace);
            thirdFace.SetActive(!isFirstFace);

            currentCamera = isFirstFace ? firstFace.GetComponent<Camera>() : thirdFace.GetComponent<Camera>();
        }

        bool isMoving = !flying && !inWater && moveInput.sqrMagnitude > 0f;
        anim.SetBool("Walk", isMoving && !isRunning);
        anim.SetBool("Run", isMoving && isRunning);
        anim.SetBool("Crouch", isCrouching);
        anim.SetFloat("CrouchMove", moveInput.magnitude);
    }

    void LateUpdate()
    {
        Vector3 swimmingCenter = SwimmingMotion.ColliderCenter(standingSize, standingCenter);
        swimmingAnimation?.Apply(isSwimming, swimColliderActive, cameraPitch, Time.deltaTime, standingCenter, swimmingCenter);
        cameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        crouchDrop = Mathf.MoveTowards(crouchDrop, isCrouching ? crouchDistance : 0f, 2.2f * Time.deltaTime);
        cameraPivot.localPosition = standingPivot + Vector3.down * crouchDrop;
        if (swimmingAnimation != null)
        {
            Vector3 eyes = swimmingCenter + Vector3.up * 0.1f;
            Vector3 swimmingPivot = eyes - cameraPivot.localRotation * firstFace.transform.localPosition;
            cameraPivot.localPosition = Vector3.Lerp(cameraPivot.localPosition, swimmingPivot, swimmingAnimation.Weight);// Глаза внутри хитбокса даже у стены
        }
        if (head != null)
            head.rotation = cameraPivot.rotation;// Поворот головы за камерой

        if (!isFirstFace && thirdCamera != null)
            UpdateThirdCamera();
    }

    void UpdateThirdCamera()// Камера от третьего лица
    {
        Transform mount = thirdCamera.transform;
        Vector3 eyes = firstFace.transform.position;
        Vector3 home = mount.parent.TransformPoint(thirdCameraHome);
        Vector3 offset = home - eyes;
        float near = thirdCamera.nearClipPlane;
        float halfHeight = near * Mathf.Tan(thirdCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        Vector3 halfScreen = new Vector3(halfHeight * thirdCamera.aspect, halfHeight, 0.01f);

        Vector3 planeStart = eyes + mount.forward * near;// Центр ближней плоскости камеры
        float fullDistance = offset.magnitude;
        if (fullDistance < 0.001f)
            return;
        float distance = fullDistance;
        Vector3 direction = offset / fullDistance;
        if (Physics.CheckBox(planeStart, halfScreen, mount.rotation, cameraMask, QueryTriggerInteraction.Ignore))
            distance = 0f;
        else if (Physics.BoxCast(planeStart, halfScreen, direction, out RaycastHit hit, mount.rotation, distance, cameraMask, QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(0f, hit.distance - 0.02f);

        if (distance > 0f && Physics.SphereCast(eyes, 0.05f, direction, out RaycastHit bodyHit, distance, cameraMask, QueryTriggerInteraction.Ignore))
            distance = Mathf.Max(0f, bodyHit.distance - 0.02f);
        thirdCameraDistance = Mathf.Min(distance, thirdCameraDistance + 12f * Time.deltaTime);// Плавно отдаляем камеру
        mount.localPosition = Vector3.Lerp(firstFace.transform.localPosition, thirdCameraHome, thirdCameraDistance / fullDistance);
    }

    void UpdateCrouch(Quaternion rotation)// Высота игрока на Shift
    {
        if (isSwimming)
        {
            Vector3 size = SwimmingMotion.ColliderSize;
            Vector3 center = SwimmingMotion.ColliderCenter(standingSize, standingCenter);
            if (!swimColliderActive && !CanFitBody(size, center, rotation))
            {
                isSwimming = false;
                return;
            }
            bodyBox.size = size;
            bodyBox.center = center;
            swimColliderActive = true;
            isCrouching = false;
            return;
        }
        if (swimColliderActive)
        {
            float exitDrop = crouchHeld ? crouchDistance : 0f;
            Vector3 size = standingSize - Vector3.up * exitDrop;
            Vector3 center = standingCenter - Vector3.up * (exitDrop * 0.5f);
            if (!CanFitBody(size, center, rotation)) return;// Под потолком не раздуваем хитбокс в блок
            bodyBox.size = size;
            bodyBox.center = center;
            swimColliderActive = false;
            isCrouching = crouchHeld;
            return;
        }
        if (crouchHeld == isCrouching)
            return;
        if (!crouchHeld && crouchDistance > 0.002f)
        {
            Vector3 top = standingCenter + Vector3.up * ((standingSize.y - crouchDistance) * 0.5f);
            Vector3 half = new Vector3(standingSize.x, crouchDistance, standingSize.z) * 0.5f - Vector3.one * 0.001f;
            if (Physics.CheckBox(rb.position + rotation * top, half, rotation, solidLayers, QueryTriggerInteraction.Ignore))
                return;// Над головой блок
        }
        isCrouching = crouchHeld;
        float drop = isCrouching ? crouchDistance : 0f;
        bodyBox.size = standingSize - Vector3.up * drop;
        bodyBox.center = standingCenter - Vector3.up * (drop * 0.5f);// Ноги остаются на земле
    }

    bool CanFitBody(Vector3 size, Vector3 center, Quaternion rotation)
    {
        Vector3 scale = transform.lossyScale;
        Vector3 half = Vector3.Scale(size, scale) * 0.5f - Vector3.one * 0.002f;
        return !Physics.CheckBox(rb.position + rotation * Vector3.Scale(center, scale), half, rotation, solidLayers, QueryTriggerInteraction.Ignore);
    }

    void FixedUpdate()
    {
        Bounds bounds = bodyBox.bounds;
        Vector3 feetPoint = new Vector3(bounds.center.x, bounds.min.y + 0.1f, bounds.center.z);

        inWater = IsWaterAt(bounds.center) || IsWaterAt(feetPoint);
        if (!inWater || (fly != null && fly.isActiveAndEnabled && fly.isFlying)) isSwimming = false;

        if (inWater)
        {
            crouchHeld = false;
        }

        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        rb.MoveRotation(rotation);// Поворот игрока мышкой
        UpdateCrouch(rotation);
        FindNearbyBlocks();
        if (fly != null && fly.isActiveAndEnabled && fly.isFlying)
        {
            jumpBuffer = 0f;
            fly.Move(rotation);
            return;
        }

        if (inWater)
        {
            MoveInWater(rotation);
            return;
        }

        float forward = moveInput.y;
        if (forward < 0f)
            forward *= backwardsMultiplayer;

        float speed = isRunning ? runningSpeed : walkingSpeed;
        if (isCrouching || swimColliderActive)
            speed = crouchingSpeed;

        Vector3 targetVelocity = rotation * new Vector3(moveInput.x, 0f, forward) * speed;
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;// Ходьба по X и Z
        Vector3 nextVelocity = Vector3.MoveTowards(velocity, targetVelocity, acceleration * Time.fixedDeltaTime);

        bool grounded = (jumpBuffer > 0f || isCrouching) && rb.linearVelocity.y < 0.4f &&
            groundBox.enabled && groundBox.gameObject.activeInHierarchy && HasSupport(rb.position, rb.rotation);
        bool canJump = jumpBuffer > 0f && grounded;
        if (isCrouching && grounded && !canJump)
            nextVelocity = StayOnBlock(Vector3.ClampMagnitude(nextVelocity, crouchingSpeed));
        rb.AddForce(nextVelocity - velocity, ForceMode.VelocityChange);

        if (canJump)
        {
            Vector3 landingVelocity = rb.linearVelocity;
            if (landingVelocity.y < 0f)
                rb.linearVelocity = new Vector3(landingVelocity.x, 0f, landingVelocity.z);
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);// Прыгаем вверх
            jumpBuffer = 0f;
        }

        jumpBuffer = Mathf.Max(0f, jumpBuffer - Time.fixedDeltaTime);
    }

    bool HasSupport(Vector3 position, Quaternion rotation)// Есть ли земля под ногами
    {
        Vector3 half = new Vector3(bodyBox.size.x * 0.5f - EdgeInset, 0.002f, bodyBox.size.z * 0.5f - EdgeInset);
        return FloorUnder(position + rotation * bodyBox.center, half, rotation);
    }

    bool FloorUnder(Vector3 start, Vector3 half, Quaternion rotation)
    {
        Bounds sensor = groundBox.bounds;
        start.y = sensor.max.y + Physics.defaultContactOffset;
        return Physics.BoxCast(start, half, Vector3.down, out RaycastHit hit, rotation,
            start.y - sensor.min.y, groundLayer, QueryTriggerInteraction.Ignore) && hit.distance > 0f && hit.normal.y >= 0.7f;
    }

    bool CanSneakTo(Vector3 position)
    {
        return FloorUnder(position, sneakProbeHalf, Quaternion.identity) ||
            FloorUnder(position, sneakProbeHalf, DiagonalProbe);
    }

    Vector3 StayOnBlock(Vector3 velocity)// Ходьба по краю на Shift
    {
        Vector3 step = velocity * Time.fixedDeltaTime;
        if (CanSneakTo(rb.position + step))
            return velocity;

        if (step.x != 0f && CanSneakTo(rb.position + Vector3.right * step.x))
            return Vector3.right * velocity.x;
        if (step.z != 0f && CanSneakTo(rb.position + Vector3.forward * step.z))
            return Vector3.forward * velocity.z;
        return Vector3.zero;
    }

    private void OnDestroy()
    {
        if (movementMaterial != null) Destroy(movementMaterial);
    }
}
