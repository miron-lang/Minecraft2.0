using UnityEngine;

internal static class SwimmingMotion
{
    public static readonly Vector3 ColliderSize = Vector3.one * 0.6f;

    public static Vector3 ColliderCenter(Vector3 standingSize, Vector3 standingCenter)
    {
        return standingCenter + Vector3.down * ((standingSize.y - ColliderSize.y) * 0.5f);// Низ хитбокса остаётся на месте
    }

    public static Vector3 Velocity(Vector2 input, Quaternion rotation, float pitch, bool sprint, bool up, bool down,
        float speed, float sprintSpeed, float upSpeed, float downSpeed, float sinking)
    {
        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 velocity;
        if (sprint)
        {
            Vector3 forward = Quaternion.Euler(pitch, 0f, 0f) * Vector3.forward;
            velocity = rotation * (Vector3.right * input.x + forward * input.y) * sprintSpeed;// Плывём куда смотрим
        }
        else
        {
            velocity = rotation * new Vector3(input.x, 0f, input.y) * speed;
            velocity.y = -sinking;
        }
        if (up) velocity.y = sprint ? velocity.y + upSpeed : upSpeed;
        else if (down) velocity.y -= downSpeed;
        return velocity;
    }
}

internal sealed class SprintInput
{
    private bool forwardHeld, sprinting;
    private float lastForward = float.NegativeInfinity;

    public bool Read(bool forward, bool sprint, bool allowed, float time)
    {
        bool pressed = forward && !forwardHeld;
        forwardHeld = forward;
        if (!allowed)
        {
            sprinting = false;
            lastForward = float.NegativeInfinity;
            return false;
        }
        if (pressed)
        {
            if (time - lastForward <= 0.3f) sprinting = true;// Два раза W включает бег
            lastForward = time;
        }
        if (!forward) sprinting = false;
        else if (sprint) sprinting = true;
        return sprinting;
    }

    public void Reset()
    {
        forwardHeld = sprinting = false;
        lastForward = float.NegativeInfinity;
    }
}
