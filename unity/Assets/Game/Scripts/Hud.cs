using System.Collections.Generic;
using UnityEngine;

// 00's touch controls, mark for mark: a stick that appears under the left thumb, look with the right, and one column on the
// right: Y, X, B, A in a diamond, AIM left of Y and the bomb right of it, FIRE in the corner. Every held button still looks
// when it is dragged. Places, sizes and rules are engine/input/touch.ts, ui/layout/hud.view.ts and ui/hud/*.view.ts.
[DefaultExecutionOrder(-50)]
public class Hud : MonoBehaviour
{
    public Player player;
    public Updater updater;
    public Shader marks;
    public Font medium, strong, mono;
    [System.NonSerialized] public int wood;
    public Vector2 Stick { get; private set; }
    // how far the look moved, in screen points
    public Vector2 Look { get; private set; }
    public bool Aim => player.GunOut && (aimLatched || Held("aim"));
    public bool Any => down.Count > (down.Contains("update") ? 1 : 0);

    const float Split = .45f, TapTime = .4f, TapSlop = 16, Radius = 55;
    class Finger { public string verb; public Vector2 start, last; public float at; }
    readonly Dictionary<int, Finger> fingers = new Dictionary<int, Finger>();
    readonly HashSet<string> down = new HashSet<string>(), pressed = new HashSet<string>();
    int stickId = -1, lookId = -1;
    bool aimLatched;
    Vector2 origin;
    float hitShown;

    // hud.view.ts, in its own units
    const float Face = 40, Fire = 60, Small = 36, Reach = 34, Margin = 22, Bezel = 24, Gap = 16, Inset = 10, StickSize = 120, HudMargin = 60, AmmoScale = .8f, AmmoW = 260, AmmoH = 96, ReadW = 300, ReadH = 84;
    const float Span = Face + Reach * 2, ClusterW = Inset * 2 + Small + Gap + Span + Gap + Small, ClusterH = Span;
    const float Dx = Inset + Small + Gap + Face / 2 + Reach, Dy = Span / 2 + 1;
    struct Cell { public string verb; public Vector2 at; public float r; }
    static readonly Cell[] cells =
    {
        new Cell { verb = "A", at = new Vector2(Dx, Dy + Reach), r = Face / 2 },
        new Cell { verb = "B", at = new Vector2(Dx + Reach, Dy), r = Face / 2 },
        new Cell { verb = "X", at = new Vector2(Dx - Reach, Dy), r = Face / 2 },
        new Cell { verb = "Y", at = new Vector2(Dx, Dy - Reach), r = Face / 2 },
        new Cell { verb = "aim", at = new Vector2(Inset + Small / 2, Dy - Reach), r = Small / 2 },
        new Cell { verb = "bomb", at = new Vector2(Dx + Face / 2 + Reach + Gap + Small / 2, Dy - Reach), r = Small / 2 },
    };

    // the screen in 00's points: a browser's points are 160 to the inch, the same as Android's
    struct Frame
    {
        public float w, h, css, left, right, top, bottom, k, hud, ui;
        public Vector2 cluster, fire;
        public Frame(float pw, float ph, float dpi, Rect safe)
        {
            css = dpi > 60 ? dpi / 160 : ph / 400;
            css = Mathf.Clamp(css, ph / 900, ph / 320);
            w = pw / css; h = ph / css;
            left = safe.xMin / css; right = (pw - safe.xMax) / css; bottom = safe.yMin / css; top = (ph - safe.yMax) / css;
            ui = Mathf.Clamp(h / 820, 1, 2.4f);
            float s = Mathf.Clamp(h / 820, 1 / Mathf.Min(css, 2), 2.4f);
            hud = s >= 1 ? 1 + (s - 1) * .3f : 1 + (s - 1) * .7f;
            float want = Mathf.Max(ui, h / 520), room = h - (HudMargin + 56 + Gap) * hud - AmmoH * hud * AmmoScale;
            k = Mathf.Max(.1f, Mathf.Min(want, room / (ClusterH + Gap + Fire + Margin + Bezel + Gap), w * .48f / ClusterW));
            float edge = w - (Margin + Bezel) * k - right;
            fire = new Vector2(edge - Fire * k, h - (Margin + Bezel) * k - Fire * k - bottom);
            cluster = new Vector2(edge - ClusterW * k, fire.y - Gap * k - ClusterH * k);
        }
    }
    static Frame Now => new Frame(Screen.width, Screen.height, Screen.dpi, Screen.safeArea);

