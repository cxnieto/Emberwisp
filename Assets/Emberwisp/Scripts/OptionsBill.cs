using System;
using UnityEngine;
using UnityEngine.UI;

/// The options, the same card in the menu and in the interval.
public static class OptionsBill
{
    static float armedUntil;
    static bool? full;

    static float Step(float v) => v >= 0.99f ? 0f : Mathf.Min(1f, v + 0.2f);
    static string On(bool b) => b ? "on" : "off";

    public static Button Draw(Bill ui, Transform page, bool playing, Action restyle, Action again, Action back)
    {
        full ??= Screen.fullScreen;
        bool armed = Time.unscaledTime < armedUntil;
        var rows = new (string id, string text, Action act)[]
        {
            ("music", $"Music  {Options.Music * 100f:0}%", () => Options.Music = Step(Options.Music)),
            ("sfx", $"Effects  {Options.Sfx * 100f:0}%", () => { Options.Sfx = Step(Options.Sfx); Sound.Refresh(); }),
            ("light", $"Light size  {Options.Light * 100f:0}%", () => Options.Light = Options.Light >= 1.95f ? 1f : Options.Light + 0.25f),
            ("contrast", "High contrast  " + On(Options.Contrast), () => { Options.Contrast = !Options.Contrast; restyle(); }),
            ("calm", "Reduce motion  " + On(Options.Calm), () => Options.Calm = !Options.Calm),
            ("rumble", "Rumble  " + On(Options.Rumble), () => Options.Rumble = !Options.Rumble),
            ("screen", "Full screen  " + On(full.Value), () => { full = !full.Value; Full(full.Value); }),
            ("sync", "Vertical sync  " + On(Options.Sync), () => Options.Sync = !Options.Sync),
            ("reset", armed ? "Press again to erase" : "Erase progress", () => { if (armed) { Save.Reset(); armedUntil = 0f; } else armedUntil = Time.unscaledTime + 4f; }),
        };
        int n = playing ? rows.Length - 1 : rows.Length;
        float h = 226f + n * 70f;
        var card = ui.Box(page, "bill", Bill.C, 0f, -30f, 720f, h).transform;
        ui.Ribbon(card, "Options", Bill.TC, 0f, 44f);
        Button first = null;
        for (int i = 0; i < n; i++)
        {
            var r = rows[i];
            var b = ui.Button(card, r.text, Bill.TC, 0f, -66f - i * 70f, 540f, 72f, () => { r.act(); again(); }, 38);
            b.name = r.id;
            first ??= b;
        }
        ui.Button(card, "Back", Bill.BC, 0f, 74f, 300f, 72f, () => { PlayerPrefs.Save(); back(); }, 38);
        ui.Label(card, "A game by Christian Xavier Nieto", Bill.Tiny, Bill.BC, 0f, 34f, Theme.Brown, TextAnchor.UpperCenter, 600f);
        return first;
    }

    static void Full(bool on)
    {
        var r = Screen.currentResolution;
        if (on) Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
        else Screen.SetResolution(r.width * 3 / 4, r.height * 3 / 4, FullScreenMode.Windowed);
    }
}
