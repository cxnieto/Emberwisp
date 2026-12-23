using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Menu
{
    static readonly string[] Numerals = { "I", "II", "III", "IV", "V" };
    static readonly string[] UpIcons = { "wick", "oil", "paper", "glass" };

    readonly Game game;
    readonly Bill ui;
    readonly Stack<Action> back = new();
    RectTransform page;
    Text wax;
    Action here;
    int shelf;
    float resetTime;
    string focus;

    static Profile P => Save.Data;

    public Menu(Game g)
    {
        game = g;
        ui = new Bill("Menu", 4);
    }

    public void Close() => ui.Root.gameObject.SetActive(false);

    public void Home()
    {
        back.Clear();
        ui.Root.gameObject.SetActive(true);
        Go(Main, false);
    }

    public void Open(int act)
    {
        back.Clear();
        ui.Root.gameObject.SetActive(true);
        back.Push(Main);
        Go(() => Board(act), false);
    }

    void Go(Action screen, bool push = true)
    {
        if (push && here != null) back.Push(here);
        here = screen;
        focus = null;
        screen();
    }

    void Again()
    {
        focus = EventSystem.current.currentSelectedGameObject ? EventSystem.current.currentSelectedGameObject.name : null;
        here();
    }

    public void Back()
    {
        if (back.Count == 0) return;
        Sound.Click();
        Go(back.Pop(), false);
    }

    void Page(string title, float dim = 0.5f)
    {
        game.Showcase(-2);
        Bill.Clear(ui.Root);
        page = ui.Group(ui.Root, "Page");
        if (dim > 0f) ui.Shade(page, dim);
        if (title != null) ui.Ribbon(page, title, Bill.TL, 180f, -118f);
        wax = ui.Wax(page);
        wax.text = P.wax.ToString("N0");
        if (title != null) ui.Button(page, "Back", Bill.BL, 190f, 44f, 230f, 80f, Back);
    }

    void Focus(Button fallback)
    {
        GameObject target = fallback ? fallback.gameObject : null;
        if (focus != null)
            foreach (var b in page.GetComponentsInChildren<Button>())
                if (b.name == focus && b.interactable) { target = b.gameObject; break; }
        EventSystem.current.SetSelectedGameObject(target);
    }

    void Main()
    {
        Page(null, 0f);
        game.Showcase(-1);
        game.Attract(-1);
        ui.Icon(page, "logo", Bill.TL, new Vector2(180f, -120f), 0.62f);
        ui.Label(page, "A shadow play in five acts", 40, Bill.TL, 196f, -318f, Theme.Ivory, outline: true);
        var card = ui.Box(page, "bill", Bill.BR, -200f, 196f, 520f, 270f).transform;
        var title = ui.Label(card, "", Bill.Big, Bill.TL, 44f, -24f, Theme.Red);
        var text = ui.Lines(card, "", Bill.Small, Bill.TL, 44f, -100f, 440f, 90f, Theme.Ink);
        var foot = ui.Label(card, "", Bill.Small, Bill.BL, 44f, 40f, Theme.Brown);
        var rows = new (string name, string text, string foot, Action go)[]
        {
            ("The Play", "Thirty scenes, five guardians, one small flame.", $"{P.Stars} / 90 stars", () => Go(() => Board(Current()))),
            ("Endless Show", "One touch and it is over. How far can you go?", $"Best {P.best}", () => game.StartEndless()),
            ("Tonight's Show", "The same show for everyone, a new one every night.", $"Today {(P.dailyKey == Save.Today ? P.dailyBest : 0)}", () => Go(DailyCard)),
            ("Lights Out", "You only see what your flame can reach.", $"Best {P.darkBest} m", () => game.StartDark()),
            ("Workshop", "Lanterns, paper, tassels and a better flame.", "Paid in wax", () => { shelf = P.lamp; Go(Workshop); }),
            ("Playbook", "The story, page by page. The pages are out there.", $"{P.Pages} / 20 pages", () => Go(() => Book(0))),
            ("Trophies", "Thirty trophies and everything you have done.", $"{P.trophies.Count} / 30", () => Go(Wall)),
            ("Options", "Sound, light and comfort.", "", () => Go(OptionsCard)),
            ("Quit", "Mind the step on your way out.", "", game.Quit),
        };
        var art = new[] { null, Theme.Art("firefly"), Theme.Art("moth"), Theme.Art("flame"), Theme.Art($"lamp{P.lamp}_ink"), Theme.Art("page"), Bill.Sprite("star_on") };
        Button first = null;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            var b = i == 0 ? ui.Button(page, r.name, Bill.TL, 190f, -372f, 756f, 120f, () => r.go(), 60)
                : i < 7 ? ui.Tile(page, r.name, art[i], 190f + (i - 1) % 3 * 254f, -498f - (i - 1) / 3 * 172f, 248f, 166f, () => r.go())
                : ui.Button(page, r.name, Bill.TL, 190f + (i - 7) * 254f, -846f, 248f, 74f, () => r.go(), 38);
            b.GetComponent<Press>().onLit = () => { title.text = r.name; text.text = r.text; foot.text = r.foot; };
            first ??= b;
        }
        title.text = rows[0].name;
        text.text = rows[0].text;
        foot.text = rows[0].foot;
        Focus(first);
    }

    static int Current()
    {
        for (int a = 4; a > 0; a--) if (P.ActOpen(a)) return a;
        return 0;
    }

    void Board(int a)
    {
        Page("The Play");
        game.Attract(a);
        for (int i = 0; i < 5; i++)
        {
            int k = i;
            var b = ui.Button(page, Numerals[i] + "   " + Catalog.Acts[i], Bill.TL, 190f, -250f - i * 112f, 330f, 96f, () => { here = () => Board(k); Again(); });
            b.interactable = P.ActOpen(i);
            if (i == a) b.GetComponent<Image>().color = Theme.Hex("FFC98A");
        }
        Button first = null;
        for (int i = 0; i < 6; i++)
        {
            var s = Scenes.All[a * 6 + i];
            bool open = P.Unlocked(s.Id);
            var card = ui.Box(page, open ? "bill" : "dark", Bill.TL, 560f + i % 3 * 390f, -250f - i / 3 * 290f, 370f, 270f);
            card.name = "scene" + i;
            ui.Label(card.transform, s.name, s.name.Length > 15 ? 38 : 44, Bill.TL, 40f, -34f, open ? Theme.Red : Theme.Hex("8A6A62"));
            if (!open) { ui.Icon(card.transform, "lock", Bill.C, new Vector2(0f, -20f)); continue; }
            ui.Lines(card.transform, s.OrderText, 32, Bill.TL, 40f, -92f, 300f, 74f, Theme.Ink);
            for (int k = 0; k < 3; k++) ui.Icon(card.transform, k < P.stars[s.Id] ? "star_on" : "star_off", Bill.TL, new Vector2(38f + k * 72f, -170f), 0.68f);
            if (s.HasPage && P.pages[s.Page]) { var pg = ui.Icon(card.transform, "white", Bill.BR, new Vector2(-32f, 32f)); pg.sprite = Theme.Art("page"); pg.rectTransform.sizeDelta = new Vector2(48f, 58f); }
            var b = ui.Hot(card, () => Go(() => Slip(s)));
            if (first == null || P.stars[s.Id] == 0) first = b;
        }
        ui.Label(page, $"{Catalog.Acts[a]}  {P.ActStars(a)} / 18", Bill.Mid, Bill.BR, -200f, 62f, Theme.Ivory, TextAnchor.UpperRight, 700f, true);
        Focus(first);
    }

    void Slip(Scene s)
    {
        Page(null);
        var c = Scenes.Build(s);
        var card = ui.Box(page, "bill", Bill.C, 0f, -30f, 900f, 640f).transform;
        ui.Ribbon(card, s.name, Bill.TC, 0f, 44f);
        ui.Label(card, $"Act {Numerals[s.act]}, scene {s.index + 1}", Bill.Small, Bill.TC, 0f, -70f, Theme.Brown, TextAnchor.UpperCenter, 700f);
        var note = ui.Lines(card, s.note, 42, Bill.TC, 0f, -122f, 740f, 100f, Theme.Ink);
        note.alignment = TextAnchor.UpperCenter;
        string[] goals = s.Boss
            ? new[] { $"Collect {Scenes.EmbersNeeded} embers", "End with 50% flame", "Do not get hit" }
            : new[] { "Reach the curtain", $"Catch {Scenes.FlyGoal(c)} of {c.Count(Kind.Firefly)} fireflies", s.OrderText };
        for (int i = 0; i < 3; i++)
        {
            ui.Icon(card, i < P.stars[s.Id] ? "star_on" : "star_off", Bill.TL, new Vector2(150f, -248f - i * 72f), 0.68f);
            ui.Label(card, goals[i], 42, Bill.TL, 236f, -256f - i * 72f, Theme.Ink);
        }
        if (s.HasPage) ui.Label(card, P.pages[s.Page] ? "Page found" : "A page of the playbook is in here", 32, Bill.BC, 0f, 134f, Theme.Red, TextAnchor.UpperCenter, 700f);
        var go = ui.Button(card, "Begin", Bill.BL, 80f, 44f, 350f, 88f, () => game.StartScene(s));
        ui.Button(card, "Back", Bill.BR, -80f, 44f, 350f, 88f, Back);
        Focus(go);
    }

    void DailyCard()
    {
        var d = Catalog.Daily(DateTime.Now);
        Page(null);
        game.Attract(d.act);
        var card = ui.Box(page, "bill", Bill.C, 0f, -30f, 860f, 600f).transform;
        ui.Ribbon(card, "Tonight's Show", Bill.TC, 0f, 44f);
        ui.Label(card, DateTime.Now.ToString("dddd d MMMM"), Bill.Mid, Bill.TL, 80f, -84f, Theme.Red);
        LampIcon(card, d.lamp, 0, Bill.TR, new Vector2(-70f, -110f), 0.7f);
        var rows = new[] { "Lantern: " + Catalog.Lamps[d.lamp].name, "Opens in: " + Catalog.Acts[d.act], "Tonight: " + d.Twist, $"Best today: {(P.dailyKey == Save.Today ? P.dailyBest : 0)}", P.lastDaily == Save.Today ? "Bonus collected" : "First show pays 40 wax" };
        for (int i = 0; i < rows.Length; i++) ui.Label(card, rows[i], 42, Bill.TL, 80f, -160f - i * 60f, i == 4 ? Theme.Brown : Theme.Ink);
        var go = ui.Button(card, "Begin", Bill.BL, 80f, 44f, 330f, 88f, () => game.StartDaily(d));
        ui.Button(card, "Back", Bill.BR, -80f, 44f, 330f, 88f, Back);
        Focus(go);
    }

    void LampIcon(Transform parent, int lamp, int paper, Vector2 anchor, Vector2 at, float k)
    {
        var holder = ui.Icon(parent, "white", anchor, at);
        holder.color = Color.clear;
        holder.rectTransform.sizeDelta = new Vector2(320f, 330f) * k;
        foreach (string layer in new[] { "paper", "trim", "ink" })
        {
            var i = ui.Icon(holder.transform, "white", Bill.TC, Vector2.zero);
            i.sprite = Theme.Art($"lamp{lamp}_{layer}");
            i.rectTransform.sizeDelta = new Vector2(320f, 420f) * k;
            if (layer != "ink") i.color = layer == "paper" ? Theme.Paper(lamp, paper) : Theme.Trim(lamp, paper);
        }
    }

    void Workshop()
    {
        Page("Workshop", 0.35f);
        var spec = Catalog.Lamps[shelf];
        bool own = P.lamps[shelf];
        game.Showcase(shelf);
        var card = ui.Box(page, "bill", Bill.TL, 190f, -660f, 460f, 270f).transform;
        ui.Label(card, spec.name, Bill.Big, Bill.TC, 0f, -26f, Theme.Red, TextAnchor.UpperCenter, 400f);
        ui.Lines(card, spec.blurb, 32, Bill.TC, 0f, -106f, 400f, 44f, Theme.Ink).alignment = TextAnchor.UpperCenter;
        var act = ui.Button(card, own ? P.lamp == shelf ? "Selected" : "Select" : $"Buy for {spec.price}", Bill.BC, 0f, 34f, 380f, 80f, () =>
        {
            if (own || P.BuyLamp(shelf)) P.lamp = shelf;
            Done();
        });
        act.interactable = own ? P.lamp != shelf : P.wax >= spec.price;
        Button first = null;
        for (int i = 0; i < 6; i++)
        {
            int k = i;
            var slot = ui.Box(page, i == shelf ? "card_on" : P.lamps[i] ? "card" : "dark", Bill.TL, 700f + i * 172f, -240f, 162f, 206f);
            slot.name = "slot" + i;
            LampIcon(slot.transform, i, P.paper[i], Bill.TC, new Vector2(0f, -14f), 0.4f);
            ui.Label(slot.transform, P.lamps[i] ? Catalog.Lamps[i].name : Catalog.Lamps[i].price.ToString(), 32, Bill.BC, 0f, 26f, P.lamps[i] || i == shelf ? Theme.Ink : Theme.Amber, TextAnchor.UpperCenter, 150f);
            var b = ui.Hot(slot, () => { shelf = k; Again(); });
            if (i == shelf) first = b;
        }

        ui.Label(page, $"Paper  {Catalog.PaperPrice}", Bill.Small, Bill.TL, 710f, -462f, Theme.Ivory, outline: true);
        ui.Label(page, $"Tassel  {Catalog.TasselPrice}", Bill.Small, Bill.TL, 1230f, -462f, Theme.Ivory, outline: true);
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            var s = ui.Box(page, P.paper[shelf] == i ? "card_on" : P.OwnsPaper(shelf, i) ? "card" : "dark", Bill.TL, 700f + i * 122f, -510f, 112f, 112f);
            s.name = "paper" + i;
            var c = ui.Icon(s.transform, "white", Bill.C, new Vector2(0f, 2f));
            c.rectTransform.sizeDelta = Vector2.one * 50f;
            c.color = Theme.Paper(shelf, i);
            if (!P.OwnsPaper(shelf, i)) ui.Icon(s.transform, "lock", Bill.C, new Vector2(0f, 2f), 0.5f);
            ui.Hot(s, () => { if (P.OwnsPaper(shelf, k) || (own && P.BuyPaper(shelf, k))) P.paper[shelf] = k; Done(); });

            var t = ui.Box(page, P.tassel[shelf] == i ? "card_on" : P.OwnsTassel(shelf, i) ? "card" : "dark", Bill.TL, 1220f + i * 122f, -510f, 112f, 112f);
            t.name = "tassel" + i;
            if (i == 0) ui.Label(t.transform, "None", Bill.Tiny, Bill.C, 0f, 2f, P.OwnsTassel(shelf, 0) || P.tassel[shelf] == 0 ? Theme.Ink : Theme.Amber, TextAnchor.MiddleCenter, 100f);
            else foreach (string layer in new[] { "trim", "ink" })
            {
                var g = ui.Icon(t.transform, "white", Bill.C, new Vector2(0f, -4f));
                g.sprite = Theme.Art($"tassel{i}_{layer}");
                g.rectTransform.sizeDelta = new Vector2(160f, 240f) * 0.36f;
                g.color = layer == "trim" ? Theme.Trim(shelf, P.paper[shelf]) : Color.white;
            }
            if (!P.OwnsTassel(shelf, i)) ui.Icon(t.transform, "lock", Bill.C, new Vector2(0f, 2f), 0.5f);
            ui.Hot(t, () => { if (P.OwnsTassel(shelf, k) || (own && P.BuyTassel(shelf, k))) P.tassel[shelf] = k; Done(); });
        }

        for (int i = 0; i < 4; i++)
        {
            int k = i, level = P.upgrades[i];
            float y = -650f - i * 76f;
            ui.Icon(page, "icon_" + UpIcons[i], Bill.TL, new Vector2(700f, y), 0.84f);
            ui.Label(page, Catalog.Upgrades[i], 38, Bill.TL, 786f, y + 4f, Theme.Ivory, outline: true);
            ui.Label(page, Catalog.UpgradeNotes[i], 26, Bill.TL, 788f, y - 40f, Theme.Hex("E8C89A"));
            for (int p = 0; p < 5; p++) ui.Icon(page, p < level ? "star_on" : "star_off", Bill.TL, new Vector2(1160f + p * 48f, y - 10f), 0.46f);
            bool max = level >= Catalog.MaxLevel;
            var b = ui.Button(page, max ? "Full" : Catalog.UpgradePrice(level).ToString(), Bill.TL, 1440f, y + 2f, 260f, 72f, () => { P.Upgrade(k); Done(); }, 38);
            b.name = "up" + i;
            b.interactable = !max && P.wax >= Catalog.UpgradePrice(level);
        }
        Focus(first);

        void Done()
        {
            Trophies.Check(P, null);
            Save.Write();
            Again();
        }
    }

    void Book(int at)
    {
        Page("Playbook");
        for (int i = 0; i < 20; i++)
        {
            int k = i;
            bool have = P.pages[i];
            var slot = ui.Box(page, i == at ? "card_on" : have ? "card" : "dark", Bill.TL, 190f + i % 4 * 116f, -250f - i / 4 * 116f, 108f, 108f);
            slot.name = "page" + i;
            ui.Label(slot.transform, (i + 1).ToString(), Bill.Small, Bill.C, 0f, 2f, have || i == at ? Theme.Ink : Theme.Hex("8A6A62"), TextAnchor.MiddleCenter, 90f);
            var b = ui.Hot(slot, () => { here = () => Book(k); Again(); });
            if (i == at) Focus(b);
        }
        var sheet = ui.Box(page, "bill", Bill.TL, 690f, -240f, 1040f, 680f).transform;
        var (title, text) = Booklet.Pages[at];
        if (!P.pages[at])
        {
            var s = Scenes.All[at / 4 * 6 + at % 4 + 1];
            ui.Icon(sheet, "lock", Bill.C, new Vector2(0f, 80f), 1.6f);
            ui.Label(sheet, "This page is still out there", Bill.Mid, Bill.C, 0f, -40f, Theme.Red, TextAnchor.MiddleCenter, 900f);
            ui.Label(sheet, $"Act {Numerals[s.act]}, {s.name}", Bill.Small, Bill.C, 0f, -104f, Theme.Brown, TextAnchor.MiddleCenter, 900f);
            return;
        }
        var pic = ui.Icon(sheet, "white", Bill.TC, new Vector2(0f, -44f));
        pic.sprite = Resources.Load<Sprite>($"Pages/page{at:00}");
        pic.rectTransform.sizeDelta = new Vector2(610f, 390f);
        ui.Label(sheet, title, Bill.Big, Bill.TC, 0f, -440f, Theme.Red, TextAnchor.UpperCenter, 900f);
        ui.Lines(sheet, text, Bill.Small, Bill.TC, 0f, -520f, 880f, 130f, Theme.Ink).alignment = TextAnchor.UpperCenter;
    }

    void Wall()
    {
        Trophies.Check(P, null);
        Page($"Trophies {P.trophies.Count} / 30");
        for (int i = 0; i < 30; i++)
        {
            var t = Trophies.All[i];
            bool have = P.trophies.Contains(t.id);
            var card = ui.Box(page, have ? "card" : "dark", Bill.TL, 176f + i % 5 * 249f, -232f - i / 5 * 118f, 246f, 116f).transform;
            ui.Icon(card, have ? "star_on" : "star_off", Bill.TL, new Vector2(22f, -16f), 0.3f);
            ui.Label(card, t.name, 25, Bill.TL, 54f, -17f, have ? Theme.Red : Theme.Hex("C9AFA0"));
            ui.Lines(card, t.text, 22, Bill.TL, 24f, -48f, 204f, 52f, have ? Theme.Ink : Theme.Hex("A08A80"));
        }
        var stats = ui.Box(page, "bill", Bill.TR, -160f, -232f, 330f, 706f).transform;
        ui.Label(stats, "So far", Bill.Big, Bill.TL, 34f, -26f, Theme.Red);
        var rows = new (string, string)[]
        {
            ("Shows", P.runs.ToString("N0")), ("Distance", $"{P.lifeMeters / 1000f:0.0} km"), ("Taps", P.lifeTaps.ToString("N0")), ("Obstacles", P.lifeGates.ToString("N0")),
            ("Fireflies", P.lifeFlies.ToString("N0")), ("Moths", P.lifeMoths.ToString("N0")), ("Embers", P.lifeEmbers.ToString("N0")), ("Best streak", P.bestStreak.ToString()),
            ("Gliding", $"{P.lifeGlide / 60f:0.0} min"), ("Hits", P.lifeHits.ToString("N0")), ("Wax", P.lifeWax.ToString("N0")), ("Guardians", $"{P.guardians} / 5"),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            ui.Label(stats, rows[i].Item1, 31, Bill.TL, 34f, -112f - i * 47f, Theme.Brown);
            ui.Label(stats, rows[i].Item2, 31, Bill.TR, -34f, -112f - i * 47f, Theme.Ink, TextAnchor.UpperRight, 220f);
        }
        Focus(page.GetComponentInChildren<Button>());
    }

    void OptionsCard()
    {
        Page(null);
        var card = ui.Box(page, "bill", Bill.C, 0f, -30f, 720f, 800f).transform;
        ui.Ribbon(card, "Options", Bill.TC, 0f, 44f);
        static float Step(float v) => v >= 0.99f ? 0f : Mathf.Min(1f, v + 0.2f);
        static string On(bool b) => b ? "on" : "off";
        bool armed = Time.unscaledTime < resetTime;
        var rows = new (string id, string text, Action act)[]
        {
            ("music", $"Music  {Options.Music * 100f:0}%", () => { Options.Music = Step(Options.Music); Sound.Refresh(); }),
            ("sfx", $"Effects  {Options.Sfx * 100f:0}%", () => { Options.Sfx = Step(Options.Sfx); Sound.Refresh(); }),
            ("light", $"Light size  {Options.Light * 100f:0}%", () => Options.Light = Options.Light >= 1.95f ? 1f : Options.Light + 0.25f),
            ("contrast", "High contrast  " + On(Options.Contrast), () => { Options.Contrast = !Options.Contrast; game.Restyle(); }),
            ("calm", "Reduce motion  " + On(Options.Calm), () => Options.Calm = !Options.Calm),
            ("rumble", "Rumble  " + On(Options.Rumble), () => Options.Rumble = !Options.Rumble),
            ("screen", "Full screen  " + On(Screen.fullScreen), () => Screen.fullScreen = !Screen.fullScreen),
            ("reset", armed ? "Press again to erase" : "Erase progress", () => { if (armed) { Save.Reset(); resetTime = 0f; } else resetTime = Time.unscaledTime + 4f; }),
        };
        Button first = null;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            var b = ui.Button(card, r.text, Bill.TC, 0f, -70f - i * 72f, 540f, 76f, () => { r.act(); Again(); }, 38);
            b.name = r.id;
            first ??= b;
        }
        ui.Button(card, "Back", Bill.BC, 0f, 76f, 300f, 72f, Back, 38);
        ui.Label(card, "A game by Christian Xavier Nieto", Bill.Tiny, Bill.BC, 0f, 34f, Theme.Brown, TextAnchor.UpperCenter, 600f);
        Focus(first);
    }
}
