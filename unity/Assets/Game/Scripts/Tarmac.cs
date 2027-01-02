using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// The roads as they are seen and driven on (Roads.cs says where they run): lengths of tarmac laid out ahead of him and taken up behind him,
// with their kerbs and cat's eyes, the rings of the roundabouts, and the signs beside them.
public partial class Tarmac : MonoBehaviour
{
    public Material road, sign, snap;
    public static Tarmac Main;
    public const float Seen = 150, Length = 24;
    const int Along = 20;
    // right of the middle, as shares of half the tarmac; the last ones dip under the verge
    static readonly float[] Over = { -1, -.8f, -.5f, -.2f, 0, .2f, .5f, .8f, 1 };
    readonly Dictionary<long, GameObject> laid = new Dictionary<long, GameObject>();
    readonly List<long> gone = new List<long>();
    static PhysicsMaterial hard;
    void Awake() { Main = this; }
    void OnDestroy() { foreach (var o in laid.Values) Gone(o); foreach (var j in jobs) if (j.mesh) { j.bake.Wait(); Gone(j.mesh); } }
    static void Gone(Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    static long Key(int kind, int line, int part) => (long)(kind & 7) << 60 | (long)(line & 0xFFFFFF) << 32 | (uint)part;

    // a length as it is worked out beside the game: first what it looks like, then what is solid of it. A roundabout took a tenth of a second
    class Job { public long key; public int kind, line, part; public Task<Heap> heap; public Mesh mesh; public Task bake; }
    readonly List<Job> jobs = new List<Job>();
    static Heap Plan(int kind, int line, int part) => kind == 4 ? Carriageways(part) : kind == 3 ? (part == 0 ? Slabs() : part == 1 ? Across() : part == 5 ? End_() : Round_(part == 3, part == 4)) : kind == 2 ? Ring(line, part) : Strip(kind == 1, line, part);
    void Send(int kind, int line, int part) => jobs.Add(new Job { key = Key(kind, line, part), kind = kind, line = line, part = part, heap = Task.Run(() => Plan(kind, line, part)) });
    bool Comes(long key) { foreach (var j in jobs) if (j.key == key) return true; return false; }
    // the next step of what is ready
    bool Next()
    {
        for (int i = 0; i < jobs.Count; i++)
        {
            var j = jobs[i];
            if (j.mesh == null)
            {
                if (!j.heap.IsCompleted) continue;
                j.mesh = Sheet(j.heap.Result, j.kind, j.line, j.part);
                var id = j.mesh.GetEntityId();
                j.bake = Task.Run(() => Physics.BakeMesh(id, false));
                return true;
            }
            if (!j.bake.IsCompleted) continue;
            j.bake.GetAwaiter().GetResult();
            jobs.RemoveAt(i);
            laid[j.key] = Put(j.mesh, j.kind, j.line, j.part);
            return true;
        }
        return false;
    }

    // lays what is missing round this place: one length at a time, or all of it at once
    // (on: where he will be in a moment. The road itself comes before all that stands beside it: at 90 miles an hour the barriers and signs of one
    // length took so many steps that the next one was not there yet)
    public bool Lay(Vector3 at, bool all, Vector3 on = default)
    {
        float Far(Vector2 p) { float d = Vector2.Distance(new Vector2(at.x, at.z), p); return on == default ? d : Mathf.Min(d, Mathf.Min(Vector2.Distance(new Vector2(at.x + on.x / 2, at.z + on.z / 2), p), Vector2.Distance(new Vector2(at.x + on.x, at.z + on.z), p))); }
        whole = all; Step = "road";
        if (all) { while (jobs.Count > 0) { foreach (var j in jobs) { j.heap.Wait(); j.bake?.Wait(); } Next(); } while (Later()) { } }
        else { if (Next()) return true; if (jobs.Count > (on == default ? 1 : 4)) return Later(); }
        gone.Clear();
        foreach (var p in laid) if (!p.Value || p.Value.transform.position is var w && Far(new Vector2(w.x, w.z)) > Seen + 60) gone.Add(p.Key);
        foreach (long k in gone) { if (laid[k]) { if (laid[k].TryGetComponent(out MeshFilter f)) Gone(f.sharedMesh); Gone(laid[k]); } laid.Remove(k); }
        // the nearest first
        while (true)
        {
            float best = Seen;
            int kind = -1, line = 0, part = 0;
            for (int e = 0; e < 2; e++)
            {
                bool east = e == 1;
                int near = Roads.Line(east, at.x, at.z);
                float t = east ? at.x : at.z, far = Mathf.Abs((east ? at.z : at.x) - Roads.Middle(east, near, t));
                if (far > Seen) continue;
                float go = east ? on.x : on.z;
                int k0 = Mathf.FloorToInt((t - Seen + Mathf.Min(0, go)) / Length), k1 = Mathf.FloorToInt((t + Seen + Mathf.Max(0, go)) / Length);
                for (int k = k0; k <= k1; k++)
                {
                    float c = (k + .5f) * Length, m = Roads.Middle(east, near, c), d = Far(east ? new Vector2(c, m) : new Vector2(m, c));
                    if (d < best && !Has(Key(e, near, k))) { best = d; kind = e; line = near; part = k; }
                }
            }
            if (Roads.Round(at.x, at.z, out var mid) < best)
            {
                int a = Roads.Line(false, at.x, at.z), b = Roads.Line(true, at.x, at.z);
                if (!Has(Key(2, a, b))) { best = 0; kind = 2; line = a; part = b; }
            }
            // the motorway, and the bridges over it
            if (Mathf.Abs(at.x - Motorway.X(at.z)) < Seen)
            {
                int k0 = Mathf.FloorToInt((at.z - Seen + Mathf.Min(0, on.z)) / Length), k1 = Mathf.FloorToInt((at.z + Seen + Mathf.Max(0, on.z)) / Length);
                for (int k = k0; k <= k1; k++)
                {
                    float c = (k + .5f) * Length, d = Mathf.Max(0, Far(new Vector2(Motorway.X(c), c)) - Motorway.Half);
                    if (d < best && !Has(Key(4, 0, k))) { best = d; kind = 4; line = 0; part = k; }
                }
            }
            {
                int b = Roads.Line(true, at.x + on.x, at.z + on.z);
                var over = Motorway.Cross(b).at;
                if (!Has(Key(5, 0, b)) && Far(over) < Mathf.Min(best, Seen)) { Step = "bridge"; laid[Key(5, 0, b)] = Bridge(b); if (!all) return true; continue; }
            }
            for (int side = 0; side < 6; side++) if (!Has(Key(3, 0, side)) && Vector2.Distance(new Vector2(at.x, at.z), side == 0 ? Roads.PaveMid : side == 1 ? Roads.FarMid : side == 2 ? Land.TwoAt : side == 3 ? Land.DipAt : side == 4 ? Land.KingAt : Land.StreetAt + new Vector2(0, Land.StreetHalf.y)) - (side == 5 ? 46 : side >= 2 ? 20 : 0) < best) { best = 0; kind = 3; line = 0; part = side; }
            if (kind < 0) { if (!all) return Later(); while (Later()) { } return false; }
            if (!all) { Send(kind, line, part); return true; }
            laid[Key(kind, line, part)] = Put(Sheet(Plan(kind, line, part), kind, line, part), kind, line, part);
        }
    }
    bool Has(long key) => laid.ContainsKey(key) || jobs.Count > 0 && Comes(key);

    // ---- one mesh of everything that lies there. uv: metres to the right of the middle, metres along; second: what is painted on it (0 a
    // broken line, 1 a longer one that warns, 1.4 bare, by the
    // lights, 2 a ring, 3 kerb, 4 a cat's eye, 5 a mark), metres to the give-way line, half the tarmac here (its sign: which side drives up to that line), kerbed
    class Heap
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<Vector4> what = new List<Vector4>();
        public readonly List<int> t = new List<int>();
        // where it lies in the world, and what it is called
        public Vector3 mid;
        public string name;
        public void Clear() { v.Clear(); n.Clear(); uv.Clear(); what.Clear(); t.Clear(); }
        public int Add(Vector3 p, Vector3 up, Vector2 u, Vector4 w) { v.Add(p); n.Add(up); uv.Add(u); what.Add(w); return v.Count - 1; }
        public void Quad(int a, int b, int c, int d) { t.Add(a); t.Add(b); t.Add(c); t.Add(c); t.Add(b); t.Add(d); }
    }
    static Vector3 Up(float x, float z) { const float e = .7f; return new Vector3(Bed(x - e, z) - Bed(x + e, z), 2 * e, Bed(x, z - e) - Bed(x, z + e)).normalized; }

