using System.Collections.Generic;
using UnityEngine;

// The traffic lights, after the Traffic Signs Manual chapter 6: at the crossing by the shop a post on either side, each with a head for both
// ways of driving, the red and green man, and the box with the button. They change as British ones do: green, amber, red, and red with amber
// before green. All phones go by the same clock, so that everybody sees the same.
public partial class Tarmac
{
    // (head, men, push, post; each as it is, thinner, and a few faces) and the sheet of street names (Plaques.cs)
    public Mesh[] signals;
    public Material signal, names;
    // the way over the road: half its width, the line where cars stop, and the posts, counted from its middle
    public const float HalfWay = 1.35f, StopAt = 4.35f, PostAt = 1.9f, Zig = 2.6f, ZigGap = .2f;
    public const int Zigs = 4;
    // where the zig-zag lines begin and end; between them there are no other lines
    public static bool Controlled(bool east, int line, float t) => !east && line == 0 && Mathf.Abs(t - Roads.Crossing) < StopAt + .3f + Zigs * (Zig + ZigGap) + .3f;

    // ---- the turn they take: seconds of green, amber, all red, green man, and red again until he is over
    public const float Green = 24, Amber = 3, Clear = 1.5f, Man = 7, Over_ = 6.5f, Both = 2, Turn = Green + Amber + Clear + Man + Over_ + Both;
    public struct Burns { public bool red, amber, green, man; }
    public static Burns At(double seconds)
    {
        float t = (float)(seconds - System.Math.Floor(seconds / Turn) * Turn);
        if (t < Green) return new Burns { green = true };
        if ((t -= Green) < Amber) return new Burns { amber = true };
        if ((t -= Amber) < Clear) return new Burns { red = true };
        if ((t -= Clear) < Man) return new Burns { red = true, man = true };
        if ((t -= Man) < Over_) return new Burns { red = true };
        return new Burns { red = true, amber = true };
    }
    public static double Clock => (System.DateTime.UtcNow - System.DateTime.UnixEpoch).TotalSeconds;
    // at a crossroads first those who go north and south, then those who go east and west, then all who walk
    public const float Go = 18, AllRed = 2, Cycle = 2 * (Both + Go + Amber + AllRed) + Man + Over_ + .5f;
    public static Burns At(double seconds, bool east)
    {
        float t = (float)(seconds - System.Math.Floor(seconds / Cycle) * Cycle), half = Both + Go + Amber + AllRed;
        if (t >= 2 * half) return new Burns { red = true, man = t < 2 * half + Man };
        if (east) t -= half;
        if (t < 0 || t >= half - AllRed) return new Burns { red = true };
        return t < Both ? new Burns { red = true, amber = true } : t < Both + Go ? new Burns { green = true } : new Burns { amber = true };
    }
    static readonly int Cars_ = Shader.PropertyToID("_Cars"), Walk_ = Shader.PropertyToID("_Walk");
    readonly int[] burns = { -1, -1, -1 };
    readonly Material[] of_ = new Material[3];
    // the lamps of the crossing by the shop, and those of each way at the crossroads
    Material Lamps_(int k) { if (!of_[k]) { of_[k] = k == 0 ? signal : new Material(signal) { name = "signals " + k }; burns[k] = -1; } return of_[k]; }
    void Update() => Light(Clock);
    public void Light(double seconds)
    {
        if (!signal) return;
        Light(0, At(seconds)); Light(1, At(seconds, false)); Light(2, At(seconds, true));
    }
    void Light(int k, Burns b)
    {
        var with = Lamps_(k);
        int now = (b.red ? 1 : 0) | (b.amber ? 2 : 0) | (b.green ? 4 : 0) | (b.man ? 8 : 0);
        if (now == burns[k]) return;
        burns[k] = now;
        with.SetVector(Cars_, new Vector4(b.red ? 1 : 0, b.amber ? 1 : 0, b.green ? 1 : 0, 0));
        with.SetVector(Walk_, new Vector4(b.man ? 0 : 1, b.man ? 1 : 0, b.man ? 0 : 1, 0));
    }

