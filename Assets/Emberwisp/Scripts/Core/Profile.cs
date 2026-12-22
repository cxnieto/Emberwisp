using System;
using System.Collections.Generic;

[Serializable]
public class Profile
{
    public int wax, lamp, best, bestGates, darkBest, dailyBest, dailyKey, dailies, lastDaily, runs, outs, guardians;
    public int lifeWax, lifeFlies, lifeMoths, lifeTaps, lifeGates, lifeHits, lifeEmbers, bestStreak;
    public float lifeMeters, lifeGlide, lifeTime;
    public int[] stars = new int[30], upgrades = new int[4], papers = { 1, 1, 1, 1, 1, 1 }, paper = new int[6], tassels = { 1, 1, 1, 1, 1, 1 }, tassel = new int[6];
    public bool[] lamps = { true, false, false, false, false, false }, pages = new bool[20];
    public List<string> trophies = new();

    public int Stars { get { int n = 0; foreach (int s in stars) n += s; return n; } }
    public int Pages => Array.FindAll(pages, p => p).Length;

    public int ActStars(int a)
    {
        int n = 0;
        for (int i = 0; i < 6; i++) n += stars[a * 6 + i];
        return n;
    }

    public bool Unlocked(int id) => id == 0 || stars[id - 1] > 0;
    public bool ActOpen(int a) => Unlocked(a * 6);

    bool Spend(int price)
    {
        if (wax < price) return false;
        wax -= price;
        return true;
    }

    public void Earn(int n)
    {
        if (n <= 0) return;
        wax += n;
        lifeWax += n;
    }

    public bool BuyLamp(int i)
    {
        if (lamps[i] || !Spend(Catalog.Lamps[i].price)) return false;
        return lamps[i] = true;
    }

    public bool OwnsPaper(int l, int p) => (papers[l] & (1 << p)) != 0;
    public bool OwnsTassel(int l, int p) => (tassels[l] & (1 << p)) != 0;

    public bool BuyPaper(int l, int p)
    {
        if (OwnsPaper(l, p) || !Spend(Catalog.PaperPrice)) return false;
        papers[l] |= 1 << p;
        return true;
    }

    public bool BuyTassel(int l, int p)
    {
        if (OwnsTassel(l, p) || !Spend(Catalog.TasselPrice)) return false;
        tassels[l] |= 1 << p;
        return true;
    }

    public bool Upgrade(int i)
    {
        if (upgrades[i] >= Catalog.MaxLevel || !Spend(Catalog.UpgradePrice(upgrades[i]))) return false;
        upgrades[i]++;
        return true;
    }

    public RunReport Finish(Run r, Scene scene, int today)
    {
        var o = new RunReport { wax = r.Wax };
        runs++;
        if (!r.finished) outs++;
        lifeFlies += r.flies;
        lifeMoths += r.moths;
        lifeTaps += r.taps;
        lifeGates += r.gates;
        lifeHits += r.hits;
        lifeEmbers += r.embers;
        lifeMeters += r.Meters;
        lifeGlide += r.glideTime;
        lifeTime += r.time;
        bestStreak = Math.Max(bestStreak, r.bestStreak);
        switch (r.setup.mode)
        {
            case Mode.Scene:
                o.stars = r.Stars(scene);
                if (scene.Boss && r.finished && stars[scene.Id] == 0) guardians++;
                o.wax += Math.Max(0, o.stars - stars[scene.Id]) * 15;
                stars[scene.Id] = Math.Max(stars[scene.Id], o.stars);
                if (r.pages > 0 && scene.HasPage && !pages[scene.Page]) { pages[scene.Page] = true; o.page = scene.Page; }
                break;
            case Mode.Endless:
                o.record = r.Score > best;
                best = Math.Max(best, r.Score);
                bestGates = Math.Max(bestGates, r.gates);
                break;
            case Mode.Daily:
                if (dailyKey != today) { dailyKey = today; dailyBest = 0; }
                o.record = r.Score > dailyBest;
                dailyBest = Math.Max(dailyBest, r.Score);
                if (lastDaily != today) { lastDaily = today; dailies++; o.wax += 40; }
                break;
            case Mode.Dark:
                o.record = (int)r.Meters > darkBest;
                darkBest = Math.Max(darkBest, (int)r.Meters);
                break;
        }
        Earn(o.wax);
        o.trophies = Trophies.Check(this, r);
        return o;
    }
}