    // (the long lists are used over and over)
    static readonly ConcurrentBag<Heap> heaps = new ConcurrentBag<Heap>();
    static Heap New() { if (!heaps.TryTake(out var h)) h = new Heap(); h.Clear(); return h; }
    static Heap Done(Heap h, string name, Vector3 mid)
    {
        for (int i = 0; i < h.v.Count; i++) h.v[i] -= mid;
        h.name = name; h.mid = mid;
        return h;
    }
    readonly Dictionary<Mesh, Vector3> mids = new Dictionary<Mesh, Vector3>();
    Mesh Sheet(Heap h, int kind, int line, int part)
    {
        var m = new Mesh { name = h.name };
        mids[m] = h.mid;
        m.SetVertices(h.v); m.SetNormals(h.n); m.SetUVs(0, h.uv); m.SetUVs(1, h.what); m.SetTriangles(h.t, 0);
        m.RecalculateBounds();
        heaps.Add(h);
        return m;
    }
    GameObject Put(Mesh m, int kind, int line, int part)
    {
        Vector3 mid = mids[m];
        mids.Remove(m);
        // (all that asks what somebody stands on knows the open ground by its name)
        var o = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        o.transform.SetParent(transform, false);
        o.transform.position = mid;
        o.GetComponent<MeshFilter>().sharedMesh = m;
        var r = o.GetComponent<MeshRenderer>();
        r.sharedMaterial = kind == 3 ? pave : road;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!hard) hard = new PhysicsMaterial("road") { staticFriction = .95f, dynamicFriction = .8f };
        var c = o.GetComponent<MeshCollider>();
        c.sharedMaterial = hard;
        c.sharedMesh = m;
        var on = o.transform;
        if (kind < 2) { Then(o, "signs", () => Signs(on, kind == 1, line, part * Length)); Then(o, "street", () => Street(on, kind == 1, line, part * Length)); }
        if (kind == 4) Soon(o, "motorway", put => Furnish(on, part, put));
        if (kind == 2) { if (Roads.Lit(line, part)) Soon(o, "junction", put => Junction(on, line, part, put)); else Then(o, "junction", () => Arrows(on, line, part)); Then(o, "plates", () => Plaques(on, line, part)); }
        if (kind == 0 && line == 0 && part == Mathf.FloorToInt(Roads.Crossing / Length)) Soon(o, "crossing", put => Crossing_(on, put));
        return o;
    }
    public static bool Is(Collider c) => hard && c.sharedMaterial == hard;

    static Heap Strip(bool east, int line, int part)
    {
        var h = New();
        float t0 = part * Length;
        int w = Over.Length;
        var row = new Vector3[w];
        var inside = new bool[Along + 1];
        // which way the nearest roundabout lies: the side that drives up to it gives way
        Vector2 At(float t) { float m = Roads.Middle(east, line, t); return east ? new Vector2(t, m) : new Vector2(m, t); }
        int[] first = new int[Along + 1];
        Vector2 half_ = At(t0 + Length / 2);
        Roads.Round(half_.x, half_.y, out var near);
        float towards = (east ? near.x : near.y) > t0 + Length / 2 ? -1 : 1;
        for (int i = 0; i <= Along; i++)
        {
            float t = t0 + i * Length / Along, k = Roads.Slope(east, line, t), n = 1 / Mathf.Sqrt(1 + k * k);
            Vector2 mid = At(t), right = east ? new Vector2(k, -1) * n : new Vector2(1, -k) * n;
            float r = Roads.Round(mid.x, mid.y, out var ring), half = Roads.Wide(r), kerb = Roads.Kerbed(east, line, t, r, true);
            // how sharply it bends: a warning line in the middle there, and before a roundabout
            float bend = Mathf.Abs(Roads.Slope(east, line, t + 6) - Roads.Slope(east, line, t - 6)) / 12;
            inside[i] = r < Roads.Ring - 1.3f;
            bool lit = Roads.Lit(ring);
            for (int j = 0; j < w; j++)
            {
                float off = Over[j] * half;
                Vector2 p = mid + right * off;
                float round = Before(p, ring);
                int q = h.Add(new Vector3(p.x, Bed(p.x, p.y) + Roads.Over, p.y), Up(p.x, p.y), new Vector2(off, t), new Vector4(Controlled(east, line, t) ? 1.4f : bend > .011f || r < Roads.Ring + 48 ? lit ? 1.1f : 1 : 0, round, towards * half, kerb));
                if (j == 0) first[i] = q;
            }
            // its broken edge goes under the grass
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 p = mid + right * (s * (half + .45f));
                h.Add(new Vector3(p.x, Bed(p.x, p.y) - .05f, p.y), Vector3.up, new Vector2(s * (half + .45f), t), new Vector4(0, 99, towards * half, kerb));
            }
        }
        for (int i = 0; i < Along; i++)
        {
            if (inside[i] && inside[i + 1]) continue;
            int a = first[i], b = first[i + 1];
            for (int j = 0; j < w - 1; j++) h.Quad(a + j, b + j, a + j + 1, b + j + 1);
            h.Quad(a + w, b + w, a, b);
            h.Quad(a + w - 1, b + w - 1, a + w + 1, b + w + 1);
        }
        // kerbs, stone after stone
        for (int s = -1; s <= 1; s += 2)
        {
            int last = -1;
            for (int i = 0; i <= Along; i++)
            {
                float t = t0 + i * Length / Along, k = Roads.Slope(east, line, t), n = 1 / Mathf.Sqrt(1 + k * k);
                Vector2 mid = At(t), right = (east ? new Vector2(k, -1) : new Vector2(1, -k)) * n;
                float r = Roads.Round(mid.x, mid.y, out _), half = Roads.Wide(r), kerb = Roads.Kerbed(east, line, t, r);
                Vector2 edge = mid + right * (s * half);
                // (round the corner to the next road the ring lays them)
                if (kerb < .02f || Rounds(east, line, part * Along + i, s)) { last = -1; continue; }
                // (by the shop slabs lie behind it: Paving.cs)
                bool slabs = !east && line == 0 && t - .6f > (s < 0 ? Roads.PaveFrom : Roads.FarFrom) && t - .6f < Roads.PaveTo;
                last = Stone(h, edge, right * s, kerb, t, last, s > 0, slabs);
            }
        }
        // cat's eyes between the marks in the middle
        for (float t = Mathf.Ceil(t0 / 15.6f) * 15.6f; t < t0 + Length; t += 15.6f)
        {
            float k = Roads.Slope(east, line, t), n = 1 / Mathf.Sqrt(1 + k * k);
            Vector2 mid = At(t), way = (east ? new Vector2(1, k) : new Vector2(k, 1)) * n;
            if (Roads.Round(mid.x, mid.y, out _) > Roads.Ring + 6) Eye(h, mid, way);
        }
        Vector2 c = At(t0 + Length / 2);
        return Done(h, "road", new Vector3(c.x, Bed(c.x, c.y), c.y));
    }
    static Vector2 At_(bool east, int line, float t) { float m = Roads.Middle(east, line, t); return east ? new Vector2(t, m) : new Vector2(m, t); }
    // how far before the line this is where a road ends: to give way at a roundabout, to stop at the lights
    static float Before(Vector2 p, Vector2 ring) => Vector2.Distance(p, ring) - Roads.Size(ring) - (Roads.Lit(ring) ? Roads.Walk + JunctionStop - .95f : 0);
    static Vector2 Cross_(Vector2 p) { Roads.Round(p.x, p.y, out var mid); return mid; }

    // one more joint of a kerb: its face, its top, and its back that goes into the ground
    static int Stone(Heap h, Vector2 edge, Vector2 outward, float kerb, float along, int last, bool turn, bool slabs = false)
    {
        const float Thick = .17f;
        float y = Bed(edge.x, edge.y), high = Roads.Kerb * kerb;
        Vector3 o = new Vector3(outward.x, 0, outward.y), foot = new Vector3(edge.x, y, edge.y);
        var what = new Vector4(3, 99, 0, kerb);
        int q = h.Add(foot - Vector3.up * .06f, -o, new Vector2(0, along), what);
        h.Add(foot + Vector3.up * (high - .025f) + o * .01f, -o, new Vector2(.1f, along), what);
        h.Add(foot + Vector3.up * high + o * .035f, Vector3.up, new Vector2(.14f, along), what);
        h.Add(foot + Vector3.up * high + o * Thick, Vector3.up, new Vector2(.28f, along), what);
        // behind it a footway of smooth tarmac
        var path = new Vector4(2, 99, 0, 1);
        h.Add(foot + Vector3.up * high + o * Thick, Vector3.up, new Vector2(Thick, along), path);
        h.Add(foot + Vector3.up * high + o * Roads.Foot, Vector3.up, new Vector2(Roads.Foot, along), path);
        h.Add(foot + Vector3.up * -.25f + o * (Roads.Foot + .06f), o, new Vector2(Roads.Foot + .3f, along), path);
        if (last >= 0)
            for (int j = 0; j < (slabs ? 3 : 6); j++) if (j == 3) continue; else if (turn) h.Quad(last + j, q + j, last + j + 1, q + j + 1); else h.Quad(q + j, last + j, q + j + 1, last + j + 1);
        return q;
    }

    static void Eye(Heap h, Vector2 at, Vector2 way)
    {
        Vector3 f = new Vector3(way.x, 0, way.y), r = new Vector3(way.y, 0, -way.x), p = new Vector3(at.x, Bed(at.x, at.y) + Roads.Over, at.y);
        const float w = .075f, l = .085f, up = .02f;
        for (int s = -1; s <= 1; s += 2)
        {
            // a sloping face each way, with the two glass eyes in it
            Vector3 lie = f * s, side = r * s;
            Vector3 n = (Vector3.up * .6f + lie).normalized;
            int a = h.Add(p + lie * l - side * w, n, new Vector2(0, 0), new Vector4(4, 99, 0, 0)), b = h.Add(p + Vector3.up * up - side * w, n, new Vector2(0, 1), new Vector4(4, 99, 0, 0)),
                c = h.Add(p + lie * l + side * w, n, new Vector2(1, 0), new Vector4(4, 99, 0, 0)), d = h.Add(p + Vector3.up * up + side * w, n, new Vector2(1, 1), new Vector4(4, 99, 0, 0));
            h.Quad(b, a, d, c);
        }
    }

    // a joint of the kerb of a road, counted from where its line begins; s: 1 right of the way that goes up, -1 left of it
    static void Joint(bool east, int line, int i, int s, out Vector2 at, out Vector2 outward)
    {
        int part = Mathf.FloorToInt(i / (float)Along);
        float t = part * Length + (i - part * Along) * Length / Along, k = Roads.Slope(east, line, t), n = 1 / Mathf.Sqrt(1 + k * k);
        Vector2 mid = At_(east, line, t);
        outward = (east ? new Vector2(k, -1) : new Vector2(1, -k)) * (n * s);
        at = mid + outward * Roads.Wide(Roads.Round(mid.x, mid.y, out _));
    }
    // the first joint, away from a roundabout, where the road has its own edge again; way: 1 where the road goes up from it, -1 down
    static int Leaves(bool east, int line, Vector2 ring, int way, int s)
    {
        const float Step = Length / Along;
        float c = (east ? ring.x : ring.y) / Step;
        int i = way > 0 ? Mathf.CeilToInt(c) : Mathf.FloorToInt(c);
        for (int n = 0; n < 60; n++, i += way)
        {
            Joint(east, line, i, s, out var p, out _);
            if (Vector2.Distance(p, ring) >= Roads.Size(ring) + Roads.Bow && Roads.Mouth(p.x, p.y) > -.02f) break;
        }
        return i;
    }
    static bool Rounds(bool east, int line, int i, int s)
    {
        Vector2 mid = At_(east, line, i * (Length / Along));
        if (Roads.Round(mid.x, mid.y, out var ring) > Roads.Ring + 30) return false;
        int way = (east ? mid.x - ring.x : mid.y - ring.y) >= 0 ? 1 : -1;
        return (i - Leaves(east, line, ring, way, s)) * way < 0;
    }

    // the rounded corner from one road to the next: its kerb in one piece, and tarmac from there in to the ring and the two roads
    static void Corner(Heap h, Vector2 ring, bool e0, int l0, int w0, int s0, bool e1, int l1, int w1, int s1)
    {
        const float Step = .6f;
        const int Deep = 4;
        Joint(e0, l0, Leaves(e0, l0, ring, w0, s0), s0, out var p, out var o);
        Joint(e1, l1, Leaves(e1, l1, ring, w1, s1), s1, out var end, out var endOut);
        var at = new List<Vector2> { p }; var way = new List<Vector2> { o };
        for (int i = 0; i < 200 && (i < 6 || Vector2.Distance(p, end) > Step * 1.5f); i++)
        {
            p += new Vector2(o.y, -o.x) * Step;
            for (int k = 0; k < 2; k++) { o = Roads.Out(p); p -= o * Roads.Mouth(p.x, p.y); }
            at.Add(p); way.Add(o);
        }
        at.Add(end); way.Add(endOut);
        int last = -1;
        float along = 0;
        var row = new Vector2[at.Count, Deep];
        for (int i = 0; i < at.Count; i++)
        {
            if (i > 0) along += Vector2.Distance(at[i], at[i - 1]);
            // (by the shop slabs lie behind it: Paving.cs)
            bool slabs = i > 0 && !Outside(at[i]) && !Outside(at[i - 1]);
            last = Stone(h, at[i], way[i], 1, along, last, false, slabs);
            // in as far as the ring or a road
            float far = .15f;
            while (far < 9 && Roads.Mouth(at[i].x - way[i].x * far, at[i].y - way[i].y * far, true) > -.15f) far += .15f;
            for (int j = 0; j < Deep; j++) row[i, j] = at[i] - way[i] * (far * j / (Deep - 1));
        }
        for (int i = 0; i + 1 < at.Count; i++)
        {
            // which of the two roads it belongs to: the lines before the ring run on over it to the kerb
            Vector2 m = (at[i] + at[i + 1]) / 2;
            float From(bool east) => Roads.On(east, m.x, m.y, 60, out var q) ? Mathf.Abs(q.off) - Roads.Wide(Roads.Round(q.mid.x, q.mid.y, out _)) : 99;
            bool first = From(e0) < From(e1), its = first ? e0 : e1;
            float towards = (first ? w0 : w1) * 1000;
            int a = h.v.Count;
            for (int k = 0; k < 2; k++)
                for (int j = 0; j < Deep; j++)
                {
                    Vector2 v = row[i + k, j];
                    Roads.On(its, v.x, v.y, 80, out var q);
                    h.Add(new Vector3(v.x, Bed(v.x, v.y) + Roads.Over + .009f, v.y), Up(v.x, v.y), new Vector2(q.off, q.along), new Vector4(Roads.Lit(ring) ? 1.1f : 1, Before(v, ring), towards, 1));
                }
            for (int j = 0; j < Deep - 1; j++) h.Quad(a + Deep + j + 1, a + j + 1, a + Deep + j, a + j);
        }
        bool Outside(Vector2 v) { bool far = v.x > Roads.X(0, v.y); return v.y < (far ? Roads.FarFrom : Roads.PaveFrom) || v.y > Roads.PaveTo || Mathf.Abs(v.x - (far ? Roads.FarEdge(v.y) : Roads.PaveEdge(v.y))) > 1; }
    }

    static Heap Ring(int a, int b)
    {
        var h = New();
        Vector2 mid = Roads.Cross(a, b);
        const int Round = 84;
        bool lit = Roads.Lit(a, b);
        float[] at = lit ? new[] { 0, 1.5f, 3, 4.5f, 6.3f, Roads.Box, Roads.Box + 1.6f, Roads.Box + 1.9f } : new[] { Roads.Isle, Roads.Isle + .6f, 9.5f, 12.4f, 15, Roads.Ring - .7f, Roads.Ring, Roads.Ring + .4f };
        for (int i = 0; i <= Round; i++)
        {
            float g = i * 2 * Mathf.PI / Round;
            Vector2 out_ = new Vector2(Mathf.Sin(g), Mathf.Cos(g));
            for (int j = 0; j < at.Length; j++)
            {
                Vector2 p = mid + out_ * at[j];
                bool under = j == at.Length - 1;
                h.Add(new Vector3(p.x, Bed(p.x, p.y) + (under ? -.05f : Roads.Over + .006f), p.y), under ? Vector3.up : Up(p.x, p.y), new Vector2(lit ? 40 : at[j], g * 12.4f), new Vector4(2, 99, 0, 1));
            }
        }
        for (int i = 0; i < Round; i++)
            for (int j = 0; j < at.Length - 1; j++) { int q = i * at.Length + j, w = q + at.Length; h.Quad(w + 0, q + 0, w + 1, q + 1); }
        // the island's kerb, and the outer one where no road comes in
        int inner = -1;
        for (int i = 0; i <= Round && !lit; i++)
        {
            float g = i * 2 * Mathf.PI / Round;
            Vector2 way = new Vector2(Mathf.Sin(g), Mathf.Cos(g));
            inner = Stone(h, mid + way * Roads.Isle, way * -1, 1, g * Roads.Isle, inner, true);
        }
        // from each road round to the next, clockwise: north, east, south, west
        Corner(h, mid, false, a, 1, 1, true, b, 1, -1);
        Corner(h, mid, true, b, 1, 1, false, a, -1, 1);
        Corner(h, mid, false, a, -1, -1, true, b, -1, 1);
        Corner(h, mid, true, b, -1, -1, false, a, 1, -1);
        return Done(h, lit ? "crossroads" : "roundabout", new Vector3(mid.x, Bed(mid.x, mid.y), mid.y));
    }
    void Arrows(Transform on, int a, int b)
    {
        Vector2 mid = Roads.Cross(a, b);
        // the boards with the arrows, one before each road that comes in
        foreach (var (east, s) in new[] { (false, -1), (false, 1), (true, -1), (true, 1) })
        {
            float t = (east ? mid.x : mid.y) + s * (Roads.Ring + 10), m = Roads.Middle(east, east ? b : a, t);
            Vector2 from = (east ? new Vector2(t, m) : new Vector2(m, t)) - mid;
            from *= 1 / from.magnitude;
            Vector2 p = mid + from * (Roads.Isle - 1.5f);
            Board(on, p, from, 1.5f, .62f, .5f, 3, 1, 2);
        }
    }

    // ---- signs: sixteen pictures on a sheet (blender/signs.py), on grey posts
    readonly Dictionary<int, Mesh> plates = new Dictionary<int, Mesh>();
    // where the picture on the sheet is: which column and row, how many columns wide; shape: 0 round, 1 a triangle, 2 a board
    void Board(Transform on, Vector2 at, Vector2 faces, float wide, float high, float foot, int cell, int shape, int posts)
    {
        var o = new GameObject("Sign", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
        o.transform.SetParent(on, false);
        o.transform.SetPositionAndRotation(new Vector3(at.x, Bed(at.x, at.y), at.y), Quaternion.LookRotation(new Vector3(faces.x, 0, faces.y)));
        int key = cell * 64 + (int)(foot * 10) % 64;
        if (!plates.TryGetValue(key, out var m) || !m) plates[key] = m = Plate(wide, high, foot, cell, shape, posts);
        o.GetComponent<MeshFilter>().sharedMesh = m;
        o.GetComponent<MeshRenderer>().sharedMaterial = sign;
        var c = o.GetComponent<BoxCollider>();
        c.center = new Vector3(0, (foot + high) / 2, 0);
        c.size = new Vector3(.12f, foot + high, .12f);
    }
    // (faces +z; the sheet has four by four, and the grey of the posts and backs in its last corner)
    static Mesh Plate(float wide, float high, float foot, int cell, int shape, int posts)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        Vector2 grey = new Vector2(.985f, .015f), corner = new Vector2(cell % 4, 3 - cell / 4) * .25f;
        float across = .25f, y = foot + high / 2;
        // its outline, from above clockwise as it is read
        var rim = new List<Vector2>();
        bool chevrons = cell == 3;
        if (chevrons || shape == 2) { rim.Add(new Vector2(-1, 1)); rim.Add(new Vector2(1, 1)); rim.Add(new Vector2(1, -1)); rim.Add(new Vector2(-1, -1)); }
        else if (shape == 0) for (int i = 0; i < 28; i++) { float a = i * 2 * Mathf.PI / 28; rim.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * .985f); }
        else
        {
            // three corners, each rounded; one that gives way stands on its point
            for (int i = 0; i < 3; i++)
                for (int k = -2; k <= 2; k++)
                {
                    float a = (i * 120 + k * 30) * Mathf.Deg2Rad, mid = i * 120 * Mathf.Deg2Rad;
                    Vector2 p = new Vector2(Mathf.Sin(mid), Mathf.Cos(mid)) * .985f + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * .13f;
                    p.y -= .27f;
                    if (cell == 5) p = new Vector2(-p.x, -p.y);
                    rim.Add(p);
                }
        }
        // front (its left is his right: he looks at it), then the grey back
        for (int side = 0; side < 2; side++)
        {
            int first = v.Count;
            foreach (var p in rim)
            {
                v.Add(new Vector3(-p.x * wide / 2, y + p.y * high / 2, side == 0 ? .035f : .025f));
                n.Add(side == 0 ? Vector3.forward : Vector3.back);
                uv.Add(side == 0 ? corner + new Vector2((p.x * .5f + .5f) * across, (p.y * .5f + .5f) * .25f) : grey);
            }
            for (int i = 1; i < rim.Count - 1; i++) { t.Add(first); if (side == 0) { t.Add(first + i); t.Add(first + i + 1); } else { t.Add(first + i + 1); t.Add(first + i); } }
        }
        for (int p = 0; p < posts; p++)
        {
            float x = posts == 1 ? 0 : (p * 2 - 1) * wide * .32f;
            const float r = .038f;
            int first = v.Count;
            for (int i = 0; i <= 8; i++)
            {
                float a = i * Mathf.PI / 4;
                Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                foreach (float h in new[] { -.4f, foot + high * .86f }) { v.Add(new Vector3(x, h, -.012f) + d * r); n.Add(d); uv.Add(grey); }
            }
            for (int i = 0; i < 8; i++) { int a = first + i * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
        }
        var m = new Mesh { name = "sign " + cell };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    // on the left as one drives, the picture towards those who come
    void Signs(Transform on, bool east, int line, float t0)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            // s: which way they drive
            void Put(float t, int cell, int shape, float wide, float high, float foot)
            {
                if (t < t0 || t >= t0 + Length) return;
                float m = Roads.Middle(east, line, t), k = Roads.Slope(east, line, t), n = 1 / Mathf.Sqrt(1 + k * k);
                Vector2 mid = east ? new Vector2(t, m) : new Vector2(m, t), way = (east ? new Vector2(1, k) : new Vector2(k, 1)) * (n * s), left = new Vector2(-way.y, way.x);
                float r = Roads.Round(mid.x, mid.y, out _);
                Vector2 at = Roads.Aside(mid, left, 1.15f);
                // never on the tarmac of a roundabout or of another road, nor far off beside it
                if (Roads.Off(at.x, at.y) < .5f || Vector2.Distance(at, mid) > Roads.Wide(r) + 7) return;
                Board(on, at, way * -1, wide, high, foot, cell, shape, 1);
            }
            for (int k = -1; k <= 1; k++)
            {
                int here = Roads.Line(!east, east ? t0 + k * 200 : 0, east ? 0 : t0 + k * 200);
                Vector2 ring = east ? Roads.Cross(here, line) : Roads.Cross(line, here);
                if (k > -1 && here == Roads.Line(!east, east ? t0 + (k - 1) * 200 : 0, east ? 0 : t0 + (k - 1) * 200)) continue;
                float c = east ? ring.x : ring.y, size = Roads.Size(ring);
                bool lit = Roads.Lit(ring);
                // before the roundabout: that it comes, then that one gives way; after it how fast one may go
                Put(c - s * (size + 66), lit ? 11 : 4, 1, .95f, .95f, 2.1f);
                if (!lit) Put(c - s * (size + 1.8f), 5, 1, 1.0f, 1.0f, 1.9f);
                // (a road with street lights is a 30 without being told again; past the shop it is a zone of 20, over both its ends)
                bool zone = !east && line == 0 && here == 0 && s < 0;
                // (just before the clothes store, not in its door)
                if (zone) Put(Roads.Crossing + 9.6f, 10, 2, .62f, .84f, 2.1f);
                else Put(c + s * (size + 21), 0, 0, .6f, .6f, 2.1f);
                if (!east && line == 0 && here == 0) Put(-44, s > 0 ? 10 : 0, s > 0 ? 2 : 0, s > 0 ? .62f : .6f, s > 0 ? .84f : .6f, 2.1f);
                // a speed camera, told of before one comes to it
                if (Watched(east, line, here) == s)
                {
                    float at = c - s * (size + Watch);
                    Put(at - s * Told, 9, 2, .5f, .83f, 2.1f);
                    if (at >= t0 && at < t0 + Length) Camera_(on, east, line, at, s);
                }
            }
            // a sharp bend is told of
            for (float t = Mathf.Ceil(t0 / 12) * 12; t < t0 + Length; t += 12)
            {
                // the way he drives in now and then, and how far it turns between
                Vector2 Way(float at) { float k = Roads.Slope(east, line, at), n = s / Mathf.Sqrt(1 + k * k); return (east ? new Vector2(1, k) : new Vector2(k, 1)) * n; }
                float Turn(float from) { Vector2 a = Way(from), b = Way(from + s * 40); return a.x * b.y - a.y * b.x; }
                float ahead = Turn(t + s * 35);
                Vector2 here_ = At_(east, line, t);
                if (Roads.Round(here_.x, here_.y, out _) < Roads.Ring + 40) continue;
                if (Mathf.Abs(ahead) < .40f || Mathf.Abs(Turn(t + s * 23)) >= .40f) continue;
                bool right = ahead < 0;
                Put(t, right ? 7 : 6, 1, .95f, .95f, 2.1f);
            }
        }
    }
}
