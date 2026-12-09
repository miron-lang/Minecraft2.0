using UnityEngine;
using UnityEngine.Rendering;

public class SunMovement : MonoBehaviour
{
    [Header("Time")]
    [Min(0f)] public float ticksPerSecond = 20f;// Скорость времени
    [Min(0)] public int dayCount;// Сколько прошло дней
    [Range(0, 23999)] public int currentTick = 6000;// Время сейчас
    public const int ticksPerDay = 24000;// Тиков за оборот

    [Header("Sky")]
    public Material skybox;// Небо
    public float sunYaw = -30f;// Направление солнца
    [Min(0f)] public float sunIntensity = 2f;// Свет днём
    [Min(0f)] public float moonIntensity = 0.12f;// Свет ночью

    [Header("Shadows")]
    [Min(0)] public int shadowUpdateInterval = 20;// Раз в сколько тиков солнца обновлять тени, 0 каждый кадр

    private double tickProgress;
    private Light sun;
    private Light moon;
    private Material skyInstance;
    private Material oldSky;
    private Light oldSun;
    private AmbientMode oldAmbientMode;
    private Color oldSkyColor, oldEquatorColor, oldGroundColor, oldFogColor, oldSunColor;
    private float oldSunIntensity;
    private Quaternion oldRotation;
    private static readonly float[] moonBrightness = { 1f, 0.75f, 0.5f, 0.25f, 0.08f, 0.25f, 0.5f, 0.75f };
    private static readonly int skyTimeId = Shader.PropertyToID("_SkyTime");
    private static readonly int cloudLightId = Shader.PropertyToID("_CloudLightDirection");
    private int lastPhase = -1;
    private long lastShadowTick;
    private int lastShadowInterval = -1;
    private float lastShadowYaw;

