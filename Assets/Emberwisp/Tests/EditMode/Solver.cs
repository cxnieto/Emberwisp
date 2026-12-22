using System;
using System.Collections.Generic;

public static class Solver
{
    const float Dt = 1f / 60f;
    const int Hold = 4;

    class Node
    {
        public Body body;
        public HashSet<int> gone;
        public int flies, embers, moths, pages, taps, streak, best;
    }

    public struct Result
    {
        public bool ok;
        public float s;
        public int flies, embers, moths, pages, taps, streak;
    }

    public enum Aim { Finish, Flies, Taps, Streak, Rare }

    public static Result Solve(Course c, Func<float, float> speed, Aim aim, float until, int width = 400)
    {
        var start = new Node { gone = new HashSet<int>() };
        start.body.y = 0.6f;
        var beam = new List<Node> { start };
        float s = 0f;
        int lo = 0;
        while (true)
        {
            float v = speed(s);
            while (lo < c.props.Count && c.props[lo].x < s - 8f) lo++;
            var next = new Dictionary<(int, int, bool), Node>();
            foreach (var n in beam)
                for (int press = 0; press < 2; press++)
                {
                    var m = Advance(c, n, press == 1, s, v, lo);
                    if (m == null) continue;
                    var key = ((int)MathF.Round(m.body.y * 6f), (int)MathF.Round(m.body.vy), m.body.held);
                    if (!next.TryGetValue(key, out var old) || Value(m, aim) > Value(old, aim)) next[key] = m;
                }
            if (next.Count == 0) return new Result { s = s };
            s += v * Dt * Hold;
            beam = new List<Node>(next.Values);
            beam.Sort((a, b) => Value(b, aim).CompareTo(Value(a, aim)));
            if (s >= until) return Pack(beam[0], s);
            if (beam.Count > width) beam.RemoveRange(width, beam.Count - width);
        }
    }

    static Result Pack(Node n, float s) => new() { ok = true, s = s, flies = n.flies, embers = n.embers, moths = n.moths, pages = n.pages, taps = n.taps, streak = n.best };

    static float Value(Node n, Aim aim) => aim switch
    {
        Aim.Flies => n.flies * 3 + n.embers * 9,
        Aim.Taps => -n.taps * 2,
        Aim.Streak => n.best * 3 + n.streak,
        Aim.Rare => n.moths * 20 + n.pages * 20 + n.embers * 9,
        _ => 0f,
    } - MathF.Abs(n.body.y) * 0.05f;

    static Node Advance(Course c, Node from, bool press, float s, float v, int lo)
    {
        var n = new Node { body = from.body, gone = from.gone, flies = from.flies, embers = from.embers, moths = from.moths, pages = from.pages, taps = from.taps, streak = from.streak, best = from.best };
        for (int k = 0; k < Hold; k++)
        {
            s += v * Dt;
            n.body.Step(press, Dt, c.Lift(s));
            if (n.body.tapped) n.taps++;
            if (n.body.grounded) return null;
            for (int i = lo; i < c.props.Count; i++)
            {
                var p = c.props[i];
                if (p.x > s + 6f) break;
                if (p.Hurts) { if (p.Touches(s, n.body.y, Body.Radius)) return null; continue; }
                if (n.gone.Contains(i)) continue;
                bool missed = p.kind == Kind.Firefly && s > p.x + 1.2f;
                if (!missed && !p.Touches(s, n.body.y, Body.Radius)) continue;
                n.gone = new HashSet<int>(n.gone) { i };
                if (missed) { n.streak = 0; continue; }
                if (p.kind == Kind.Firefly) { n.flies++; n.best = Math.Max(n.best, ++n.streak); }
                if (p.kind == Kind.Ember) n.embers++;
                if (p.kind == Kind.Moth) n.moths++;
                if (p.kind == Kind.Page) n.pages++;
            }
        }
        return n;
    }
}
