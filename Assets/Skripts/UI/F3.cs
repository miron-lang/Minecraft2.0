using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public class F3 : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] Rigidbody player;// Игрок
    [SerializeField] Transform head;// Голова игрока

    [Header("F3 settings")]
    [SerializeField] bool showF3;// Открыта ли панель
    [SerializeField, Range(12, 28)] int fontSize = 18;// Размер текста
    [SerializeField] Font font;// Шрифт панели

    private readonly Queue<float> frameTimes = new Queue<float>(1024);
    private const float AverageSeconds = 10f;// За сколько секунд средний FPS
    private float frameSeconds;
    private float fpsSeconds;
    private int fpsFrames;
    private float fps;
    private float nextTextUpdate;
    private float nextTemperatureUpdate;
    private SunMovement dayCycle;
    private readonly string[] playerLines = new string[9];
    private readonly string[] computerLines = new string[8];
    private Canvas panelCanvas;
    private PanelRow[] playerRows;
    private PanelRow[] computerRows;
    private int panelWidth;
    private int panelHeight;
    private Font panelFont;
    private bool ownsFont;
    private AmdSensors sensors;
    private Task<Temperatures> temperatureTask;
    private Temperatures temperatures = new Temperatures();

    void Awake()
    {
        if (player == null)
        {
            Movement movement = FindFirstObjectByType<Movement>();
            if (movement != null)
                player = movement.GetComponent<Rigidbody>();
        }
        if (head == null && player != null)
            head = player.transform.Find("Torso/Head");

        panelFont = font;
        if (panelFont == null)
        {
            panelFont = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "DejaVu Sans Mono", "Courier New" }, fontSize);
            ownsFont = true;
        }
        computerLines[0] = "CPU: " + SystemInfo.processorType;
        computerLines[1] = "Threads: " + SystemInfo.processorCount;
        computerLines[2] = "GPU: " + SystemInfo.graphicsDeviceName;
        computerLines[3] = FormattableString.Invariant($"VRAM: {SystemInfo.graphicsMemorySize / 1024f:0.0} GB");
        computerLines[4] = FormattableString.Invariant($"RAM: {SystemInfo.systemMemorySize / 1024f:0.0} GB");
        sensors = new AmdSensors(SystemInfo.graphicsDeviceName);
    }

    void Update()
    {
        SampleFrame(Time.unscaledDeltaTime);
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)// Если F3 нажата
        {
            showF3 = !showF3;
            nextTextUpdate = 0f;
            nextTemperatureUpdate = 0f;
        }
        if (showF3)
            UpdateTemperatures();
    }

    void SampleFrame(float seconds)// Считаем кадры за время
    {
        if (seconds <= 0f)
            return;
        frameTimes.Enqueue(seconds);
        frameSeconds += seconds;
        while (frameTimes.Count > 1 && frameSeconds - frameTimes.Peek() >= AverageSeconds)
            frameSeconds -= frameTimes.Dequeue();

        fpsFrames++;
        fpsSeconds += seconds;
        if (fpsSeconds >= 0.25f)
        {
            fps = fpsFrames / fpsSeconds;
            fpsFrames = 0;
            fpsSeconds = 0f;
        }
    }

    void LateUpdate()
    {
        if (!showF3)
        {
            HidePanel();
            return;
        }
        if (panelCanvas == null)
            CreatePanel();
        if (!panelCanvas.gameObject.activeSelf)
        {
            panelCanvas.gameObject.SetActive(true);
            nextTextUpdate = 0f;
        }
        if (panelWidth != Screen.width || panelHeight != Screen.height)
            nextTextUpdate = 0f;
        if (Time.unscaledTime < nextTextUpdate)
            return;
        nextTextUpdate = Time.unscaledTime + 0.1f;
        UpdateText();
        UpdatePanel();
    }

    void UpdateText()// Цифры на панели
    {
        playerLines[0] = $"FPS: {fps:0}";
        float average = frameSeconds > 0f ? frameTimes.Count / frameSeconds : 0f;
        playerLines[1] = FormattableString.Invariant($"Average FPS ({Mathf.Min(frameSeconds, AverageSeconds):0.0} s): {average:0}");
        if (dayCycle == null) dayCycle = FindFirstObjectByType<SunMovement>(FindObjectsInactive.Include);
        playerLines[2] = dayCycle != null ? $"Day: {dayCycle.dayCount}" : "Day: unavailable";
        if (player != null)
        {
            Vector3 position = player.position;
            Vector3 speed = player.linearVelocity;
            playerLines[3] = FormattableString.Invariant($"XYZ: {position.x:0.000} / {position.y:0.000} / {position.z:0.000}");
            playerLines[6] = FormattableString.Invariant($"Speed: {speed.x:0.00}, {speed.y:0.00}, {speed.z:0.00}");
            playerLines[7] = FormattableString.Invariant($"Total speed: {speed.magnitude:0.00}");
            float horizontalSpeed = new Vector2(speed.x, speed.z).magnitude;
            playerLines[8] = FormattableString.Invariant($"Horizontal speed: {horizontalSpeed:0.00}");
        }
        else
        {
            playerLines[3] = "Player not found";
            for (int i = 6; i < playerLines.Length; i++)
                playerLines[i] = "";
        }
        if (head != null)
        {
            float yaw = Mathf.DeltaAngle(0f, head.eulerAngles.y);
            float pitch = Mathf.DeltaAngle(0f, head.eulerAngles.x);
            playerLines[4] = FormattableString.Invariant($"Facing: X {pitch:0.0}° / Y {yaw:0.0}°");
        }
        else
        {
            playerLines[4] = "Facing: unavailable";
        }
        playerLines[5] = "";
        computerLines[5] = "CPU temperature: " + TemperatureText(temperatures.cpu);
        computerLines[6] = "GPU temperature: " + TemperatureText(temperatures.gpu);
        computerLines[7] = float.IsNaN(temperatures.soc) ? "" : "SoC temperature: " + TemperatureText(temperatures.soc);
    }

    string TemperatureText(float value)
    {
        if (!float.IsNaN(value))
            return value.ToString("0") + " °C";
        return temperatureTask != null ? "Reading..." : "Sensor unavailable";
    }

    void UpdateTemperatures()// Читаем температуру раз в секунду
    {
        if (temperatureTask != null)
        {
            if (!temperatureTask.IsCompleted)
                return;
            temperatures = temperatureTask.Status == TaskStatus.RanToCompletion ? temperatureTask.Result : new Temperatures();
            if (temperatureTask.IsFaulted)
                _ = temperatureTask.Exception;
            temperatureTask = null;
            nextTemperatureUpdate = Time.unscaledTime + 1f;
            nextTextUpdate = 0f;
        }
        if (Time.unscaledTime >= nextTemperatureUpdate)
            temperatureTask = Task.Run(sensors.Read);// Датчики читаются в фоне
    }

    void CreatePanel()// Панель без обработки событий мышки
    {
        var panel = new GameObject("F3 panel", typeof(RectTransform), typeof(Canvas));
        panel.SetActive(false);
        panel.transform.SetParent(transform, false);
        panel.layer = gameObject.layer;
        panelCanvas = panel.GetComponent<Canvas>();
        panelCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        panelCanvas.sortingOrder = short.MaxValue;
        playerRows = CreateRows(playerLines.Length, "Player");
        computerRows = CreateRows(computerLines.Length, "Computer");
    }

    PanelRow[] CreateRows(int count, string name)
    {
        var rows = new PanelRow[count];
        for (int i = 0; i < count; i++)
        {
            var background = new GameObject(name + " " + i, typeof(RectTransform), typeof(Image));
            background.transform.SetParent(panelCanvas.transform, false);
            background.layer = gameObject.layer;
            RectTransform box = (RectTransform)background.transform;
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0f, 1f);
            Image image = background.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.6f);
            image.raycastTarget = false;

            var label = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            label.transform.SetParent(box, false);
            label.layer = gameObject.layer;
            Text text = label.GetComponent<Text>();
            text.font = panelFont;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(4f, 2f);
            text.rectTransform.offsetMax = new Vector2(-4f, -2f);
            Shadow shadow = label.GetComponent<Shadow>();
            shadow.effectColor = Color.black;
            shadow.effectDistance = new Vector2(1f, -1f);
            rows[i] = new PanelRow { box = box, text = text };
        }
        return rows;
    }

    void UpdatePanel()// Обновляем текст раз в 0.1 секунды
    {
        panelWidth = Screen.width;
        panelHeight = Screen.height;
        float scale = Mathf.Clamp(Mathf.Min(panelWidth / 1280f, panelHeight / 720f), 0.1f, 1f);
        panelCanvas.scaleFactor = scale;
        float screenWidth = panelWidth / scale;
        float columnWidth = Mathf.Max(9f, Mathf.Min(520f, (screenWidth - 24f) * 0.5f));
        UpdateRows(playerLines, playerRows, 8f, columnWidth, false);
        UpdateRows(computerLines, computerRows, screenWidth - 8f - columnWidth, columnWidth, true);
    }

    void UpdateRows(string[] lines, PanelRow[] rows, float x, float width, bool right)// Строки с тёмным фоном
    {
        float y = 8f;
        for (int i = 0; i < lines.Length; i++)
        {
            PanelRow row = rows[i];
            bool visible = !string.IsNullOrEmpty(lines[i]);
            if (row.box.gameObject.activeSelf != visible)
                row.box.gameObject.SetActive(visible);
            if (!visible)
            {
                y += fontSize * 0.6f;
                continue;
            }

            row.text.fontSize = fontSize;
            row.text.text = lines[i];
            float lineWidth = Mathf.Min(width, row.text.preferredWidth + 8f);
            row.box.sizeDelta = new Vector2(lineWidth, row.box.sizeDelta.y);
            float height = Mathf.Max(fontSize, row.text.preferredHeight);
            float left = right ? x + width - lineWidth : x;
            row.box.anchoredPosition = new Vector2(left, -y);
            row.box.sizeDelta = new Vector2(lineWidth, height + 4f);
            y += height + 4f;
        }
    }

    void HidePanel()
    {
        if (panelCanvas != null && panelCanvas.gameObject.activeSelf)
            panelCanvas.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        HidePanel();
    }

    void OnDestroy()
    {
        if (panelCanvas != null)
            Destroy(panelCanvas.gameObject);
        if (ownsFont && panelFont != null)
            Destroy(panelFont);
        AmdSensors reader = sensors;
        if (temperatureTask != null)
            _ = temperatureTask.ContinueWith(task =>
            {
                _ = task.Exception;
                reader.Dispose();
            }, TaskScheduler.Default);
        else if (reader != null)
            _ = Task.Run(reader.Dispose);
    }

    class PanelRow
    {
        public RectTransform box;
        public Text text;
    }

    class Temperatures
    {
        public float cpu = float.NaN;
        public float gpu = float.NaN;
        public float soc = float.NaN;
    }

    sealed class AmdSensors : IDisposable
    {
        private readonly string gpuName;
        private bool initialized;
        private IntPtr context;
        private int adapter = -1;

        public AmdSensors(string name)
        {
            gpuName = name;
        }

        public Temperatures Read()// Датчики установленного драйвера AMD
        {
            var result = new Temperatures();
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            try
            {
                if (!initialized)
                {
                    initialized = true;
                    Open();
                }
                if (context == IntPtr.Zero || adapter < 0)
                    return result;

                var data = new SensorData { size = Marshal.SizeOf<SensorData>(), values = new Sensor[256] };
                if (ADL2_New_QueryPMLogData_Get(context, adapter, ref data) != 0)
                    return result;
                result.cpu = ReadSensor(data, 32);// Температура CPU
                result.gpu = ReadSensor(data, 28);// Температура графического ядра
                if (float.IsNaN(result.gpu))
                    result.gpu = ReadSensor(data, 8);
                result.soc = ReadSensor(data, 29);// Температура SoC
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            catch (BadImageFormatException) { }
#endif
            return result;
        }

        public void Dispose()
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if (context != IntPtr.Zero)
            {
                ADL2_Main_Control_Destroy(context);
                context = IntPtr.Zero;
            }
#endif
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        void Open()
        {
            if (ADL2_Main_Control_Create(Allocator, 1, out context) != 0)
            {
                context = IntPtr.Zero;
                return;
            }
            if (ADL2_Adapter_NumberOfAdapters_Get(context, out int count) != 0 || count < 1 || count > 250)
                return;
            int size = Marshal.SizeOf<AdapterInfo>();
            IntPtr buffer = Marshal.AllocHGlobal(size * count);
            try
            {
                if (ADL2_Adapter_AdapterInfo_Get(context, buffer, size * count) != 0)
                    return;
                for (int i = 0; i < count; i++)
                {
                    AdapterInfo info = Marshal.PtrToStructure<AdapterInfo>(IntPtr.Add(buffer, i * size));
                    if (string.Equals(info.name, gpuName, StringComparison.OrdinalIgnoreCase))
                    {
                        adapter = info.index;
                        break;
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        static float ReadSensor(SensorData data, int index)
        {
            Sensor sensor = data.values[index];
            return sensor.supported != 0 && sensor.value > 0 && sensor.value < 150 ? sensor.value : float.NaN;
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate IntPtr Allocate(int size);
        private static readonly Allocate Allocator = AllocateMemory;

        [AOT.MonoPInvokeCallback(typeof(Allocate))]
        static IntPtr AllocateMemory(int size)
        {
            return Marshal.AllocHGlobal(size);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        struct AdapterInfo
        {
            public int size, index;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string udid;
            public int bus, device, function, vendor;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string display;
            public int present, exists;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string driverPath;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string driverPathExt;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string pnp;
            public int displayIndex;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Sensor
        {
            public int supported, value;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct SensorData
        {
            public int size;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)] public Sensor[] values;
        }

        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int ADL2_Main_Control_Create(Allocate callback, int connected, out IntPtr context);
        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int ADL2_Main_Control_Destroy(IntPtr context);
        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, out int count);
        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int ADL2_Adapter_AdapterInfo_Get(IntPtr context, IntPtr adapters, int size);
        [DllImport("atiadlxx.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int ADL2_New_QueryPMLogData_Get(IntPtr context, int adapter, ref SensorData data);
#endif
    }
}
