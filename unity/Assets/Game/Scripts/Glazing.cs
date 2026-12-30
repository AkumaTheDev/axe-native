using System.Collections.Generic;
using UnityEngine;

// The panes of one place: while they are whole they are drawn as one mesh, as they came; one that is hit is taken out of it and goes its own
// way. Window glass cracks and falls out piece by piece; the toughened glass of doors goes white all over and then drops as dice, all of it.
public class Glazing : MonoBehaviour
{
    public bool hard;
    // the leaf of a door these are in: it is solid, but its glass lets a round through
    public Transform leaf;
    public Site site;
    // the thick blocks that keep him from walking through the windows
    public Collider[] stop = new Collider[0];
    class Pane
    {
        // its lower corner, the ways along it and up it, how big it is
        public Vector3 at; public Quaternion turn; public float w, h;
        public int first;
        public Cracks cracks; public Transform t; public Mesh mesh; public MeshRenderer r; public Material mat;
        public bool gone, open;
        // toughened: when it went white, from where, how far it has fallen
        public float since = -1, fell; public Vector2 from; public Vector3 way;
        public Collider own;
        public float struck = -9;
    }
    Pane[] panes;
    Mesh mine;
    int[] tris;
    float now;
    public int Count { get { Read(); return panes.Length; } }

    void OnEnable() { if (!Glass.all.Contains(this)) Glass.all.Add(this); }
    void OnDisable() { Glass.all.Remove(this); }

