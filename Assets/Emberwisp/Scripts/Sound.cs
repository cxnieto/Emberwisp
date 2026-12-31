using System;
using UnityEngine;

public class Sound : MonoBehaviour
{
    const int Rate = 44100;
    static Sound instance;
    readonly AudioSource[] voices = new AudioSource[8];
    AudioSource music, last, rain;
    int voice;
    float wet;
    bool low;
    AudioClip[] clips;
    string playing;

    enum Fx { Click, Hover, Puff, Fly, Moth, Page, Ember, Hit, Bell, Out, Win, Gong, Clap, Low, Curtain }

    static Sound I
    {
        get
        {
            if (instance) return instance;
            instance = new GameObject("Sound").AddComponent<Sound>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Init();
            return instance;
        }
    }

    void Init()
    {
        for (int i = 0; i < voices.Length; i++) voices[i] = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();
        last = gameObject.AddComponent<AudioSource>();
        rain = gameObject.AddComponent<AudioSource>();
        music.loop = last.loop = rain.loop = true;
        music.ignoreListenerVolume = last.ignoreListenerVolume = true;
        var r = new System.Random(9);
        float soft = 0f;
        float N() => (float)r.NextDouble() * 2f - 1f;
        float Breath(float a) => soft += (N() - soft) * a;
        float Sin(float t, float f) => Mathf.Sin(t * f * 6.2831853f);
        float Ding(float t, float f) => t < 0f ? 0f : (Sin(t, f) + 0.5f * Sin(t, f * 2.76f) * Mathf.Exp(-t * 5f)) * Mathf.Exp(-t * 6f);
        Func<float, float, float> Notes(float step, float g, params float[] f) => (t, k) =>
        {
            float v = 0f;
            for (int i = 0; i < f.Length; i++) v += Ding(t - i * step, f[i]);
            return v * g;
        };
        clips = new AudioClip[15];
        void Set(Fx f, float len, Func<float, float, float> fn) => clips[(int)f] = Make(f.ToString(), len, fn);
        Set(Fx.Click, 0.1f, (t, k) => (Sin(t, 820f) + 0.5f * Sin(t, 1960f)) * Mathf.Exp(-t * 60f) * 0.3f);
        Set(Fx.Hover, 0.06f, (t, k) => Sin(t, 1240f) * Mathf.Exp(-t * 80f) * 0.12f);
        Set(Fx.Puff, 0.22f, (t, k) => Breath(0.12f) * Mathf.Sin(k * Mathf.PI) * (1f - k) * 1.1f + Sin(t, Mathf.Lerp(150f, 260f, k)) * (1f - k) * 0.1f);
        Set(Fx.Fly, 0.4f, Notes(0.05f, 0.14f, 1174.7f, 1568f));
        Set(Fx.Moth, 0.9f, Notes(0.07f, 0.13f, 880f, 1174.7f, 1318.5f, 1760f));
        Set(Fx.Page, 0.5f, (t, k) => N() * Mathf.Exp(-k * 6f) * (0.5f + 0.5f * Sin(t, 22f)) * 0.25f + Ding(t - 0.12f, 987.8f) * 0.12f);
        Set(Fx.Ember, 0.7f, (t, k) => Breath(0.3f) * (1f - k) * 0.3f + Ding(t, 587.3f) * 0.16f + Ding(t - 0.08f, 880f) * 0.16f);
        Set(Fx.Hit, 0.4f, (t, k) => (Breath(0.35f) * 0.9f + Sin(t, Mathf.Lerp(190f, 60f, k))) * Mathf.Exp(-k * 6f) * 0.5f);
        Set(Fx.Bell, 1.2f, (t, k) => (Ding(t, 660f) + Ding(t, 667f)) * 0.2f);
        Set(Fx.Out, 1.3f, (t, k) => Breath(0.06f) * Mathf.Exp(-k * 3f) * 1.4f + Sin(t, Mathf.Lerp(220f, 90f, k)) * Mathf.Exp(-k * 5f) * 0.2f);
        Set(Fx.Win, 1.6f, Notes(0.12f, 0.13f, 587.3f, 740f, 880f, 1174.7f, 1480f, 1760f));
        Set(Fx.Gong, 2.2f, (t, k) => (Sin(t, 98f) * Mathf.Exp(-t * 1.6f) + 0.6f * Sin(t, 145f) * Mathf.Exp(-t * 2.4f) + 0.4f * Sin(t, 266f) * Mathf.Exp(-t * 4f)) * 0.35f);
        float clap = 0f;
        Set(Fx.Clap, 1.9f, (t, k) =>
        {
            if (r.NextDouble() < 0.0022) clap = 1f;
            clap *= 0.9965f;
            return N() * clap * Mathf.Sin(k * Mathf.PI) * 0.22f;
        });
        Set(Fx.Low, 0.5f, Notes(0.16f, 0.12f, 440f, 330f));
        Set(Fx.Curtain, 0.6f, (t, k) => Breath(0.05f) * Mathf.Sin(k * Mathf.PI) * 1.1f);

        const int beat = Rate * 3, seam = Rate / 4;
        var drops = new float[beat + seam];
        float drop = 0f;
        for (int i = 0; i < drops.Length; i++)
        {
            if (r.NextDouble() < 0.004) drop = 1f;
            drop *= 0.985f;
            drops[i] = Breath(0.25f) * 0.16f + N() * drop * 0.1f;
        }
        for (int i = 0; i < seam; i++) drops[i] = Mathf.Lerp(drops[beat + i], drops[i], i / (float)seam);
        rain.clip = AudioClip.Create("Rain", beat, 1, Rate, false);
        rain.clip.SetData(drops[..beat], 0);
        rain.volume = 0f;
    }

