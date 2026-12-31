using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Game : MonoBehaviour
{
    const float Dt = 1f / 120f;

    enum State { Menu, Change, Ready, Play, Paused, Ending, Over, Resume }

    State state;
    Stage stage;
    Lantern lamp;
    Hud hud;
    Menu menu;
    Run run;
    Scene scene;
    Action again, onClosed;
    Course backdrop;
    float debt, overTime, rumble, scroll, showScale = 1.7f, backLight = 1f, tapHint;
    int backdropAct = -1, bestBefore, show = -1, night;
    float still, trail;
    bool letGo, inOptions, hadPad;

    static Profile P => Save.Data;

    void Start()
    {
        stage = gameObject.AddComponent<Stage>();
        stage.Init(Camera.main);
        lamp = new GameObject("Lantern").AddComponent<Lantern>();
        lamp.Init(Resources.Load<Material>("Mats/M_Puppet"));
        hud = new Hud();
        menu = new Menu(this);
        menu.Home();
        stage.Curtain(false);
    }

    public void Restyle() => stage.Refresh();

    public void Attract(int act)
    {
        Dress(P.lamp);
        if (act < 0) act = backdropAct >= 0 ? backdropAct : 0;
        if (state == State.Menu && act == backdropAct) return;
        state = State.Menu;
        backdropAct = act;
        hud.Hide();
        backdrop = new Course();
        backdrop.acts.Add((-99f, act));
        stage.Load(backdrop, new HashSet<int>(), -1);
        Sound.Music("menu");
    }

    public void Showcase(int l)
    {
        show = l;
        Dress(l >= 0 ? l : P.lamp);
    }

    void Dress(int l) => lamp.Dress(l, P.paper[l], P.tassel[l]);

    public void StartScene(Scene s)
    {
        scene = s;
        again = () => StartScene(s);
        bool page = s.HasPage && !P.pages[s.Page];
        Launch(Catalog.ForScene(s, P.lamp, P.upgrades, page), P.lamp, s.Boss ? s.act : -1, s.Boss ? Catalog.Guardians[s.act] : s.name, s.Boss ? $"Five embers and {(s.act == 0 ? "she lets" : "he lets")} you go" : s.OrderText, s.Boss ? "guardian" : Theme.Songs[s.act]);
    }

    public void StartEndless()
    {
        scene = null;
        again = StartEndless;
        bestBefore = P.best;
        Launch(Catalog.ForEndless(UnityEngine.Random.Range(1, 1000000), P.lamp, P.upgrades), P.lamp, -1, "Endless Show", $"Best {P.best}", Theme.Songs[0]);
    }

    public void StartDark()
    {
        scene = null;
        again = StartDark;
        bestBefore = P.darkBest;
        int seed = UnityEngine.Random.Range(1, 1000000);
        Launch(Catalog.ForDark(seed, P.lamp, P.upgrades), P.lamp, -1, "Lights Out", $"Best {P.darkBest} m", Theme.Songs[seed % 5]);
    }

    public void StartDaily(DailySpec d)
    {
        scene = null;
        again = () => StartDaily(d);
        night = d.seed;
        bestBefore = P.dailyKey == night ? P.dailyBest : 0;
        Launch(Catalog.ForDaily(d), d.lamp, -1, "Tonight's Show", d.Twist, Theme.Songs[d.act]);
    }

    void Launch(RunSetup setup, int lantern, int boss, string title, string text, string song)
    {
        Change(() =>
        {
            run = new Run(setup);
            menu.Close();
            Dress(lantern);
            show = -1;
            debt = overTime = still = 0f;
            inOptions = false;
            Sound.Interval(false);
            backdropAct = -1;
            stage.Load(run.course, run.gone, boss);
            hud.Begin(run, scene, bestBefore);
            hud.Banner(title, text, 99f);
            Sound.Music(song);
            state = State.Ready;
            letGo = false;
            tapHint = 0f;
        });
    }

    void Change(Action then)
    {
        state = State.Change;
        onClosed = then;
        stage.Curtain(true);
    }

    static bool Pressing()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        var g = Gamepad.current;
        var t = Touchscreen.current;
        return (k != null && (Down(k.anyKey) && !k.escapeKey.isPressed))
            || (m != null && (Down(m.leftButton) || Down(m.rightButton))) || (t != null && Down(t.primaryTouch.press))
            || (g != null && (Down(g.buttonSouth) || Down(g.buttonWest) || Down(g.buttonNorth) || Down(g.buttonEast) || Down(g.rightShoulder) || Down(g.leftShoulder) || Down(g.rightTrigger) || Down(g.leftTrigger)));
    }

    /// A tap shorter than a frame counts too.
    static bool Down(UnityEngine.InputSystem.Controls.ButtonControl b) => b.isPressed || b.wasPressedThisFrame;

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        var k = Keyboard.current;
        var g = Gamepad.current;
        bool esc = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
        bool east = g != null && g.buttonEast.wasPressedThisFrame;

        bool pad = g != null;
        if (state == State.Play && (hadPad && !pad || !Application.isFocused)) Pause(true);
        hadPad = pad;

        switch (state)
        {
            case State.Menu:
                if (esc || east) menu.Back();
                Backdrop(dt);
                break;

            case State.Change:
                if (run != null && backdropAct < 0) Scenery(dt); else Backdrop(dt);
                if (!stage.CurtainClosed) break;
                var then = onClosed;
                onClosed = null;
                then();
                stage.Curtain(false);
                break;

            case State.Ready:
                if (!Pressing()) letGo = true;
                scroll += run.Speed * 0.4f * dt;
                tapHint += dt;
                run.body.y = 0.6f + Mathf.Sin(Time.time * 2.4f) * 0.16f;
                if (tapHint > 1.2f && P.runs < 4) hud.Banner("Tap to rise", "Hold to glide", 99f);
                Scenery(dt);
                if (esc) { Leave(); break; }
                if (!letGo || !Wants(true)) break;
                hud.Banner("", "");
                state = State.Play;
                break;

            case State.Play:
                if (esc) { Pause(true); break; }
                Play(dt);
                break;

            case State.Paused:
                if (!esc && !east) break;
                if (inOptions) CloseOptions(); else Pause(false);
                break;

            case State.Resume:
                if (esc) { Pause(true); break; }
                if (!Pressing()) letGo = true;
                if (!letGo || !Wants(true)) break;
                hud.Banner("", "");
                state = State.Play;
                break;

            case State.Ending:
                After(dt);
                break;

            case State.Over:
                if (esc || east) Leave();
                Scenery(dt * 0.3f);
                break;
        }
        hud.Frame(dt);

        rumble = Mathf.MoveTowards(rumble, 0f, dt * 2.4f);
        if (g != null) g.SetMotorSpeeds(Options.Rumble ? rumble * 0.6f : 0f, Options.Rumble ? rumble : 0f);
        bool on = state is State.Ready or State.Play or State.Ending;
        Sound.Rain(on && run != null && run.course.Raining(run.s));