    // each pane is two triangles on four corners
    public void Read()
    {
        if (panes != null) return;
        if (!Glass.all.Contains(this)) Glass.all.Add(this);
        var f = GetComponent<MeshFilter>();
        var v = f.sharedMesh.vertices;
        tris = f.sharedMesh.triangles;
        var got = new List<Pane>();
        for (int i = 0; i + 5 < tris.Length; i += 6)
        {
            Vector3 lo = v[tris[i]], up = transform.InverseTransformDirection(Vector3.up);
            Vector3 mid = Vector3.zero;
            for (int k = 0; k < 6; k++) mid += v[tris[i + k]] / 6;
            Vector3 n = Vector3.Cross(v[tris[i + 1]] - v[tris[i]], v[tris[i + 2]] - v[tris[i]]).normalized, along = Vector3.Cross(up, n).normalized;
            float x0 = 9, x1 = -9, y0 = 9, y1 = -9;
            for (int k = 0; k < 6; k++)
            {
                Vector3 d = v[tris[i + k]] - mid;
                float x = Vector3.Dot(d, along), y = Vector3.Dot(d, up);
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            got.Add(new Pane { at = mid + along * x0 + up * y0, turn = Quaternion.LookRotation(n, up), w = x1 - x0, h = y1 - y0, first = i });
        }
        panes = got.ToArray();
    }

    Vector3 In(Pane p, Vector3 world) => Quaternion.Inverse(p.turn) * (transform.InverseTransformPoint(world) - p.at);
    public Vector3 Middle(int i) { Read(); var p = panes[i]; return transform.TransformPoint(p.at + p.turn * new Vector3(p.w / 2, p.h / 2, 0)); }
    public Vector3 Normal(int i) { Read(); return transform.TransformDirection(panes[i].turn * Vector3.forward); }
    public Vector2 Size(int i) { Read(); return new Vector2(panes[i].w, panes[i].h); }
    public Cracks Of(int i) { Read(); return panes[i].cracks; }
    public bool Gone(int i) { Read(); return panes[i].gone; }
    public bool Opened(int i) { Read(); return panes[i].open; }

    // is there glass in this pane at a place in it
    static bool Solid(Pane p, Vector2 q)
    {
        if (p.gone || q.x < 0 || q.y < 0 || q.x > p.w || q.y > p.h) return false;
        if (p.since >= 0) return (q - p.from).magnitude > p.fell;
        return p.cracks == null || p.cracks.At(q) != null;
    }
    static bool Cross(Vector3 a, Vector3 b, out float k) { k = Mathf.Abs(a.z - b.z) < 1e-6f ? -1 : a.z / (a.z - b.z); return k >= 0 && k <= 1; }

    public void Meet(Vector3 from, Vector3 way, float far, List<Glass.Met> into)
    {
        Read();
        // (no pane is further than this from the middle of its place)
        if (Vector3.Cross(transform.position - from, way).sqrMagnitude > 900) return;
        for (int i = 0; i < panes.Length; i++)
        {
            var p = panes[i];
            if (p.gone) continue;
            Vector3 a = In(p, from), b = In(p, from + way * far);
            if (!Cross(a, b, out float k)) continue;
            Vector3 q = Vector3.Lerp(a, b, k);
            if (!Solid(p, q)) continue;
            Vector3 n = transform.TransformDirection(p.turn * Vector3.forward);
            into.Add(new Glass.Met { of = this, pane = i, far = far * k, at = from + way * (far * k), normal = Vector3.Dot(n, way) > 0 ? -n : n });
        }
    }
    // a line that meets the leaf here goes on through one of its panes, whether there is glass in it or not
    public bool Covers(Vector3 at, Vector3 way)
    {
        Read();
        foreach (var p in panes)
        {
            Vector3 a = In(p, at - way * .2f), b = In(p, at + way * .3f);
            if (!Cross(a, b, out float k)) continue;
            Vector3 q = Vector3.Lerp(a, b, k);
            if (q.x > 0 && q.y > 0 && q.x < p.w && q.y < p.h) return true;
        }
        return false;
    }

    // ---- struck
    // this one is no longer one of many
    void Part(Pane p)
    {
        if (p.t) return;
        if (!mine)
        {
            var f = GetComponent<MeshFilter>();
            f.sharedMesh = mine = Instantiate(f.sharedMesh);
        }
        for (int k = 0; k < 6; k++) tris[p.first + k] = tris[p.first];
        mine.SetTriangles(tris, 0);
        var o = new GameObject("Broken pane", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
        p.t = o.transform;
        p.t.SetParent(transform, false);
        p.t.localPosition = p.at; p.t.localRotation = p.turn;
        p.mesh = new Mesh { name = "cracked" };
        p.mesh.MarkDynamic();
        o.GetComponent<MeshFilter>().sharedMesh = p.mesh;
        p.r = o.GetComponent<MeshRenderer>();
        p.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var own = GetComponent<Renderer>().sharedMaterial;
        p.mat = new Material(hard ? Glass.Main.dice : Glass.Main.sheet);
        p.mat.SetTexture("_Room", own.GetTexture("_Room"));
        p.mat.SetColor("_Tint", own.GetColor("_Tint"));
        p.r.sharedMaterials = new[] { p.mat, Glass.Main.edge };
    }

    readonly List<Cracks.Cell> outs = new List<Cracks.Cell>();
    public bool Hit(int i, Vector3 at, Vector3 way, float power, bool blunt)
    {
        Read();
        var p = panes[i];
        Vector2 q = In(p, at);
        if (!Glass.Main || !Solid(p, q)) return false;
        // one blow is one blow, however many steps it takes to pass
        if (blunt && now - p.struck < .12f) return true;
        p.struck = now;
        Part(p);
        if (hard)
        {
            if (p.since < 0) { p.since = 0; p.from = q; p.way = way * (blunt ? 1.2f : 2); Whole(p); Sfx.Crack(at, 1); }
            return true;
        }
        p.cracks ??= new Cracks(p.w, p.h, Random.Range(0, 99999));
        outs.Clear();
        if (!p.cracks.Hit(q, power, blunt, outs)) return false;
        Glass.Main.Out(p.t, outs, p.cracks, p.mat, way, blunt ? 1.6f : 3.4f, true);
        p.cracks.Settle(now);
        Show(p);
        if (blunt) Sfx.Shatter(at, .5f + .5f * power); else Sfx.Crack(at, .8f);
        return true;
    }

    public void Blast(Vector3 at, float reach)
    {
        Read();
        for (int i = 0; i < panes.Length; i++)
        {
            var p = panes[i];
            if (p.gone) continue;
            Vector3 q = In(p, at);
            Vector2 near = new Vector2(Mathf.Clamp(q.x, .02f, p.w - .02f), Mathf.Clamp(q.y, .02f, p.h - .02f));
            Vector3 on = transform.TransformPoint(p.at + p.turn * near), to = on - at;
            float far = to.magnitude;
            if (far > reach * 2) continue;
            // behind a wall it only rattles
            if (far > .5f && Physics.Raycast(at, to / far, far - .3f, Glass.Seen, QueryTriggerInteraction.Ignore) && far > reach * .7f) continue;
            Vector3 way = to / Mathf.Max(far, .05f);
            if (hard) { if (Solid(p, near)) Hit(i, on, way, 1, true); continue; }
            Part(p);
            p.cracks ??= new Cracks(p.w, p.h, Random.Range(0, 99999));
            outs.Clear();
            for (int k = 0; k < (far < reach ? 3 : 1); k++) p.cracks.Hit(k == 0 ? near : new Vector2(Random.Range(.1f, .9f) * p.w, Random.Range(.1f, .9f) * p.h), 1, true, outs);
            if (far < reach) p.cracks.Burst(near, Mathf.Lerp(2.5f, .35f, far / reach), outs);
            if (outs.Count > 0) Glass.Main.Out(p.t, outs, p.cracks, p.mat, way, Mathf.Lerp(8, 1.5f, far / (reach * 2)), true);
            p.cracks.Settle(now);
            Show(p);
            Sfx.Shatter(on, 1);
        }
    }

    static readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
    static readonly List<Color> c = new List<Color>();
    static readonly List<Vector2> u = new List<Vector2>(), rim = new List<Vector2>();
    static readonly List<int> f = new List<int>(), e = new List<int>();
    static void Clear() { v.Clear(); n.Clear(); c.Clear(); u.Clear(); f.Clear(); e.Clear(); }
    void Show(Pane p)
    {
        Clear();
        var k = p.cracks;
        foreach (var x in k.cells)
        {
            if (x.gone) continue;
            k.Outline(x, .04f, rim);
            Glass.Fan(rim, k.Bend(x.mid), x.lean, x.frost, v, n, c, u, f);
            float slant = ((x.strong * 977 + x.area * 5000) % 1 - .5f) * .0024f, bright = Mathf.Lerp(.45f + .5f * ((x.strong * 3571) % 1), 1, x.frost);
            for (int i = 0; i < x.p.Count; i++)
            {
                Vector2 a = x.p[i], b = x.p[(i + 1) % x.p.Count];
                if (k.OnFrame(a, b)) continue;
                int m = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / .04f));
                Vector2 was = k.Bend(a);
                for (int s = 1; s <= m; s++) { Vector2 q = k.Bend(Vector2.Lerp(a, b, s / (float)m)); Glass.Edge(was, q, slant, bright, v, n, c, u, e); was = q; }
            }
        }
        foreach (var x in k.loose) if (k.At(k.Bend((x.a + x.b) / 2)) != null) Glass.Edge(k.Bend(x.a), k.Bend(x.b), .0012f, .5f, v, n, c, u, e);
        Glass.Filled("cracked", v, n, c, u, f, e, p.mesh);
        // the paint on it goes with the glass it was on
        if (Paint.Main) Paint.Main.Prune(p.t, q => k.At(q) == null);
        if (!p.open && k.Open > .62f) Through(p);
        if (k.Left_ == 0) p.gone = true;
    }
    // toughened: one sheet, whose dice are drawn by its material
    void Whole(Pane p)
    {
        Clear();
        rim.Clear();
        rim.AddRange(new[] { new Vector2(0, 0), new Vector2(p.w, 0), new Vector2(p.w, p.h), new Vector2(0, p.h) });
        Glass.Fan(rim, new Vector2(p.w, p.h) / 2, Vector2.zero, 1, v, n, c, u, f);
        Glass.Filled("cracked", v, n, c, u, f, e, p.mesh);
        p.mat.SetVector("_From", new Vector4(p.from.x, p.from.y, 0, 0));
    }