public class RunReport
{
    public int wax, stars, page = -1;
    public bool record;
    public List<Trophy> trophies;
}

public class Trophy
{
    public string id, name, text;
    public Func<Profile, Run, bool> test;
}

public static class Trophies
{
    static Trophy T(string id, string name, string text, Func<Profile, Run, bool> test) => new() { id = id, name = name, text = text, test = test };

    static int Extras(int[] masks)
    {
        int n = 0;
        foreach (int m in masks) for (int i = 1; i < 4; i++) if ((m & (1 << i)) != 0) n++;
        return n;
    }

    static bool Full(Profile p, int act) => p.ActStars(act) == 18;

    public static readonly Trophy[] All =
    {
        T("first", "Curtain up", "Finish a scene", (p, r) => p.Stars > 0),
        T("stars30", "Good review", "Earn 30 stars", (p, r) => p.Stars >= 30),
        T("stars60", "Great review", "Earn 60 stars", (p, r) => p.Stars >= 60),
        T("stars90", "Standing ovation", "Earn all 90 stars", (p, r) => p.Stars >= 90),
        T("crane", "Warm eggs", "Win the Crane's embers", (p, r) => p.stars[5] > 0),
        T("fox", "Fair trade", "Win the Fox's embers", (p, r) => p.stars[11] > 0),
        T("carp", "Not dinner", "Win the Carp's embers", (p, r) => p.stars[17] > 0),
        T("bear", "Applause", "Win the Bear's embers", (p, r) => p.stars[23] > 0),
        T("dragon", "Not a berry", "Win the first flame back", (p, r) => p.stars[29] > 0),
        T("act1", "Festival master", "Every star in act one", (p, r) => Full(p, 0)),
        T("act5", "Storm proof", "Every star in act five", (p, r) => Full(p, 4)),
        T("end25", "Encore", "Score 25 in Endless", (p, r) => p.best >= 25),
        T("end60", "Second encore", "Score 60 in Endless", (p, r) => p.best >= 60),
        T("end120", "They won't leave", "Score 120 in Endless", (p, r) => p.best >= 120),
        T("dark200", "Night eyes", "Fly 200 m in Lights Out", (p, r) => p.darkBest >= 200),
        T("dark600", "Who needs light", "Fly 600 m in Lights Out", (p, r) => p.darkBest >= 600),
        T("daily", "Regular", "See 7 of Tonight's Shows", (p, r) => p.dailies >= 7),
        T("flies", "Swarm", "Catch 500 fireflies", (p, r) => p.lifeFlies >= 500),
        T("streak", "Not one missed", "20 fireflies in a row", (p, r) => p.bestStreak >= 20),
        T("moths", "Moth to a flame", "Catch 15 white moths", (p, r) => p.lifeMoths >= 15),
        T("taps", "Tired thumb", "Tap 5,000 times", (p, r) => p.lifeTaps >= 5000),
        T("glide", "Paper wings", "Glide for 5 minutes", (p, r) => p.lifeGlide >= 300f),
        T("km", "Long way home", "Fly 10 km in total", (p, r) => p.lifeMeters >= 10000f),
        T("ember", "Last breath", "Finish under 10% flame", (p, r) => r != null && r.setup.mode == Mode.Scene && r.finished && r.flame < 0.1f),
        T("full", "Barely smoked", "95% flame, act II or later", (p, r) => r != null && r.setup.mode == Mode.Scene && r.finished && r.course.ActAt(0f) > 0 && r.flame >= 0.95f),
        T("page1", "Page one", "Find a playbook page", (p, r) => p.Pages > 0),
        T("pages", "Bound edition", "Find all 20 pages", (p, r) => p.Pages >= 20),
        T("lamps", "Lamp shop", "Own every lantern", (p, r) => Array.TrueForAll(p.lamps, b => b)),
        T("paint", "Dressed up", "Buy 6 papers or tassels", (p, r) => Extras(p.papers) + Extras(p.tassels) >= 6),
        T("maxed", "Craftsman", "Max out an upgrade", (p, r) => Array.Exists(p.upgrades, u => u >= Catalog.MaxLevel)),
    };

    public static List<Trophy> Check(Profile p, Run r)
    {
        var fresh = new List<Trophy>();
        foreach (var t in All)
        {
            if (p.trophies.Contains(t.id) || !t.test(p, r)) continue;
            p.trophies.Add(t.id);
            fresh.Add(t);
        }
        return fresh;
    }
}
