using System.Collections.Generic;
using UnityEngine;

// Axe's own buttons (its src/styles/app.css, index.html and main.js): the cross jumps, the square strikes and shoots, the circle reloads, the
// triangle gets on and off what stands there, each in Axe's place, size and colour; and its weapon button, a tap on which takes the next one.
public partial class Hud
{
    public Shader keyShader;
    public Texture2D keyGlow;

    // in css px at Axe's --ui-scale 1, from the bottom right corner inside the edges (12 px at least): its four "right" and "bottom", to the middle
    const float KeyR = 22, SmallR = 18;
    struct Cell { public string verb; public int shape; public Vector2 at; public float r; public Color neon; }
    static readonly Cell[] cells =
    {
        new Cell { verb = "cross", shape = 0, at = new Vector2(-72, -60), r = KeyR, neon = Neon(0, 180, 255) },
        new Cell { verb = "triangle", shape = 1, at = new Vector2(-72, -156), r = KeyR, neon = Neon(0, 228, 135) },
        new Cell { verb = "square", shape = 2, at = new Vector2(-116, -108), r = KeyR, neon = Neon(247, 131, 201) },
        new Cell { verb = "circle", shape = 3, at = new Vector2(-28, -108), r = KeyR, neon = Neon(255, 55, 55) },
        // the two of this game that Axe does not have, over the four
        new Cell { verb = "aim", shape = -1, at = new Vector2(-124, -170), r = SmallR },
        new Cell { verb = "bomb", shape = -1, at = new Vector2(-20, -170), r = SmallR },
    };
    static Color Neon(float r, float g, float b) => new Color(r / 255, g / 255, b / 255);
    // Axe's third button of the row at the bottom, right of the middle
    static Vector2 Arms(Frame f) => new Vector2(f.w / 2 + 54 * f.pad, f.h - f.bottom - 14 - KeyR * f.pad);

    // a css transition: from where it was, "ease", and shorter when it turns back half way
    class Change { public float from, to, at, takes; }
    readonly Dictionary<string, Change> changes = new Dictionary<string, Change>();
    bool settled;
    float Along(string what, bool on, float takes)
    {
        if (settled) return on ? 1 : 0;
        if (!changes.TryGetValue(what, out var c)) changes[what] = c = new Change { takes = 1 };
        float now = Time.unscaledTime, v = Mathf.Lerp(c.from, c.to, Ease((now - c.at) / c.takes)), to = on ? 1 : 0;
        if (c.to != to) { c.from = v; c.to = to; c.at = now; c.takes = Mathf.Max(.001f, takes * Mathf.Abs(to - v)); }
        return v;
    }
    // cubic-bezier(.25, .1, .25, 1)
    static float Ease(float x) => Bezier(x, .25f, .1f, .25f, 1);
    static float Bezier(float x, float x1, float y1, float x2, float y2)
    {
        if (x <= 0) return 0;
        if (x >= 1) return 1;
        float lo = 0, hi = 1, t = x;
        float At(float a, float b) => 3 * (1 - t) * (1 - t) * t * a + 3 * (1 - t) * t * t * b + t * t * t;
        for (int i = 0; i < 16; i++) { if (At(x1, x2) < x) lo = t; else hi = t; t = (lo + hi) / 2; }
        return At(y1, y2);
    }

    // Axe's charge: a pink glow round the square, 6 css px wide at first, 22 when full, and then beating between 18 and 28 three times a second
    float Glow()
    {
        var b = player.boom;
        if (!b || !player.body.spark || b.phase != Boomerang.Phase.Draws) return 0;
        return b.Full ? 23 + Mathf.Sin((settled ? 0 : Time.unscaledTime) * 6 * Mathf.PI) * 5 : 6 + b.Charged * 16;
    }

    void Pad(Frame f)
    {
        m.Pane(f.corner.x * f.css, f.corner.y * f.css, 1, 1, f.pad * f.css);
        var g = player.body.sim;
        // its circle asks for a reload; one second there and back, "ease-in-out" each way
        bool empty = player.GunOut && g.mag <= 0 && g.reload <= 0;
        float beat = Mathf.PingPong(settled ? .5f : Time.unscaledTime * 2, 1);
        foreach (var c in cells)
        {
            bool held = Held(c.verb) || c.verb == "aim" && Aim;
            if (c.shape >= 0) { m.charge = c.shape == 2 ? Glow() : 0; m.Key(c.shape, c.at.x, c.at.y, c.neon, Along(c.verb, held, .18f), held, c.shape == 3 && empty ? 1 + Bezier(beat, .42f, 0, .58f, 1) : 0); continue; }
            Color tone = held ? Marks.Ink : Marks.Dim;
            float w = held ? 2.4f : 1.5f, r = c.r, x = c.at.x, y = c.at.y;
            m.Ring(x, y, r * .78f, tone, w);
            if (c.verb == "aim") { m.Ring(x, y, r * .28f, tone, 1); continue; }
            m.Disc(x, y, r * .3f, tone);
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI / 4 + i * Mathf.PI / 2, cos = Mathf.Cos(a) * r, sin = Mathf.Sin(a) * r;
                m.Line(x + cos * .42f, y + sin * .42f, x + cos * .58f, y + sin * .58f, 1, tone);
            }
        }
        // what he would strike or shoot with; touched it only gives way a little
        Vector2 at = Arms(f);
        m.Pane(at.x * f.css, at.y * f.css, 1, 1, f.pad * f.css * Mathf.Lerp(1, .94f, Along("weapon", Held("weapon"), .14f)));
        int k = player.Weapon;
        m.charge = 0;
        m.Key(4, 0, 0, new Color(1, 1, 1, player.Laden ? .4f : 1), 0, false, 0, new Rect(k % 4 / 4f, k < 4 ? .5f : 0, .25f, .5f));
    }

    // the triangle over something, small: this button does it
    void Shows(float x, float y, float k)
    {
        m.Pane(x, y, 1, 1, k * .55f);
        m.Key(1, 0, 0, cells[1].neon, 0, false, 0);
    }
}
