using UnityEngine;

// Draws 00's marks (ui/paint/chrome.view.ts, ui/hud/pad.view.ts) straight onto the screen: rings, discs, bars and letters,
// each sharp at the screen's own size. A readout leans back like a pane beside the view, as 00's do (ui/surface).
public class Marks
{
    public static readonly Color Ink = Rgb(0xf2f6f8), Dim = Rgb(0xa8b6bd), Faint = Rgb(0x6f7d84), Soft = Rgb(0xdbe4e8), Night = Rgb(0x080c11), Rail = Rgb(0x101820);
    static Color Rgb(int c) => new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
    public static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

    readonly Material mat, key;
    readonly Font medium, strong, mono;
    int wide, high;
    // the pane being drawn on: its corner and size on the screen, how far it is turned and tipped, and how much it bows
    float px, py, pw, ph, k = 1, bow;
    bool leans;
    Quaternion lean;

    public Marks(Material mat, Material key, Texture glow, Texture icons, Font medium, Font strong, Font mono)
    {
        this.mat = mat; this.key = key;
        key.SetTexture("_Glow", glow); key.SetTexture("_Icon", icons);
        this.medium = medium; this.strong = strong; this.mono = mono;
    }

    // screen points from the top left corner
    public void Begin(int w, int h)
    {
        wide = w; high = h;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, w, h, 0);
        Flat();
    }
    public void End() => GL.PopMatrix();

    // a pane in its own units: x, y its corner on the screen, w by h of its units, each k points
    public void Pane(float x, float y, float w, float h, float k) { px = x; py = y; pw = w; ph = h; this.k = k; leans = false; }
    public void Pane(float x, float y, float w, float h, float k, float yaw, float pitch, float bow)
    {
        Pane(x, y, w, h, k);
        leans = true;
        this.bow = bow;
        lean = Quaternion.Euler(-pitch, -yaw, 0);
    }
    public void Flat() => Pane(0, 0, wide, high, 1);

    // where a place on the pane is on the screen: 00's lens is 50 degrees tall
    Vector2 At(float x, float y)
    {
        if (!leans) return new Vector2(px + x * k, py + y * k);
        float w = pw * k, h = ph * k, u = x / pw * 2 - 1, v = y / ph * 2 - 1;
        float Bulge(float a, float b) => bow * (.17f * Mathf.Abs(a * a * a) * w / 2 + .38f * Mathf.Abs(b * b * b) * h / 2);
        float far = high / (2 * Mathf.Tan(25 * Mathf.Deg2Rad));
        Vector3 p = lean * new Vector3(u * w / 2, -v * h / 2, -Bulge(u, v));
        float cx = px + w / 2 - wide / 2f, cy = high / 2f - py - h / 2;
        float z = far + Bulge(1, 1) + p.z;
        return new Vector2(wide / 2f + (cx + p.x) * far / z, high / 2f - (cy + p.y) * far / z);
    }

    void Point(float x, float y, float u, float v) { GL.MultiTexCoord2(0, u, v); Vector2 p = At(x, y); GL.Vertex3(p.x, p.y, 0); }
    static Color Lit(Color c) { bool l = QualitySettings.activeColorSpace == ColorSpace.Linear; return l ? c.linear : c; }
    void Start(Color c, float kind, float r = 0, float line = 0, Texture tex = null)
    {
        mat.mainTexture = tex;
        mat.SetPass(0);
        GL.Begin(GL.QUADS);
        GL.Color(Lit(c));
        GL.MultiTexCoord3(1, kind, r, line);
    }

    void Round(float x, float y, float r, float line, float kind, Color c)
    {
        if (c.a <= .003f) return;
        float o = r + line + 1.5f / k, q = o * k;
        Start(c, kind, r * k, line * k);
        Point(x - o, y - o, -q, -q); Point(x + o, y - o, q, -q); Point(x + o, y + o, q, q); Point(x - o, y + o, -q, q);
        GL.End();
    }
    public void Ring(float x, float y, float r, Color c, float line) => Round(x, y, r, line, 1, c);
    public void Disc(float x, float y, float r, Color c) => Round(x, y, r, 0, 2, c);

    // one of Axe's buttons (Key.shader), 44 of the pane's units wide: 0 cross, 1 triangle, 2 square, 3 circle, 4 a drawing from the sheet
    public float charge;
    public void Key(int shape, float x, float y, Color neon, float on, bool held, float empty, Rect cell = default)
    {
        key.SetFloat("_Shape", shape); key.SetFloat("_Px", 1 / k); key.SetFloat("_On", on); key.SetFloat("_Held", held ? 1 : 0); key.SetFloat("_Empty", empty); key.SetFloat("_Charge", charge);
        key.SetVector("_Neon", neon); key.SetVector("_Cell", new Vector4(cell.x, cell.y, cell.width, cell.height));
        key.SetPass(0);
        float o = on > 0 || empty > 0 || charge > 0 ? 91 : 44;
        GL.Begin(GL.QUADS);
        for (int i = 0; i < 4; i++)
        {
            float u = i == 1 || i == 2 ? o : -o, v = i > 1 ? o : -o;
            Vector2 p = At(x + u, y + v);
            GL.MultiTexCoord2(0, u, v);
            GL.MultiTexCoord2(1, p.x / wide, 1 - p.y / high);
            GL.Vertex3(p.x, p.y, 0);
        }
        GL.End();
    }

    public void Bar(float x, float y, float w, float h, Color c)
    {
        if (c.a <= .003f || w <= 0) return;
        Start(c, 0);
        Point(x, y, 0, 0); Point(x + w, y, 0, 0); Point(x + w, y + h, 0, 0); Point(x, y + h, 0, 0);
        GL.End();
    }
    // a line at any slope
    public void Line(float x0, float y0, float x1, float y1, float w, Color c)
    {
        Vector2 n = new Vector2(y0 - y1, x1 - x0).normalized * (w / 2);
        Start(c, 0);
        Point(x0 + n.x, y0 + n.y, 0, 0); Point(x1 + n.x, y1 + n.y, 0, 0); Point(x1 - n.x, y1 - n.y, 0, 0); Point(x0 - n.x, y0 - n.y, 0, 0);
        GL.End();
    }

    public enum Face { Medium, Strong, Mono, MonoStrong }
    // y is the line the letters stand on; tracking in letter heights; align -1 left, 0 middle, 1 right. Returns the width
    public float Text(string s, float x, float y, float size, Color c, Face face = Face.Medium, float tracking = 0, int align = -1, bool middle = false)
    {
        Font f = face == Face.Medium ? medium : face == Face.Strong ? strong : mono;
        var style = face == Face.MonoStrong ? FontStyle.Bold : FontStyle.Normal;
        int px = Mathf.Max(6, Mathf.RoundToInt(size * k));
        f.RequestCharactersInTexture(s, px, style);
        float u = size / px, w = -tracking * size;
        foreach (char ch in s) if (f.GetCharacterInfo(ch, out var i, px, style)) w += i.advance * u + tracking * size;
        x -= align < 0 ? 0 : align == 0 ? w / 2 : w;
        // canvas's "middle" is the middle of a letter's em box
        if (middle && f.GetCharacterInfo(s[0], out var one, px, style)) y += (one.maxY + one.minY) * u / 2;
        // light letters get a soft dark edge, so they read over sunlit ground as well
        if (Mathf.Max(c.r, Mathf.Max(c.g, c.b)) > .4f)
        {
            Color dark = new Color(.02f, .03f, .03f, c.a * .30f);
            float e = Mathf.Clamp(size * .07f, .8f, 1.6f);
            for (int a = 0; a < 8; a++) Letters(s, f, px, style, u, tracking * size, x + Mathf.Cos(a * .7854f) * e, y + Mathf.Sin(a * .7854f) * e, dark);
        }
        Letters(s, f, px, style, u, tracking * size, x, y, c);
        return w;
    }
    void Letters(string s, Font f, int px, FontStyle style, float u, float gap, float x, float y, Color c)
    {
        Start(c, 3, 0, 0, f.material.mainTexture);
        foreach (char ch in s)
        {
            if (!f.GetCharacterInfo(ch, out var i, px, style)) continue;
            float l = x + i.minX * u, r = x + i.maxX * u, t = y - i.maxY * u, b = y - i.minY * u;
            if (!leans)
            {
                // on whole points, so an edge is never spread over two
                float ox = Mathf.Round(this.px + l * k) - (this.px + l * k), oy = Mathf.Round(py + t * k) - (py + t * k);
                l += ox / k; r += ox / k; t += oy / k; b += oy / k;
            }
            Put(l, t, i.uvTopLeft); Put(r, t, i.uvTopRight); Put(r, b, i.uvBottomRight); Put(l, b, i.uvBottomLeft);
            x += i.advance * u + gap;
        }
        GL.End();
    }
    // a drawing from a sheet (only its alpha counts), its middle at x, y, with the same soft dark edge as the letters
    public void Icon(Texture tex, Rect cell, float x, float y, float size, Color c)
    {
        float e = size * .022f, h = size / 2;
        void One(float ox, float oy, Color tone)
        {
            Start(tone, 3, 0, 0, tex);
            Point(x + ox - h, y + oy - h, cell.xMin, cell.yMax); Point(x + ox + h, y + oy - h, cell.xMax, cell.yMax); Point(x + ox + h, y + oy + h, cell.xMax, cell.yMin); Point(x + ox - h, y + oy + h, cell.xMin, cell.yMin);
            GL.End();
        }
        for (int a = 0; a < 4; a++) One(Mathf.Cos(a * 1.5708f + .785f) * e, Mathf.Sin(a * 1.5708f + .785f) * e, new Color(.02f, .03f, .03f, c.a * .30f));
        One(0, 0, c);
    }
    void Put(float x, float y, Vector2 uv) => Point(x, y, uv.x, uv.y);

    // 00's instrument label: small capitals, spaced
    public float Label(string s, float x, float y, Color c, int align = -1) => Text(s.ToUpperInvariant(), x, y, 11, c, Face.Strong, .16f, align);
    // counted at a glance rather than guessed
    public void Meter(float x, float y, float w, float h, float share, int cells, Color c)
    {
        float one = (w - 2 * (cells - 1)) / cells, full = Mathf.Clamp01(share) * cells;
        for (int i = 0; i < cells; i++)
        {
            Bar(x + i * (one + 2), y, one, h, Fade(Ink, .1f));
            Bar(x + i * (one + 2), y, one * Mathf.Clamp01(full - i), h, c);
        }
    }
}