    /// One song goes out while the next comes in, and everything goes down in the interval.
    void Update()
    {
        float d = Time.unscaledDeltaTime;
        music.volume = Mathf.MoveTowards(music.volume, Options.Music * (low ? 0.35f : 1f), d * 0.9f);
        if (last.isPlaying)
        {
            last.volume = Mathf.MoveTowards(last.volume, 0f, d * 0.7f);
            if (last.volume <= 0f) last.Stop();
        }
        rain.volume = Mathf.MoveTowards(rain.volume, low ? wet * 0.3f : wet, d * 0.8f);
        if (rain.volume > 0f && !rain.isPlaying) rain.Play();
        else if (rain.volume <= 0f && rain.isPlaying) rain.Stop();
    }

    public static void Interval(bool on) => I.low = on;
    public static void Rain(bool on) => I.wet = on ? 1f : 0f;

    static AudioClip Make(string name, float seconds, Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = f(i / (float)Rate, i / (float)n) * Mathf.Min(1f, (n - i) / 200f);
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(Fx f, float volume = 1f, float pitch = 1f)
    {
        var s = I;
        var v = s.voices[s.voice = (s.voice + 1) % s.voices.Length];
        v.pitch = pitch;
        v.PlayOneShot(s.clips[(int)f], volume);
    }

    public static void Click() => Play(Fx.Click);
    public static void Hover() => Play(Fx.Hover);
    public static void Star() => Play(Fx.Moth);
    public static void Curtain() => Play(Fx.Curtain);
    public static void Clap() => Play(Fx.Clap);

    /// Fireflies caught in a row climb a pentatonic scale.
    static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16 };

    public static void For(Cue c, int streak)
    {
        switch (c)
        {
            case Cue.Tap: Play(Fx.Puff, 0.7f, UnityEngine.Random.Range(0.92f, 1.1f)); break;
            case Cue.Fly: Play(Fx.Fly, 1f, Mathf.Pow(2f, Scale[Mathf.Clamp(streak - 1, 0, Scale.Length - 1)] / 12f)); break;
            case Cue.Moth: Play(Fx.Moth); break;
            case Cue.Page: Play(Fx.Page); break;
            case Cue.Ember: Play(Fx.Ember); Play(Fx.Clap, 0.6f); break;
            case Cue.Hit: Play(Fx.Hit); break;
            case Cue.Bell: Play(Fx.Bell); break;
            case Cue.Low: Play(Fx.Low); break;
            case Cue.Out: Play(Fx.Out); break;
            case Cue.Finish: Play(Fx.Win); Play(Fx.Clap); break;
            case Cue.Act: Play(Fx.Gong); Play(Fx.Clap, 0.7f); break;
        }
    }

    public static void Music(string name)
    {
        var s = I;
        if (s.playing == name) return;
        s.playing = name;
        (s.last, s.music) = (s.music, s.last);
        s.music.clip = Resources.Load<AudioClip>("Music/" + name);
        s.music.volume = 0f;
        if (s.music.clip) s.music.Play();
    }

    public static void Refresh() => AudioListener.volume = Options.Sfx;
}
