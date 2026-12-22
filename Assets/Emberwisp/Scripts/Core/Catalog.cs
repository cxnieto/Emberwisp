using System;

public class LampSpec
{
    public string name, blurb;
    public int price;
    public string[] papers;
}

public struct DailySpec
{
    public int seed, lamp, act, twist;
    public string Twist => Catalog.Twists[twist];
}

public static class Catalog
{
    public const int PaperPrice = 30, TasselPrice = 40, MaxLevel = 5;
    public static readonly string[] Acts = { "Festival", "Forest", "River", "Mountain", "Storm" };
    public static readonly string[] Guardians = { "The Crane", "The Fox", "The Carp", "The Bear", "The Dragon" };
    public static readonly string[] Upgrades = { "Wick", "Oil", "Thicker paper", "Clear glass" };
    public static readonly string[] UpgradeNotes = { "The flame burns down slower", "A bigger flame to start with", "Hits cost less flame", "Light reaches further" };
    public static readonly string[] Twists = { "Strong wind", "Quick show", "Swarm night", "Full house" };
    public static readonly string[] Tassels = { "None", "Ribbon", "Bells", "Feathers" };

    static LampSpec L(string n, string blurb, int price, params string[] papers) => new() { name = n, blurb = blurb, price = price, papers = papers };

    public static readonly LampSpec[] Lamps =
    {
        L("Paper", "Fireflies feed the flame more.", 0, "E8553A", "5E8FD8", "8DB255", "F0E6D2"),
        L("Moth", "Fireflies come to you.", 80, "9CC96B", "E8A33A", "C66BA8", "6FB7C9"),
        L("Kite", "Hold to glide much longer.", 140, "5E8FD8", "F2C14E", "E8553A", "F0E6D2"),
        L("Bell", "The first hit only rings.", 220, "FFC25A", "8FC4B0", "D8674E", "B79BE0"),
        L("Coal", "Burns slowly and ignores the rain.", 320, "A66BC0", "E8553A", "5AA39A", "F2C14E"),
        L("Moon", "More light and half again the wax.", 450, "F0E6D2", "A9C8F0", "F7B7C0", "C9E3A8"),
    };

    public static int UpgradePrice(int level) => 40 + level * 40;

    public static Traits Fit(int lamp, int[] up)
    {
        var t = new Traits
        {
            drain = 0.036f * (1f - 0.09f * up[0]),
            max = 1f + 0.08f * up[1],
            hit = 0.34f - 0.028f * up[2],
            light = 1f + 0.08f * up[3],
        };
        switch (lamp)
        {
            case 0: t.firefly *= 1.5f; break;
            case 1: t.pull = 1.8f; break;
            case 2: t.glide = 1.9f; break;
            case 3: t.bells = 1; break;
            case 4: t.drain *= 0.6f; t.rain = 1f; break;
            case 5: t.light *= 1.3f; t.wax = 1.5f; break;
        }
        return t;
    }

    public static DailySpec Daily(DateTime day)
    {
        int key = day.Year * 10000 + day.Month * 100 + day.Day;
        var r = new Random(key);
        return new DailySpec { seed = key, lamp = r.Next(Lamps.Length), act = r.Next(5), twist = r.Next(Twists.Length) };
    }

    public static RunSetup ForScene(Scene s, int lamp, int[] up, bool page)
    {
        var c = Scenes.Build(s, page);
        return new RunSetup { mode = Mode.Scene, course = c, speed = s.speed, traits = Fit(lamp, up), embersNeeded = s.Boss ? Scenes.EmbersNeeded : 0 };
    }

    public static RunSetup ForEndless(int seed, int lamp, int[] up)
    {
        var st = new Stream(seed, 0);
        return new RunSetup { mode = Mode.Endless, stream = st, course = st.course, traits = Fit(lamp, up), oneHit = true };
    }

    public static RunSetup ForDark(int seed, int lamp, int[] up)
    {
        var st = new Stream(seed, seed % 5, 0.6f);
        var t = Fit(lamp, up);
        t.drain *= 1.15f;
        return new RunSetup { mode = Mode.Dark, stream = st, course = st.course, traits = t, speed = 3f, dark = true };
    }

    public static RunSetup ForDaily(DailySpec d)
    {
        var st = new Stream(d.seed, d.act);
        var t = Fit(d.lamp, new int[4]);
        var r = new RunSetup { mode = Mode.Daily, stream = st, course = st.course, traits = t, oneHit = true, speed = d.twist == 1 ? 4.2f : 3.3f };
        if (d.twist == 0) for (int i = 0; i < 40; i++) r.course.zones.Add(new Zone { kind = i % 2 == 0 ? Weather.Updraft : Weather.Downdraft, x0 = 30f + i * 26f, x1 = 40f + i * 26f });
        if (d.twist == 2) t.pull += 1.6f;
        if (d.twist == 3) t.wax *= 2f;
        return r;
    }
}
