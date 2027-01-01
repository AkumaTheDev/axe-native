using System;
using System.Collections.Generic;
using UnityEngine;

// The M1 as it is seen and driven on (Motorway.cs says where it runs): both carriageways with their lines and studs, the slip roads, the concrete
// barrier between them, and the bridges on which the other roads cross it. Laid and taken up piece by piece, as they are (Tarmac.cs).
public partial class Tarmac
{
    public Material works;
    // in this order, each in three steps from near to far (blender/motorway.py)
    public Mesh[] kit;
    public enum Kit { Barrier, Bay, Pier, Seat, Gantry, Lane, Marker, Phone, Rail, Column, North, South, Exit0, Exit1, J0, J1, J2, J3, J4, J5, Camera, Count1, Count2, Count3, Start, End }
    const float Big = 1.3f, Bay_ = 3 * Big, Lights_ = 52;

    // the height of the soil, or of the bridge that carries a road here
    static float Bed(float x, float z) => Land.Bare(x, z, Motorway.Spans(x, z));

    static readonly float[] Cols_ = { -Motorway.Half, -Motorway.Outer - .3f, -Motorway.Outer + Motorway.Lane, -Motorway.Lanes - Motorway.Lane, -Motorway.Lanes, -Motorway.Inner, 0,
        Motorway.Inner, Motorway.Lanes, Motorway.Lanes + Motorway.Lane, Motorway.Outer - Motorway.Lane, Motorway.Outer + .3f, Motorway.Half };
    static Vector3 Up_(float x, float z) { const float e = .7f; return new Vector3(Land.Bare(x - e, z) - Land.Bare(x + e, z), 2 * e, Land.Bare(x, z - e) - Land.Bare(x, z + e)).normalized; }
    static Vector3 Low(Vector2 p, float over) => new Vector3(p.x, Land.Bare(p.x, p.y) + over, p.y);

