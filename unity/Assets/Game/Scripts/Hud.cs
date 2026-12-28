using UnityEngine;

// Touch controls: left half moves, right half turns the camera, round button swings the axe.
[DefaultExecutionOrder(-50)]
public class Hud : MonoBehaviour
{
    public int wood;
    public Vector2 Stick { get; private set; }
    public Vector2 Look { get; private set; }
    public bool Chop { get; private set; }
    int stickId = -1, lookId = -1;
    Vector2 origin, knob;
    Texture2D disc, ring;
    GUIStyle text;
    float U => Screen.height / 100f;
    Vector2 Button => new Vector2(Screen.safeArea.xMax - 20 * U, Screen.safeArea.yMin + 22 * U);

    void Awake() { disc = Circle(0); ring = Circle(.86f); }

    static Texture2D Circle(float hole)
    {
        const int n = 128;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f;
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - r) * 40) * Mathf.Clamp01((r - hole) * 40 + (hole > 0 ? 0 : 1))));
            }
        t.Apply();
        return t;
    }

    void Update()
    {
        Look = Vector2.zero;
        Chop = false;
        bool stickHeld = false, lookHeld = false;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began)
            {
                if (Vector2.Distance(t.position, Button) < 13 * U) { Chop = true; continue; }
                if (t.position.x < Screen.width * .45f && stickId < 0) { stickId = t.fingerId; origin = t.position; }
                else if (lookId < 0) lookId = t.fingerId;
            }
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
            if (t.fingerId == stickId)
            {
                stickHeld = true;
                Vector2 d = Vector2.ClampMagnitude((t.position - origin) / (13 * U), 1);
                Stick = d;
                knob = origin + d * 13 * U;
            }
            else if (t.fingerId == lookId) { lookHeld = true; Look = t.deltaPosition * (1080f / Screen.height); }
        }
        if (!stickHeld) { stickId = -1; Stick = Vector2.zero; }
        if (!lookHeld) lookId = -1;
    }

    void Draw(Texture t, Vector2 c, float r, Color k)
    {
        GUI.color = k;
        GUI.DrawTexture(new Rect(c.x - r, Screen.height - c.y - r, r * 2, r * 2), t);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (text == null) text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        Vector2 rest = new Vector2(Screen.safeArea.xMin + 24 * U, Screen.safeArea.yMin + 24 * U);
        bool on = stickId >= 0;
        Draw(ring, on ? origin : rest, 13 * U, new Color(1, 1, 1, on ? .5f : .28f));
        Draw(disc, on ? knob : rest, 5.5f * U, new Color(1, 1, 1, on ? .55f : .25f));
        Draw(disc, Button, 11 * U, new Color(.08f, .06f, .04f, .45f));
        Draw(ring, Button, 11 * U, new Color(1, .85f, .55f, .8f));
        text.fontSize = (int)(4.6f * U);
        GUI.Label(new Rect(Button.x - 11 * U, Screen.height - Button.y - 11 * U, 22 * U, 22 * U), "CHOP", text);
        GUI.Label(new Rect(Screen.width / 2f - 30 * U, Screen.height - Screen.safeArea.yMax + 3 * U, 60 * U, 8 * U), "Trees chopped: " + wood, text);
    }
}
