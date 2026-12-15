using UnityEngine;

public class Gate : MonoBehaviour
{
    const float PoleWidth = 1f;

    public bool Passed { get; set; }
    public Transform Firefly { get; private set; }
    public float GapCenter { get; private set; }

    public static Gate Create(Transform parent, float x, float gapCenter, float gap, bool firefly)
    {
        var go = new GameObject("Gate");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, 0f, 0f);
        var gate = go.AddComponent<Gate>();
        gate.GapCenter = gapCenter;

        float top = gapCenter + gap * 0.5f, bottom = gapCenter - gap * 0.5f;
        gate.Pole("Top", top, 7f);
        gate.Pole("Bottom", -6f, bottom);

        Sprite cap = Art.Get("cap", 128f);
        Art.Place("CapTop", go.transform, cap, new Vector3(0f, top + 0.35f, 0f), 6).transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
        Art.Place("CapBottom", go.transform, cap, new Vector3(0f, bottom - 0.35f, 0f), 6);

        if (firefly)
        {
            var fly = Art.Place("Firefly", go.transform, Art.Get("soft", 96f), new Vector3(0.9f, gapCenter, 0f), 8);
            fly.color = new Color(1f, 0.92f, 0.5f);
            gate.Firefly = fly.transform;
        }
        return gate;
    }

    void Pole(string name, float from, float to)
    {
        var r = Art.Place(name, transform, Art.Get("pole", 128f), new Vector3(0f, (from + to) * 0.5f, 0f), 5);
        r.drawMode = SpriteDrawMode.Tiled;
        r.size = new Vector2(PoleWidth, to - from);
        var box = r.gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(PoleWidth * 0.72f, to - from);
    }

    void Update()
    {
        if (Firefly == null) return;
        float t = Time.time * 3f + transform.position.x;
        Firefly.localPosition = new Vector3(0.9f + Mathf.Sin(t * 0.7f) * 0.15f, GapCenter + Mathf.Sin(t) * 0.25f, 0f);
        Firefly.localScale = Vector3.one * (1.05f + Mathf.Sin(t * 2.3f) * 0.15f);
    }

}