    static Heap Carriageways(int part)
    {
        var h = New();
        float t0 = part * Length;
        int w = Cols_.Length;
        var first = new int[Along + 1];
        for (int i = 0; i <= Along; i++)
        {
            float t = t0 + i * Length / Along;
            for (int j = 0; j < w; j++)
            {
                Vector2 p = Motorway.At(t, Cols_[j]);
                int q = h.Add(Low(p, Roads.Over), Up_(p.x, p.y), new Vector2(Cols_[j], t), new Vector4(6, 99, Motorway.Half, Motorway.Gore(Cols_[j] < 0 ? -1 : 1, t)));
                if (j == 0) first[i] = q;
            }
            for (int s = -1; s <= 1; s += 2) h.Add(Low(Motorway.At(t, s * (Motorway.Half + .45f)), -.05f), Vector3.up, new Vector2(s * (Motorway.Half + .45f), t), new Vector4(6, 99, Motorway.Half, Motorway.Gore(s, t)));
        }
        for (int i = 0; i < Along; i++)
        {
            int a = first[i], b = first[i + 1];
            for (int j = 0; j < w - 1; j++) h.Quad(a + j, b + j, a + j + 1, b + j + 1);
            h.Quad(a + w, b + w, a, b);
            h.Quad(a + w - 1, b + w - 1, a + w + 1, b + w + 1);
        }
        for (int side = -1; side <= 1; side += 2) Slip_(h, t0, side);
        // studs: white between the lanes, red by the shoulder, amber by the reserve
        for (float t = Mathf.Ceil(t0 / 24) * 24; t < t0 + Length; t += 24)
        {
            float k = Motorway.Slope(t), n = 1 / Mathf.Sqrt(1 + k * k);
            Vector2 way = new Vector2(k, 1) * n;
            for (int s = -1; s <= 1; s += 2)
            {
                Stud(h, Motorway.At(t, s * (Motorway.Lanes + Motorway.Lane)), way, 0);
                Stud(h, Motorway.At(t, s * (Motorway.Lanes + 2 * Motorway.Lane)), way, 0);
                Stud(h, Motorway.At(t, s * (Motorway.Lanes - .25f)), way, 2);
                Stud(h, Motorway.At(t, s * (Motorway.Outer + .25f)), way, 1);
            }
        }
        Vector2 c = Motorway.At(t0 + Length / 2, 0);
        return Done(h, "motorway", new Vector3(c.x, Land.Bare(c.x, c.y), c.y));
    }
    // (they lie on the low road, where a bridge may be over them)
    static void Stud(Heap h, Vector2 at, Vector2 way, int colour)
    {
        int from = h.v.Count;
        Eye(h, at, way);
        float up = Land.Bare(at.x, at.y) - Bed(at.x, at.y);
        for (int i = from; i < h.v.Count; i++) { h.v[i] += Vector3.up * up; var q = h.what[i]; q.w = colour; h.what[i] = q; }
    }
    static readonly float[] Across7 = { -1, -.6f, 0, .6f, 1 };
    static void Slip_(Heap h, float t0, int side)
    {
        int last = -1, w = Across7.Length;
        for (int i = 0; i <= Along; i++)
        {
            float t = t0 + i * Length / Along;
            bool is_ = Motorway.Slips(side * (Motorway.Half + 5), t, out _, out _, out int way, out float s, out _) && s > Roads.Half - .2f;
            float mid = is_ ? Motorway.OffOf(s) : 0, half = is_ ? Motorway.HalfOf(s) : 0;
            // what of it lies on the motorway is the motorway's
            if (!is_ || mid + half < Motorway.Half + .1f) { last = -1; continue; }
            int f = h.v.Count;
            for (int j = 0; j < w; j++)
            {
                float a = Mathf.Max(Motorway.Half - .02f, mid + Across7[side > 0 ? j : w - 1 - j] * half);
                Vector2 p = Motorway.At(t, side * a);
                h.Add(Low(p, Roads.Over), Up_(p.x, p.y), new Vector2(a - mid, t), new Vector4(7, 99, half, mid - half > Motorway.Half ? 1 : 0));
            }
            foreach (int e in new[] { -1, 1 })
            {
                float a = mid + e * (half + .45f);
                bool open = a < Motorway.Half;
                if (open) a = Motorway.Half - .02f;
                h.Add(Low(Motorway.At(t, side * a), open ? Roads.Over : -.05f), Vector3.up, new Vector2(e * half, t), new Vector4(7, 99, half, 0));
            }
            if (last >= 0)
            {
                for (int j = 0; j < w - 1; j++) h.Quad(last + j, f + j, last + j + 1, f + j + 1);
                int lo = side > 0 ? w : w + 1, hi = side > 0 ? w + 1 : w;
                h.Quad(last + lo, f + lo, last, f);
                h.Quad(last + w - 1, f + w - 1, last + hi, f + hi);
            }
            last = f;
        }
    }

    // ---- what stands on it
    GameObject Piece(Transform on, Kit what, Vector3 at, Quaternion turn, float near = .30f, float far = .07f, float end = .006f)
    {
        var o = new GameObject(what.ToString(), typeof(LODGroup));
        o.transform.SetParent(on, false);
        o.transform.SetPositionAndRotation(at, turn);
        o.transform.localScale = Vector3.one * Big;
        var lods = new LOD[3];
        for (int i = 0; i < 3; i++)
        {
            var d = new GameObject("lod" + i, typeof(MeshFilter), typeof(MeshRenderer));
            d.transform.SetParent(o.transform, false);
            d.GetComponent<MeshFilter>().sharedMesh = kit[(int)what * 3 + i];
            var r = d.GetComponent<MeshRenderer>();
            r.sharedMaterial = works;
            if (i == 2) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lods[i] = new LOD(i == 0 ? near : i == 1 ? far : end, new Renderer[] { r });
        }
        var g = o.GetComponent<LODGroup>();
        g.SetLODs(lods);
        g.RecalculateBounds();
        return o;
    }
    static BoxCollider Solid(GameObject o, Vector3 mid, Vector3 size) { var c = o.AddComponent<BoxCollider>(); c.center = mid; c.size = size; return c; }

