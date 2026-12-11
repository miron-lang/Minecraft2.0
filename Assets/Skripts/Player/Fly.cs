using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Rigidbody), typeof(Movement))]
public class Fly : MonoBehaviour
{
    [Header("Fly settings")]
    [Min(0.05f)] public float doublePressTime = 0.3f;// Время между двумя пробелами
    [SerializeField, HideInInspector] private bool flying;
    public bool isFlying => flying;
    public bool SpaceConsumedThisFrame => controls.consumed;

    private Rigidbody rb;
    private const float FlySpeed = 7.5f;// Обычная скорость полёта
    private const float SprintSpeed = 12.5f;// Скорость полёта на Ctrl
    private FlySpace controls = new FlySpace();
    private Vector2 moveInput;
    private bool spaceHeld;
    private bool downHeld;
    private bool sprintHeld;
    private bool oldGravity;

    private Movement movement;

    void OnEnable()
    {
        movement = GetComponent<Movement>();

        rb = GetComponent<Rigidbody>();
        oldGravity = rb.useGravity;
        controls = new FlySpace(flying);// Сохраняем полёт при перезагрузке скриптов
        if (flying) rb.useGravity = false;
    }

    void Update()
    {
        spaceHeld = Input.GetKey(KeyCode.Space);

        if (!flying && movement != null && movement.inWater)
        {
            controls = new FlySpace();
            return;
        }

        controls.Read(spaceHeld, Time.unscaledTime, Mathf.Max(0.05f, doublePressTime));

        if (flying != controls.flying)
        {
            flying = controls.flying;
            ApplyFlight();
        }

        moveInput = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        downHeld = Input.GetKey(KeyCode.LeftShift);
        sprintHeld = Input.GetKey(KeyCode.LeftControl);
    }

    void ApplyFlight()
    {
        if (isFlying)
        {
            oldGravity = rb.useGravity;
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;// Останавливаем падение
        }
        else
        {
            rb.useGravity = oldGravity;
            Vector3 velocity = rb.linearVelocity;
            rb.linearVelocity = new Vector3(velocity.x, 0f, velocity.z);
        }
        rb.WakeUp();
    }

    public void Move(Quaternion rotation)// Вызывается из физики Movement
    {
        if (!isFlying || rb == null) return;
        float vertical = spaceHeld ? 1f : downHeld ? -1f : 0f;// Пробел поднимает даже если Shift ещё зажат
        Vector3 velocity = rotation * new Vector3(moveInput.x, 0f, moveInput.y);
        velocity.y = vertical;// Вверх по мировой Y
        rb.useGravity = false;
        float speed = sprintHeld ? SprintSpeed : FlySpeed;
        rb.linearVelocity = Vector3.ClampMagnitude(velocity, 1f) * speed;
    }

    void OnDisable()
    {
        if (isFlying && rb != null)
        {
            rb.useGravity = oldGravity;
            rb.linearVelocity = Vector3.zero;
        }
        controls = new FlySpace(flying);
        spaceHeld = false;
        sprintHeld = false;
        moveInput = Vector2.zero;
    }
}

internal sealed class FlySpace
{
    public bool flying { get; private set; }
    public bool consumed { get; private set; }
    public bool upHeld { get; private set; }
    private float lastPress = float.NegativeInfinity;
    private bool wasHeld;

    public FlySpace(bool alreadyFlying = false)
    {
        flying = alreadyFlying;
    }

    public void Read(bool held, float time, float doubleTime)
    {
        bool pressed = held && !wasHeld;// Одно нажатие считаем только один раз
        wasHeld = held;
        consumed = flying && pressed;
        if (pressed)
        {
            if (time - lastPress <= doubleTime)
            {
                flying = !flying;// Два пробела включают или выключают полёт
                lastPress = float.NegativeInfinity;
                consumed = true;
            }
            else lastPress = time;
        }
        upHeld = flying && held;// Пробел сразу поднимает вверх без задержки
    }
}
