using System;
using System.Collections.Generic;

public enum Kind { Gate, Pendulum, Crow, Lunge, Rise, Leap, Fire, Firefly, Moth, Page, Ember }

public struct Prop
{
    public const float PostHalf = 0.36f, LungeHalf = 0.28f, Pivot = 5.4f;

    public Kind kind;
    public float x, y, gap, amp, freq, phase, squeeze;
    public int style;

    public bool Hurts => kind <= Kind.Fire;

    public float Gap(float s) => gap * (1f - squeeze * (0.5f - 0.5f * MathF.Cos(freq * (s - x) + phase)));
    public float Angle(float s) => amp * MathF.Sin(freq * (s - x) + phase);

    public float Reach(float s)
    {
        float u = Math.Clamp((s - x + 3.9f) / 2.2f, 0f, 1f);
        float back = Math.Clamp((s - x - 1.2f) / 1.6f, 0f, 1f);
        return MathF.Min(u * u * (3f - 2f * u), 1f - back);
    }

    public (float x, float y) At(float s)
    {
        float wave = amp * MathF.Sin(freq * (s - x) + phase);
        return kind switch
        {
            Kind.Pendulum => (x + MathF.Sin(wave) * gap, Pivot - MathF.Cos(wave) * gap),
            Kind.Crow => (x + (x - s) * 0.45f, y + wave),
            Kind.Fire => (x + (x - s) * 0.9f, y + wave),
            Kind.Lunge => (x, 4.7f + (y - 4.7f) * Reach(s)),
            Kind.Rise => (x, -4.6f + (y + 4.6f) * Reach(s)),
            Kind.Leap => (x - (s - x) * 0.25f, -5.2f + (y + 5.2f) * MathF.Sin(MathF.PI * Math.Clamp((s - x + 3f) / 5f, 0f, 1f))),
            _ => (x, y + wave),
        };
    }

    static bool Circle(float dx, float dy, float r) => dx * dx + dy * dy < r * r;

    static bool Box(float px, float py, float r, float x0, float x1, float y0, float y1)
    {
        float dx = px - Math.Clamp(px, x0, x1), dy = py - Math.Clamp(py, y0, y1);
        return Circle(dx, dy, r);
    }

    public bool Touches(float s, float y0, float r)
    {
        var (px, py) = At(s);
        switch (kind)
        {
            case Kind.Gate:
                float half = Gap(s) * 0.5f;
                return Box(s, y0, r, px - PostHalf, px + PostHalf, py + half, 99f) || Box(s, y0, r, px - PostHalf, px + PostHalf, -99f, py - half);
            case Kind.Lunge: return Box(s, y0, r, px - LungeHalf, px + LungeHalf, py, 99f);
            case Kind.Rise: return Box(s, y0, r, px - LungeHalf, px + LungeHalf, -99f, py);
            case Kind.Pendulum: return Circle(px - s, py - y0, r + 0.4f);
            case Kind.Leap: return Circle(px - s, py - y0, r + 0.42f);
            case Kind.Crow: case Kind.Fire: return Circle(px - s, py - y0, r + 0.26f);
            default: return Circle(px - s, py - y0, r + 0.36f);
        }
    }
}

public enum Weather { Updraft, Downdraft, Rain }

public struct Zone
{
    public Weather kind;
    public float x0, x1;
    public float Lift => kind == Weather.Updraft ? 5f : kind == Weather.Downdraft ? -5f : 0f;
}

public class Course
{
    public const float Floor = -3.35f, Ceiling = 3.6f;

    public readonly List<Prop> props = new();
    public readonly List<Zone> zones = new();
    public readonly List<(float x, int act)> acts = new();
    public float finish = float.MaxValue;

    public int Count(Kind k)
    {
        int n = 0;
        foreach (var p in props) if (p.kind == k) n++;
        return n;
    }

    public float Lift(float s)
    {
        float f = 0f;
        foreach (var z in zones) if (s >= z.x0 && s < z.x1) f += z.Lift;
        return f;
    }

    public bool Raining(float s)
    {
        foreach (var z in zones) if (z.kind == Weather.Rain && s >= z.x0 && s < z.x1) return true;
        return false;
    }

    public int ActAt(float s)
    {
        int a = 0;
        foreach (var (x, act) in acts) if (s >= x) a = act;
        return a;
    }
}
