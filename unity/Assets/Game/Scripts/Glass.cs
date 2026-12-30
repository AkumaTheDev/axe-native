using System.Collections.Generic;
using UnityEngine;

// All the glass of the world: what meets it, the pieces that fall out of it, and what they do on the floor. The panes are in Glazing.cs, the
// cracks themselves in Cracks.cs.
public class Glass : MonoBehaviour
{
    public static Glass Main;
    // what a shot and a look can meet: not him, not what stops him at a window, not the shards
    public const int Stop = 9, Shards = 10, Seen = ~(1 << 2 | 1 << Stop | 1 << Shards);
    public const float Thick = .006f;
    public Material sheet, edge, dice;
    public static readonly List<Glazing> all = new List<Glazing>();
    public struct Met { public Glazing of; public int pane; public float far; public Vector3 at, normal; }

    class Shard { public GameObject o; public Rigidbody body; public List<Vector2> p; public float area, age, still; public Vector3 vel; public int gen; public Material mat; public Mesh mesh; }
    readonly List<Shard> shards = new List<Shard>();
    const int Most = 44;
    public int Lying => shards.Count;
    // how many large pieces have burst on the floor
    public int Broken { get; private set; }

    public void Ready()
    {
        Main = this;
        foreach (int k in new[] { 2, Loose.Layer, Stop, Shards }) Physics.IgnoreLayerCollision(Shards, k, true);
    }
    void Awake() => Ready();

    // ---- what a straight line meets
    // the first solid thing: the frame of a door is one, the glass in it is not
    public static bool Ray(Vector3 from, Vector3 way, float far, out RaycastHit hit)
    {
        float gone = 0;
        for (int i = 0; i < 6; i++)
        {
            if (!Physics.Raycast(from + way * gone, way, out hit, far - gone, Seen, QueryTriggerInteraction.Ignore)) return false;
            hit.distance += gone;
            if (!InPane(hit.collider, hit.point, way)) return true;
            gone = hit.distance + .02f;
            if (gone >= far) break;
        }
        hit = default;
        return false;
    }
    static bool InPane(Collider c, Vector3 at, Vector3 way)
    {
        if (!c.TryGetComponent<BoxCollider>(out _)) return false;
        foreach (var g in all) if (g && g.leaf == c.transform && g.Covers(at, way)) return true;
        return false;
    }
    static readonly List<Met> met = new List<Met>();
    // every pane that still has glass where the line goes through it, the nearest first
    public static List<Met> Panes(Vector3 from, Vector3 way, float far)
    {
        met.Clear();
        foreach (var g in all) if (g) g.Meet(from, way, far, met);
        met.Sort((a, b) => a.far.CompareTo(b.far));
        return met;
    }

    // ---- what is done to it
    // a round goes through all of them
    public static void Round(Vector3 from, Vector3 way, float far)
    {
        foreach (var m in Panes(from, way, far).ToArray()) m.of.Hit(m.pane, m.at, way, 1, false);
    }
    // something broad on its way from a to b
    // (wide: how far to its sides it still catches glass, when it goes through a hole)
    public static bool Strike(Vector3 a, Vector3 b, float power, Vector3 speed, float wide = 0)
    {
        Vector3 d = b - a;
        float far = d.magnitude;
        if (far < 1e-4f) return false;
        bool any = false;
        foreach (var m in Panes(a, d / far, far).ToArray()) any |= m.of.Hit(m.pane, m.at, speed.sqrMagnitude > .01f ? speed.normalized : d / far, power, true);
        if (any || wide <= 0) return any;
        Vector3 side = Vector3.Cross(d, Mathf.Abs(d.y) < .9f * far ? Vector3.up : Vector3.right).normalized;
        for (int i = 0; i < 8 && !any; i++)
        {
            Vector3 off = Quaternion.AngleAxis(i * 135, d) * side * wide;
            foreach (var m in Panes(a + off, d / far, far).ToArray()) any |= m.of.Hit(m.pane, m.at, d / far, power, true);
        }
        return any;
    }
    // a burst: what is near is blown out, further off it cracks
    public static void Blast(Vector3 at, float reach) { foreach (var g in all.ToArray()) if (g) g.Blast(at, reach); }

