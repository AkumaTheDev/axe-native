using System.Collections.Generic;
using UnityEngine;

// How a pane of window glass breaks, in the pane's own flat metres. A blow sends straight cracks out from where it lands, then rings between
// them; every crack ends where it meets an older one, so the second shot can be told from the first. What is cut free on all sides and held
// by nothing drops out, the rest hangs in the frame or stands in it as teeth.
public class Cracks
{
    public class Cell
    {
        public readonly List<Vector2> p = new List<Vector2>();
        public float area, frost, strong, held, due = float.MaxValue;
        // it leans a hair out of the pane: what mirrors in it breaks up
        public Vector2 lean;
        public Vector2 mid;
        public bool gone, tired;
    }
    public struct Scratch { public Vector2 a, b; }
    public readonly float w, h;
    public readonly List<Cell> cells = new List<Cell>();
    // cracks that end somewhere in the glass, and the places that were hit
    public readonly List<Scratch> loose = new List<Scratch>();
    public readonly List<Vector2> hits = new List<Vector2>();
    readonly System.Random dice;
    readonly Vector4 wave;
    // how well a sound piece must be held to stay
    public static float Firm = .62f;
    const float Least = .00012f;
    public const float Hole = .0075f;

    public Cracks(float w, float h, int seed)
    {
        this.w = w; this.h = h;
        dice = new System.Random(seed);
        wave = new Vector4(R(0, 6.28f), R(0, 6.28f), R(0, 6.28f), R(0, 6.28f));
        var c = new Cell { strong = 1 };
        c.p.AddRange(new[] { new Vector2(0, 0), new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h) });
        Done(c);
        cells.Add(c);
    }
    // a piece that has already fallen out, to be broken again
    public Cracks(List<Vector2> piece, int seed)
    {
        w = h = 0;
        dice = new System.Random(seed);
        var c = new Cell { strong = 1 };
        c.p.AddRange(piece);
        Done(c);
        cells.Add(c);
    }
    float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
    public bool Whole => hits.Count == 0;

    // ---- no crack is quite straight: the whole pattern is bent a little, the same everywhere, and not at all at the frame
    public Vector2 Bend(Vector2 p)
    {
        if (w <= 0) return p;
        float edge = Mathf.Min(Mathf.Min(p.x, w - p.x), Mathf.Min(p.y, h - p.y)), k = Mathf.Clamp01(edge / .09f) * .0045f;
        return p + new Vector2(
            1.6f * Mathf.Sin(p.y * 5.1f + wave.x) + .4f * Mathf.Sin(p.x * 9.7f + p.y * 13 + wave.y) + .06f * Mathf.Sin(p.x * 47 - p.y * 39 + wave.z),
            1.6f * Mathf.Sin(p.x * 4.7f + wave.z) + .4f * Mathf.Sin(p.y * 9.1f - p.x * 12 + wave.w) + .06f * Mathf.Sin(p.y * 51 + p.x * 33 + wave.x)) * k;
    }
    public Vector2 Flat(Vector2 seen)
    {
        Vector2 q = seen;
        for (int i = 0; i < 6; i++) q = seen - (Bend(q) - q);
        return q;
    }

    // ---- shapes
    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    static void Done(Cell c)
    {
        float s = 0;
        Vector2 m = Vector2.zero;
        for (int i = 0; i < c.p.Count; i++) { Vector2 a = c.p[i], b = c.p[(i + 1) % c.p.Count]; float x = Cross(a, b); s += x; m += (a + b) * x; }
        c.area = s / 2;
        c.mid = s > 1e-9f ? m / (3 * s) : c.p.Count > 0 ? c.p[0] : m;
    }
    static bool Inside(Cell c, Vector2 q)
    {
        for (int i = 0; i < c.p.Count; i++) if (Cross(c.p[(i + 1) % c.p.Count] - c.p[i], q - c.p[i]) < 0) return false;
        return true;
    }
    // the part left of the line from a towards b
    static List<Vector2> Left(List<Vector2> p, Vector2 a, Vector2 b)
    {
        var o = new List<Vector2>(p.Count + 1);
        Vector2 d = (b - a).normalized;
        for (int i = 0; i < p.Count; i++)
        {
            Vector2 u = p[i], v = p[(i + 1) % p.Count];
            float s = Cross(d, u - a), t = Cross(d, v - a);
            if (s >= -1e-7f) o.Add(u);
            if (s > 1e-7f && t < -1e-7f || s < -1e-7f && t > 1e-7f) o.Add(u + (v - u) * (s / (s - t)));
        }
        return o;
    }
    static Cell Made(List<Vector2> p, Cell from)
    {
        var c = new Cell { frost = from.frost * .5f };
        foreach (var q in p) if (c.p.Count == 0 || (q - c.p[c.p.Count - 1]).sqrMagnitude > 1e-9f) c.p.Add(q);
        while (c.p.Count > 1 && (c.p[0] - c.p[c.p.Count - 1]).sqrMagnitude <= 1e-9f) c.p.RemoveAt(c.p.Count - 1);
        if (c.p.Count < 3) return null;
        Done(c);
        return c.area > 1e-7f ? c : null;
    }

    public Cell At(Vector2 seen)
    {
        Vector2 q = Flat(seen);
        foreach (var c in cells) if (!c.gone && Inside(c, q)) return c;
        return null;
    }

    // ---- a blow. power: 1 a rifle's round; blunt: something broad and slow, which leaves no hole but breaks more out. What is knocked out at
    // once is given back; false when there was no glass there
    public bool Hit(Vector2 seen, float power, bool blunt, List<Cell> outs)
    {
        Vector2 at = Flat(seen);
        Cell c = null;
        foreach (var x in cells) if (!x.gone && Inside(x, at)) { c = x; break; }
        if (c == null) return false;
        hits.Add(at);
        if (c.area < .0011f) { c.gone = true; outs.Add(c); Near(at, .10f, .30f * power, outs); return true; }
        cells.Remove(c);
        int n = blunt ? dice.Next(9, 14) : dice.Next(9, 14);
        var ray = new float[n];
        float turn = R(0, 6.28f), step = 6.2831853f / n;
        for (int i = 0; i < n; i++) ray[i] = turn + (i + R(-.33f, .33f)) * step;
        Vector2 Way(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        // where the rings run: close together at the hole, wider apart further out
        float[] rings = blunt ? new[] { R(.035f, .06f), R(.10f, .15f), R(.22f, .32f), R(.42f, .60f) } : new[] { Hole, R(.020f, .030f), R(.052f, .078f), R(.13f, .19f), R(.30f, .46f) };
        for (int i = 0; i < n; i++)
        {
            float a = ray[i], b = i + 1 < n ? ray[i + 1] : ray[0] + 6.2831853f;
            var wedge = Left(Left(c.p, at, at + Way(a)), at + Way(b), at);
            if (wedge.Count < 3) continue;
            // the short cracks in between
            int more = blunt ? dice.Next(0, 2) : dice.Next(1, 3);
            var side = new List<(float at, float far)>();
            for (int k = 0; k < more; k++) side.Add((Mathf.Lerp(a, b, (k + R(.35f, .65f)) / more), blunt ? R(.05f, .30f) : R(.03f, .13f) + (dice.NextDouble() < .25 ? .2f : 0)));
            var rest = wedge;
            float inner = 0;
            for (int k = 0; k <= rings.Length && rest.Count >= 3; k++)
            {
                List<Vector2> band = rest;
                float r = k < rings.Length ? rings[k] : 99;
                if (k < rings.Length)
                {
                    // further out a ring does not run all the way round
                    if (k >= (blunt ? 2 : 3) && dice.NextDouble() < .22 + .22 * (k - 2)) continue;
                    float skew = k == 0 ? .16f : .22f;
                    Vector2 u = at + Way(a) * (r * R(1 - skew, 1 + skew)), v = at + Way(b) * (r * R(1 - skew, 1 + skew));
                    band = Left(rest, u, v);
                    rest = Left(rest, v, u);
                }
                else rest = new List<Vector2>();
                var pieces = new List<List<Vector2>> { band };
                foreach (var s in side)
                {
                    if (s.far < Mathf.Min(r, 5) * .8f) { if (s.far > inner * 1.15f && s.far - inner > .012f) Short(c, at + Way(s.at) * inner, at + Way(s.at + R(-.05f, .05f)) * s.far); continue; }
                    var next = new List<List<Vector2>>();
                    foreach (var q in pieces) { next.Add(Left(q, at, at + Way(s.at))); next.Add(Left(q, at + Way(s.at), at)); }
                    pieces = next;
                }
                foreach (var q in pieces)
                {
                    if (q.Count < 3) continue;
                    var x = Made(q, c);
                    if (x == null) continue;
                    float tilt = Mathf.Lerp(.030f, .006f, Mathf.Clamp01(x.area / .03f));
                    x.lean = c.lean + new Vector2(R(-tilt, tilt), R(-tilt, tilt));
                    x.strong = R(.55f, 1);
                    if (!blunt) x.frost = Mathf.Max(x.frost, k == 0 ? 1 : k == 1 ? R(.75f, 1) : k == 2 ? R(.10f, .45f) : 0);
                    // the hole itself, and what flies out round it
                    float loses = k == 0 ? 1 : k == 1 ? (blunt ? 1 : .45f) : k == 2 ? (blunt ? .92f : .12f) : blunt && k == 3 ? .5f : 0;
                    if (x.area < Least || dice.NextDouble() < loses * (k == 0 ? 1 : power)) { x.gone = true; outs.Add(x); }
                    cells.Add(x);
                }
                inner = r;
            }
        }
        // every blow shakes the whole pane, most of all close by
        foreach (var x in cells)
        {
            x.strong *= Mathf.Lerp(blunt ? .7f : .82f, blunt ? .9f : .955f, (x.mid - at).magnitude / .7f);
            if (x.strong < .42f && hits.Count > 2 && dice.NextDouble() < .09) x.tired = true;
        }
        // what was cracked before and lies close is shaken out
        Near(at, blunt ? .30f : .13f, (blunt ? .45f : .22f) * power, outs);
        if (blunt && w > 0) Breach(at, (hits.Count > 1 ? .33f : .23f) * Mathf.Clamp01(power), outs);
        return true;
    }
    // a crack that runs dead ends at the latest where the piece it is in does
    void Short(Cell c, Vector2 a, Vector2 b)
    {
        for (int i = 0; i < c.p.Count; i++)
        {
            Vector2 u = c.p[i], d = c.p[(i + 1) % c.p.Count] - u;
            float s = Cross(d, a - u), t = Cross(d, b - u);
            if (s < 0) return;
            if (t < 0) b = a + (b - a) * (s / (s - t));
        }
        if ((b - a).sqrMagnitude > 1e-4f) loose.Add(new Scratch { a = a, b = b });
    }
    // something as heavy as an axe goes through: at least this much of the pane is out where it struck, whatever way the cracks ran
    void Breach(Vector2 at, float open, List<Cell> outs)
    {
        var close = cells.FindAll(c => (c.mid - at).magnitude < .75f);
        close.Sort((a, b) => (a.mid - at).sqrMagnitude.CompareTo((b.mid - at).sqrMagnitude));
        float sum = 0;
        foreach (var c in close) if (c.gone) sum += c.area;
        foreach (var c in close)
        {
            if (sum >= open) return;
            if (c.gone || c.area > .30f) continue;
            c.gone = true; outs.Add(c); sum += c.area;
        }
    }
    void Near(Vector2 at, float far, float chance, List<Cell> outs)
    {
        if (hits.Count < 2) return;
        foreach (var c in cells)
            if (!c.gone && c.area < .012f && (c.mid - at).magnitude < far && dice.NextDouble() < chance * (1 - (c.mid - at).magnitude / far)) { c.gone = true; outs.Add(c); }
    }
    // everything within this far of a place goes at once
    public void Burst(Vector2 seen, float far, List<Cell> outs)
    {
        Vector2 at = Flat(seen);
        foreach (var c in cells) if (!c.gone && (c.mid - at).magnitude < far) { c.gone = true; outs.Add(c); }
    }

    // ---- what holds each piece: the frame it sits in, most of all from below, and the pieces it is wedged between
    float Rim(Cell c)
    {
        float s = 0;
        const float e = 2e-4f;
        for (int i = 0; i < c.p.Count; i++)
        {
            Vector2 a = c.p[i], b = c.p[(i + 1) % c.p.Count];
            float l = (b - a).magnitude;
            if (a.y < e && b.y < e) s += l * 1.7f;
            else if (a.x < e && b.x < e || a.x > w - e && b.x > w - e) s += l;
            else if (a.y > h - e && b.y > h - e) s += l * .75f;
        }
        return s;
    }
    static float Shared(Cell a, Cell b)
    {
        float sum = 0;
        for (int i = 0; i < a.p.Count; i++)
        {
            Vector2 p = a.p[i], d = a.p[(i + 1) % a.p.Count] - p;
            float l = d.magnitude;
            if (l < 1e-5f) continue;
            d /= l;
            for (int k = 0; k < b.p.Count; k++)
            {
                Vector2 u = b.p[k] - p, v = b.p[(k + 1) % b.p.Count] - p;
                if (Mathf.Abs(Cross(d, u)) > 2e-4f || Mathf.Abs(Cross(d, v)) > 2e-4f) continue;
                float s = Vector2.Dot(d, u), t = Vector2.Dot(d, v);
                sum += Mathf.Max(0, Mathf.Min(l, Mathf.Max(s, t)) - Mathf.Max(0, Mathf.Min(s, t)));
            }
        }
        return sum;
    }

    // tells each piece that nothing holds any more when it will drop; the time now
    public void Settle(float now)
    {
        var on = new List<Cell>();
        foreach (var c in cells) if (!c.gone) on.Add(c);
        int n = on.Count;
        var lo = new Vector2[n]; var hi = new Vector2[n];
        var rim = new float[n];
        for (int i = 0; i < n; i++)
        {
            lo[i] = hi[i] = on[i].p[0];
            foreach (var q in on[i].p) { lo[i] = Vector2.Min(lo[i], q); hi[i] = Vector2.Max(hi[i], q); }
            rim[i] = Rim(on[i]);
        }
        var link = new List<(int a, int b, float l)>();
        const float e = 3e-4f;
        for (int i = 0; i < n; i++)
            for (int k = i + 1; k < n; k++)
            {
                if (lo[i].x > hi[k].x + e || lo[k].x > hi[i].x + e || lo[i].y > hi[k].y + e || lo[k].y > hi[i].y + e) continue;
                float l = Shared(on[i], on[k]);
                if (l > 1e-3f) link.Add((i, k, l));
            }
        var need = new float[n]; var held = new float[n]; var get = new float[n];
        for (int i = 0; i < n; i++) { need[i] = .35f * Mathf.Sqrt(on[i].area) + 1.1f * on[i].area; held[i] = on[i].tired ? 0 : Mathf.Clamp01(rim[i] / need[i]); }
        for (int turn = 0; turn < 24; turn++)
        {
            for (int i = 0; i < n; i++) get[i] = rim[i];
            foreach (var (a, b, l) in link)
            {
                // what lies under a piece carries it better than what it hangs from
                float up = Mathf.Clamp((on[a].mid.y - on[b].mid.y) / .1f, -1, 1);
                get[a] += held[b] * l * (.40f + .14f * up);
                get[b] += held[a] * l * (.40f - .14f * up);
            }
            for (int i = 0; i < n; i++) held[i] = on[i].tired ? 0 : Mathf.Clamp01(get[i] / need[i]);
        }
        for (int i = 0; i < n; i++)
        {
            on[i].held = held[i];
            // a shaken piece needs more to hold it
            float weak = Mathf.Min(.98f, Firm / Mathf.Max(.05f, on[i].strong));
            if (held[i] >= weak) { on[i].due = float.MaxValue; continue; }
            float soon = held[i] < .12f ? R(.02f, .22f) : R(.25f, 2.6f);
            on[i].due = Mathf.Min(on[i].due, now + soon);
        }
    }
    // the next pieces whose time has come
    public bool Falls(float now, List<Cell> outs)
    {
        bool any = false;
        foreach (var c in cells) if (!c.gone && c.due <= now) { c.gone = true; outs.Add(c); any = true; }
        return any;
    }
    // how much of the pane is open
    public float Open { get { float s = 0; foreach (var c in cells) if (c.gone) s += c.area; return s / (w * h); } }
    public int Left_ { get { int k = 0; foreach (var c in cells) if (!c.gone) k++; return k; } }

    // the rim of a piece as it is seen, walked in short steps so that it can bend
    public void Outline(Cell c, float step, List<Vector2> into)
    {
        into.Clear();
        for (int i = 0; i < c.p.Count; i++)
        {
            Vector2 a = c.p[i], b = c.p[(i + 1) % c.p.Count];
            int k = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / step));
            for (int s = 0; s < k; s++) into.Add(Bend(Vector2.Lerp(a, b, s / (float)k)));
        }
    }
    public bool OnFrame(Vector2 a, Vector2 b)
    {
        const float e = 3e-4f;
        return a.x < e && b.x < e || a.y < e && b.y < e || a.x > w - e && b.x > w - e || a.y > h - e && b.y > h - e;
    }
}