    static Quaternion Facing(Vector2 to) => Quaternion.LookRotation(new Vector3(to.x, 0, to.y));
    void Furnish(Transform on, int part, List<Action> put)
    {
        if (kit == null || kit.Length < 78) return;
        float t0 = part * Length, t1 = t0 + Length;
        bool Here(float t) => t >= t0 && t < t1;
        float Bridged(float t) => Mathf.Abs(t - Motorway.Cross(Roads.Line(true, Motorway.Middle, t)).at.y);
        // the barrier, three metres after three metres, but where a pier stands in its line
        var row = new List<Link>();
        // (from t to u along it, this far from its middle)
        Link Along_(float t, float u, float off, float over)
        {
            Vector3 Way_(float w) => (Low(Motorway.At(w + .5f, off), 0) - Low(Motorway.At(w - .5f, off), 0)).normalized * Mathf.Sign(u - t);
            return new Link { a = Low(Motorway.At(t, off), over), b = Low(Motorway.At(u, off), over), da = Way_(t), db = Way_(u) };
        }
        for (float t = Mathf.Ceil(t0 / Bay_) * Bay_; t < t1; t += Bay_)
            if (Bridged(t + Bay_ / 2) > Roads.Half * 2 + 2.6f) row.Add(Along_(t, t + Bay_, 0, Roads.Over));
        var middle = row;
        put.Add(() => Row(on, Kit.Barrier, middle, new Vector3(0, .45f, 0), new Vector3(0, .9f, .36f), .5f, .16f, .01f));
        // the lights over both sides, in a block of it
        for (float t = Mathf.Ceil(t0 / Lights_) * Lights_; t < t1; t += Lights_)
        {
            if (Bridged(t) < 16) continue;
            Vector2 p = Motorway.At(t, 0), k = new Vector2(Motorway.Slope(t), 1);
            Vector3 foot = Low(p, Roads.Over);
            put.Add(() =>
            {
                var o = Piece(on, Kit.Column, foot, Facing(k) * Quaternion.Euler(0, -90, 0), .5f, .16f, .012f);
                Solid(o, new Vector3(0, .5f, 0), new Vector3(1.7f, 1, .72f));
                Solid(o, new Vector3(0, 6, 0), new Vector3(.2f, 12, .2f));
            });
        }
        for (int s = -1; s <= 1; s += 2)
        {
            // (they drive on the left: north on the western side)
            Vector2 Way(float t) => new Vector2(Motorway.Slope(t), 1).normalized * -s;
            // the crash rail along the verge, its face to the road; none where a slip road is
            var rail = new List<Link>();
            for (float t = Mathf.Ceil(t0 / Bay_) * Bay_; t < t1; t += Bay_)
            {
                Vector2 a = Motorway.At(t, s * (Motorway.Half + .98f)), b = Motorway.At(t + Bay_, s * (Motorway.Half + .98f));
                if (Motorway.Off(a.x, a.y) < .9f || Motorway.Off(b.x, b.y) < .9f) continue;
                float off = s * (Motorway.Half + .98f);
                if (s > 0) rail.Add(Along_(t, t + Bay_, off, 0)); else rail.Insert(0, Along_(t + Bay_, t, off, 0));
            }
            put.Add(() => Row(on, Kit.Rail, rail, new Vector3(0, .5f, -.1f), new Vector3(0, .9f, .3f), .4f, .13f, .008f));
            // behind it the marker posts, and now and then a telephone
            for (float t = Mathf.Ceil(t0 / 130) * 130; t < t1; t += 130)
            {
                Vector2 p = Motorway.At(t, s * (Motorway.Half + 1.9f));
                if (Motorway.Off(p.x, p.y) < 1.8f || Bridged(t) < 14) continue;
                Vector3 post = Low(p, 0);
                Quaternion to = Facing(-Way(t));
                put.Add(() => Solid(Piece(on, Kit.Marker, post, to, .1f, .03f, .004f), new Vector3(0, .5f, 0), new Vector3(.14f, 1.05f, .06f)));
                if (Mathf.RoundToInt(t / 130) % 4 != 0) continue;
                p = Motorway.At(t + 3, s * (Motorway.Half + 2.4f));
                Vector3 box = Low(p, 0);
                put.Add(() => Solid(Piece(on, Kit.Phone, box, to, .16f, .05f, .006f), new Vector3(0, .85f, 0), new Vector3(.44f, 1.75f, .42f)));
            }
            // at every junction: 20 m before the bridge that comes before it the signs over the lanes, then a marker for every hundred yards to the exit
            int near = Mathf.RoundToInt(Roads.Line(true, Motorway.Middle, t0) / 4f) * 4;
            for (int j = near - 4; j <= near + 4; j += 4)
            {
                float z = Motorway.Cross(j).at.y, up = -s;
                float t = Motorway.Cross(j + s).at.y + s * 20;
                if (Here(t)) Gantry_(on, t, s, Way(t), j, put);
                t = (Motorway.Cross(j - s).at.y + Motorway.Cross(j - 2 * s).at.y) / 2;
                if (Here(t)) Gantry_(on, t, s, Way(t), int.MinValue, put);
                for (int n = 1; n <= 3; n++)
                {
                    t = z - up * (Motorway.Long + n * 91);
                    if (Here(t)) Post_(on, Kit.Count1 + (n - 1), Motorway.At(t, s * (Motorway.Half + 2.2f)), -Way(t), .9f, 1.35f, .8f, put);
                }
                // where the slip road comes down from the road above the motorway begins, and where one goes up to it, it ends
                foreach (int k in new[] { -1, 1 })
                {
                    float far = k > 0 ? 24 : 60;
                    t = Motorway.FootOf(j, s).y + up * k * far;
                    if (Here(t)) Post_(on, k > 0 ? Kit.Start : Kit.End, Motorway.At(t, s * (Motorway.OffOf(far) + Motorway.HalfOf(far) + 1.5f)), -Way(t), 1.6f, 1.5f, 1.3f, put);
                }
            }
        }
    }
    void Post_(Transform on, Kit what, Vector2 at, Vector2 faces, float up, float high, float wide, List<Action> put)
    {
        if (Motorway.Off(at.x, at.y) < .6f) return;
        Vector3 foot = Low(at, 0);
        put.Add(() =>
        {
            var o = Piece(on, what, foot, Facing(faces), .2f, .06f, .006f);
            Solid(o, new Vector3(0, up + high / 2, 0), new Vector3(wide, high, .1f));
            Solid(o, new Vector3(0, up / 2, -.09f), new Vector3(wide * .7f, up, .09f));
        });
    }
    // a gantry, looked at by those who come: a signal over each lane on its front, above them the blue boards, its left leg in the verge
    // (junction: the one they come to, or none)
    void Gantry_(Transform on, float t, int s, Vector2 way, int junction, List<Action> put)
    {
        const float Span = 17.6f, Beam = 6.925f, Top = 7.95f;
        float from = Motorway.Inner - .95f, mid = from + Span * Big / 2;
        Vector2 c = Motorway.At(t, s * mid);
        float y = Mathf.Min(Low(Motorway.At(t, s * from), 0).y, Low(Motorway.At(t, s * (2 * mid - from)), 0).y);
        var turn = Facing(-way);
        var root = new Vector3(c.x, y, c.y);
        // (as it is drawn in blender/motorway.py: x to the right of those who look at it, back away from them, up)
        Vector3 Hang(float x, float back, float up) => root + turn * (new Vector3(-x, up, -back) * Big);
        put.Add(() =>
        {
            var o = Piece(on, Kit.Gantry, root, turn, .5f, .18f, .01f);
            for (int g = -1; g <= 1; g += 2) Solid(o, new Vector3(g * Span / 2, 3.7f, 0), new Vector3(.4f, 7.6f, .9f));
        });
        for (int k = 0; k < 4; k++)
        {
            float off = k < 3 ? Motorway.Lanes + (2.5f - k) * Motorway.Lane : (Motorway.Outer + Motorway.Half) / 2;
            put.Add(() => Piece(on, Kit.Lane, Hang((mid - off) / Big, -.84f, Beam), turn, .2f, .06f, .006f));
        }
        put.Add(() => Piece(on, Kit.Camera, Hang(7.75f, -.44f, Beam), turn, .1f, .03f, .004f));
        put.Add(() => Piece(on, s < 0 ? Kit.North : Kit.South, Hang(-3.8f, 0, Top), turn, .2f, .06f, .006f));
        if (junction == int.MinValue) return;
        put.Add(() => Piece(on, junction == 0 ? Kit.Exit0 : Kit.Exit1, Hang(-5.05f, 0, Top + 1.16f), turn, .2f, .06f, .006f));
        put.Add(() => Piece(on, Kit.J0 + Mathf.Clamp(junction / 4 + 2, 0, 5), Hang(.1f, -.09f, Top + .35f), turn, .1f, .03f, .004f));
    }