    void OnEnable()
    {
        sun = GetComponent<Light>();
        oldSky = RenderSettings.skybox;
        oldSun = RenderSettings.sun;
        oldAmbientMode = RenderSettings.ambientMode;
        oldSkyColor = RenderSettings.ambientSkyColor;
        oldEquatorColor = RenderSettings.ambientEquatorColor;
        oldGroundColor = RenderSettings.ambientGroundColor;
        oldFogColor = RenderSettings.fogColor;
        oldRotation = transform.rotation;
        if (sun != null)
        {
            oldSunColor = sun.color;
            oldSunIntensity = sun.intensity;
            moon = new GameObject("Moon light").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 1f);
            moon.shadows = sun.shadows;
            moon.shadowStrength = sun.shadowStrength;
            moon.shadowBias = sun.shadowBias;
            moon.shadowNormalBias = sun.shadowNormalBias;
            moon.cullingMask = sun.cullingMask;
        }
        if (skybox == null) skybox = Resources.Load<Material>("Skybox");
        if (skybox != null)
        {
            skyInstance = new Material(skybox) { name = "Sky runtime" };
            RenderSettings.skybox = skyInstance;
        }
        lastPhase = -1;
        lastShadowInterval = -1;
        ApplyTime();
        Clouds.EnsureClouds();
    }

    internal static void AdvanceClock(ref int days, ref int ticks, long passedTicks)
    {
        long total = System.Math.Max(0, ticks) + System.Math.Max(0L, passedTicks);
        days = (int)System.Math.Min(int.MaxValue, System.Math.Max(0L, days) + total / ticksPerDay);
        ticks = (int)(total % ticksPerDay);
    }

    void Update()
    {
        tickProgress += Time.deltaTime * Mathf.Max(0f, ticksPerSecond);
        long passedTicks = (long)tickProgress;
        tickProgress -= passedTicks;
        AdvanceClock(ref dayCount, ref currentTick, passedTicks);// Полные сутки прибавляем к дням
        ApplyTime();
    }

    void ApplyTime()
    {
        Quaternion skyRotation = Quaternion.Euler(currentTick * (360f / ticksPerDay), sunYaw, 0f);
        Vector3 direction = -(skyRotation * Vector3.forward);
        Vector3 cloudDirection = direction;
        Vector3 skyUp = skyRotation * Vector3.up;
        UpdateSunShadows(skyRotation);
        float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.15f, 0.12f, direction.y));
        int phase = Mathf.Max(0, dayCount) % 8;
        if (sun != null)
        {
            sun.intensity = sunIntensity * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.04f, 0.18f, direction.y));
            sun.color = Color.Lerp(new Color(1f, 0.48f, 0.22f), oldSunColor, Mathf.InverseLerp(0f, 0.25f, direction.y));
            moon.transform.rotation = Quaternion.LookRotation(direction, skyUp);
            moon.intensity = moonIntensity * moonBrightness[phase] * (1f - daylight);
            Light mainLight = sun.intensity >= moon.intensity ? sun : moon;
            if (mainLight == sun && RenderSettings.sun != sun) UpdateSunShadows(skyRotation, true);// На рассвете сразу обновляем направление
            RenderSettings.sun = mainLight;// Ночью светит луна
            cloudDirection = mainLight == sun ? direction : -direction;
        }
        Shader.SetGlobalVector(cloudLightId, new Vector4(cloudDirection.x, cloudDirection.y, cloudDirection.z, 1f));// Облачные тени двигаются без интервала
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.055f, 0.075f, 0.12f), new Color(0.42f, 0.5f, 0.65f), daylight);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.035f, 0.045f, 0.075f), new Color(0.27f, 0.31f, 0.38f), daylight);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.02f, 0.025f, 0.04f), new Color(0.12f, 0.14f, 0.18f), daylight);
        RenderSettings.fogColor = Color.Lerp(new Color(0.035f, 0.045f, 0.08f), new Color(0.64f, 0.77f, 0.94f), daylight);
        Shader.SetGlobalVector(skyTimeId, new Vector4(daylight, moonBrightness[phase], 0f, 1f));
        if (skyInstance == null) return;
        skyInstance.SetVector("_SunDirection", direction);
        skyInstance.SetVector("_SkyRight", skyRotation * Vector3.right);
        skyInstance.SetVector("_SkyUp", skyUp);
        skyInstance.SetFloat("_Daylight", daylight);
        if (phase != lastPhase)
        {
            skyInstance.SetTexture("_MoonTex", skybox.GetTexture("_MoonPhase" + phase));
            lastPhase = phase;
        }
    }

    void UpdateSunShadows(Quaternion rotation, bool force = false)
    {
        int interval = Mathf.Max(0, shadowUpdateInterval);
        long tick = (long)Mathf.Max(0, dayCount) * ticksPerDay + Mathf.Max(0, currentTick);
        long elapsed = tick - lastShadowTick;
        if (!force && interval > 0 && interval == lastShadowInterval && sunYaw == lastShadowYaw && elapsed >= 0 && elapsed < interval)
            return;
        transform.rotation = rotation;// Направление солнечных теней держим до следующего обновления
        lastShadowTick = tick;
        lastShadowInterval = interval;
        lastShadowYaw = sunYaw;
    }

    void OnDisable()
    {
        RenderSettings.skybox = oldSky;
        RenderSettings.sun = oldSun;
        RenderSettings.ambientMode = oldAmbientMode;
        RenderSettings.ambientSkyColor = oldSkyColor;
        RenderSettings.ambientEquatorColor = oldEquatorColor;
        RenderSettings.ambientGroundColor = oldGroundColor;
        RenderSettings.fogColor = oldFogColor;
        transform.rotation = oldRotation;
        if (sun != null) { sun.color = oldSunColor; sun.intensity = oldSunIntensity; }
        if (moon != null) Destroy(moon.gameObject);
        if (skyInstance != null) Destroy(skyInstance);
        Shader.SetGlobalVector(skyTimeId, Vector4.zero);
        Shader.SetGlobalVector(cloudLightId, Vector4.zero);
    }
}