#if UNITY_EDITOR
        if (k != null) Cheat(k);
#endif
    }

    bool Wants(bool starting)
    {
#if UNITY_EDITOR
        if (pilot) return starting || Autopilot();
#endif
        return Pressing();
    }

#if UNITY_EDITOR
    bool pilot;

    void Cheat(Keyboard k)
    {
        if (k.f5Key.wasPressedThisFrame) pilot = !pilot;
        if (k.f7Key.wasPressedThisFrame) Time.timeScale = Time.timeScale > 1f ? 1f : 3f;
        if (state is State.Menu or State.Over)
            for (int i = 0; i < 10; i++)
                if (k[Key.Digit1 + i].wasPressedThisFrame) StartScene(Scenes.All[i < 5 ? i * 6 + 2 : (i - 5) * 6 + 5]);
        if (state == State.Menu && k.f8Key.wasPressedThisFrame) { for (int i = 0; i < 29; i++) P.stars[i] = Mathf.Max(1, P.stars[i]); P.Earn(2000); menu.Home(); }
        if (state == State.Play && k.f6Key.wasPressedThisFrame) run.safe = 9999f;
        if (state == State.Play && k.f9Key.wasPressedThisFrame) run.flame = 0.12f;
        if (state == State.Play && k.f10Key.wasPressedThisFrame && !run.setup.oneHit) run.flame = run.setup.traits.max;
    }

    bool Autopilot()
    {
        float target = 0.6f, near = 99f;
        foreach (var p in run.course.props)
        {
            float d = p.x - run.s;
            if (d < (p.kind == Kind.Gate ? -0.7f : -0.4f) || d > near || d > 6f) continue;
            if (!p.Hurts && (p.kind != Kind.Ember && p.kind != Kind.Firefly && p.kind != Kind.Moth && p.kind != Kind.Page || run.gone.Contains(run.course.props.IndexOf(p)))) continue;
            near = d;
            var (_, y) = p.At(p.x);
            target = p.kind switch
            {
                Kind.Pendulum => y - 1.35f,
                Kind.Crow or Kind.Fire => p.y > 0f ? y - 1.25f : y + 1.25f,
                Kind.Lunge => p.y - 1.05f,
                Kind.Rise => p.y + 1.05f,
                Kind.Leap => p.y + 1.35f,
                _ => y,
            };
        }
        return !run.body.held && run.body.y < target - 0.32f && run.body.vy < 1f;
    }
