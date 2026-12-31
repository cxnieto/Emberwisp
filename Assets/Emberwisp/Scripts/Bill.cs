using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class Bill
{
    public const int Tiny = 28, Small = 36, Mid = 46, Big = 64, Huge = 150;

    public static readonly Vector2 TL = new(0f, 1f), TR = Vector2.one, TC = new(0.5f, 1f), BL = Vector2.zero, BR = new(1f, 0f), BC = new(0.5f, 0f), C = new(0.5f, 0.5f);

    static readonly Dictionary<string, Sprite> sprites = new();
    static Font body, title;
    static Font Body => body ? body : body = Resources.Load<Font>("Fonts/Grenze-SemiBold");
    static Font Title => title ? title : title = Resources.Load<Font>("Fonts/GrenzeGotisch-SemiBold");

    public static Sprite Sprite(string name)
    {
        if (!sprites.TryGetValue(name, out var s) || !s) sprites[name] = s = Resources.Load<Sprite>("UI/" + name);
        return s;
    }

    public readonly RectTransform Root;

    public Bill(string name, int order)
    {
        if (!Object.FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Root = (RectTransform)go.transform;
    }

    static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    public RectTransform Group(Transform parent, string name)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    public Image Shade(Transform parent, float alpha)
    {
        var i = Icon(parent, "white", C, Vector2.zero);
        i.rectTransform.sizeDelta = Vector2.one * 5000f;
        i.color = new Color(Theme.Ink.r, Theme.Ink.g, Theme.Ink.b, alpha);
        return i;
    }

    public Image Box(Transform parent, string sprite, Vector2 anchor, float x, float y, float w, float h)
    {
        var go = new GameObject(sprite, typeof(RectTransform), typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = Sprite(sprite);
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        Place(go, parent, anchor, new Vector2(x, y), new Vector2(w, h));
        return img;
    }

    public Image Icon(Transform parent, string sprite, Vector2 anchor, Vector2 pos, float scale = 1f)
    {
        var go = new GameObject(sprite, typeof(RectTransform), typeof(Image));
        var img = go.GetComponent<Image>();
        img.sprite = Sprite(sprite);
        img.raycastTarget = false;
        Place(go, parent, anchor, pos, img.sprite ? img.sprite.rect.size * scale : Vector2.one * 64f);
        return img;
    }

    public Text Label(Transform parent, string text, int size, Vector2 anchor, float x, float y, Color color, TextAnchor align = TextAnchor.UpperLeft, float width = 900f, bool outline = false)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        Place(go, parent, anchor, new Vector2(x, y), new Vector2(width, size));
        var t = go.GetComponent<Text>();
        t.text = text;
        t.font = size >= Big ? Title : Body;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        if (!outline) return t;
        var o = go.AddComponent<Outline>();
        o.effectColor = Theme.Ink;
        o.effectDistance = new Vector2(3f, 3f);
        o.useGraphicAlpha = false;
        var s = go.AddComponent<Shadow>();
        s.effectColor = Theme.Ink;
        s.effectDistance = new Vector2(0f, -6f);
        return t;
    }

    public Text Lines(Transform parent, string text, int size, Vector2 anchor, float x, float y, float w, float h, Color color)
    {
        var t = Label(parent, text, size, anchor, x, y, color, TextAnchor.UpperLeft, w);
        t.rectTransform.sizeDelta = new Vector2(w, h);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.lineSpacing = 0.9f;
        return t;
    }

    public RectTransform Ribbon(Transform parent, string text, Vector2 anchor, float x, float y)
    {
        var probe = Label(parent, text, Big, anchor, 0f, 0f, Theme.Ivory);
        var box = Box(parent, "ribbon", anchor, x, y, probe.preferredWidth + 150f, 96f);
        probe.transform.SetParent(box.transform, false);
        probe.alignment = TextAnchor.MiddleCenter;
        var r = probe.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = C;
        r.anchoredPosition = new Vector2(0f, 8f);
        return box.rectTransform;
    }

    public Button Button(Transform parent, string text, Vector2 anchor, float x, float y, float w, float h, UnityAction action, int size = 42)
    {
        var img = Box(parent, "button", anchor, x, y, w, h);
        img.raycastTarget = true;
        img.name = text;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.SpriteSwap;
        var on = Sprite("button_on");
        b.spriteState = new SpriteState { highlightedSprite = on, selectedSprite = on, pressedSprite = on, disabledSprite = Sprite("button_off") };
        b.onClick.AddListener(Sound.Click);
        if (action != null) b.onClick.AddListener(action);
        img.gameObject.AddComponent<Press>().label = Label(img.transform, text, size, C, 0f, 5f, Theme.Ivory, TextAnchor.MiddleCenter, w);
        return b;
    }

    /// A playbill that works as a button, with a picture on top and its name below.
    public Button Tile(Transform parent, string name, Sprite picture, float x, float y, float w, float h, UnityAction action)
    {
        var img = Box(parent, "card", TL, x, y, w, h);
        img.raycastTarget = true;
        img.name = name;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.SpriteSwap;
        var on = Sprite("card_on");
        b.spriteState = new SpriteState { highlightedSprite = on, selectedSprite = on, pressedSprite = on };
        b.onClick.AddListener(Sound.Click);
        b.onClick.AddListener(action);
        img.gameObject.AddComponent<Press>().lift = 6f;
        var pic = Icon(img.transform, "white", TC, new Vector2(0f, -22f));
        pic.sprite = picture;
        pic.preserveAspect = true;
        pic.rectTransform.sizeDelta = new Vector2(w - 70f, h - 84f);
        Label(img.transform, name, 31, BC, 0f, 24f, Theme.Ink, TextAnchor.LowerCenter, w);
        return b;
    }

    public Button Hot(Image img, UnityAction action)
    {
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(Sound.Click);
        b.onClick.AddListener(action);
        img.gameObject.AddComponent<Press>().lift = 8f;
        return b;
    }

    public Text Wax(Transform parent)
    {
        Icon(parent, "wax", TR, new Vector2(-330f, -128f), 0.75f);
        return Label(parent, "", Mid, TR, -190f, -132f, Theme.Amber, TextAnchor.UpperLeft, 130f, true);
    }

    public static void Clear(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            t.GetChild(i).gameObject.SetActive(false);
            Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}

public class Press : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    public float lift;
    public Text label;
    public System.Action onLit;
    Vector2 home;
    bool lit, ready;

    void Start()
    {
        home = ((RectTransform)transform).anchoredPosition;
        ready = true;
    }

    void Lit(bool on)
    {
        if (on && !lit) { Sound.Hover(); onLit?.Invoke(); }
        lit = on;
    }

    void Update()
    {
        if (label) label.color = lit ? Theme.Ink : TryGetComponent(out Selectable s) && !s.interactable ? Theme.Grey : Theme.Ivory;
        if (ready && lift > 0f) ((RectTransform)transform).anchoredPosition = home + (lit ? Vector2.up * lift : Vector2.zero);
    }

    void OnDisable() => lit = false;
    public void OnSelect(BaseEventData e) => Lit(true);
    public void OnDeselect(BaseEventData e) => Lit(false);
    public void OnPointerEnter(PointerEventData e)
    {
        if (TryGetComponent(out Selectable s) && s.interactable) EventSystem.current.SetSelectedGameObject(gameObject);
    }
    public void OnPointerExit(PointerEventData e) { }
}
