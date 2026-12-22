using System;

public enum Beat { Gate, Sway, Shutter, Pair, Pendulum, Crow, Lunge, Leap, Rise, Fire, Rest }

public class Weaver
{
    const float Low = -1.9f, High = 2f;

    public readonly Course course = new();
    readonly Random r;
    public float x = 11f, y, gap = 3.2f, spacing = 5.4f, step = 1.9f, flies = 0.6f;
    public int act;

    public Weaver(int seed, int act)
    {
        r = new Random(seed);
        SetAct(act);
    }

    public float Roll => (float)r.NextDouble();
    public int Pick(int n) => r.Next(n);
    float Sign => r.Next(2) == 0 ? -1f : 1f;

    public void SetAct(int a)
    {
        act = a;
        course.acts.Add((course.acts.Count == 0 ? -99f : x - 3f, a));
    }

    float Wander()
    {
        float to = y + (Roll * 2f - 1f) * step;
        if (MathF.Abs(to - y) < 0.4f) to = y + Sign * 0.7f;
        return Math.Clamp(to, Low, High);
    }

    public void Add(Kind k, float px, float py, float amp = 0f, float freq = 0f, float phase = 0f, float g = 0f, float squeeze = 0f, int style = -1) =>
        course.props.Add(new Prop { kind = k, x = px, y = py, amp = amp, freq = freq, phase = phase, gap = g, squeeze = squeeze, style = style < 0 ? act : style });

    void Trail(float x0, float y0, float x1, float y1, int n)
    {
        for (int i = 1; i <= n; i++)
        {
            float t = i / (n + 1f);
            Add(Kind.Firefly, x0 + (x1 - x0) * t, y0 + (y1 - y0) * (t * t * (3f - 2f * t)));
        }
    }

    public void Put(Beat b)
    {
        float from = y, x0 = x;
        x += b == Beat.Pair ? spacing * 0.9f : spacing;
        y = Wander();
        switch (b)
        {
            case Beat.Gate: Add(Kind.Gate, x, y, g: gap); break;
            case Beat.Sway:
                float amp = 0.7f + Roll * 0.4f, phase = Roll * 6.28f;
                Add(Kind.Gate, x, y - amp * MathF.Sin(phase), amp, 0.55f, phase, gap);
                break;
            case Beat.Shutter: Add(Kind.Gate, x, y, 0f, 1.1f, Sign * 0.5f, gap * 1.08f, 0.62f); break;
            case Beat.Pair:
                Add(Kind.Gate, x, y, g: gap);
                x += 2.5f;
                y = Math.Clamp(y + Sign * 0.5f, Low, High);
                Add(Kind.Gate, x, y, g: gap);
                break;
            case Beat.Pendulum:
                y = Math.Clamp(y, Low, 0.8f);
                float swing = 0.55f + Roll * 0.25f, ph = Roll * 6.28f, a = swing * MathF.Sin(ph);
                float len = (Prop.Pivot - y - 1.35f) / MathF.Cos(a);
                Add(Kind.Pendulum, x - MathF.Sin(a) * len, 0f, swing, 0.6f, ph, len);
                break;
            case Beat.Crow:
                Add(Kind.Crow, x, y + (y > 0f ? -1.25f : 1.25f), 0.25f, 0.8f);
                break;
            case Beat.Lunge:
                y = MathF.Min(y, 0.9f);
                Add(Kind.Lunge, x, y + 1.05f);
                break;
            case Beat.Rise:
                y = MathF.Max(y, -0.7f);
                Add(Kind.Rise, x, y - 1.05f);
                break;
            case Beat.Leap:
                y = MathF.Max(y, -0.4f);
                Add(Kind.Leap, x, y - 1.35f);
                break;
            case Beat.Fire:
                Add(Kind.Fire, x, y + (y > 0f ? -1.2f : 1.2f), 0.15f, 0.9f);
                break;
        }
        float x1 = b == Beat.Pair ? x - 2.5f : x;
        if (b == Beat.Rest || Roll < flies) Trail(x0, from, x1, y, b == Beat.Rest ? 4 : 2);
        if (b == Beat.Rest || Roll < flies * 0.5f) Add(Kind.Firefly, x, y);
    }

    public void Wind(float length) => course.zones.Add(new Zone { kind = Roll < 0.5f ? Weather.Updraft : Weather.Downdraft, x0 = x + 1f, x1 = x + 1f + length });
    public void Rain(float length) => course.zones.Add(new Zone { kind = Weather.Rain, x0 = x + 1f, x1 = x + 1f + length });

    public Course Close()
    {
        course.finish = x + 7f;
        course.props.Sort((a, b) => a.x.CompareTo(b.x));
        return course;
    }
}

public class Stream
{
    public const int GatesPerAct = 20;
    static readonly Beat[][] Extras =
    {
        new[] { Beat.Pendulum, Beat.Pair },
        new[] { Beat.Crow, Beat.Sway, Beat.Lunge },
        new[] { Beat.Leap, Beat.Sway, Beat.Pendulum },
        new[] { Beat.Shutter, Beat.Crow, Beat.Lunge },
        new[] { Beat.Fire, Beat.Shutter, Beat.Rise, Beat.Leap },
    };

    readonly Weaver w;
    readonly int start;
    readonly float hazard;
    int beats;

    public Course course => w.course;

    public Stream(int seed, int act, float hazard = 1f)
    {
        w = new Weaver(seed, act) { flies = 0.45f };
        start = act;
        this.hazard = hazard;
        Extend(40f);
    }

    public void Extend(float until)
    {
        while (w.x < until)
        {
            if (beats > 0 && beats % GatesPerAct == 0) w.SetAct((start + beats / GatesPerAct) % 5);
            w.gap = MathF.Max(2.55f, 3.4f - 0.02f * beats);
            bool extra = beats > 5 && w.Roll < Math.Min(0.45f, 0.15f + beats * 0.006f) * hazard;
            var set = Extras[w.act];
            w.Put(extra ? set[w.Pick(set.Length)] : Beat.Gate);
            beats++;
            if (beats % 9 == 0 && w.act >= 2 && w.act < 4) w.Wind(9f);
            if (beats % 10 == 0 && w.act == 4) w.Rain(14f);
            if (beats % 13 == 0) w.Add(Kind.Moth, w.x + 2.6f, w.y > 0f ? w.y - 1.3f : w.y + 1.3f, 0.3f, 0.9f);
        }
    }
}