    public bool Held(string v) => down.Contains(v);
    public bool Pressed(string v) => pressed.Contains(v);

    // the update button, top middle, only while there is something newer
    const float OfferW = 250, OfferH = 36;
    static Rect Offer(Frame f) => new Rect(f.w / 2 - OfferW / 2, f.top + 14, OfferW, OfferH);

    // the nearest mark whose reach covers the finger
    string Under(Vector2 p)
    {
        Frame f = Now;
        p = new Vector2(p.x, Screen.height - p.y) / f.css;
        if (updater.Label != "" && Offer(f).Contains(p)) return "update";
        if (new Rect(f.fire, Vector2.one * (Fire * f.k)).Contains(p)) return "fire";
        Vector2 q = (p - f.cluster) / f.k;
        string best = null;
        float near = float.MaxValue;
        foreach (var c in cells)
        {
            float d = Vector2.Distance(q, c.at);
            if (d < c.r + 10 && d < near) { near = d; best = c.verb; }
        }
        return best;
    }

    void Update()
    {
        pressed.Clear();
        Look = Vector2.zero;
        float point = Now.css;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began)
            {
                string verb = Under(t.position);
                if (verb != null && !down.Contains(verb)) { down.Add(verb); pressed.Add(verb); }
                else if (t.position.x < Screen.width * Split && stickId < 0) { verb = "walk"; stickId = t.fingerId; origin = t.position; }
                else if (lookId < 0) { verb = "look"; lookId = t.fingerId; }
                else continue;
                fingers[t.fingerId] = new Finger { verb = verb, start = t.position, last = t.position, at = Time.unscaledTime };
            }
            if (!fingers.TryGetValue(t.fingerId, out var f)) continue;
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { Release(t.fingerId, f, t.position); continue; }
            if (f.verb == "walk") Stick = Vector2.ClampMagnitude((t.position - origin) / (Radius * point), 1);
            else Look += (t.position - f.last) / point;
            f.last = t.position;
        }
        if (Pressed("update")) updater.Tap();
        if (Input.touchCount == 0 && fingers.Count > 0) { fingers.Clear(); down.Clear(); stickId = lookId = -1; Stick = Vector2.zero; }
        if (!player.GunOut || player.Down) aimLatched = false;
        hitShown = player.marker.Landed ? .28f : Mathf.Max(0, hitShown - Time.unscaledDeltaTime);
    }

    void Release(int id, Finger f, Vector2 at)
    {
        fingers.Remove(id);
        if (f.verb == "walk") { stickId = -1; Stick = Vector2.zero; return; }
        if (f.verb == "look") { lookId = -1; return; }
        // a tap on AIM keeps it aimed until the next tap
        if (f.verb == "aim" && Vector2.Distance(at, f.start) <= TapSlop * Now.css) aimLatched = Time.unscaledTime - f.at <= TapTime && !aimLatched;
        down.Remove(f.verb);
    }

    Marks m;
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        Paint(Now, stickId >= 0 ? new Vector2(origin.x, Screen.height - origin.y) : (Vector2?)null);
    }
    // for the check pictures: any size of screen, with some buttons held
    public void Paint(int w, int h, float dpi, string[] held, Vector2? thumb, Vector2 stick)
    {
        down.Clear();
        foreach (string v in held) down.Add(v);
        Stick = stick;
        Paint(new Frame(w, h, dpi, new Rect(0, 0, w, h)), thumb);
        down.Clear();
        Stick = Vector2.zero;
    }

    void Paint(Frame f, Vector2? thumb)
    {
        if (m == null) m = new Marks(new Material(marks), medium, strong, mono);
        bool srgb = GL.sRGBWrite;
        GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
        m.Begin(Mathf.RoundToInt(f.w * f.css), Mathf.RoundToInt(f.h * f.css));
        float c = f.css;
        Pad(f);
        if (thumb is Vector2 at) StickAt(at, f.ui * c);
        if (player.GunOut) Ammo(f, player.body.sim); else Trees(f);
        if (!player.Down) Tank(f);
        if (player.GunOut && !player.Down) Cross(f, player.body.sim);
        if (updater.Label != "") Update(f);
        m.End();
        GL.sRGBWrite = srgb;
    }

    // pad.view.ts: a mark is a ring or a disc in the ink itself, brighter and heavier while held, with nothing behind it
    void Pad(Frame f)
    {
        m.Pane(f.cluster.x * f.css, f.cluster.y * f.css, ClusterW, ClusterH, f.k * f.css);
        foreach (var c in cells)
        {
            bool held = Held(c.verb) || c.verb == "aim" && Aim;
            Color tone = held ? Marks.Ink : Marks.Dim;
            float w = held ? 2.4f : 1.5f, r = c.r, x = c.at.x, y = c.at.y;
            if (c.verb == "aim") { m.Ring(x, y, r * .78f, tone, w); m.Ring(x, y, r * .28f, tone, 1); }
            else if (c.verb == "bomb")
            {
                m.Ring(x, y, r * .78f, tone, w);
                m.Disc(x, y, r * .3f, tone);
                for (int i = 0; i < 4; i++)
                {
                    float a = Mathf.PI / 4 + i * Mathf.PI / 2, cos = Mathf.Cos(a) * r, sin = Mathf.Sin(a) * r;
                    m.Line(x + cos * .42f, y + sin * .42f, x + cos * .58f, y + sin * .58f, 1, tone);
                }
            }
            else
            {
                m.Ring(x, y, r * .82f, tone, w);
                m.Text(c.verb, x, y + .5f, 11, tone, held ? Marks.Face.Strong : Marks.Face.Medium, 0, 0, true);
            }
        }
        m.Pane(f.fire.x * f.css, f.fire.y * f.css, Fire, Fire, f.k * f.css);
        m.Disc(Fire / 2, Fire / 2, Fire * .42f, Held("fire") ? Marks.Ink : Marks.Dim);
    }

    // drawn where the thumb came down: a ring and a square nub
    void StickAt(Vector2 at, float k)
    {
        float r = StickSize * .42f, travel = r * .62f, nub = r * .28f, mid = StickSize / 2;
        m.Pane(at.x - mid * k, at.y - mid * k, StickSize, StickSize, k);
        m.Ring(mid, mid, r, Marks.Dim, 1.5f);
        m.Bar(mid + Stick.x * travel - nub, mid - Stick.y * travel - nub, nub * 2, nub * 2, Marks.Ink);
    }

    // the corner readout, over the pad
    void Corner(Frame f, string name, string number, string under, Color tone)
    {
        float k = f.hud * AmmoScale;
        m.Pane((f.cluster.x + ClusterW * f.k - AmmoW * k) * f.css, (f.cluster.y - AmmoH * k) * f.css, AmmoW, AmmoH, k * f.css, -16, -10, .22f);
        m.Label(name, AmmoW, 11, Marks.Soft, 1);
        m.Text(number, AmmoW, 63, 40, tone, Marks.Face.Mono, 0, 1);
        if (under != null) m.Text(under, AmmoW, 84, 13, Marks.Soft, Marks.Face.Mono, 0, 1);
    }
    void Ammo(Frame f, GunSim g) => Corner(f, g.reload > 0 ? "Reloading" : "Magazine", g.mag.ToString(), "/ " + GunSim.Mag, g.reload > 0 ? Marks.Faint : Marks.Ink);
    void Trees(Frame f) => Corner(f, "Trees", wood.ToString(), null, Marks.Ink);

    // flight.view.ts: the jetpack's tank, only while he flies or some of it is gone
    void Tank(Frame f)
    {
        var fly = player.body.flight;
        float fuel = Mathf.Clamp01(1 - fly.spent);
        bool flying = fly.thrust;
        if (!flying && fuel > .996f) return;
        bool low = fuel <= .1f;
        Color tone = flying || low ? Marks.Ink : Marks.Faint;
        m.Pane((f.left + HudMargin * f.hud) * f.css, (f.h - f.bottom - (HudMargin + ReadH + 8 + ReadH) * f.hud) * f.css, ReadW, ReadH, f.hud * f.css, 16, -10, .22f);
        m.Label(low ? "Thrust — low" : flying ? "Thrust" : "Refuelling", 0, 11, Marks.Soft);
        m.Meter(0, 27, ReadW, 14, fuel, 10, tone);
        m.Text(Mathf.RoundToInt(fuel * 100) + "%", 0, 67, 22, tone, Marks.Face.MonoStrong);
    }

    // in the way 00 draws a row that is waiting for you: a dark rail and a thin line round it
    void Update(Frame f)
    {
        Rect o = Offer(f);
        bool held = Held("update");
        m.Pane(o.x * f.css, o.y * f.css, o.width, o.height, f.css);
        m.Bar(0, 0, OfferW, OfferH, Marks.Fade(Marks.Rail, held ? .95f : .82f));
        m.Bar(0, OfferH - 3, OfferW * Mathf.Clamp01(updater.Share), 3, Marks.Ink);
        float t = held ? 2 : 1;
        m.Bar(0, 0, OfferW, t, Marks.Ink); m.Bar(0, OfferH - t, OfferW, t, Marks.Ink); m.Bar(0, t, t, OfferH - 2 * t, Marks.Ink); m.Bar(OfferW - t, t, t, OfferH - 2 * t, Marks.Ink);
        // long messages are set smaller
        float size = Mathf.Min(11, 11 * 23f / updater.Label.Length);
        m.Text(updater.Label, OfferW / 2, OfferH / 2, size, Marks.Ink, Marks.Face.Strong, .16f, 0, true);
    }

    // crosshair.view.ts: the brackets stand exactly as wide as the next ball may stray, with a mark when one lands
    void Cross(Frame f, GunSim g)
    {
        float k = Mathf.Max(1, Mathf.Round(f.hud * f.css)), cx = Mathf.Round(f.w * f.css / 2), cy = Mathf.Round(f.h * f.css / 2);
        m.Pane(cx, cy, 1, 1, k);
        float s = Mathf.Min(60, Mathf.Round((6 + g.Spread(player.body.flight.across.magnitude) * 700) / 2) * 2);
        for (int pass = 0; pass < 2; pass++)
        {
            float p = pass == 0 ? 1 : 0, t = 1 + 2 * p, arm = 5 + p;
            Color c = pass == 0 ? Marks.Fade(Marks.Night, .6f) : Marks.Ink;
            m.Bar(-1 - p, -1 - p, 2 + 2 * p, 2 + 2 * p, c);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sy in new[] { -1, 1 })
                {
                    float x = sx * s, y = sy * s;
                    m.Bar(sx > 0 ? x - p : x - arm, y - t / 2, arm + p, t, c);
                    m.Bar(x - t / 2, sy > 0 ? y - p : y - arm, t, arm + p, c);
                    if (hitShown > 0) m.Line(sx * (7 - p), sy * (7 - p), sx * (14 + p), sy * (14 + p), 2 + 2 * p, Marks.Fade(c, hitShown / .28f));
                }
        }
        m.Flat();
    }
}