    // ---- a bridge: its bays one after another under the road that crosses, the pier in the middle and the walls on the banks
    static Vector3 Deck(int b, float x) { float z = Roads.Z(b, x); return new Vector3(x, Land.Bare(x, z, true) + Roads.Over - .01f, z); }
    GameObject Bridge(int b)
    {
        var c = Motorway.Cross(b);
        var o = new GameObject("Bridge");
        o.transform.SetParent(transform, false);
        o.transform.position = new Vector3(c.at.x, c.level, c.at.y);
        if (kit != null && kit.Length >= 78) Soon(o, "bridge", put => Spanned(o, b, c, put));
        return o;
    }
    void Spanned(GameObject o, int b, Motorway.Over c, List<Action> put)
    {
        const int N = Motorway.Bays;
        Vector3 Runs(float x) => (Deck(b, x + .5f) - Deck(b, x - .5f)).normalized;
        var row = new List<Link>();
        for (int i = -N; i < N; i++)
        {
            float x0 = c.at.x + i * Bay_, x1 = x0 + Bay_;
            // (five bays are one thing to draw)
            row.Add(new Link { a = Deck(b, x0), b = Deck(b, x1), da = Runs(x0), db = Runs(x1) });
            if (row.Count < 5) continue;
            var five = row;
            row = new List<Link>();
            put.Add(() => Row(o.transform, Kit.Bay, five, default, default, .9f, .22f, .01f, false));
            foreach (var l in five) put.Add(() => Stops(o.transform, l));
        }
        // a crash rail leads from each end of its parapets along the verge, its face to the road, but where a slip road opens
        for (int g = -1; g <= 1; g += 2)
            for (int h = -1; h <= 1; h += 2)
            {
                Vector3 Beside_(float u) { float x = c.at.x + g * u, k = Roads.Slope(true, b, x), n = 1 / Mathf.Sqrt(1 + k * k); return Low(new Vector2(x - h * 7.9f * k * n, Roads.Z(b, x) + h * 7.9f * n), 0); }
                var rail = new List<Link>();
                for (int i = 0; i < 5; i++)
                {
                    float u = Motorway.End + i * Bay_, v = u + Bay_;
                    Vector3 p = Beside_(u), q = Beside_(v);
                    if (Motorway.Off(p.x, p.z) < .9f || Motorway.Off(q.x, q.z) < .9f) break;
                    Vector3 dp = (Beside_(u + .5f) - Beside_(u - .5f)).normalized, dq = (Beside_(v + .5f) - Beside_(v - .5f)).normalized;
                    // (south of the road it runs east, north of it west: so its left is the road's side)
                    if (g * h < 0) rail.Add(new Link { a = p, b = q, da = dp, db = dq }); else rail.Insert(0, new Link { a = q, b = p, da = -dq, db = -dp });
                }
                put.Add(() => Row(o.transform, Kit.Rail, rail, new Vector3(0, .5f, -.1f), new Vector3(0, .9f, .3f), .4f, .13f, .008f));
            }
        Vector3 m = Deck(b, c.at.x), ahead = Deck(b, c.at.x + 1) - Deck(b, c.at.x - 1);
        ahead.y = 0;
        var flat = Quaternion.LookRotation(ahead) * Quaternion.Euler(0, -90, 0);
        put.Add(() =>
        {
            var pier = Piece(o.transform, Kit.Pier, m, flat, .4f, .12f, .006f);
            Solid(pier, new Vector3(0, -1.36f, 0), new Vector3(1.1f, .84f, 12.1f));
            for (int g = -1; g <= 1; g++) Solid(pier, new Vector3(0, -3.6f, g * 3.7f), new Vector3(.72f, 4, .72f));
            Solid(pier, new Vector3(0, -5.3f, 0), new Vector3(1.25f, 1.1f, 9.6f));
        });
        for (int g = -1; g <= 1; g += 2)
        {
            Vector3 e = Deck(b, c.at.x + g * N * Bay_), r = e - Deck(b, c.at.x + g * (N * Bay_ - 1));
            r.y = 0;
            put.Add(() =>
            {
                var seat = Piece(o.transform, Kit.Seat, e, Quaternion.LookRotation(-r) * Quaternion.Euler(0, -90, 0), .4f, .12f, .006f);
                Solid(seat, new Vector3(1.4f, -2.2f, 0), new Vector3(1, 2.5f, 12.5f));
                for (int h = -1; h <= 1; h += 2)
                {
                    Solid(seat, new Vector3(-.2f, -.4f, h * 4.93f), new Vector3(.44f, 1.2f, 2.98f));
                    Solid(seat, new Vector3(-.2f, .6f, h * 6.1f), new Vector3(.5f, 1.3f, .56f));
                }
            });
        }
    }

