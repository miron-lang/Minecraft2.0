using UnityEngine;

internal sealed class SwimmingAnimation
{
    private readonly Transform[] bones;
    private readonly Vector3[] restPosition, savedPosition;
    private readonly Quaternion[] restRotation, savedRotation;
    private readonly Vector3 pivot;
    private bool applied;
    private float phase;
    public float Weight { get; private set; }

    public SwimmingAnimation(Transform player)
    {
        bones = new[] { player.Find("Torso"), player.Find("RightLeg"), player.Find("LeftLeg"),
            player.Find("Torso/RightArm"), player.Find("Torso/LeftArm") };
        restPosition = new Vector3[bones.Length];
        savedPosition = new Vector3[bones.Length];
        restRotation = new Quaternion[bones.Length];
        savedRotation = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++)
            if (bones[i] != null)
            {
                restPosition[i] = bones[i].localPosition;
                restRotation[i] = bones[i].localRotation;
            }
        pivot = restPosition[0] + Vector3.up * 0.25f;
    }

    public void Restore()
    {
        if (!applied) return;
        for (int i = 0; i < bones.Length; i++)
            if (bones[i] != null)
            {
                bones[i].localPosition = savedPosition[i];
                bones[i].localRotation = savedRotation[i];
            }
        applied = false;
    }

    public void Reset()
    {
        Restore();
        Weight = 0f;
        phase = 0f;
    }

    public void Apply(bool swimming, bool compact, float pitch, float deltaTime, Vector3 standingCenter, Vector3 swimmingCenter)
    {
        Weight = Mathf.MoveTowards(Weight, compact ? 1f : 0f, deltaTime * 6f);
        if (Weight <= 0f) { phase = 0f; return; }
        if (swimming) phase = Mathf.Repeat(phase + deltaTime / 1.4f, 1f);// Без спринта нет гребков
        Quaternion body = Quaternion.Euler(90f + pitch, 0f, 0f);
        Vector3 offset = swimmingCenter - (pivot + body * (standingCenter - pivot));// Модель в том же месте что хитбокс
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == null) continue;
            savedPosition[i] = bones[i].localPosition;
            savedRotation[i] = bones[i].localRotation;
            Vector3 position = restPosition[i];
            Quaternion rotation;
            if (i < 3)
            {
                position = pivot + body * (position - pivot) + offset;
                float kick = i == 0 || !swimming ? 0f : Mathf.Sin(phase * Mathf.PI * 4f + (i == 1 ? 0f : Mathf.PI)) * 14f;
                rotation = body * Quaternion.Euler(kick, 0f, 0f) * restRotation[i];
            }
            else
            {
                Vector3 angles = ArmAngles(phase, i == 3);
                rotation = Quaternion.Slerp(savedRotation[i], restRotation[i], Weight) * Quaternion.Euler(angles * Weight);// Поднимаем руки через бок без переворота
            }
            bones[i].localPosition = Vector3.Lerp(savedPosition[i], position, Weight);
            bones[i].localRotation = i < 3 ? Quaternion.Slerp(savedRotation[i], rotation, Weight) : rotation;
        }
        applied = true;
    }

    internal static Vector3 ArmAngles(float cycle, bool right)
    {
        float pull = cycle < 0.55f ? Mathf.SmoothStep(0f, 1f, cycle / 0.55f) :
            1f - Mathf.SmoothStep(0f, 1f, (cycle - 0.55f) / 0.45f);
        float recovery = cycle < 0.55f ? 0f : Mathf.Sin((cycle - 0.55f) / 0.45f * Mathf.PI);
        return new Vector3(-20f * recovery, 0f, (right ? 1f : -1f) * Mathf.Lerp(170f, 10f, pull));
    }
}