    // ---- pieces. at: the middle of the pane's corner, x along it, y up it
    public void Out(Transform pane, List<Cracks.Cell> cells, Cracks of, Material mat, Vector3 way, float speed, bool shot)
    {
        var l = Litter.Main;
        foreach (var c in cells)
        {
            Vector3 at = pane.TransformPoint(of.Bend(c.mid));
            // a round takes most of it along and some comes back; what only drops goes down the way it leaned
            Vector3 vel = !shot ? pane.forward * Random.Range(-.22f, .22f) : (Random.value < .72f ? way * Random.Range(.35f, 1.1f) : -way * Random.Range(.15f, .5f)) * speed + Random.insideUnitSphere * (speed * .22f);
            if (c.area < .0028f || shards.Count >= Most && c.area < .012f)
            {
                float s = Mathf.Sqrt(c.area) * 1.25f;
                if (s < .0025f) continue;
                if (l) l.Throw(c.p.Count > 3 ? Litter.Kind.Flake : Litter.Kind.Sliver, at, vel, new Vector3(s * Random.Range(.9f, 1.4f), Thick, s * Random.Range(.55f, .95f)));
                continue;
            }
            var rim = new List<Vector2>();
            of.Outline(c, .03f, rim);
            for (int i = 0; i < rim.Count; i++) rim[i] -= of.Bend(c.mid);
            var p = new List<Vector2>();
            foreach (var q in c.p) p.Add(q - c.mid);
            // a tall piece tips out at the top
            Make(at, pane.rotation, p, rim, c.area, mat, vel, pane.right * (Random.Range(-1.2f, 1.2f)) + Random.insideUnitSphere * (shot ? 4 : .5f), 0);
        }
        // the dust of it
        if (shot && l && of.hits.Count > 0) for (int i = 0; i < 16; i++) l.Throw(i % 2 == 0 ? Litter.Kind.Sliver : Litter.Kind.Flake, pane.TransformPoint(of.Bend(of.hits[of.hits.Count - 1])), (i < 11 ? way : -way) * Random.Range(1, 5.5f) + Random.insideUnitSphere * 1.6f, new Vector3(Random.Range(.004f, .012f), .003f, Random.Range(.003f, .008f)));
    }