    // ---- a post with all that hangs on it, in one piece; it looks along the road, and the men look
    // over it, to its left, at the other side
    const float HeadUp = 3.0125f, MenUp = 2.56f, PushUp = 1.17f;
    // (two: heads for both ways of driving, or for one)
    readonly Mesh[] posts_ = new Mesh[6];
    Mesh Post(int detail, bool two)
    {
        int key = two ? detail : detail + 3;
        if (posts_[key]) return posts_[key];
        CombineInstance One(int what, float up, float turn) => new CombineInstance { mesh = signals[what * 3 + detail], transform = Matrix4x4.TRS(Vector3.up * up, Quaternion.Euler(0, turn, 0), Vector3.one) };
        var m = new Mesh { name = "signal " + key };
        var all = new List<CombineInstance> { One(3, 0, 0), One(0, HeadUp, 0), One(1, MenUp, -90), One(2, PushUp, 180) };
        if (two) all.Add(One(0, HeadUp, 180));
        m.CombineMeshes(all.ToArray(), true, true);
        m.RecalculateBounds();
        return posts_[key] = m;
    }
    void Pole(Transform on, Vector2 at, Vector2 faces, int with = 0)
    {
        var o = new GameObject("Traffic light", typeof(CapsuleCollider), typeof(LODGroup));
        o.transform.SetParent(on, false);
        o.transform.SetPositionAndRotation(new Vector3(at.x, Land.Bare(at.x, at.y), at.y), Quaternion.LookRotation(new Vector3(faces.x, 0, faces.y)));
        var c = o.GetComponent<CapsuleCollider>();
        c.radius = .07f; c.height = 3.6f; c.center = Vector3.up * 1.8f;
        var lods = new LOD[3];
        for (int i = 0; i < 3; i++)
        {
            var d = new GameObject("lod" + i, typeof(MeshFilter), typeof(MeshRenderer));
            d.transform.SetParent(o.transform, false);
            d.GetComponent<MeshFilter>().sharedMesh = Post(i, with == 0);
            d.GetComponent<MeshRenderer>().sharedMaterial = Lamps_(with);
            // (the full one to about eight metres, the thin one to thirty, then the last as far as a road is laid)
            lods[i] = new LOD(i == 0 ? .45f : i == 1 ? .12f : .004f, new Renderer[] { d.GetComponent<MeshRenderer>() });
        }
        var g = o.GetComponent<LODGroup>();
        g.SetLODs(lods);
        g.RecalculateBounds();
    }

    // the crossing by the shop: what is painted, and its two posts
    void Crossing_(Transform on)
    {
        if (signals == null || signals.Length < 12) return;
        float c = Roads.Crossing;
        // driving north one keeps to the left, west of the middle: the post there stands before the crossing, the other one behind it
        foreach (int s in new[] { -1, 1 })
        {
            float t = c + s * PostAt, k = Roads.Slope(false, 0, t);
            Vector2 mid = At_(false, 0, t), way = new Vector2(k, 1).normalized, right = new Vector2(way.y, -way.x);
            Pole(on, Roads.Aside(mid, right * s, .62f), way * s);
        }
        Put(Painted(false, 0, c, 0), 2, 0, 0, on, "paint");
    }

