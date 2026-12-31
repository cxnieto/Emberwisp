using System.Collections.Generic;
using UnityEngine;

public class Stage : MonoBehaviour
{
    public const float LampX = -4f;

    class Puppet
    {
        public int prop;
        public GameObject go;
        public SpriteRenderer main, twin, rod;
    }

    static readonly (Vector2 at, float scale, float swing)[] Joints =
    {
        (new(0.45f, 0.2f), 1f, 14f), (new(1.75f, -0.2f), 1f, 18f), (new(2.15f, -0.05f), 1f, 16f), (new(-0.9f, 0.2f), 1f, 30f), (new(-2.3f, 0.45f), 0.55f, 9f),
    };

    Camera cam;
    Material puppet, danger, cloth, dark, spark;
    Transform props, set;
    readonly List<SpriteRenderer>[] layers = { new(), new(), new() };
    SpriteRenderer sky, ground, curtainL, curtainR, valance;
    readonly List<SpriteRenderer> crowd = new();
    SpriteRenderer guard, part;
    readonly Stack<Puppet> pool = new();
    readonly Dictionary<int, Puppet> live = new();
    readonly List<int> drop = new();
    ParticleSystem sparks;
    Course course;
    HashSet<int> gone;
    int lo, act = -1, boss = -1;
    float raised = 1f, shake, flash, cheer, weather, bossPain, bossIn, curtain = 1f, curtainTo, night;
    bool bossDown;

    public float HalfWidth => cam.orthographicSize * cam.aspect;
    public bool CurtainClosed => curtain > 0.985f;
    public Vector3 BossPoint => guard.transform.position;

    public void Init(Camera c)
    {
        cam = c;
        puppet = new Material(Resources.Load<Material>("Mats/M_Puppet"));
        danger = new Material(Resources.Load<Material>("Mats/M_Danger"));
        cloth = new Material(Resources.Load<Material>("Mats/M_Cloth"));
        dark = new Material(Resources.Load<Material>("Mats/M_Dark"));
        spark = new Material(Resources.Load<Material>("Mats/M_Spark"));
        set = new GameObject("Set").transform;
        props = new GameObject("Props").transform;
        Quad("Cloth", cloth, -100);
        Quad("Dark", dark, 40);
        for (int l = 0; l < 3; l++)
            for (int i = 0; i < 3; i++) layers[l].Add(Lantern.Part(set, "bg0_0", -90 + l * 10, puppet));
        sky = Lantern.Part(set, "sky0", -95, puppet);
        ground = Lantern.Part(set, "white", -69, puppet);
        guard = Lantern.Part(set, "guard0", -50, puppet);
        part = Lantern.Part(guard.transform, "guard0_part", -51, puppet);
        curtainL = Lantern.Part(set, "curtain", 60, puppet);
        curtainR = Lantern.Part(set, "curtain", 60, puppet);
        valance = Lantern.Part(set, "valance", 61, puppet);
        for (int i = 0; i < 2; i++) crowd.Add(Lantern.Part(set, "audience", 65, puppet));

        sparks = new GameObject("Sparks").AddComponent<ParticleSystem>();
        sparks.Stop();
        var main = sparks.main;
        main.playOnAwake = false;
        main.startSpeed = 0f;
        main.maxParticles = 900;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = sparks.emission;
        emission.enabled = false;
        var shape = sparks.shape;
        shape.enabled = false;
        var fade = sparks.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        var r = sparks.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = spark;
        r.sortingOrder = 30;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.045f;
        r.lengthScale = 1f;
        sparks.Play();
        Refresh();
    }