    void Make(Vector3 at, Quaternion turn, List<Vector2> p, List<Vector2> rim, float area, Material mat, Vector3 vel, Vector3 spin, int gen)
    {
        while (shards.Count >= Most) Drop(0);
        var o = new GameObject("Shard", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider), typeof(Rigidbody)) { layer = Shards };
        o.transform.SetPositionAndRotation(at, turn);
        var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var f = new List<int>(); var e = new List<int>(); var u = new List<Vector2>();
        Fan(rim, Vector2.zero, Vector2.zero, 0, v, n, c, u, f);
        Vector2 lo = Vector2.one * 9, hi = -lo;
        for (int i = 0; i < rim.Count; i++) { Edge(rim[i], rim[(i + 1) % rim.Count], 0, 1, v, n, c, u, e); lo = Vector2.Min(lo, rim[i]); hi = Vector2.Max(hi, rim[i]); }
        var m = Filled("shard", v, n, c, u, f, e);
        o.GetComponent<MeshFilter>().sharedMesh = m;
        var r = o.GetComponent<MeshRenderer>();
        r.sharedMaterials = new[] { mat, edge };
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var box = o.GetComponent<BoxCollider>();
        box.center = (lo + hi) / 2;
        box.size = new Vector3((hi.x - lo.x) * .8f, (hi.y - lo.y) * .8f, .012f);
        var b = o.GetComponent<Rigidbody>();
        b.mass = Mathf.Max(.05f, area * 15);
        b.maxAngularVelocity = 20;
        b.linearVelocity = vel;
        b.angularVelocity = spin;
        shards.Add(new Shard { o = o, body = b, p = p, area = area, vel = vel, gen = gen, mat = mat, mesh = m });
    }
    void Drop(int i)
    {
        var s = shards[i];
        shards.RemoveAt(i);
        Kill(s.mesh); Kill(s.o);
    }
    public static void Kill(Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    // ---- the shapes of glass
    // a flat piece; what mirrors in it goes by how it leans
    public static void Fan(List<Vector2> rim, Vector2 mid, Vector2 lean, float frost, List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector2> u, List<int> f)
    {
        int b = v.Count;
        Vector3 up = new Vector3(lean.x, lean.y, -1).normalized;
        for (int i = -1; i < rim.Count; i++) { Vector2 p = i < 0 ? mid : rim[i]; v.Add(p); n.Add(up); c.Add(new Color(1, 1, 1, frost)); u.Add(Vector2.zero); }
        for (int i = 0; i < rim.Count; i++) { f.Add(b); f.Add(b + 1 + (i + 1) % rim.Count); f.Add(b + 1 + i); }
    }
    // a broken edge: from the one face to the other, never quite square to them, and never thinner on the screen than can be seen
    public static void Edge(Vector2 p, Vector2 q, float slant, float strong, List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector2> u, List<int> f)
    {
        Vector2 d = q - p;
        if (d.sqrMagnitude < 1e-10f) return;
        d.Normalize();
        Vector2 side = new Vector2(-d.y, d.x), off = side * slant;
        int b = v.Count;
        v.Add(new Vector3(p.x, p.y, -Thick / 2)); v.Add(new Vector3(q.x, q.y, -Thick / 2));
        v.Add(new Vector3(q.x + off.x, q.y + off.y, Thick / 2)); v.Add(new Vector3(p.x + off.x, p.y + off.y, Thick / 2));
        for (int i = 0; i < 4; i++) { n.Add(side); c.Add(new Color(1, 1, 1, strong)); u.Add(new Vector2(i < 2 ? -1 : 1, slant >= 0 ? 1 : -1)); }
        f.Add(b); f.Add(b + 1); f.Add(b + 2); f.Add(b); f.Add(b + 2); f.Add(b + 3);
    }
    public static Mesh Filled(string name, List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector2> u, List<int> f, List<int> e, Mesh into = null)
    {
        var m = into ? into : new Mesh { name = name };
        m.Clear();
        if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, u);
        m.subMeshCount = 2;
        m.SetTriangles(f, 0); m.SetTriangles(e, 1);
        m.RecalculateBounds();
        return m;
    }

    void FixedUpdate() => Tick(Time.fixedDeltaTime);
    readonly List<Cracks.Cell> bits = new List<Cracks.Cell>();
    // sixty times a second: a piece that meets something hard goes to pieces itself
    public void Tick(float dt)
    {
        foreach (var g in all) if (g) g.Tick(dt);
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            var s = shards[i];
            s.age += dt;
            if (!s.o || s.age > 40 || s.o.transform.position.y < -200) { Drop(i); continue; }
            Vector3 now = s.body.linearVelocity, hit = now - (s.vel + Physics.gravity * dt);
            s.vel = now;
            if (s.age < .04f || hit.magnitude < 1.1f) continue;
            if (s.gen > 1) continue;
            Sfx.Tinkle(s.o.transform.position, Mathf.Clamp01(s.area * 9 + .15f));
            Broken++;
            var t = s.o.transform;
            var c = new Cracks(s.p, Random.Range(0, 99999));
            bits.Clear();
            // it breaks from the corner it came down on
            Vector2 low = s.p[0];
            foreach (var q in s.p) if (t.TransformDirection(q).y < t.TransformDirection(low).y) low = q;
            c.Hit(low * Random.Range(.35f, .7f), 1, true, bits);
            foreach (var x in c.cells)
            {
                if (x.area < 1e-6f) continue;
                Vector3 at = t.TransformPoint(x.mid), vel = s.body.GetPointVelocity(at) * .35f + new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(.1f, 1.1f), Random.Range(-1.1f, 1.1f));
                at.y += .01f;
                if (x.area < .004f || s.gen > 0 && x.area < .01f || shards.Count >= Most)
                {
                    float z = Mathf.Min(.09f, Mathf.Sqrt(x.area) * 1.2f);
                    if (Litter.Main && z > .003f) Litter.Main.Throw(Random.value < .5f ? Litter.Kind.Flake : Litter.Kind.Sliver, at, vel, new Vector3(z * Random.Range(.9f, 1.5f), Thick, z * Random.Range(.5f, .9f)));
                    continue;
                }
                var p = new List<Vector2>();
                foreach (var q in x.p) p.Add(q - x.mid);
                Make(at, t.rotation, p, p, x.area, s.mat, vel * .5f, s.body.angularVelocity * .5f + Random.insideUnitSphere * 2, s.gen + 1);
            }
            int own = shards.IndexOf(s);
            if (own >= 0) Drop(own);
            if (i > shards.Count) i = shards.Count;
        }
    }
}
