using System;
using NUnit.Framework;

public class ProfileTests
{
    static Run Won(Scene s, float flame = 1f)
    {
        var r = new Run(Catalog.ForScene(s, 0, new int[4], true)) { over = true, finished = true, flame = flame };
        r.flies = Scenes.FlyGoal(r.course);
        return r;
    }

    [Test]
    public void StarsUnlockTheNextScene()
    {
        var p = new Profile();
        Assert.IsFalse(p.Unlocked(1));
        var o = p.Finish(Won(Scenes.All[0]), Scenes.All[0], 1);
        Assert.AreEqual(3, o.stars);
        Assert.IsTrue(p.Unlocked(1));
        Assert.AreEqual(o.wax, p.wax);
    }

    [Test]
    public void StarsPayOnce()
    {
        var p = new Profile();
        int first = p.Finish(Won(Scenes.All[0]), Scenes.All[0], 1).wax;
        int second = p.Finish(Won(Scenes.All[0]), Scenes.All[0], 1).wax;
        Assert.AreEqual(45, first - second);
    }

    [Test]
    public void ShopTakesWaxAndRemembers()
    {
        var p = new Profile { wax = 120 };
        Assert.IsTrue(p.BuyLamp(1));
        Assert.IsFalse(p.BuyLamp(1));
        Assert.IsTrue(p.BuyPaper(1, 2));
        Assert.IsTrue(p.OwnsPaper(1, 2));
        Assert.IsFalse(p.OwnsPaper(0, 2));
        Assert.IsFalse(p.BuyTassel(1, 1));
        Assert.AreEqual(10, p.wax);
    }

    [Test]
    public void UpgradesStopAtFive()
    {
        var p = new Profile { wax = 5000 };
        for (int i = 0; i < 5; i++) Assert.IsTrue(p.Upgrade(0));
        Assert.IsFalse(p.Upgrade(0));
        Assert.AreEqual(5000 - 600, p.wax);
    }

    [Test]
    public void EveryLampDoesSomething()
    {
        var up = new int[4];
        var plain = new Traits();
        Assert.Greater(Catalog.Fit(0, up).firefly, plain.firefly);
        Assert.Greater(Catalog.Fit(1, up).pull, 0f);
        Assert.Greater(Catalog.Fit(2, up).glide, 1f);
        Assert.AreEqual(1, Catalog.Fit(3, up).bells);
        Assert.AreEqual(1f, Catalog.Fit(4, up).rain, 0f);
        Assert.Greater(Catalog.Fit(5, up).wax, 1f);
    }

    [Test]
    public void PagesAreKept()
    {
        var p = new Profile();
        var s = Scenes.All[1];
        var r = Won(s);
        r.pages = 1;
        Assert.AreEqual(0, p.Finish(r, s, 1).page);
        Assert.AreEqual(-1, p.Finish(r, s, 1).page);
        Assert.AreEqual(1, p.Pages);
    }

    [Test]
    public void DailyIsTheSameForEveryoneAndPaysOnce()
    {
        var day = new DateTime(2026, 12, 24);
        Assert.AreEqual(Catalog.Daily(day).seed, Catalog.Daily(day.AddHours(9)).seed);
        var p = new Profile();
        var r = new Run(Catalog.ForDaily(Catalog.Daily(day))) { over = true };
        int a = p.Finish(r, null, 20261224).wax, b = p.Finish(r, null, 20261224).wax;
        Assert.AreEqual(40, a - b);
        Assert.AreEqual(1, p.dailies);
    }

    [Test]
    public void ThirtyTrophiesWithTheirOwnIds()
    {
        Assert.AreEqual(30, Trophies.All.Length);
        var ids = new System.Collections.Generic.HashSet<string>();
        foreach (var t in Trophies.All) Assert.IsTrue(ids.Add(t.id), t.id);
        Assert.AreEqual(0, Trophies.Check(new Profile(), null).Count);
    }
}
