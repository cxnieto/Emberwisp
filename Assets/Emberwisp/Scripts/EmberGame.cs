using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class EmberGame : MonoBehaviour
{
    public enum State { Title, Playing, Dead }
    const string BestKey = "Emberwisp.Best";

    public float gateSpacing = 5.4f;
    public float ceiling = 5.6f, floor = -3.85f;

    public State Current { get; private set; }
    public int Score { get; private set; }

    readonly List<Gate> gates = new();
    readonly List<Parallax> layers = new();
    Transform world;
    Wisp wisp;
    Camera cam;
    float speed, distanceToNext, deadTime, shake;
    int best;
    Vector3 camHome;

    Font font;
    Text scoreText, hintText, resultText;
    RawImage logo;
    GameObject resultPanel;
    Image flash;

    void Start()
    {
        cam = Camera.main;
        camHome = cam.transform.position;
        best = PlayerPrefs.GetInt(BestKey, 0);
        font = Resources.Load<Font>("Fonts/Fredoka-SemiBold");
        world = new GameObject("World").transform;
        BuildBackdrop();
        wisp = Wisp.Create(world);
        BuildUi();
        ToTitle();
    }

    void BuildBackdrop()
    {
        float h = cam.orthographicSize * 2f, w = h * 1920f / 1080f;
        var sky = Art.Place("Sky", world, Art.Get("sky", 1080f / h), new Vector3(0f, 0f, 0f), -20);
        sky.transform.localScale = Vector3.one * Mathf.Max(1f, cam.aspect / (16f / 9f));
        float bottom = -cam.orthographicSize;
        layers.Add(Parallax.Create("mountains", world, bottom + 1.2f, w, -15, 0.05f));
        layers.Add(Parallax.Create("hills", world, bottom + 0.7f, w, -14, 0.12f));
        layers.Add(Parallax.Create("roofs", world, bottom + 0.6f, w, -12, 0.3f));
        layers.Add(Parallax.Create("grass", world, bottom - 0.4f, w, 20, 1f));
    }

    void BuildUi()
    {
        var canvas = new GameObject("Ui", typeof(Canvas), typeof(CanvasScaler));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var root = (RectTransform)canvas.transform;

        flash = new GameObject("Flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        Stretch(flash.rectTransform, root);
        flash.color = new Color(1f, 0.95f, 0.85f, 0f);
        flash.raycastTarget = false;

        logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        logo.rectTransform.SetParent(root, false);
        logo.rectTransform.anchoredPosition = new Vector2(0f, 260f);
        logo.rectTransform.sizeDelta = new Vector2(1000f, 273f);
        logo.texture = Resources.Load<Texture2D>("Art/logo");
        logo.raycastTarget = false;

        scoreText = Label(root, new Vector2(0.5f, 1f), new Vector2(0f, -70f), 120);
        hintText = Label(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), 44);

        resultPanel = new GameObject("Result", typeof(RectTransform), typeof(Image));
        var panelRect = (RectTransform)resultPanel.transform;
        panelRect.SetParent(root, false);
        panelRect.sizeDelta = new Vector2(620f, 380f);
        var panelImage = resultPanel.GetComponent<Image>();
        panelImage.sprite = Art.Get("button", 100f);
        panelImage.type = Image.Type.Sliced;
        panelImage.color = new Color(0.12f, 0.09f, 0.2f, 0.9f);
        resultText = Label(panelRect, new Vector2(0.5f, 0.5f), Vector2.zero, 52);
        resultText.lineSpacing = 1.1f;
    }

    static void Stretch(RectTransform rect, Transform parent)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    Text Label(RectTransform parent, Vector2 anchor, Vector2 position, int size)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, anchor.y);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(1400f, size * 4f);
        var text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 0.95f, 0.86f);
        text.raycastTarget = false;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        var shadow = go.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.1f, 0.06f, 0.15f, 0.8f);
        shadow.effectDistance = new Vector2(0f, -5f);
        return text;
    }

    void ToTitle()
    {
        Current = State.Title;
        ClearGates();
        wisp.Revive();
        wisp.transform.localPosition = new Vector3(-3.5f, 0.5f, 0f);
        speed = Difficulty.Speed(0);
        logo.enabled = true;
        resultPanel.SetActive(false);
        scoreText.text = "";
        hintText.text = best > 0 ? $"Best {best}\nTap, click or Space to rise" : "Tap, click or Space to rise";
    }

    void StartRun()
    {
        Current = State.Playing;
        Score = 0;
        speed = Difficulty.Speed(0);
        distanceToNext = 2f;
        logo.enabled = false;
        hintText.text = "";
        scoreText.text = "0";
        wisp.Flap();
    }

    void ClearGates()
    {
        foreach (Gate g in gates) Destroy(g.gameObject);
        gates.Clear();
    }

    bool Pressed()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        var t = Touchscreen.current;
        var g = Gamepad.current;
        return (k != null && (k.spaceKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame))
            || (m != null && m.leftButton.wasPressedThisFrame)
            || (t != null && t.primaryTouch.press.wasPressedThisFrame)
            || (g != null && g.buttonSouth.wasPressedThisFrame);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool pressed = Pressed();

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (Current == State.Title) Quit();
            else ToTitle();
            return;
        }

        switch (Current)
        {
            case State.Title:
                wisp.Idle(dt);
                Scroll(speed * 0.5f * dt);
                hintText.color = new Color(1f, 0.95f, 0.86f, 0.6f + Mathf.Sin(Time.time * 3f) * 0.4f);
                if (pressed) StartRun();
                break;

            case State.Playing:
                if (pressed) wisp.Flap();
                wisp.Step(dt);
                Scroll(speed * dt);
                MoveGates(speed * dt);
                CheckWisp();
                break;

            case State.Dead:
                deadTime += dt;
                if (wisp.transform.localPosition.y > floor - 1f) wisp.Step(dt);
                if (deadTime > 0.7f && !resultPanel.activeSelf) ShowResult();
                if (deadTime > 1f && pressed) { ToTitle(); StartRun(); }
                break;
        }

        flash.color = new Color(1f, 0.95f, 0.85f, Mathf.MoveTowards(flash.color.a, 0f, dt * 2.5f));
        shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
        cam.transform.position = camHome + (Vector3)(Random.insideUnitCircle * shake * 0.35f);
    }

    void Scroll(float d)
    {
        foreach (Parallax layer in layers) layer.Scroll(d);
    }

    void MoveGates(float d)
    {
        distanceToNext -= d;
        if (distanceToNext <= 0f)
        {
            distanceToNext += gateSpacing;
            float gap = Difficulty.Gap(Score);
            float center = Random.Range(floor + gap * 0.5f + 0.6f, ceiling - 1.6f - gap * 0.5f);
            float x = cam.orthographicSize * cam.aspect + 1.5f;
            gates.Add(Gate.Create(world, x, center, gap, Random.value < 0.45f));
        }

        float wispX = wisp.transform.position.x;
        for (int i = gates.Count - 1; i >= 0; i--)
        {
            Gate g = gates[i];
            g.transform.position += Vector3.left * d;
            if (!g.Passed && g.transform.position.x < wispX)
            {
                g.Passed = true;
                AddScore(1);
                Sfx.Pass();
            }

            if (g.Firefly != null && Vector2.Distance(g.Firefly.position, wisp.transform.position) < 0.6f)
            {
                Destroy(g.Firefly.gameObject);
                AddScore(1);
                Sfx.Chime();
            }

            if (g.transform.position.x < -cam.orthographicSize * cam.aspect - 2f)
            {
                Destroy(g.gameObject);
                gates.RemoveAt(i);
            }
        }
    }

    void AddScore(int amount)
    {
        Score += amount;
        speed = Difficulty.Speed(Score);
        scoreText.text = Score.ToString();
        scoreText.transform.localScale = Vector3.one * 1.25f;
    }

    void LateUpdate()
    {
        scoreText.transform.localScale = Vector3.Lerp(scoreText.transform.localScale, Vector3.one, Time.deltaTime * 10f);
    }

    void CheckWisp()
    {
        float y = wisp.transform.localPosition.y;
        if (y < floor || y > ceiling || wisp.Hits()) Die();
    }

    void Die()
    {
        Current = State.Dead;
        deadTime = 0f;
        shake = 1f;
        flash.color = new Color(1f, 0.95f, 0.85f, 0.7f);
        wisp.Die();
    }

    void ShowResult()
    {
        bool record = Score > best;
        if (record)
        {
            best = Score;
            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.Save();
        }

        resultPanel.SetActive(true);
        resultText.text = $"Score  {Score}\nBest  {best}\n{(record ? "<color=#FFB54A>New best!</color>" : "")}\n<size=34>Tap to fly again · Esc for title</size>";
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