#endif

    void Backdrop(float dt)
    {
        float t = Time.time, sway = Options.Calm ? 0f : 1f;
        scroll += dt * 0.9f * sway;
        showScale = Mathf.MoveTowards(showScale, show >= 0 ? 2.2f : 1.7f, dt * 4f);
        bool shop = show >= 0;
        var at = shop ? new Vector2(-5.05f, 1.45f) : show == -1 ? new Vector2(1.9f, 0.7f) : new Vector2(1.9f, 9f);
        at += new Vector2(Mathf.Sin(t * 0.7f) * 0.15f, Mathf.Sin(t * 1.3f) * 0.22f) * sway;
        lamp.Frame(at, Mathf.Cos(t * 1.3f) * 0.4f, backLight, showScale, dt, false, false, false);
        stage.Frame(0f, scroll, at, backLight, 1.5f, false, dt);
    }

    void Play(float dt)
    {
        if (still > 0f)
        {
            still -= dt;
            Scenery(0f);
            return;
        }
        debt += dt;
        float before = run.s;
        while (debt >= Dt && !run.over)
        {
            debt -= Dt;
            run.Tick(Wants(false), Dt);
        }
        scroll += run.s - before;
        Cues();
        trail -= dt;
        if (trail <= 0f && !run.over)
        {
            trail = run.body.gliding ? 0.05f : 0.11f;
            stage.Trail(new Vector3(Stage.LampX - 0.2f, run.body.y - 0.45f, 0f), run.Speed, run.body.gliding);
        }
        Scenery(dt);
        if (!run.over) return;
        state = State.Ending;
        overTime = 0f;
    }

    void Scenery(float dt)
    {
        float light = run.setup.oneHit ? (run.over && !run.finished ? 0f : 1f) : run.over && !run.finished ? 0f : run.Glow;
        bool playing = state == State.Play;
        // the rules run in steps of 1/120 s: what is left of the frame is drawn ahead, or the scenery shivers
        float ahead = playing && !run.over ? debt : 0f;
        var at = new Vector2(Stage.LampX, Mathf.Clamp(run.body.y + run.body.vy * ahead, Course.Floor, Course.Ceiling));
        lamp.Frame(at, run.body.vy, light, 1f, dt, playing && run.body.gliding, playing && run.safe > 0f, true);
        stage.Frame(run.s + run.Speed * ahead, scroll + run.Speed * ahead, at, Mathf.Max(light, 0.02f), run.setup.traits.light, run.setup.dark, dt);
    }

    void After(float dt)
    {
        overTime += dt;
        if (run.finished)
        {
            run.s += run.Speed * dt;
            scroll += run.Speed * dt;
            run.body.y = Mathf.Lerp(run.body.y, 0.8f + Mathf.Sin(overTime * 4f) * 0.3f, dt * 3f);
            run.body.vy = 0f;
        }
        else
        {
            run.body.vy -= Body.Gravity * 0.55f * dt;
            run.body.y += run.body.vy * dt;
        }
        Scenery(dt);
        if (overTime < (run.finished ? 2f : 1.1f)) return;
        state = State.Over;
        // a show that crosses midnight still belongs to the night it started
        var report = P.Finish(run, scene, run.setup.mode == Mode.Daily ? night : Save.Today);
        Save.Write();
        Action next = null;
        if (scene != null && run.finished && scene.Id < 29) { var s = Scenes.All[scene.Id + 1]; next = () => StartScene(s); }
        hud.Results(run, scene, report, next, () => again(), Leave);
    }

    void Leave()
    {
        int act = scene != null ? scene.act : -1;
        Change(() =>
        {
            Sound.Interval(false);
            hud.Hide();
            state = State.Over;
            if (act >= 0) menu.Open(act);
            else menu.Home();
        });
    }

    void Pause(bool on)
    {
        state = on ? State.Paused : State.Resume;
        inOptions = letGo = false;
        rumble = 0f;
        Sound.Interval(on);
        hud.Pause(on, () => Pause(false), OpenOptions, () => again(), Leave);
        if (!on) hud.Banner("", "Tap to go on", 99f);
    }

    void OpenOptions()
    {
        inOptions = true;
        hud.OptionsCard(Restyle, CloseOptions);
    }

    void CloseOptions()
    {
        PlayerPrefs.Save();
        Pause(true);
    }

    void Cues()
    {
        foreach (var (cue, i) in run.cues)
        {
            Sound.For(cue, run.streak);
            var at = new Vector3(Stage.LampX, run.body.y, 0f);
            var there = at;
            if (i >= 0) { var (px, py) = run.course.props[i].At(run.s); there = new Vector3(px - run.s + Stage.LampX, py, 0f); }
            switch (cue)
            {
                case Cue.Tap: lamp.Kick(-0.7f); stage.Burst(at + Vector3.down * 0.4f, Theme.Warm, 3, 1.4f, 0.1f, 0.4f); break;
                case Cue.Gate: if (run.setup.stream != null) { hud.Pop(); if (run.gates % 10 == 0) { stage.Cheer(0.7f); Sound.Clap(); } } break;
                case Cue.Fly: lamp.Shine(); hud.Pop(); stage.Burst(at, Theme.Amber, 7, 2.6f, 0.1f); break;
                case Cue.Moth: lamp.Shine(); stage.Burst(at, Color.white, 22, 4.5f); stage.Cheer(1f); hud.Banner("", "The white moth", 1.4f); break;
                case Cue.Page: stage.Burst(at, Theme.Ivory, 18, 4f, 0.14f); stage.Cheer(1f); hud.Banner("", "A page of the playbook", 1.6f); break;
                case Cue.Ember: lamp.Shine(); stage.Burst(at, Theme.Flame, 24, 5f); stage.Burst(stage.BossPoint, Theme.Amber, 26, 6f, 0.18f); stage.HurtBoss(); stage.Flash(0.5f); stage.Cheer(0.8f); break;
                case Cue.Bell: stage.Burst(at, Theme.Warm, 20, 5f); stage.Shake(0.4f); rumble = 0.4f; break;
                case Cue.Hit: lamp.Kick(1f); stage.Burst(at, Theme.Red, 18, 5f); stage.Shake(0.9f); stage.Flash(0.4f); rumble = 0.9f; still = Options.Calm ? 0f : 0.06f; break;
                case Cue.Low: hud.Banner("", "The flame is low", 1.4f); break;
                case Cue.Out: run.body.vy = 6f; stage.Burst(at, Theme.Hex("6A5A5E"), 26, 2.4f, 0.24f, 1.4f); stage.Shake(1f); rumble = 1f; if (scene != null && scene.Boss && run.flame > 0f) stage.DropBoss(); break;
                case Cue.Finish: stage.Cheer(2.5f); stage.DropBoss(); for (int c = 0; c < 5; c++) stage.Burst(new Vector3(-5f + c * 2.5f, 3f, 0f), new[] { Theme.Red, Theme.Amber, Theme.Ivory, Theme.Flame, Theme.Hex("5E8FD8") }[c], 18, 6f, 0.16f, 1.8f); break;
                case Cue.Act: hud.Banner("", Catalog.Acts[run.act], 2f); stage.ChangeSet(run.act); stage.Cheer(1f); Sound.Music(Theme.Songs[run.act]); break;
            }
        }
        run.cues.Clear();
    }

    void OnDisable() => Gamepad.current?.SetMotorSpeeds(0f, 0f);

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
