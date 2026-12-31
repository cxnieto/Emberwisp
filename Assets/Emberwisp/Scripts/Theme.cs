using System.Collections.Generic;
using UnityEngine;

public static class Theme
{
    public static readonly Color Ink = Hex("130D12"), Ivory = Hex("F6E3BE"), Red = Hex("C23B2C"), Amber = Hex("FFC850"), Brown = Hex("7A4B32"), Grey = Hex("8A736A"), Rim = Hex("EC5434"), Flame = Hex("FF9A2E"), Warm = Hex("FFD678");

    public static readonly (Color centre, Color edge, Color lamp)[] Acts =
    {
        (Hex("FFC460"), Hex("C45430"), Hex("FFCC73")),
        (Hex("CED68C"), Hex("5C6E4A"), Hex("FFE59A")),
        (Hex("AAD6D6"), Hex("3A6884"), Hex("FFE2A8")),
        (Hex("DECEE2"), Hex("685C8A"), Hex("FFDCB0")),
        (Hex("B0BCDC"), Hex("3E3A68"), Hex("FFD9A0")),
    };

    public static readonly string[] Songs = { "festival", "forest", "river", "mountain", "storm" };

    static readonly Dictionary<string, Sprite> art = new();

    public static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.magenta;

    public static Color Paper(int lamp, int paper) => Hex(Catalog.Lamps[lamp].papers[paper]);

    public static Color Trim(int lamp, int paper) => Color.Lerp(Paper(lamp, paper), new Color(1f, 0.95f, 0.75f), 0.7f);

    public static Sprite Art(string name)
    {
        if (!art.TryGetValue(name, out var s) || !s) art[name] = s = Resources.Load<Sprite>("Art/" + name);
        return s;
    }

    public static Color Layer(int act, int layer)
    {
        var (c, e, _) = Acts[act];
        float t = layer == 0 ? 0.24f : layer == 1 ? 0.42f : 0.62f;
        var tone = Color.Lerp(Color.Lerp(c, e, 0.55f), Ink, Options.Contrast ? t * 0.5f : t);
        // the mountain is painted darker, so that its snow can be the lightest thing on it
        return act == 3 ? new Color(Mathf.Min(1f, tone.r * 1.9f), Mathf.Min(1f, tone.g * 1.9f), Mathf.Min(1f, tone.b * 1.9f)) : tone;
    }
}
