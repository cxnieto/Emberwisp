using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source;
    static AudioClip flap, chime, pass, hit;

    static void Ensure()
    {
        if (source) return;
        var go = new GameObject("Sfx");
        Object.DontDestroyOnLoad(go);
        source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        var rng = new System.Random(4);
        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        flap = Make("flap", 0.16f, (t, k) =>
        {
            float env = Mathf.Sin(k * Mathf.PI) * (1f - k);
            return Noise() * env * 0.35f + Mathf.Sin(t * Mathf.PI * 2f * Mathf.Lerp(380f, 220f, k)) * env * 0.15f;
        });
        chime = Make("chime", 0.45f, (t, k) =>
        {
            float env = Mathf.Exp(-k * 6f);
            float f = k < 0.25f ? 1318.5f : 1760f;
            return (Mathf.Sin(t * Mathf.PI * 2f * f) + 0.3f * Mathf.Sin(t * Mathf.PI * 4f * f)) * env * 0.22f;
        });
        pass = Make("pass", 0.12f, (t, k) => Mathf.Sin(t * Mathf.PI * 2f * 880f) * Mathf.Exp(-k * 8f) * 0.12f);
        hit = Make("hit", 0.5f, (t, k) =>
        {
            float env = Mathf.Exp(-k * 7f);
            return (Mathf.Sin(t * Mathf.PI * 2f * Mathf.Lerp(140f, 45f, k)) * 0.7f + Noise() * 0.35f * Mathf.Exp(-k * 18f)) * env * 0.6f;
        });
    }

    static AudioClip Make(string name, float seconds, System.Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = f(i / (float)Rate, i / (float)n);
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip, float pitchJitter = 0f)
    {
        Ensure();
        source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        source.PlayOneShot(clip);
    }

    public static void Flap() { Ensure(); Play(flap, 0.08f); }
    public static void Chime() { Ensure(); Play(chime); }
    public static void Pass() { Ensure(); Play(pass, 0.04f); }
    public static void Hit() { Ensure(); Play(hit); }
}