    void Quad(string name, Material m, int order)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(set, false);
        go.transform.localScale = new Vector3(40f, 14f, 1f);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.sortingOrder = order;
    }

    public void Refresh()
    {
        danger.SetFloat("_RimSize", Options.Contrast ? 8f : 4.5f);
        danger.SetColor("_Rim", Options.Contrast ? new Color(1f, 0.25f, 0.1f) : Theme.Rim);
        int a = act;
        act = -1;
        if (a >= 0) Dress(a);
    }

    public void Dress(int a)
    {
        if (a == act) return;
        act = a;
        for (int l = 0; l < 3; l++)
            foreach (var r in layers[l]) { r.sprite = Theme.Art($"bg{a}_{l}"); r.color = Theme.Layer(a, l); r.transform.localScale = new Vector3(1f, a is 1 or 4 ? 1.09f : 1f, 1f); }
        sky.sprite = Theme.Art("sky" + a);
        ground.color = Theme.Layer(a, 2) * new Color(0.8f, 0.8f, 0.8f, 1f);
        cloth.SetColor("_LampColor", Theme.Acts[a].lamp);
    }

    public void ChangeSet(int a)
    {
        Dress(a);
        raised = 0f;
    }

    public void Load(Course c, HashSet<int> taken, int guardian)
    {
        foreach (var p in live.Values) Free(p);
        live.Clear();
        course = c;
        gone = taken;
        lo = 0;
        boss = guardian;
        bossDown = false;
        bossIn = bossPain = 0f;
        guard.gameObject.SetActive(boss >= 0);
        if (boss >= 0)
        {
            guard.sprite = Theme.Art("guard" + boss);
            part.sprite = Theme.Art($"guard{boss}_part");
            part.sortingOrder = boss == 3 ? -49 : -51;
            part.transform.localPosition = Joints[boss].at;
            part.transform.localScale = Vector3.one * Joints[boss].scale;
        }
        Dress(c.ActAt(0f));
        var (ce, ed, _) = Theme.Acts[act];
        cloth.SetColor("_Center", ce);
        cloth.SetColor("_Edge", ed);
        sparks.Clear();
    }

    public void Curtain(bool closed)
    {
        curtainTo = closed ? 1f : 0f;
        Sound.Curtain();
    }

    public void Shake(float v) => shake = Mathf.Max(shake, Options.Calm ? 0f : v);
    public void Flash(float v) => flash = Mathf.Max(flash, Options.Calm ? v * 0.3f : v);
    public void Cheer(float v) => cheer = Mathf.Max(cheer, v);
    public void HurtBoss() => bossPain = 1f;
    public void DropBoss() => bossDown = true;

    /// A little of the wick that stays behind the lantern.
    public void Trail(Vector3 at, float speed, bool gliding)
    {
        if (Options.Calm) return;
        Emit(at + (Vector3)Random.insideUnitCircle * 0.12f, new Vector2(-speed * 0.6f, Random.Range(-0.5f, 0.3f)), gliding ? Theme.Warm : Theme.Flame, Random.Range(0.05f, 0.09f), Random.Range(0.4f, 0.8f));
    }

    public void Burst(Vector3 at, Color c, int n, float speed, float size = 0.12f, float life = 0.7f)
    {
        for (int i = 0; i < n; i++)
        {
            var v = Random.insideUnitCircle * speed;
            Emit(at, v, c, size * Random.Range(0.6f, 1.3f), life * Random.Range(0.6f, 1.2f));
        }
    }

    void Emit(Vector3 at, Vector2 v, Color c, float size, float life) =>
        sparks.Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startColor = c, startSize = size, startLifetime = life }, 1);

    public void Frame(float s, float scroll, Vector2 lamp, float light, float radius, bool lightsOut, float dt)
    {
        cam.orthographicSize = Mathf.Max(5f, 8.89f / cam.aspect);
        float half = HalfWidth;
        shake = Mathf.MoveTowards(shake, 0f, dt * 2.2f);
        flash = Mathf.MoveTowards(flash, 0f, dt * 2.5f);
        cam.transform.position = new Vector3((Random.value - 0.5f) * shake * 0.35f, (Random.value - 0.5f) * shake * 0.35f, -10f);

        var (centre, edge, _) = Theme.Acts[act];
        float k = 1f - Mathf.Exp(-dt * 1.6f);
        cloth.SetColor("_Center", Color.Lerp(cloth.GetColor("_Center"), centre, k));
        cloth.SetColor("_Edge", Color.Lerp(cloth.GetColor("_Edge"), edge, k));
        cloth.SetVector("_Lamp", new Vector4(lamp.x, lamp.y, 1.7f * radius * Mathf.Lerp(0.55f, 1f, light), light));
        cloth.SetFloat("_Sway", Options.Calm ? 0f : 1f);
        cloth.SetFloat("_Flash", flash * 0.35f);
        float want = lightsOut ? 0.985f : Mathf.Clamp01((0.32f - light) / 0.3f) * 0.6f;
        night = Mathf.MoveTowards(night, want, dt * 1.5f);
        dark.SetFloat("_Amount", night);
        dark.SetVector("_Lamp", new Vector4(lamp.x, lamp.y, (lightsOut ? Mathf.Lerp(2.4f, 5.2f, light) : Mathf.Lerp(3.5f, 7f, light)) * radius * Options.Light, 0f));

        raised = Mathf.MoveTowards(raised, 1f, dt * 0.8f);
        for (int l = 0; l < 3; l++)
        {
            float drop = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(raised * 1.6f - l * 0.3f))) * 7.5f;
            float w = layers[l][0].sprite.bounds.size.x, off = Mathf.Repeat(scroll * (0.08f + l * 0.14f), w);
            for (int i = 0; i < 3; i++) layers[l][i].transform.position = new Vector3((i - 1) * w - off + w * 0.5f, -3.55f - l * 0.08f - drop, 0f);
        }
        float air = Mathf.SmoothStep(0f, 1f, raised);
        sky.transform.position = new Vector3(Options.Calm ? 0f : Mathf.Sin(scroll * 0.012f) * 0.7f, -4.2f + (1f - air) * 1.5f, 0f);
        sky.transform.localScale = Vector3.one * Mathf.Max(1f, HalfWidth / 8.9f);
        sky.color = new Color(1f, 1f, 1f, air * (Options.Contrast ? 0.5f : 1f));
        ground.transform.position = new Vector3(0f, -4.6f, 0f);
        ground.transform.localScale = new Vector3(40f * 16f, 2.05f * 16f, 1f);

        curtain = Mathf.MoveTowards(curtain, curtainTo, dt * 2.6f);
        float open = Mathf.SmoothStep(0f, 1f, curtain), cw = curtainL.sprite.bounds.size.x, sway = Options.Calm ? 0f : Mathf.Sin(Time.time * 0.9f) * 0.012f;
        float top = cam.orthographicSize, wide = Mathf.Lerp(Mathf.Max(0.55f, (half - 7.35f) / cw), half / cw + 0.12f, open);
        curtainL.transform.position = new Vector3(-half - 0.02f, top, 0f);
        curtainR.transform.position = new Vector3(half + 0.02f, top, 0f);
        float tall = top * 2f / curtainL.sprite.bounds.size.y;
        curtainL.transform.localScale = new Vector3(wide + sway, tall, 1f);
        curtainR.transform.localScale = new Vector3(-wide + sway, tall, 1f);
        valance.transform.position = new Vector3(0f, top + 0.42f, 0f);
        valance.transform.localScale = new Vector3(Mathf.Max(1f, half * 2f / valance.sprite.bounds.size.x + 0.01f), 1f, 1f);

        cheer = Mathf.MoveTowards(cheer, 0f, dt * 0.6f);
        for (int i = 0; i < 2; i++)
        {
            float w = crowd[i].sprite.bounds.size.x;
            float bob = Mathf.Abs(Mathf.Sin(Time.time * 9f)) * Mathf.Min(1f, cheer) * 0.22f;
            crowd[i].transform.position = new Vector3((i - 0.5f) * (w - 0.02f), -top - 0.25f + bob, 0f);
            crowd[i].flipX = i == 1;
        }

        Sky(s, half, dt);
        if (boss >= 0) Guardian(dt, half);
        Props(s, half);
    }

    void Sky(float s, float half, float dt)
    {
        weather += dt * (Options.Calm ? 0.35f : 1f);
        bool rain = course != null && course.Raining(s);
        float lift = course != null ? course.Lift(s) : 0f;
        float rate = act switch { 0 => 5f, 1 => 6f, 2 => 5f, 3 => 14f, _ => rain ? 130f : 26f };
        if (lift != 0f) rate += 26f;
        while (weather > 1f / rate)
        {
            weather -= 1f / rate;
            float x = Random.Range(-half, half + 3f);
            if (lift != 0f && Random.value < 0.7f)
            {
                float y0 = lift > 0f ? -3.4f : 4f;
                Emit(new Vector3(x, y0, 0f), new Vector2(-2.2f, lift * 1.1f), new Color(1f, 1f, 1f, 0.55f), Random.Range(0.05f, 0.1f), 1.3f);
                continue;
            }
            switch (act)
            {
                case 0: Emit(new Vector3(x, 4.2f, 0f), new Vector2(Random.Range(-1.2f, -0.2f), -0.8f), Color.Lerp(Theme.Red, Theme.Amber, Random.value), 0.09f, 9f); break;
                case 1: Emit(new Vector3(x, 4f, 0f), new Vector2(Random.Range(-1.6f, -0.5f), -0.9f), Theme.Hex("5A5A34"), 0.11f, 8f); break;
                case 2: Emit(new Vector3(x, Random.Range(-3f, 1f), 0f), new Vector2(-0.5f, 0.15f), new Color(1f, 1f, 1f, 0.35f), 0.08f, 5f); break;
                case 3: Emit(new Vector3(x, 4.2f, 0f), new Vector2(Random.Range(-1.4f, -0.4f), -1.3f), new Color(1f, 1f, 1f, 0.85f), Random.Range(0.05f, 0.12f), 6f); break;
                default: Emit(new Vector3(x + 1f, 4.4f, 0f), new Vector2(-2.6f, -11f), new Color(0.86f, 0.9f, 1f, 0.75f), Random.Range(0.06f, 0.1f), 0.72f); break;
            }
        }
    }

    void Guardian(float dt, float half)
    {
        bossPain = Mathf.MoveTowards(bossPain, 0f, dt * 1.6f);
        bossIn = Mathf.MoveTowards(bossIn, bossDown ? 0f : 1f, dt * (bossDown ? 0.9f : 0.6f));
        float ease = Mathf.SmoothStep(0f, 1f, bossIn), t = Time.time;
        float x = Mathf.Lerp(half + 5f, half - 3.4f, ease), y = (boss == 0 ? -0.6f : boss is 1 or 3 ? -1.1f : 0.6f) + Mathf.Sin(t * 1.3f) * 0.18f;
        if (bossDown) y -= (1f - ease) * 5f;
        guard.transform.position = new Vector3(x + Mathf.Sin(t * 40f) * bossPain * 0.12f, y, 0f);
        guard.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 2.5f - bossPain * 12f);
        guard.transform.localScale = Vector3.one * (boss == 4 ? 0.85f : 1f);
        guard.color = part.color = Color.Lerp(Color.white, Theme.Amber, bossPain * 0.7f);
        part.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3.1f) * Joints[boss].swing);
    }

    Puppet Take(int i)
    {
        Puppet p;
        if (pool.Count > 0) p = pool.Pop();
        else
        {
            p = new Puppet { go = new GameObject("Puppet") };
            p.go.transform.SetParent(props, false);
            p.rod = Lantern.Part(p.go.transform, "white", -2, puppet);
            p.rod.color = Theme.Ink;
            p.main = Lantern.Part(p.go.transform, "white", 0, puppet);
            p.twin = Lantern.Part(p.go.transform, "white", 0, puppet);
        }
        p.prop = i;
        p.go.SetActive(true);
        var d = course.props[i];
        p.main.sharedMaterial = p.twin.sharedMaterial = d.Hurts ? danger : puppet;
        p.main.color = p.twin.color = Color.white;
        p.twin.enabled = d.kind is Kind.Gate or Kind.Firefly or Kind.Ember or Kind.Moth or Kind.Page;
        p.rod.enabled = d.kind is Kind.Pendulum or Kind.Crow;
        p.main.sortingOrder = p.twin.sortingOrder = d.Hurts && d.kind != Kind.Fire ? 0 : 45;
        p.main.transform.localRotation = p.twin.transform.localRotation = Quaternion.identity;
        string style = d.style.ToString();
        p.main.sprite = Theme.Art(d.kind switch
        {
            Kind.Gate => boss == 3 ? "gbear_bot" : $"g{style}_bot",
            Kind.Pendulum => "bob" + style,
            Kind.Crow => "crow0",
            Kind.Lunge => boss == 0 ? "beak" : "snuffer",
            Kind.Rise => "tail",
            Kind.Leap => "carp",
            Kind.Fire => "fireball",
            Kind.Moth => "moth",
            Kind.Page => "page",
            Kind.Ember => "ember",
            _ => "firefly",
        });
        p.main.transform.localScale = Vector3.one * (d.kind switch { Kind.Gate => 1f, Kind.Pendulum => 0.56f, Kind.Lunge or Kind.Rise => 0.65f, Kind.Leap => 0.55f, Kind.Firefly => 0.42f, _ => 0.5f });
        if (d.kind is Kind.Lunge or Kind.Rise) p.main.transform.localScale = new Vector3(0.65f, 0.8f, 1f);
        if (d.kind == Kind.Gate)
        {
            p.twin.sprite = Theme.Art(boss == 3 ? "gbear_top" : $"g{style}_top");
            p.twin.transform.localScale = Vector3.one;
        }
        else if (p.twin.enabled)
        {
            p.twin.sprite = Theme.Art("glow");
            p.twin.sortingOrder = 44;
            p.twin.color = d.kind == Kind.Moth || d.kind == Kind.Page ? new Color(1f, 1f, 1f, 0.7f) : new Color(1f, 0.86f, 0.45f, 0.75f);
            p.twin.transform.localScale = Vector3.one * (d.kind == Kind.Firefly ? 0.5f : 0.95f);
        }
        return p;
    }

    void Free(Puppet p)
    {
        p.go.SetActive(false);
        pool.Push(p);
    }

    void Props(float s, float half)
    {
        if (course == null) return;
        while (lo < course.props.Count && course.props[lo].x < s - half - 2f) lo++;
        for (int i = lo; i < course.props.Count && course.props[i].x < s + half + 6f; i++)
            if (!live.ContainsKey(i) && (course.props[i].Hurts || !gone.Contains(i))) live[i] = Take(i);
        drop.Clear();
        foreach (var (i, p) in live)
        {
            var d = course.props[i];
            if (i < lo || (!d.Hurts && gone.Contains(i))) { drop.Add(i); continue; }
            Pose(p, d, s);
        }
        foreach (int i in drop) { Free(live[i]); live.Remove(i); }
    }

    void Pose(Puppet p, in Prop d, float s)
    {
        var (px, py) = d.At(s);
        var at = new Vector3(px - s + LampX, py, 0f);
        float t = Time.time;
        var m = p.main.transform;
        switch (d.kind)
        {
            case Kind.Gate:
                float half = d.Gap(s) * 0.5f;
                m.position = at + Vector3.down * half;
                p.twin.transform.position = at + Vector3.up * half;
                break;
            case Kind.Pendulum:
                m.position = at;
                var pivot = new Vector3(d.x - s + LampX, Prop.Pivot, 0f);
                var line = pivot - at;
                m.rotation = Quaternion.FromToRotation(Vector3.up, line);
                p.rod.transform.SetPositionAndRotation((pivot + at) * 0.5f, m.rotation);
                p.rod.transform.localScale = new Vector3(0.6f, line.magnitude * 16f, 1f);
                break;
            case Kind.Crow:
                m.position = at;
                p.main.sprite = Theme.Art(t * 5f % 1f < 0.5f ? "crow0" : "crow1");
                p.rod.transform.SetPositionAndRotation(at + new Vector3(0.15f, -4f, 0f), Quaternion.Euler(0f, 0f, 2f));
                p.rod.transform.localScale = new Vector3(0.45f, 7.6f * 16f, 1f);
                break;
            case Kind.Fire:
                m.position = at;
                m.localScale = Vector3.one * (0.5f + 0.03f * Mathf.Sin(t * 30f));
                if (Random.value < 0.35f) Emit(at + new Vector3(0.6f, 0f, 0f), new Vector2(1f, Random.Range(-0.6f, 0.6f)), Theme.Flame, 0.12f, 0.4f);
                break;
            case Kind.Lunge:
            case Kind.Rise:
                m.position = at + Vector3.right * (Mathf.Sin(t * 9f) * 0.04f * (1f - d.Reach(s)));
                break;
            case Kind.Leap:
                m.position = at;
                m.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 8f) * 5f);
                break;
            case Kind.Moth:
                m.position = p.twin.transform.position = at;
                m.localScale = new Vector3(0.5f * Mathf.Lerp(0.55f, 1f, Mathf.Abs(Mathf.Sin(t * 9f))), 0.5f, 1f);
                break;
            case Kind.Page:
                m.position = p.twin.transform.position = at;
                m.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2f) * 12f);
                break;
            case Kind.Ember:
                m.position = p.twin.transform.position = at;
                m.rotation = Quaternion.Euler(0f, 0f, t * 40f);
                break;
            default:
                m.position = p.twin.transform.position = at + new Vector3(0f, Mathf.Sin(t * 4f + d.x) * 0.06f, 0f);
                m.localScale = new Vector3(0.42f * Mathf.Lerp(0.7f, 1f, Mathf.Abs(Mathf.Sin(t * 14f + d.x))), 0.42f, 1f);
                break;
        }
    }
}
