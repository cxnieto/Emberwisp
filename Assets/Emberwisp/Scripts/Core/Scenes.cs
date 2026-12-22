using System;

public enum Order { NoHit, Bright, FewTaps, Streak, Moth }

public class Scene
{
    public int act, index, amount, seed, beats;
    public string name, note;
    public Order order;
    public float speed, gap, wind, rain;
    public Beat[] mix;

    public int Id => act * 6 + index;
    public bool Boss => index == 5;
    public bool HasPage => index is > 0 and < 5;
    public int Page => act * 4 + index - 1;
    public string OrderText => order switch
    {
        Order.NoHit => "Do not get hit",
        Order.Bright => $"End with {amount}% flame",
        Order.FewTaps => $"Use {amount} taps or fewer",
        Order.Streak => $"Catch {amount} fireflies in a row",
        _ => "Catch the white moth",
    };
}

public static class Scenes
{
    public const int EmbersNeeded = 5;
    public const float BrightBoss = 0.5f;

    static Scene S(string name, string note, Order order, int amount, params Beat[] mix) => new() { name = name, note = note, order = order, amount = amount, mix = mix };

    public static readonly Scene[] All = Number(new[]
    {
        S("Lamplighting", "The street is dark. Somebody has to go first.", Order.NoHit, 0, Beat.Gate, Beat.Gate, Beat.Rest),
        S("Paper Rain", "Every wish they threw is coming back down.", Order.Streak, 10, Beat.Gate, Beat.Rest),
        S("Two Poles", "Stilt walkers never look at their feet.", Order.FewTaps, 55, Beat.Gate, Beat.Pair),
        S("The Swing", "Do not ring the lanterns. They hate it.", Order.Moth, 0, Beat.Gate, Beat.Pendulum),
        S("Moon Alley", "The last street before the trees.", Order.Bright, 60, Beat.Gate, Beat.Pendulum, Beat.Pair),
        S("The Crane", "She keeps five embers under her wing.", Order.NoHit, 0, Beat.Lunge, Beat.Gate),

        S("First Trees", "The trees lean in to have a look.", Order.NoHit, 0, Beat.Gate, Beat.Sway),
        S("Crow Post", "They deliver bad news, quickly.", Order.Moth, 0, Beat.Gate, Beat.Crow),
        S("Long Arms", "Something above collects candle ends.", Order.FewTaps, 46, Beat.Gate, Beat.Lunge),
        S("Whispering Wood", "Hold still. The branches do not.", Order.Streak, 9, Beat.Sway, Beat.Crow, Beat.Rest),
        S("Den Mouth", "A tail. Only a tail. So far.", Order.Bright, 60, Beat.Sway, Beat.Lunge, Beat.Crow),
        S("The Fox", "He will trade embers for nothing.", Order.NoHit, 0, Beat.Rise, Beat.Gate),

        S("Reed Bank", "The wind has the reeds on strings.", Order.NoHit, 0, Beat.Gate, Beat.Sway),
        S("Jumping Water", "Dinner time in the river. You look like dinner.", Order.FewTaps, 43, Beat.Gate, Beat.Leap),
        S("Under the Bridge", "Mind your handle.", Order.Moth, 0, Beat.Pair, Beat.Pendulum),
        S("Crosswind", "Let it carry you. Then do not.", Order.Streak, 9, Beat.Gate, Beat.Sway, Beat.Rest),
        S("Deep Pool", "The water here is not empty.", Order.Bright, 55, Beat.Leap, Beat.Sway, Beat.Pendulum),
        S("The Carp", "Older than the bridge and twice as wide.", Order.NoHit, 0, Beat.Leap, Beat.Gate),

        S("Foothills", "The stones open and shut like mouths.", Order.NoHit, 0, Beat.Gate, Beat.Shutter),
        S("Thin Air", "Up is easy. Staying is not.", Order.Moth, 0, Beat.Gate, Beat.Crow, Beat.Shutter),
        S("Rope Way", "Somebody left the bells hanging.", Order.FewTaps, 41, Beat.Pendulum, Beat.Shutter),
        S("White Pass", "Nobody lit this road for a hundred years.", Order.Bright, 55, Beat.Shutter, Beat.Lunge, Beat.Gate),
        S("Echo Ledge", "It repeats everything except your name.", Order.Streak, 9, Beat.Shutter, Beat.Sway, Beat.Rest),
        S("The Bear", "He claps when he likes the show.", Order.NoHit, 0, Beat.Shutter, Beat.Gate),

        S("First Drops", "Rain is just the sky blowing out candles.", Order.Bright, 50, Beat.Gate, Beat.Shutter),
        S("Black Sails", "Half the roof went past an hour ago.", Order.NoHit, 0, Beat.Crow, Beat.Sway, Beat.Shutter),
        S("Tower Bells", "Ring one and they all wake up.", Order.Moth, 0, Beat.Pendulum, Beat.Shutter, Beat.Lunge),
        S("Falling Sparks", "Not all fire is on your side.", Order.FewTaps, 43, Beat.Fire, Beat.Gate),
        S("Eye of the Storm", "Quiet. That is the worst part.", Order.Streak, 8, Beat.Fire, Beat.Shutter, Beat.Leap, Beat.Rest),
        S("The Dragon", "He swallowed the first flame. Ask for it back.", Order.NoHit, 0, Beat.Fire, Beat.Gate),
    });

    static Scene[] Number(Scene[] all)
    {
        for (int i = 0; i < all.Length; i++)
        {
            var s = all[i];
            s.act = i / 6;
            s.index = i % 6;
            s.seed = 700 + i * 31;
            s.beats = s.Boss ? 30 : 17 + s.act + s.index;
            s.speed = 3.4f + s.act * 0.3f + s.index * 0.07f;
            s.gap = 3.35f - s.act * 0.1f - s.index * 0.03f;
            s.wind = s.act is 2 or 3 && s.index != 1 ? 1f : 0f;
            s.rain = s.act == 4 ? 1f : 0f;
        }
        return all;
    }

    public static Course Build(Scene s, bool page = true)
    {
        var w = new Weaver(s.seed, s.act) { gap = s.gap, flies = s.Boss ? 0.25f : 0.62f };
        Beat last = Beat.Rest;
        for (int i = 0; i < s.beats; i++)
        {
            var b = i < 2 ? Beat.Gate : s.mix[w.Pick(s.mix.Length)];
            if (b == Beat.Rest && last == Beat.Rest) b = s.mix[0];
            if (s.Boss && i % 3 == 0) b = s.mix[0];
            w.Put(b);
            last = b;
            if (s.Boss && i >= 3 && i % 3 == 0) w.Add(Kind.Ember, w.x + 2.7f, Math.Clamp(w.y + (w.Roll - 0.5f) * 1.6f, -2.4f, 2.6f));
            if (s.wind > 0f && i % 6 == 3) w.Wind(8f);
            if (s.rain > 0f && i % 7 == 4) w.Rain(13f);
            if (!s.Boss && i == s.beats / 2) w.Add(Kind.Moth, w.x + 2.7f, w.y > 0f ? w.y - 1.2f : w.y + 1.2f, 0.35f, 0.9f);
            if (s.HasPage && page && i == s.beats * 3 / 4) w.Add(Kind.Page, w.x + 2.7f, w.y > 0f ? w.y - 1.4f : w.y + 1.4f, 0.12f, 0.5f);
        }
        return w.Close();
    }

    public static int FlyGoal(Course c) => (int)MathF.Ceiling(c.Count(Kind.Firefly) * 0.7f);
}
