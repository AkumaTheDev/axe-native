using System.Collections.Generic;
using UnityEngine;

// The M1 as it is seen and driven on (Motorway.cs says where it runs): both carriageways with their lines and studs, the slip roads, the concrete
// barrier between them, and the bridges on which the other roads cross it. Laid and taken up piece by piece, as they are (Tarmac.cs).
public partial class Tarmac
{
    public Material works;
    // barrier, bay, pier, seat, gantry, lane, marker, phone: each in three steps from near to far (blender/motorway.py)
    public Mesh[] kit;
    enum Kit { Barrier, Bay, Pier, Seat, Gantry, Lane, Marker, Phone }
    const float Big = 1.3f, Bay_ = 3 * Big, Gantries = 480;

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
                int q = h.Add(Low(p, Roads.Over), Up_(p.x, p.y), new Vector2(Cols_[j], t), new Vector4(6, 99, Motorway.Half, 0));
                if (j == 0) first[i] = q;
            }
            for (int s = -1; s <= 1; s += 2) h.Add(Low(Motorway.At(t, s * (Motorway.Half + .45f)), -.05f), Vector3.up, new Vector2(s * (Motorway.Half + .45f), t), new Vector4(6, 99, Motorway.Half, 0));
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

    void Furnish(Transform on, int part)
    {
        if (kit == null || kit.Length < 24) return;
        float t0 = part * Length;
        // the barrier, three metres after three metres, but where a pier stands in its line
        for (float t = Mathf.Ceil(t0 / Bay_) * Bay_; t < t0 + Length; t += Bay_)
        {
            Vector2 a = Motorway.At(t, 0), b = Motorway.At(t + Bay_, 0), m = (a + b) / 2;
            int line = Roads.Line(true, m.x, m.y);
            if (Mathf.Abs(m.y - Motorway.Cross(line).at.y) < Roads.Half * 2 + 2.6f) continue;
            Vector3 p = Low(a, Roads.Over), q = Low(b, Roads.Over);
            var o = Piece(on, Kit.Barrier, (p + q) / 2, Quaternion.LookRotation(q - p) * Quaternion.Euler(0, -90, 0), .16f, .045f, .008f);
            Solid(o, new Vector3(0, .45f, 0), new Vector3(3, .9f, .36f));
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Vector2 way = new Vector2(Motorway.Slope(t0), 1).normalized * -s;
            // (they drive on the left: north on the western side)
            for (float t = Mathf.Ceil(t0 / 130) * 130; t < t0 + Length; t += 130)
            {
                Vector2 p = Motorway.At(t, s * (Motorway.Half + .9f));
                if (Motorway.Off(p.x, p.y) < .5f || Mathf.Abs(t - Motorway.Cross(Roads.Line(true, p.x, p.y)).at.y) < 14) continue;
                var o = Piece(on, Kit.Marker, Low(p, 0), Quaternion.LookRotation(new Vector3(way.x, 0, way.y)), .1f, .03f, .004f);
                Solid(o, new Vector3(0, .5f, 0), new Vector3(.14f, 1.05f, .06f));
            }
            for (float t = Mathf.Ceil((t0 - s * 240) / Gantries) * Gantries + s * 240; t < t0 + Length; t += Gantries) if (t >= t0) Gantry_(on, t, s, way);
        }
    }
    void Gantry_(Transform on, float t, int s, Vector2 way)
    {
        float z = Motorway.Cross(Roads.Line(true, Motorway.Middle, t)).at.y;
        // (not before a bridge, nor where a slip road is)
        if (Mathf.Abs(t - z) < 40) return;
        float from = Motorway.Inner - .95f, mid = from + 17.6f * Big / 2;
        Vector2 c = Motorway.At(t, s * mid);
        float y = Mathf.Min(Land.Bare(Motorway.At(t, s * from).x, t), Land.Bare(Motorway.At(t, s * (2 * mid - from)).x, t));
        var turn = Quaternion.LookRotation(new Vector3(way.x, 0, way.y));
        var o = Piece(on, Kit.Gantry, new Vector3(c.x, y, c.y), turn, .5f, .18f, .01f);
        for (int g = -1; g <= 1; g += 2) Solid(o, new Vector3(g * 8.8f, 3.5f, 0), new Vector3(.4f, 7, .9f));
        for (int k = 0; k < 4; k++)
        {
            float off = k < 3 ? Motorway.Lanes + (k + .5f) * Motorway.Lane : (Motorway.Outer + Motorway.Half) / 2;
            Vector2 p = Motorway.At(t, s * off) - way * .68f * Big;
            Piece(on, Kit.Lane, new Vector3(p.x, y + 7.45f * Big, p.y), turn, .2f, .06f, .006f);
        }
    }

    // ---- a bridge: its bays one after another under the road that crosses, the pier in the middle and the walls on the banks
    static Vector3 Deck(int b, float x) { float z = Roads.Z(b, x); return new Vector3(x, Land.Bare(x, z, true) + Roads.Over - .01f, z); }
    GameObject Bridge(int b)
    {
        var c = Motorway.Cross(b);
        var o = new GameObject("Bridge");
        o.transform.SetParent(transform, false);
        o.transform.position = new Vector3(c.at.x, c.level, c.at.y);
        if (kit == null || kit.Length < 24) return o;
        const int N = 10;
        for (int i = -N; i < N; i++)
        {
            Vector3 p = Deck(b, c.at.x + i * Bay_), q = Deck(b, c.at.x + (i + 1) * Bay_);
            var bay = Piece(o.transform, Kit.Bay, (p + q) / 2, Quaternion.LookRotation(q - p) * Quaternion.Euler(0, -90, 0), .55f, .16f, .006f);
            for (int g = -1; g <= 1; g += 2)
            {
                // the parapet, its edge beam, and the footway one walks on
                Solid(bay, new Vector3(0, .75f, g * 6.24f), new Vector3(3, 1.2f, .22f));
                Solid(bay, new Vector3(0, -.15f, g * 6.14f), new Vector3(3, .68f, .52f));
                Solid(bay, new Vector3(0, .03f, g * 4.66f), new Vector3(3, .17f, 2.46f));
            }
            Solid(bay, new Vector3(0, -.52f, 0), new Vector3(3, .78f, 10.4f));
        }
        Vector3 m = Deck(b, c.at.x), ahead = Deck(b, c.at.x + 1) - Deck(b, c.at.x - 1);
        ahead.y = 0;
        var flat = Quaternion.LookRotation(ahead) * Quaternion.Euler(0, -90, 0);
        var pier = Piece(o.transform, Kit.Pier, m, flat, .4f, .12f, .006f);
        Solid(pier, new Vector3(0, -1.36f, 0), new Vector3(1.1f, .84f, 12.1f));
        for (int g = -1; g <= 1; g++) Solid(pier, new Vector3(0, -3.6f, g * 3.7f), new Vector3(.72f, 4, .72f));
        Solid(pier, new Vector3(0, -5.3f, 0), new Vector3(1.25f, 1.1f, 9.6f));
        for (int g = -1; g <= 1; g += 2)
        {
            Vector3 e = Deck(b, c.at.x + g * N * Bay_), r = e - Deck(b, c.at.x + g * (N * Bay_ - 1));
            r.y = 0;
            var seat = Piece(o.transform, Kit.Seat, e, Quaternion.LookRotation(-r) * Quaternion.Euler(0, -90, 0), .4f, .12f, .006f);
            Solid(seat, new Vector3(-.55f, -1.85f, 0), new Vector3(1.1f, 1.86f, 12.5f));
        }
        return o;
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
        float long_ = 10 * Bay_, side = Wide_2 + Mathf.Abs(Deck(b, c.at.x + long_).z - c.at.y) + Mathf.Abs(Deck(b, c.at.x - long_).z - c.at.y) + 2;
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
