using System;
using NUnit.Framework;

public class SceneTests
{
    [Test]
    public void ThirtyScenesWithNamesAndNotes()
    {
        Assert.AreEqual(30, Scenes.All.Length);
        foreach (var s in Scenes.All) Assert.IsTrue(s.name.Length > 0 && s.note.Length > 0, s.Id.ToString());
        Assert.AreEqual(20, Booklet.Pages.Length);
    }

    [Test]
    public void EveryFireflyCanBeCaught([Range(0, 29)] int id)
    {
        var s = Scenes.All[id];
        var c = Scenes.Build(s);
        var r = Solver.Solve(c, _ => s.speed, Solver.Aim.Flies, c.finish - 0.5f);
        Assert.IsTrue(r.ok, $"stuck at {r.s:0}");
        Assert.GreaterOrEqual(r.flies, Scenes.FlyGoal(c));
        if (s.Boss) Assert.GreaterOrEqual(r.embers, Scenes.EmbersNeeded);
    }

    [Test]
    public void OrdersAreFair([Range(0, 29)] int id)
    {
        var s = Scenes.All[id];
        var c = Scenes.Build(s);
        float until = c.finish - 0.5f;
        if (s.order == Order.FewTaps) Assert.GreaterOrEqual(s.amount, Solver.Solve(c, _ => s.speed, Solver.Aim.Taps, until).taps * 5 / 4);
        if (s.order == Order.Streak) Assert.GreaterOrEqual(Solver.Solve(c, _ => s.speed, Solver.Aim.Streak, until).streak, s.amount);
        var rare = Solver.Solve(c, _ => s.speed, Solver.Aim.Rare, until);
        if (s.order == Order.Moth) Assert.AreEqual(1, rare.moths);
        if (s.HasPage) Assert.AreEqual(1, rare.pages);
    }

    [Test]
    public void EndlessNeverClosesTheWay([Range(1, 12)] int seed)
    {
        var st = new Stream(seed * 77, seed % 5);
        st.Extend(700f);
        var r = Solver.Solve(st.course, x => MathF.Min(Run.TopSpeed, 3.3f + 0.06f * x / 5.4f), Solver.Aim.Finish, 600f);
        Assert.IsTrue(r.ok, $"stuck at {r.s:0}");
    }

    [Test]
    public void SceneIsTheSameEveryTime()
    {
        var a = Scenes.Build(Scenes.All[8]);
        var b = Scenes.Build(Scenes.All[8]);
        Assert.AreEqual(a.props.Count, b.props.Count);
        for (int i = 0; i < a.props.Count; i++) Assert.AreEqual(a.props[i].y, b.props[i].y, 0f);
    }
}
