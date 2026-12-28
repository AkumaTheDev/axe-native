using System.Collections.Generic;
using UnityEngine;

// 00's touch controls: walk with a stick that appears under the left thumb, look with the right, and a cluster in one
// column on the right: Y, X, B, A in a diamond, AIM beside it, FIRE in the corner. Every held button still looks when
// it is dragged. Same places and rules as engine/input/touch.ts and ui/layout/hud.view.ts, drawn larger and in glass.
[DefaultExecutionOrder(-50)]
public class Hud : MonoBehaviour
{
    public Texture2D art;
    public Player player;
    public Updater updater;
    [System.NonSerialized] public int wood;
    public Vector2 Stick { get; private set; }
    // how far the look moved, in screen points
    public Vector2 Look { get; private set; }
    public bool Aim => player.GunOut && (aimLatched || Held("aim"));
    public bool Any => down.Count > (down.Contains("update") ? 1 : 0);

    const float Split = .45f, TapTime = .4f, TapSlop = 16, Radius = 55;
    class Finger { public string verb; public Vector2 start, last; public float at; }
    class Button { public string verb; public Vector2 at; public float r; public int glyph; public float press; }
    readonly Dictionary<int, Finger> fingers = new Dictionary<int, Finger>();
    readonly HashSet<string> down = new HashSet<string>(), pressed = new HashSet<string>();
    int stickId = -1, lookId = -1;
    bool aimLatched;
    Vector2 origin, knob;
    float stickShown, hitShown;
    // from the bottom right corner, in 00's units
    readonly Button[] buttons =
    {
        new Button { verb = "Y", at = new Vector2(162, 210), r = 20, glyph = 11 },
        new Button { verb = "X", at = new Vector2(196, 176), r = 20, glyph = 10 },
        new Button { verb = "B", at = new Vector2(128, 176), r = 20, glyph = 9 },
        new Button { verb = "A", at = new Vector2(162, 142), r = 20, glyph = 8 },
        new Button { verb = "aim", at = new Vector2(250, 210), r = 20, glyph = -1 },
        new Button { verb = "fire", at = new Vector2(76, 76), r = 33, glyph = -2 },
    };
    GUIStyle small, big, mid;

    // 00 fits the pad to 520 units of height; a phone's thumbs want it a little larger
    float K => Screen.height / 455f;
    float Point => Screen.height / 400f;
    Vector2 At(Button b) => new Vector2(Screen.safeArea.xMax - b.at.x * K + 22 * K, Screen.safeArea.yMin + b.at.y * K - 8 * K);
    public bool Held(string v) => down.Contains(v);
    public bool Pressed(string v) => pressed.Contains(v);
    bool Shown(Button b) => player.GunOut || b.verb != "aim" && b.verb != "X";

    // the update button, top middle, only while there is something newer
    Rect Offer => updater.Label == "" ? new Rect() : new Rect(Screen.width / 2f - 120 * K, Screen.height - Screen.safeArea.yMax + 12 * K, 240 * K, 32 * K);

    string Under(Vector2 p)
    {
        // the nearest button whose reach covers the finger
        if (Offer.Contains(new Vector2(p.x, Screen.height - p.y))) return "update";
        string best = null;
        float score = 1;
        foreach (var b in buttons)
        {
            if (!Shown(b)) continue;
            float d = Vector2.Distance(p, At(b)) / (b.r * K * 1.28f);
            if (d < score) { score = d; best = b.verb; }
        }
        return best;
    }

