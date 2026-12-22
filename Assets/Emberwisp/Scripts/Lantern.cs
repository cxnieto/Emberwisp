using UnityEngine;

public class Lantern : MonoBehaviour
{
    SpriteRenderer paper, flame, front, trim, ink, tassel, tasselTrim, glow, rod;
    float swing, swingV, kick, shine;
    Color tint;

    public static SpriteRenderer Part(Transform parent, string sprite, int order, Material mat)
    {
        var r = new GameObject(sprite).AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.sharedMaterial = mat;
        r.sprite = Theme.Art(sprite);
        r.sortingOrder = order;
        return r;
    }

    public void Init(Material mat)
    {
        rod = Part(transform, "white", -4, mat);
        rod.color = new Color(Theme.Ink.r, Theme.Ink.g, Theme.Ink.b, 0.45f);
        glow = Part(transform, "glow", -5, mat);
        tasselTrim = Part(transform, "tassel1_trim", 10, mat);
        tassel = Part(transform, "tassel1_ink", 11, mat);
        paper = Part(transform, "lamp0_paper", 12, mat);
        flame = Part(transform, "flame", 13, mat);
        front = Part(transform, "lamp0_paper", 14, mat);
        trim = Part(transform, "lamp0_trim", 15, mat);
        ink = Part(transform, "lamp0_ink", 16, mat);
        tassel.transform.localPosition = tasselTrim.transform.localPosition = new Vector3(0f, -0.88f, 0f);
        flame.transform.localPosition = new Vector3(0f, -0.35f, 0f);
    }

    public void Dress(int lamp, int color, int deco)
    {
        tint = Theme.Paper(lamp, color);
        paper.sprite = front.sprite = Theme.Art($"lamp{lamp}_paper");
        trim.sprite = Theme.Art($"lamp{lamp}_trim");
        ink.sprite = Theme.Art($"lamp{lamp}_ink");
        trim.color = tasselTrim.color = Theme.Trim(lamp, color);
        tassel.enabled = tasselTrim.enabled = deco > 0;
        if (deco == 0) return;
        tassel.sprite = Theme.Art($"tassel{deco}_ink");
        tasselTrim.sprite = Theme.Art($"tassel{deco}_trim");
    }

    public void Kick(float v) => kick = v;
    public void Shine() => shine = 1f;

    public void Frame(Vector2 at, float vy, float light, float scale, float dt, bool gliding, bool hidden, bool rodOn)
    {
        transform.position = at;
        swingV += (-swing * 60f - swingV * 5f + vy * 9f) * dt;
        swing += swingV * dt;
        kick = Mathf.MoveTowards(kick, 0f, dt * 5f);
        shine = Mathf.MoveTowards(shine, 0f, dt * 3f);
        float flat = kick * 0.16f + (gliding ? 0.06f : 0f);
        transform.localScale = new Vector3(1f + flat, 1f - flat, 1f) * (0.5f * scale);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(swing * 0.6f, -16f, 16f));
        float flick = 1f + 0.07f * Mathf.Sin(Time.time * 17f) + 0.05f * Mathf.Sin(Time.time * 29f);
        flame.transform.localScale = new Vector3(0.75f, 0.8f, 1f) * (Mathf.Lerp(0.35f, 1f, light) * flick);
        flame.enabled = light > 0f;
        float lit = Mathf.Lerp(0.3f, 1f, light);
        var c = Color.Lerp(Color.Lerp(Theme.Ink, tint, 0.45f), Color.Lerp(tint, Color.white, shine * 0.6f), lit);
        paper.color = c;
        front.color = new Color(c.r, c.g, c.b, 0.3f);
        glow.color = new Color(1f, 0.82f, 0.45f, 0.55f * light + shine * 0.3f);
        glow.transform.localScale = Vector3.one * (5.5f * flick * Mathf.Lerp(0.5f, 1f, light));
        rod.enabled = rodOn;
        rod.transform.rotation = Quaternion.identity;
        rod.transform.localScale = new Vector3(0.6f, 190f, 1f);
        rod.transform.localPosition = new Vector3(0f, -6.7f, 0f);
        foreach (var r in new[] { paper, front, trim, ink, tassel, tasselTrim })
        {
            var k = r.color;
            k.a = r == front ? 0.3f : 1f;
            if (hidden) k.a *= Mathf.Sin(Time.time * 32f) > 0f ? 1f : 0.35f;
            r.color = k;
        }
    }
}
