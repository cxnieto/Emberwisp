using NUnit.Framework;

public class RunTests
{
    const float Dt = 1f / 120f;

    static Course Open(params Prop[] props)
    {
        var c = new Course { finish = 60f };
        c.acts.Add((-99f, 0));
        c.props.AddRange(props);
        return c;
    }

    static Run Make(Course c, bool oneHit = false, Traits t = null) => new(new RunSetup { course = c, oneHit = oneHit, traits = t ?? new Traits(), speed = 4f });

    static void Hover(Run r, float until, float level = 0.6f)
    {
        bool press = false;
        while (!r.over && r.s < until)
        {
            press = !press && r.body.y < level && r.body.vy < 0f;
            r.Tick(press, Dt);
        }
    }

    [Test]
    public void TapLiftsAndGravityPulls()
    {
        var b = new Body();
        b.Step(true, Dt);
        Assert.Greater(b.vy, 6f);
        for (int i = 0; i < 120; i++) b.Step(false, Dt);
        Assert.Greater(0f, b.vy);
    }

    [Test]
    public void HoldingOnlyCountsAsOneTap()
    {
        var r = Make(Open());
        for (int i = 0; i < 60; i++) r.Tick(true, Dt);
        Assert.AreEqual(1, r.taps);
    }

    [Test]
    public void GlidingFallsSlower()
    {
        Body a = new() { y = 3f }, b = new() { y = 3f, held = true };
        for (int i = 0; i < 60; i++) { a.Step(false, Dt); b.Step(true, Dt); }
        Assert.Greater(b.y, a.y + 0.5f);
        Assert.IsTrue(b.gliding);
    }

    [Test]
    public void OneHitEndsTheEndlessShow()
    {
        var r = Make(Open(new Prop { kind = Kind.Gate, x = 6f, y = -3f, gap = 2f }), true);
        Hover(r, 20f);
        Assert.IsTrue(r.over);
        Assert.IsFalse(r.finished);
    }

    [Test]
    public void HitsCostFlameAndGiveABreak()
    {
        var r = Make(Open(new Prop { kind = Kind.Gate, x = 6f, y = -3f, gap = 2f }));
        Hover(r, 9f);
        Assert.AreEqual(1, r.hits);
        Assert.IsFalse(r.over);
        Assert.Greater(0.66f, r.flame);
    }

    [Test]
    public void BellTakesTheFirstHit()
    {
        var r = Make(Open(new Prop { kind = Kind.Gate, x = 6f, y = -3f, gap = 2f }), true, new Traits { bells = 1 });
        Hover(r, 9f);
        Assert.IsFalse(r.over);
        Assert.AreEqual(0, r.hits);
    }

    [Test]
    public void GatesScoreOnce()
    {
        var r = Make(Open(new Prop { kind = Kind.Gate, x = 6f, y = 0.9f, gap = 4f }));
        Hover(r, 12f);
        Assert.AreEqual(1, r.gates);
        Assert.AreEqual(1, r.Score);
    }

    [Test]
    public void FirefliesFeedTheFlameAndMissingBreaksTheStreak()
    {
        var r = Make(Open(new Prop { kind = Kind.Firefly, x = 4f, y = 1.1f }, new Prop { kind = Kind.Firefly, x = 5f, y = 1.1f }, new Prop { kind = Kind.Firefly, x = 8f, y = -3f }));
        r.flame = 0.5f;
        Hover(r, 12f);
        Assert.AreEqual(2, r.flies);
        Assert.AreEqual(2, r.bestStreak);
        Assert.AreEqual(0, r.streak);
        Assert.AreEqual(0.5f + 0.09f - 0.036f * r.time, r.flame, 0.01f);
    }

    [Test]
    public void FlameRunsOut()
    {
        var r = Make(Open());
        r.flame = 0.1f;
        Hover(r, 50f);
        Assert.IsTrue(r.over);
        Assert.IsFalse(r.finished);
    }

    [Test]
    public void RainBurnsFaster()
    {
        var c = Open();
        c.zones.Add(new Zone { kind = Weather.Rain, x0 = 0f, x1 = 30f });
        Run dry = Make(Open()), wet = Make(c);
        Hover(dry, 20f);
        Hover(wet, 20f);
        Assert.Greater(dry.flame, wet.flame + 0.1f);
    }

    [Test]
    public void FiveEmbersBeatAGuardian()
    {
        var c = Open();
        for (int i = 0; i < 6; i++) c.props.Add(new Prop { kind = Kind.Ember, x = 4f + i * 2f, y = 1.1f });
        var r = new Run(new RunSetup { course = c, speed = 4f, embersNeeded = Scenes.EmbersNeeded });
        Hover(r, 50f);
        Assert.IsTrue(r.finished);
        Assert.AreEqual(5, r.embers);
    }

    [Test]
    public void GuardianWinsWithoutEmbers()
    {
        var r = new Run(new RunSetup { course = Open(), speed = 4f, embersNeeded = Scenes.EmbersNeeded, traits = new Traits { drain = 0f } });
        Hover(r, 99f);
        Assert.IsTrue(r.over);
        Assert.IsFalse(r.finished);
    }

    [Test]
    public void FloorHurts()
    {
        var r = Make(Open(), true);
        for (int i = 0; i < 400 && !r.over; i++) r.Tick(false, Dt);
        Assert.IsTrue(r.over);
    }
}