    void Update()
    {
        pressed.Clear();
        Look = Vector2.zero;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began)
            {
                string verb = Under(t.position);
                if (verb != null && !down.Contains(verb)) { down.Add(verb); pressed.Add(verb); }
                else if (t.position.x < Screen.width * Split && stickId < 0) { verb = "walk"; stickId = t.fingerId; origin = knob = t.position; }
                else if (lookId < 0) { verb = "look"; lookId = t.fingerId; }
                else continue;
                fingers[t.fingerId] = new Finger { verb = verb, start = t.position, last = t.position, at = Time.unscaledTime };
            }
            if (!fingers.TryGetValue(t.fingerId, out var f)) continue;
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { Release(t.fingerId, f, t.position); continue; }
            if (f.verb == "walk")
            {
                Vector2 d = Vector2.ClampMagnitude((t.position - origin) / (Radius * Point), 1);
                Stick = d;
                knob = origin + d * (Radius * Point);
            }
            else Look += (t.position - f.last) / Point;
            f.last = t.position;
        }
        if (Pressed("update")) updater.Tap();
        if (Input.touchCount == 0 && fingers.Count > 0) { fingers.Clear(); down.Clear(); stickId = lookId = -1; Stick = Vector2.zero; }
        if (!player.GunOut || player.Down) aimLatched = false;
        foreach (var b in buttons) b.press = Mathf.MoveTowards(b.press, Held(b.verb) || b.verb == "aim" && Aim ? 1 : 0, Time.unscaledDeltaTime * 14);
        stickShown = Mathf.MoveTowards(stickShown, stickId >= 0 ? 1 : 0, Time.unscaledDeltaTime * 9);
        hitShown = player.marker.Landed ? .28f : Mathf.Max(0, hitShown - Time.unscaledDeltaTime);
    }

    void Release(int id, Finger f, Vector2 at)
    {
        fingers.Remove(id);
        if (f.verb == "walk") { stickId = -1; Stick = Vector2.zero; return; }
        if (f.verb == "look") { lookId = -1; return; }
        // a tap on AIM keeps it aimed until the next tap
        if (f.verb == "aim" && Vector2.Distance(at, f.start) <= TapSlop * Point) aimLatched = Time.unscaledTime - f.at <= TapTime && !aimLatched;
        down.Remove(f.verb);
    }

    static Rect Cell(int i) => new Rect(i % 4 * .25f, (3 - i / 4) * .25f, .25f, .25f);
    void Put(int cell, Vector2 c, float r, Color k)
    {
        if (k.a <= .003f) return;
        GUI.color = k;
        GUI.DrawTextureWithTexCoords(new Rect(c.x - r, Screen.height - c.y - r, r * 2, r * 2), art, Cell(cell));
        GUI.color = Color.white;
    }
    static Color White(float a) => new Color(1, 1, 1, a);
    static readonly Color Ink = new Color(.949f, .965f, .973f), Dim = new Color(.659f, .714f, .741f), Night = new Color(.031f, .047f, .067f);
    static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, a);

    void Text(Rect r, string s, GUIStyle g, Color k)
    {
        g.normal.textColor = Fade(Night, .55f * k.a);
        float o = Mathf.Max(1, Screen.height / 700f);
        GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), s, g);
        g.normal.textColor = k;
        GUI.Label(r, s, g);
    }

    static Texture2D dot;
    static void Bar(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), dot); GUI.color = Color.white; }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (!dot) dot = Texture2D.whiteTexture;
        if (small == null)
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Roboto", "sans-serif", "Arial" }, 32);
            small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            if (font) small.font = font;
            big = new GUIStyle(small);
            mid = new GUIStyle(small);
        }
        float k = K;
        small.fontSize = (int)(11 * k);
        mid.fontSize = (int)(15 * k);
        big.fontSize = (int)(38 * k);
        // the stick is drawn where the thumb came down
        if (stickShown > 0)
        {
            float a = Ik.Smooth(stickShown);
            Put(6, origin, Radius * Point * 1.12f, White(a));
            Put(7, knob, 21 * Point, White(a));
        }
        foreach (var b in buttons)
        {
            if (!Shown(b)) continue;
            Vector2 c = At(b);
            float p = Ik.Smooth(b.press), r = b.r * k * (1.1f - .07f * p);
            int idle = b.verb == "aim" ? 2 : b.verb == "fire" ? 4 : 0;
            Put(idle, c, r, White(1 - p * .999f));
            Put(idle + 1, c, r, White(p));
            if (b.glyph >= 0) Put(b.glyph, c, r, Color.Lerp(Ink, Night, p));
            if (b.verb == "fire") Put(player.GunOut ? 13 : 12, c, r * .66f, Fade(Night, .86f));
        }
        Rect o = Offer;
        if (o.width > 0)
        {
            Bar(o.x - k, o.y - k, o.width + 2 * k, o.height + 2 * k, Fade(Ink, .35f));
            Bar(o.x, o.y, o.width, o.height, Fade(Night, Held("update") ? .55f : .82f));
            Bar(o.x, o.yMax - 3 * k, o.width * Mathf.Clamp01(updater.Share), 3 * k, Ink);
            small.alignment = TextAnchor.MiddleCenter;
            Text(o, updater.Label, small, Ink);
            small.alignment = TextAnchor.LowerRight;
        }
        float right = Screen.safeArea.xMax - 26 * k;
        Rect Line(float up, float h) => new Rect(right - 220 * k, Screen.height - Screen.safeArea.yMin - (up + h) * k, 220 * k, h * k);
        // the jetpack's tank, only while some of it is gone
        float spent = player.body.flight.spent;
        if (spent > .004f && !player.Down)
        {
            Vector2 a = At(buttons[3]);
            float bw = 40 * k, bx = a.x - bw / 2, by = Screen.height - a.y + 25 * k;
            Bar(bx - k, by - k, bw + 2 * k, 5 * k, Fade(Night, .55f));
            Bar(bx, by, bw * (1 - spent), 3 * k, spent > .8f ? new Color(1, .42f, .2f) : Ink);
        }
        if (player.GunOut)
        {
            var g = player.body.sim;
            bool filling = g.reload > 0;
            Text(Line(289, 14), filling ? "RELOADING" : "MAGAZINE", small, Dim);
            Text(Line(247, 42), g.mag.ToString(), big, filling ? new Color(.435f, .49f, .518f) : Ink);
            Text(Line(232, 17), "/ " + GunSim.Mag, mid, Dim);
            if (filling)
            {
                Rect w = Line(228, 3);
                Bar(w.xMax - 74 * k, w.y, 74 * k, 2.4f * k, Fade(Night, .5f));
                Bar(w.xMax - 74 * k, w.y, 74 * k * g.ReloadShare, 2.4f * k, Ink);
            }
            if (!player.Down) Cross(g);
        }
        else
        {
            Text(Line(289, 14), "TREES", small, Dim);
            Text(Line(247, 42), wood.ToString(), big, Ink);
        }
    }

    // 00's honest crosshair: the brackets stand exactly as wide as the next ball may stray, with a mark when one lands
    void Cross(GunSim g)
    {
        float u = Mathf.Max(1, Mathf.Round(Screen.height / 430f)), x = Mathf.Round(Screen.width / 2f), y = Mathf.Round(Screen.height / 2f);
        float moving = player.GetComponent<CharacterController>().velocity.magnitude;
        float s = Mathf.Round(Mathf.Min(60, 6 + g.Spread(moving) * 700)) * u, arm = 6 * u, w = 1.5f * u;
        for (int pass = 0; pass < 2; pass++)
        {
            float o = pass == 0 ? u : 0;
            Color c = pass == 0 ? Fade(Night, .6f) : Ink;
            Bar(x - u - o, y - u - o, 2 * u + 2 * o, 2 * u + 2 * o, c);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sy in new[] { -1, 1 })
                {
                    float cx = x + sx * s, cy = y + sy * s;
                    Bar((sx > 0 ? cx : cx - arm) - o, cy - w / 2 - o, arm + 2 * o, w + 2 * o, c);
                    Bar(cx - w / 2 - o, (sy > 0 ? cy : cy - arm) - o, w + 2 * o, arm + 2 * o, c);
                }
        }
        if (hitShown <= 0) return;
        var keep = GUI.matrix;
        GUIUtility.RotateAroundPivot(45, new Vector2(x, y));
        for (int i = 0; i < 4; i++)
        {
            GUIUtility.RotateAroundPivot(90, new Vector2(x, y));
            Bar(x + 7 * u, y - u, 7 * u, 2 * u, Fade(Ink, hitShown / .28f));
        }
        GUI.matrix = keep;
    }
}