    // ---- a crossroads: over each of its four roads a way with the men, before it the line where cars stop, and two posts: on the left of those
    // who come, and behind it on the left of those who come from across
    const float JunctionStop = HalfWay + 2.3f;
    void Junction(Transform on, int a, int b)
    {
        if (signals == null || signals.Length < 12) return;
        Vector2 mid = Roads.Cross(a, b);
        foreach (var (east, s) in new[] { (false, -1), (false, 1), (true, -1), (true, 1) })
        {
            int line = east ? b : a;
            float c = OutAt(east, line, mid, s, Roads.Box + Roads.Walk);
            Put(Painted(east, line, c, s), 2, a, b, on, "paint");
            foreach (int e in new[] { s, -s })
            {
                float t = c + e * PostAt, k = Roads.Slope(east, line, t);
                Vector2 m = At_(east, line, t), up = (east ? new Vector2(1, k) : new Vector2(k, 1)).normalized, right = new Vector2(up.y, -up.x);
                Pole(on, Roads.Aside(m, right * e, .62f), up * e, east ? 2 : 1);
            }
            foreach (int e in new[] { -1, 1 }) Put(Blisters(east, line, c, e), 3, a, b, on, "blisters", pave);
        }
    }
    // where along a road it is this far from there
    static float OutAt(bool east, int line, Vector2 from, int s, float far)
    {
        float t = (east ? from.x : from.y) + s * far;
        for (int i = 0; i < 6; i++) t += s * (far - Vector2.Distance(At_(east, line, t), from));
        return t;
    }
    // the buff slabs with their blisters, behind the kerb where it is let down
    static Heap Blisters(bool east, int line, float c, int side)
    {
        var h = New();
        const int Long_ = 4;
        float[] deep = { .19f, .6f, 1.13f };
        for (int i = 0; i <= Long_; i++)
        {
            float t = c + (i / (float)Long_ * 2 - 1) * 1.2f, k = Roads.Slope(east, line, t);
            Vector2 m = At_(east, line, t), right = (east ? new Vector2(k, -1) : new Vector2(1, -k)) / Mathf.Sqrt(1 + k * k), edge = m + right * (side * Roads.Wide(Roads.Round(m.x, m.y, out _)));
            float y = Land.Bare(edge.x, edge.y) + Roads.Kerb * Roads.Kerbed(east, line, t, Roads.Round(m.x, m.y, out _)) + .006f;
            foreach (float d in deep) { Vector2 p = edge + right * (side * d); h.Add(new Vector3(p.x, y, p.y), Vector3.up, new Vector2(p.x, p.y), new Vector4(5, 99, 1, 1)); }
        }
        for (int i = 0; i < Long_; i++)
            for (int j = 0; j < 2; j++)
            {
                int q = i * 3 + j, w = q + 3;
                if (Vector3.Cross(h.v[w] - h.v[q], h.v[q + 1] - h.v[q]).y > 0) h.Quad(q, w, q + 1, w + 1); else h.Quad(w, q, w + 1, q + 1);
            }
        return Done(h, "blisters", h.v[0]);
    }
    void Put(Heap h, int kind, int line, int part, Transform on, string name, Material with = null)
    {
        Vector3 mid = h.mid;
        var m = Sheet(h, kind, line, part);
        mids.Remove(m);
        var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(Own));
        o.transform.SetParent(on, false);
        o.transform.position = mid;
        o.GetComponent<MeshFilter>().sharedMesh = m;
        var r = o.GetComponent<MeshRenderer>();
        r.sharedMaterial = with ? with : road;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    // (painted with the road's own surface, worn where the tyres go: kind 5 in Road.shader)
    // only: 0 the crossing by the shop, with its zig-zags; else the side of it where cars stop
    static Heap Painted(bool east, int line_, float c, int only)
    {
        var h = New();
        float Wide(float t) { Vector2 m = At_(east, line_, t); return Roads.Wide(Roads.Round(m.x, m.y, out _)); }
        Vector2 P(float u, float t) { float k = Roads.Slope(east, line_, t); return At_(east, line_, t) + (east ? new Vector2(k, -1) : new Vector2(1, -k)) * (u / Mathf.Sqrt(1 + k * k)); }
        // a mark from one place to another, this wide across the road or along it
        void Mark(float u0, float t0, float u1, float t1, float wide, bool across)
        {
            float half = wide / 2, du = across ? 0 : half, dt = across ? half : 0;
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(new Vector2(u0, t0), new Vector2(u1, t1)) / .6f)), last = -1;
            for (int i = 0; i <= n; i++)
            {
                float u = Mathf.Lerp(u0, u1, i / (float)n), t = Mathf.Lerp(t0, t1, i / (float)n);
                int q = h.v.Count;
                for (int e = -1; e <= 1; e += 2)
                {
                    Vector2 p = P(u + e * du, t + e * dt);
                    h.Add(new Vector3(p.x, Land.Bare(p.x, p.y) + Roads.Over + .011f, p.y), Up(p.x, p.y), new Vector2(u + e * du, t + e * dt), new Vector4(5, 99, Wide(t), 1));
                }
                if (last >= 0) { Vector3 a = h.v[last], b = h.v[last + 1], d = h.v[q]; if (Vector3.Cross(b - a, d - a).y > 0) h.Quad(last, last + 1, q, q + 1); else h.Quad(last + 1, last, q + 1, q); }
                last = q;
            }
        }
        foreach (int s in new[] { -1, 1 })
        {
            // the studs at its edge
            float line = c + s * HalfWay, half = Wide(line), step = .72f;
            int n = Mathf.FloorToInt((half - .55f) / step);
            for (int i = -n; i <= n; i++) Mark(i * step - .065f, line, i * step + .065f, line, .13f, true);
            // the line where they stop, over their own half: north they drive left of the middle, south right of it
            if (only != 0 && s != only) continue;
            float stop = c + s * (only == 0 ? StopAt : JunctionStop);
            half = Wide(stop);
            Mark(s * .07f, stop, s * (half - .06f), stop, .27f, true);
            if (only != 0) continue;
            // zig-zags along both edges and the middle, and a short line at their ends
            for (int w = -1; w <= 1; w++)
            {
                int w_ = w;
                float from = stop + s * .32f;
                float At(float t) => w_ * (Wide(t) - .52f);
                for (int i = 0; i < Zigs; i++)
                {
                    float a = from + s * i * (Zig + ZigGap), b = a + s * Zig, lean = ((i & 1) == 0 ? .16f : -.16f) * (w == 0 ? 1 : w);
                    Mark(At(a) + lean, a, At(b) - lean, b, .13f, false);
                }
                float end = from + s * (Zigs * (Zig + ZigGap) + .05f);
                Mark(At(end) - .38f, end, At(end) + .38f, end, .2f, true);
            }
        }
        Vector2 m_ = At_(east, line_, c);
        return Done(h, "paint", new Vector3(m_.x, Land.Bare(m_.x, m_.y), m_.y));
    }
}