    // what stops somebody on one bay
    static void Stops(Transform on, Link l)
    {
        var bay = new GameObject("Bay");
        bay.transform.SetParent(on, false);
        bay.transform.SetPositionAndRotation((l.a + l.b) / 2, Turn_(l.a, l.b));
        bay.transform.localScale = Vector3.one * Big;
        for (int g = -1; g <= 1; g += 2)
        {
            // the parapet, its edge beam, and the footway one walks on (a little longer than the bay: in a bend they meet on its outside too)
            Solid(bay, new Vector3(0, .75f, g * 6.24f), new Vector3(3.14f, 1.2f, .22f));
            Solid(bay, new Vector3(0, -.15f, g * 6.14f), new Vector3(3.14f, .68f, .52f));
            Solid(bay, new Vector3(0, .03f, g * 4.66f), new Vector3(3.12f, .17f, 2.46f));
        }
        Solid(bay, new Vector3(0, -.52f, 0), new Vector3(3.1f, .78f, 10.4f));
    }

    // ---- what 00 is told of the bridges: their road is ground over the ground, and from below it is a lid
    readonly Dictionary<int, Moves> told = new Dictionary<int, Moves>();
    const int BridgeId = int.MaxValue - 4000;
    public void Bridges(Moves m)
    {
        int b = Roads.Line(true, m.At.x, m.At.z);
        bool near = Mathf.Abs(m.At.x - Motorway.Cross(b).at.x) < 90 && Mathf.Abs(m.At.z - Motorway.Cross(b).at.y) < 60;
        foreach (var k in new List<int>(told.Keys)) if (!near || k != b || told[k] != m) { told[k].Drop(BridgeId + (k & 1023)); told.Remove(k); }
        if (!near || told.ContainsKey(b)) return;
        told[b] = m;
        var c = Motorway.Cross(b);
        const float Step = .3f, Wide_2 = 5.88f * Big;
        float long_ = Motorway.End, side = Wide_2 + Mathf.Abs(Deck(b, c.at.x + long_).z - c.at.y) + Mathf.Abs(Deck(b, c.at.x - long_).z - c.at.y) + 2;
        int nx = Mathf.CeilToInt(2 * long_ / Step) + 1, nz = Mathf.CeilToInt(2 * side / Step) + 1;
        var top = new float[nx * nz]; var lid = new float[nx * nz];
        for (int j = 0, q = 0; j < nx; j++)
        {
            float x = c.at.x + long_ - j * Step, k = Roads.Slope(true, b, x), n = 1 / Mathf.Sqrt(1 + k * k), mid = Roads.Z(b, x), own = Deck(b, x).y;
            for (int i = 0; i < nz; i++, q++)
            {
                float z = c.at.y - side + i * Step, off = Mathf.Abs(z - mid) * n;
                top[q] = off > Wide_2 ? float.NaN : off < 3.42f * Big ? Land.Bare(x, z, true) + Roads.Over : own + .12f * Big;
                lid[q] = off > Wide_2 + .5f ? float.NaN : own - .92f * Big;
            }
        }
        m.Field(BridgeId + (b & 1023), false, c.at.x + long_, c.at.y - side, Step, nz, nx, top);
        m.Field(BridgeId + (b & 1023), true, c.at.x + long_, c.at.y - side, Step, nz, nx, lid);
    }
}
