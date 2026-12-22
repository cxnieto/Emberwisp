using System;

public struct Body
{
    public const float Tap = 6.4f, Gravity = 18f, MaxFall = 9f, GlideGravity = 6.3f, GlideFall = 2.2f, Radius = 0.28f;

    public float y, vy;
    public bool held, tapped, gliding, grounded;

    public void Step(bool press, float dt, float lift = 0f, float glide = 1f)
    {
        tapped = press && !held;
        held = press;
        if (tapped) vy = Tap;
        gliding = press && vy < 0f;
        float g = gliding ? GlideGravity / glide : Gravity, floor = gliding ? GlideFall / glide : MaxFall;
        vy = MathF.Max(vy + (lift - g) * dt, -floor);
        y += vy * dt;
        grounded = y <= Course.Floor;
        if (grounded) { y = Course.Floor; vy = 7f; }
        if (y > Course.Ceiling) { y = Course.Ceiling; vy = MathF.Min(vy, 0f); }
    }
}