    // he can go through now: the block in that opening makes way for one before each pane that still stands
    void Through(Pane p)
    {
        p.open = true;
        if (p.own) p.own.enabled = false;
        Vector3 mid = transform.TransformPoint(p.at + p.turn * new Vector3(p.w / 2, p.h / 2, 0));
        foreach (var s in stop)
        {
            if (!s || !s.enabled || !s.bounds.Contains(mid)) continue;
            foreach (var o in panes)
            {
                Vector3 at = o.at + o.turn * new Vector3(o.w / 2, o.h / 2, 0);
                if (o.open || !s.bounds.Contains(transform.TransformPoint(at))) continue;
                var b = new GameObject("pane", typeof(BoxCollider)) { layer = Glass.Stop }.GetComponent<BoxCollider>();
                b.transform.SetParent(transform, false);
                b.transform.localPosition = at; b.transform.localRotation = o.turn;
                b.size = new Vector3(o.w + .07f, o.h + .07f, .30f);
                o.own = b;
            }
            s.enabled = false;
        }
        if (site) site.Open();
    }

    public void Tick(float dt)
    {
        now += dt;
        if (panes == null || !mine) return;
        foreach (var p in panes)
        {
            if (p.gone || !p.t) continue;
            if (hard)
            {
                if (p.since < 0) continue;
                p.since += dt;
                // it hangs together for a moment, then runs out from where it was struck
                if (p.since < .16f) continue;
                float was = p.fell, far = p.fell = Mathf.Pow((p.since - .16f) * 3.2f, 1.6f), most = new Vector2(Mathf.Max(p.from.x, p.w - p.from.x), Mathf.Max(p.from.y, p.h - p.from.y)).magnitude;
                p.mat.SetVector("_From", new Vector4(p.from.x, p.from.y, far, 0));
                int many = Mathf.Min(60, Mathf.CeilToInt(150 * Mathf.PI * (far * far - was * was)));
                for (int k = 0; k < many && Litter.Main; k++)
                {
                    float a = Random.value * 6.283f, r = Mathf.Sqrt(Mathf.Lerp(was * was, far * far, Random.value));
                    Vector2 q = p.from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (q.x < 0 || q.y < 0 || q.x > p.w || q.y > p.h) continue;
                    float s = Random.Range(.008f, .016f) * (Random.value < .12f ? 2 : 1);
                    Litter.Main.Throw(Litter.Kind.Dice, p.t.TransformPoint(q), p.way * (Random.Range(.05f, .5f) * Mathf.Exp(-r)) + Random.insideUnitSphere * .35f, new Vector3(s, .007f, s * Random.Range(.7f, 1)));
                }
                if (was == 0) Sfx.Shatter(p.t.TransformPoint(p.from), 1);
                if (Paint.Main) { var pane = p; Paint.Main.Prune(p.t, q => (q - pane.from).magnitude < pane.fell); }
                if (far < most) continue;
                p.gone = p.open = true;
                p.r.enabled = false;
                continue;
            }
            outs.Clear();
            if (!p.cracks.Falls(now, outs)) continue;
            Glass.Main.Out(p.t, outs, p.cracks, p.mat, Vector3.zero, 0, false);
            p.cracks.Settle(now);
            Show(p);
        }
    }

    void OnDestroy() { if (panes != null) foreach (var p in panes) { Glass.Kill(p.mesh); Glass.Kill(p.mat); } Glass.Kill(mine); }
    // where paint on it hangs: only a pane that is on its own can lose it again
    public Transform Own(int i) { Read(); Part(panes[i]); if (panes[i].cracks == null && !hard) Plain(panes[i]); else if (hard && panes[i].since < 0) Plain(panes[i]); return panes[i].t; }
    // still whole, only by itself
    void Plain(Pane p)
    {
        if (p.mesh.vertexCount > 0) return;
        if (!hard) { p.cracks = new Cracks(p.w, p.h, Random.Range(0, 99999)); Show(p); return; }
        Clear();
        rim.Clear();
        rim.AddRange(new[] { new Vector2(0, 0), new Vector2(p.w, 0), new Vector2(p.w, p.h), new Vector2(0, p.h) });
        Glass.Fan(rim, new Vector2(p.w, p.h) / 2, Vector2.zero, 0, v, n, c, u, f);
        Glass.Filled("cracked", v, n, c, u, f, e, p.mesh);
    }
}
