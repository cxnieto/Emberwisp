using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Hud
{
    readonly Bill ui;
    readonly RectTransform root, play, over, pause;
    readonly List<Image> embers = new(), stars = new();
    readonly Queue<Trophy> toasts = new();
    Text count, score, order, banner, sub;
    Image flame, progress;
    RectTransform walker, toast;
    Run run;
    Scene scene;
    int best, goal, starsWon;
    float bannerTime, starTime, toastTime, pop, shown;
    bool beaten;

    public Hud()
    {
        ui = new Bill("Hud", 5);
        root = ui.Root;
        play = ui.Group(root, "Play");
        over = ui.Group(root, "Over");
        pause = ui.Group(root, "Pause");
        Hide();
    }

    public void Hide()
    {
        play.gameObject.SetActive(false);
        over.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);
    }

    Image Bar(string name, Vector2 anchor, float x, float y, float w, float h, Color c)
    {
        var i = ui.Icon(play, "white", anchor, Vector2.zero);
        i.name = name;
        i.color = c;
        i.rectTransform.pivot = new Vector2(0f, 1f);
        i.rectTransform.anchoredPosition = new Vector2(x, y);
        i.rectTransform.sizeDelta = new Vector2(w, h);
        return i;
    }

    public void Begin(Run r, Scene s, int record)
    {
        run = r;
        scene = s;
        best = record;
        beaten = false;
        starTime = 0f;
        shown = r.Glow;
        Bill.Clear(play);
        embers.Clear();
        over.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);
        play.gameObject.SetActive(true);
        flame = progress = null;
        walker = null;
        order = score = null;
        bool stream = r.setup.stream != null;

        if (!r.setup.oneHit)
        {
            ui.Icon(play, "gauge", Bill.TL, new Vector2(180f, -128f));
            flame = Bar("Flame", Bill.TL, 202f, -144f, 316f, 28f, Theme.Flame);
        }
        float x = r.setup.oneHit ? 180f : 580f;
        var fly = ui.Icon(play, "white", Bill.TL, new Vector2(x, -118f));
        fly.sprite = Theme.Art("firefly");
        fly.rectTransform.sizeDelta = Vector2.one * 78f;
        count = ui.Label(play, "0", Bill.Mid, Bill.TL, x + 86f, -124f, Theme.Ivory, outline: true);
        goal = s != null && !s.Boss ? Scenes.FlyGoal(r.course) : 0;

        if (s != null && s.Boss)
        {
            ui.Ribbon(play, Catalog.Guardians[s.act], Bill.TC, 0f, -110f);
            for (int i = 0; i < Scenes.EmbersNeeded; i++)
            {
                var e = ui.Icon(play, "white", Bill.TC, new Vector2((i - 2) * 72f, -208f));
                e.sprite = Theme.Art("ember");
                e.rectTransform.sizeDelta = Vector2.one * 66f;
                embers.Add(e);
            }
        }
        else if (!stream)
        {
            Bar("Track", Bill.TC, -170f, -146f, 440f, 10f, new Color(Theme.Ink.r, Theme.Ink.g, Theme.Ink.b, 0.8f));
            progress = Bar("Done", Bill.TC, -170f, -146f, 0f, 10f, Theme.Amber);
            var w = ui.Icon(play, "white", Bill.TC, Vector2.zero);
            w.sprite = Theme.Art("flame");
            w.rectTransform.sizeDelta = new Vector2(34f, 46f);
            walker = w.rectTransform;
        }
        else score = ui.Label(play, "", Bill.Huge, Bill.TC, 0f, -118f, Theme.Ivory, TextAnchor.UpperCenter, 800f, true);

        if (s != null)
        {
            var box = ui.Box(play, "card", Bill.TR, -170f, -112f, 420f, 124f).transform;
            ui.Label(box, s.OrderText, 32, Bill.TL, 36f, -17f, Theme.Ink);
            order = ui.Label(box, "", 32, Bill.TL, 36f, -54f, Theme.Red);
        }
        banner = ui.Label(play, "", 120, Bill.TC, 0f, -330f, Theme.Ivory, TextAnchor.UpperCenter, 1600f, true);
        sub = ui.Label(play, "", Bill.Mid, Bill.TC, 0f, -470f, Theme.Amber, TextAnchor.UpperCenter, 1600f, true);
        Banner("", "");
    }

    public void Banner(string title, string small, float time = 2f)
    {
        banner.text = title;
        sub.text = small;
        sub.rectTransform.anchoredPosition = new Vector2(0f, title.Length > 0 ? -470f : -290f);
        bannerTime = time;
    }

    public void Pop() => pop = 1f;

    public void Frame(float dt)
    {
        Toast(dt);
        if (starTime > 0f && over.gameObject.activeSelf) Stamp(dt);
        if (!play.gameObject.activeSelf || run == null) return;
        pop = Mathf.MoveTowards(pop, 0f, dt * 4f);
        count.text = goal > 0 ? $"{run.flies} / {goal}" : run.flies.ToString();
        count.color = goal > 0 && run.flies >= goal ? Theme.Amber : Theme.Ivory;
        for (int i = 0; i < embers.Count; i++) embers[i].color = i < run.embers ? Color.white : new Color(0.45f, 0.34f, 0.33f, 0.6f);
        if (flame)
        {
            shown = Mathf.MoveTowards(shown, run.Glow, dt * 1.4f);
            flame.rectTransform.sizeDelta = new Vector2(316f * shown, 28f);
            flame.color = run.Glow < 0.25f ? Color.Lerp(Theme.Red, Theme.Amber, Mathf.PingPong(Time.time * 4f, 1f)) : Theme.Flame;
        }
        if (score)
        {
            bool dark = run.setup.mode == Mode.Dark;
            score.text = dark ? $"{run.Meters:0} m" : run.Score.ToString();
            score.rectTransform.localScale = Vector3.one * (0.8f + pop * 0.12f);
            if (bannerTime <= 0f) sub.text = "";
            if (!beaten && best > 0 && (dark ? (int)run.Meters : run.Score) > best)
            {
                beaten = true;
                Banner("", "New record", 1.6f);
                Sound.Star();
                Sound.Clap();
            }
            if (beaten) score.color = Theme.Amber;
        }
        if (progress)
        {
            progress.rectTransform.sizeDelta = new Vector2(440f * run.Progress, 10f);
            walker.anchoredPosition = new Vector2(-153f + 440f * run.Progress, -122f);
        }
        if (order)
        {
            bool done = run.OrderDone(scene);
            order.text = scene.order switch
            {
                Order.NoHit => done ? "So far so good" : "Missed",
                Order.FewTaps => $"{run.taps} / {scene.amount}",
                Order.Bright => $"Now {run.OrderCount(scene)}%",
                Order.Moth => done ? "Caught" : "Not yet",
                _ => $"{Mathf.Min(run.bestStreak, scene.amount)} / {scene.amount}",
            };
            order.color = done ? Theme.Hex("2F6B4A") : Theme.Red;
        }
        bannerTime -= dt;
        if (bannerTime <= 0f && banner.text.Length > 0) Banner("", "");
    }

    public void Pause(bool on, Action resume, Action options, Action retry, Action quit)
    {
        Bill.Clear(pause);
        pause.gameObject.SetActive(on);
        if (!on) return;
        ui.Shade(pause, 0.6f);
        var sheet = ui.Group(pause, "Sheet");
        sheet.gameObject.AddComponent<PageIn>();
        var card = ui.Box(sheet, "bill", Bill.C, 0f, 0f, 560f, 600f).transform;
        ui.Ribbon(card, "Interval", Bill.TC, 0f, 40f);
        var first = ui.Button(card, "Resume", Bill.TC, 0f, -96f, 400f, 92f, () => resume());
        ui.Button(card, "Options", Bill.TC, 0f, -208f, 400f, 92f, () => options());
        ui.Button(card, "Start over", Bill.TC, 0f, -320f, 400f, 92f, () => retry());
        ui.Button(card, "Leave", Bill.TC, 0f, -432f, 400f, 92f, () => quit());
        EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    public void OptionsCard(Action restyle, Action back, string focus = null)
    {
        Bill.Clear(pause);
        ui.Shade(pause, 0.6f);
        void Again() => OptionsCard(restyle, back, EventSystem.current.currentSelectedGameObject ? EventSystem.current.currentSelectedGameObject.name : null);
        var first = OptionsBill.Draw(ui, pause, true, restyle, Again, back);
        var same = focus == null ? null : Array.Find(pause.GetComponentsInChildren<Button>(), b => b.name == focus);
        EventSystem.current.SetSelectedGameObject((same ? same : first).gameObject);
    }

    public void Results(Run r, Scene s, RunReport o, Action next, Action retry, Action quit)
    {
        if (o.record) { Sound.Star(); Sound.Clap(); }
        play.gameObject.SetActive(false);
        Bill.Clear(over);
        stars.Clear();
        over.gameObject.SetActive(true);
        ui.Shade(over, 0.45f);
        var sheet = ui.Group(over, "Sheet");
        sheet.gameObject.AddComponent<PageIn>().seconds = 0.4f;
        var card = ui.Box(sheet, "bill", Bill.C, 0f, -30f, 740f, 800f).transform;
        string title = r.setup.mode switch
        {
            Mode.Scene => r.finished ? s.Id == 29 ? "The End" : s.Boss ? "Flame Won" : "Curtain" : r.flame > 0f ? "It Got Away" : "Lights Out",
            Mode.Daily => "Tonight's Show",
            Mode.Dark => "Lights Out",
            _ => "Endless Show",
        };
        ui.Ribbon(card, title, Bill.TC, 0f, 44f);
        float y;
        if (s != null)
        {
            for (int i = 0; i < 3; i++) stars.Add(ui.Icon(card, "star_off", Bill.C, new Vector2((i - 1) * 150f, 270f - Mathf.Abs(i - 1) * 16f), 1.3f));
            starsWon = o.stars;
            starTime = 0.01f;
            y = -230f;
        }
        else
        {
            bool dark = r.setup.mode == Mode.Dark;
            int top = r.setup.mode switch { Mode.Dark => Save.Data.darkBest, Mode.Daily => Save.Data.dailyBest, _ => Save.Data.best };
            ui.Label(card, dark ? $"{r.Meters:0} m" : r.Score.ToString(), Bill.Huge, Bill.TC, 0f, -66f, Theme.Ink, TextAnchor.UpperCenter, 700f);
            ui.Label(card, o.record ? "New record" : "Best " + top + (dark ? " m" : ""), Bill.Small, Bill.TC, 0f, -222f, o.record ? Theme.Red : Theme.Brown, TextAnchor.UpperCenter, 700f);
            y = -290f;
        }
        void Row(string a, string b)
        {
            ui.Label(card, a, Bill.Mid, Bill.TL, 80f, y, Theme.Brown);
            ui.Label(card, b, Bill.Mid, Bill.TR, -80f, y, Theme.Ink, TextAnchor.UpperRight, 400f);
            y -= 64f;
        }
        Row("Fireflies", goal > 0 ? $"{r.flies} / {goal}" : r.flies.ToString());
        if (s != null && s.Boss) Row("Embers", $"{r.embers} / {Scenes.EmbersNeeded}");
        else Row(s != null ? "Best streak" : "Passed", s != null ? r.bestStreak.ToString() : r.gates.ToString());
        Row("Taps", r.taps.ToString());
        if (!r.setup.oneHit) Row("Flame left", $"{r.flame * 100f:0}%");
        Row("Wax", $"+{o.wax}");
        if (o.page >= 0) ui.Label(card, $"Page found: {Booklet.Pages[o.page].title}", Bill.Small, Bill.BC, 0f, 142f, Theme.Red, TextAnchor.UpperCenter, 680f);
        else if (s != null && r.finished) ui.Label(card, s.OrderText + (r.OrderDone(s) ? ": done" : ": missed"), Bill.Small, Bill.BC, 0f, 142f, r.OrderDone(s) ? Theme.Hex("2F6B4A") : Theme.Red, TextAnchor.UpperCenter, 680f);

        bool more = next != null;
        float w = more ? 200f : 290f;
        var focus = ui.Button(card, "Again", Bill.BL, 56f, 44f, w, 84f, () => retry());
        if (more) focus = ui.Button(card, "Next", Bill.BC, 0f, 44f, w, 84f, () => next());
        ui.Button(card, "Back", Bill.BR, -56f, 44f, w, 84f, () => quit());
        EventSystem.current.SetSelectedGameObject(null);
        sheet.GetComponent<PageIn>().focus = focus.gameObject;
        foreach (var t in o.trophies) toasts.Enqueue(t);
    }

    void Stamp(float dt)
    {
        starTime += dt;
        for (int i = 0; i < stars.Count; i++)
        {
            float t = starTime - 0.35f - i * 0.4f;
            if (i >= starsWon || t < 0f) continue;
            if (stars[i].sprite != Bill.Sprite("star_on")) { stars[i].sprite = Bill.Sprite("star_on"); Sound.Star(); }
            stars[i].transform.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, Mathf.Clamp01(t * 6f));
        }
    }

    void Toast(float dt)
    {
        toastTime -= dt;
        if (toast)
        {
            toast.anchoredPosition = new Vector2(Mathf.MoveTowards(toast.anchoredPosition.x, toastTime > 0.4f ? 40f : -480f, dt * 2400f), -250f);
            if (toastTime > 0f) return;
            UnityEngine.Object.Destroy(toast.gameObject);
            toast = null;
        }
        if (toasts.Count == 0) return;
        var t = toasts.Dequeue();
        toast = ui.Box(root, "bill", Bill.TL, -480f, -250f, 440f, 230f).rectTransform;
        ui.Icon(toast, "star_on", Bill.TL, new Vector2(30f, -28f), 0.7f);
        ui.Label(toast, "Trophy", Bill.Small, Bill.TL, 110f, -40f, Theme.Brown);
        ui.Label(toast, t.name, Bill.Mid, Bill.TL, 36f, -96f, Theme.Red);
        ui.Lines(toast, t.text, 30, Bill.TL, 36f, -152f, 380f, 64f, Theme.Ink);
        toastTime = 3.4f;
        Sound.Star();
    }
}
