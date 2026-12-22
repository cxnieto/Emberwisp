using System;
using System.Collections.Generic;

public enum Mode { Scene, Endless, Daily, Dark }
public enum Cue { Tap, Gate, Fly, Moth, Page, Ember, Hit, Bell, Floor, Out, Finish, Act, Low }

public class Traits
{
    public float firefly = 0.045f, pull, glide = 1f, drain = 0.036f, rain = 2.6f, light = 1f, wax = 1f, max = 1f, hit = 0.34f;
    public int bells;
}

public class RunSetup
{
    public Mode mode;
    public Course course;
    public Stream stream;
    public Traits traits = new();
    public float speed = 3.3f;
    public int embersNeeded;
    public bool oneHit, dark;
}

public class Run
{
    public const float SafeTime = 1.6f, TopSpeed = 5.8f;

    public readonly RunSetup setup;
    public readonly Course course;
    public readonly HashSet<int> gone = new();
    public readonly List<(Cue cue, int prop)> cues = new();
    public Body body;
    public float s, time, flame, safe;
    public int gates, flies, moths, pages, embers, taps, hits, streak, bestStreak, bells, act;
    public float glideTime;
    public bool over, finished, raining;
    int lo;
    bool low;

    public Run(RunSetup setup)
    {
        this.setup = setup;
        course = setup.course;
        flame = setup.traits.max;
        bells = setup.traits.bells;
        body.y = 0.6f;
        act = course.ActAt(0f);
    }

    public float Speed => setup.stream != null ? MathF.Min(TopSpeed, setup.speed + 0.06f * gates) : setup.speed;
    public int Score => gates + flies;
    public float Meters => s;
    public float Progress => setup.stream != null ? 0f : Math.Clamp(s / course.finish, 0f, 1f);
    public float Glow => Math.Clamp(flame / setup.traits.max, 0f, 1f);

    void Say(Cue c, int prop = -1) => cues.Add((c, prop));

    public void Tick(bool press, float dt)
    {
        if (over) return;
        time += dt;
        safe = MathF.Max(0f, safe - dt);
        s += Speed * dt;
        setup.stream?.Extend(s + 45f);
        body.Step(press, dt, course.Lift(s), setup.traits.glide);
        if (body.tapped) { taps++; Say(Cue.Tap); }
        if (body.gliding) glideTime += dt;
        if (body.grounded) { Say(Cue.Floor); Hurt(-1); if (over) return; }

        raining = course.Raining(s);
        if (!setup.oneHit) Burn(setup.traits.drain * (raining ? setup.traits.rain : 1f) * dt);
        if (over) return;

        int a = course.ActAt(s);
        if (a != act) { act = a; Say(Cue.Act); }
        Props();
        if (over || s < course.finish) return;
        over = true;
        finished = setup.embersNeeded == 0;
        Say(finished ? Cue.Finish : Cue.Out);
    }

    void Burn(float amount)
    {
        flame -= amount;
        if (!low && flame < 0.25f) { low = true; Say(Cue.Low); }
        if (flame > 0.35f) low = false;
        if (flame > 0f) return;
        flame = 0f;
        over = true;
        Say(Cue.Out);
    }

    void Hurt(int i)
    {
        if (safe > 0f) return;
        safe = SafeTime;
        streak = 0;
        if (bells > 0) { bells--; Say(Cue.Bell, i); return; }
        hits++;
        Say(Cue.Hit, i);
        if (setup.oneHit) { over = true; Say(Cue.Out); return; }
        Burn(setup.traits.hit);
    }

    void Props()
    {
        var list = course.props;
        while (lo < list.Count && list[lo].x < s - 8f) lo++;
        for (int i = lo; i < list.Count; i++)
        {
            var p = list[i];
            if (p.x > s + 12f) break;
            if (gone.Contains(i)) continue;
            if (p.Hurts)
            {
                if (p.Touches(s, body.y, Body.Radius)) { Hurt(i); if (over) return; }
                if (p.kind != Kind.Gate || s < p.x + Prop.PostHalf + Body.Radius) continue;
                gone.Add(i);
                gates++;
                Say(Cue.Gate, i);
                continue;
            }
            if (p.kind == Kind.Firefly && s > p.x + 1.2f) { gone.Add(i); streak = 0; continue; }
            var (px, py) = p.At(s);
            float dx = px - s, dy = py - body.y, pull = setup.traits.pull;
            bool drawn = p.kind == Kind.Firefly && dx * dx + dy * dy < pull * pull;
            if (!drawn && !p.Touches(s, body.y, Body.Radius)) continue;
            gone.Add(i);
            Collect(i, p.kind);
            if (over) return;
        }
    }

    void Feed(float amount) => flame = MathF.Min(setup.traits.max, flame + amount);

    void Collect(int i, Kind k)
    {
        switch (k)
        {
            case Kind.Firefly:
                flies++;
                bestStreak = Math.Max(bestStreak, ++streak);
                Feed(setup.traits.firefly);
                Say(Cue.Fly, i);
                break;
            case Kind.Moth: moths++; Feed(0.3f); Say(Cue.Moth, i); break;
            case Kind.Page: pages++; Say(Cue.Page, i); break;
            case Kind.Ember:
                embers++;
                Feed(0.12f);
                Say(Cue.Ember, i);
                if (setup.embersNeeded == 0 || embers < setup.embersNeeded) break;
                over = finished = true;
                Say(Cue.Finish);
                break;
        }
    }

    public int OrderCount(Scene c) => c.order switch
    {
        Order.FewTaps => taps,
        Order.Streak => bestStreak,
        Order.Moth => moths,
        Order.Bright => (int)(flame * 100f),
        _ => hits,
    };

    public bool OrderDone(Scene c) => c.order switch
    {
        Order.NoHit => hits == 0,
        Order.FewTaps => taps <= c.amount,
        Order.Moth => moths > 0,
        _ => OrderCount(c) >= c.amount,
    };

    public int Stars(Scene c)
    {
        if (!finished) return 0;
        bool second = c.Boss ? flame >= Scenes.BrightBoss : flies >= Scenes.FlyGoal(course);
        return 1 + (second ? 1 : 0) + (OrderDone(c) ? 1 : 0);
    }

    public int Wax => (int)MathF.Round((flies * 2 + moths * 10 + embers * 4 + (setup.stream != null ? gates : 0)) * setup.traits.wax);
}
