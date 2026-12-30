using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Small broken things: slivers of glass, the dice that toughened glass falls into, chips of wood and bark. Each flies, bounces and stays lying
// where it fell until newer ones take its place; all of one shape are drawn in one stroke.
public class Litter : MonoBehaviour
{
    public static Litter Main;
    public enum Kind { Sliver, Flake, Dice, Chip, Bark, Leaf }
    public Material glass, wood, bark, leaf;
    const int Most = 340;
    const float Gravity = 9.81f;
    struct Bit { public Vector3 at, vel, axis, size, normal; public Quaternion turn; public float spin, floor, wait; public byte bounced; public bool lies, used; }
    class Heap { public Mesh mesh; public Material mat; public Bit[] bit = new Bit[Most]; public Matrix4x4[] m = new Matrix4x4[Most]; public int next, used, moving; public bool flat; }
    Heap[] heaps;

    public void Ready()
    {
        Main = this;
        if (heaps != null) return;
        // each is one across; its own size is given as it is thrown
        heaps = new[]
        {
            new Heap { mesh = Slab(new[] { new Vector2(-.62f, -.35f), new Vector2(.7f, -.22f), new Vector2(-.12f, .58f) }, false), mat = glass, flat = true },
            new Heap { mesh = Slab(new[] { new Vector2(-.5f, -.42f), new Vector2(.38f, -.5f), new Vector2(.56f, .16f), new Vector2(-.1f, .5f) }, false), mat = glass, flat = true },
            new Heap { mesh = Slab(new[] { new Vector2(-.5f, -.45f), new Vector2(.45f, -.5f), new Vector2(.5f, .42f), new Vector2(-.42f, .5f) }, false), mat = glass, flat = true },
            new Heap { mesh = Slab(new[] { new Vector2(-.5f, -.30f), new Vector2(-.1f, -.48f), new Vector2(.5f, -.36f), new Vector2(.42f, .34f), new Vector2(-.2f, .5f), new Vector2(-.46f, .22f) }, true), mat = wood, flat = true },
            new Heap { mesh = Slab(new[] { new Vector2(-.5f, -.42f), new Vector2(.2f, -.5f), new Vector2(.5f, -.1f), new Vector2(.3f, .46f), new Vector2(-.38f, .5f) }, true), mat = bark, flat = true },
            new Heap { mesh = Slab(new[] { new Vector2(-.5f, -.08f), new Vector2(.5f, 0), new Vector2(-.5f, .08f) }, false), mat = leaf, flat = true },
        };
    }
    void Awake() => Ready();

    // a flat piece lying on the ground plane; a chip is thin where the blade went in
    static Mesh Slab(Vector2[] rim, bool wedge)
    {
        var v = new List<Vector3>(); var f = new List<int>(); var uv = new List<Vector2>();
        int n = rim.Length;
        float Up(Vector2 p) => wedge ? .5f * Mathf.Clamp01(.62f - p.x) : .5f;
        void Face(params Vector3[] q)
        {
            int b = v.Count;
            foreach (var p in q) { v.Add(p); uv.Add(new Vector2(p.x + .5f, p.z + .5f)); }
            for (int i = 1; i + 1 < q.Length; i++) { f.Add(b); f.Add(b + i); f.Add(b + i + 1); }
        }
        var top = new Vector3[n]; var low = new Vector3[n];
        for (int i = 0; i < n; i++) { top[n - 1 - i] = new Vector3(rim[i].x, Up(rim[i]), rim[i].y); low[i] = new Vector3(rim[i].x, -Up(rim[i]), rim[i].y); }
        Face(top); Face(low);
        for (int i = 0; i < n; i++)
        {
            Vector2 a = rim[i], b = rim[(i + 1) % n];
            Face(new Vector3(a.x, -Up(a), a.y), new Vector3(a.x, Up(a), a.y), new Vector3(b.x, Up(b), b.y), new Vector3(b.x, -Up(b), b.y));
        }
        var m = new Mesh { name = "bit" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(f, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    // size: long, thick, wide; after: how long it still hangs where it is
    public void Throw(Kind kind, Vector3 at, Vector3 vel, Vector3 size, float after = 0)
    {
        Ready();
        var h = heaps[(int)kind];
        int i = h.next;
        h.next = (i + 1) % Most;
        h.used = Mathf.Max(h.used, i + 1);
        var b = new Bit { at = at, vel = vel, size = size, axis = Random.onUnitSphere, spin = Random.Range(180, 1100f) / (1 + size.x * 8), turn = Random.rotation, wait = after, normal = Vector3.up, used = true };
        // where it will come down: a wall on the way stops it there
        float rise = Mathf.Max(0, vel.y), high = Physics.Raycast(at, Vector3.down, out var g, 30, Glass.Seen, QueryTriggerInteraction.Ignore) ? g.distance : 1;
        b.floor = g.collider ? g.point.y : at.y - 1;
        if (g.collider) b.normal = g.normal;
        float t = (vel.y + Mathf.Sqrt(Mathf.Max(0, vel.y * vel.y + 2 * Gravity * Mathf.Max(.01f, high)))) / Gravity;
        Vector3 go = new Vector3(vel.x, 0, vel.z) * t;
        float far = go.magnitude;
        if (far > .12f)
        {
            if (Physics.Raycast(at + Vector3.up * .01f, go / far, out var w, far, Glass.Seen, QueryTriggerInteraction.Ignore) && !w.rigidbody) { float k = Mathf.Max(0, w.distance - .05f) / far; b.vel.x *= k; b.vel.z *= k; go *= k; }
            if (Physics.Raycast(at + go + Vector3.up * (rise * rise / (2 * Gravity) + .02f), Vector3.down, out var d, 30, Glass.Seen, QueryTriggerInteraction.Ignore)) { b.floor = d.point.y; b.normal = d.normal; }
        }
        if (b.normal.y < .3f) b.normal = Vector3.up;
        h.bit[i] = b;
        h.m[i] = Matrix4x4.TRS(at, b.turn, size);
        h.moving++;
    }

    void Update() => Tick(Time.deltaTime);
    public void Tick(float dt)
    {
        if (heaps == null) return;
        foreach (var h in heaps)
        {
            if (h.moving == 0) continue;
            h.moving = 0;
            for (int i = 0; i < h.used; i++)
            {
                ref Bit b = ref h.bit[i];
                if (b.lies || !b.used) continue;
                h.moving++;
                if ((b.wait -= dt) > 0) continue;
                b.vel.y -= Gravity * dt;
                // a needle or a thin chip is held up by the air
                if (h.mat == leaf) b.vel *= 1 - Mathf.Min(1, 2.6f * dt);
                b.at += b.vel * dt;
                b.turn = Quaternion.AngleAxis(b.spin * dt, b.axis) * b.turn;
                float lie = b.floor + (h.flat ? b.size.y * .5f : Mathf.Min(b.size.x, b.size.z) * .5f) + .001f;
                if (b.at.y < lie && b.vel.y < 0)
                {
                    b.at.y = lie;
                    float up = -b.vel.y * (h.mat == glass ? .28f : .22f);
                    b.vel = new Vector3(b.vel.x * .55f, up, b.vel.z * .55f);
                    b.spin *= .5f;
                    if (++b.bounced > 3 || up < .35f)
                    {
                        b.lies = true;
                        Vector3 a = Vector3.ProjectOnPlane(b.turn * Vector3.right, b.normal);
                        b.turn = Quaternion.LookRotation(a.sqrMagnitude > .01f ? a : Vector3.Cross(b.normal, Vector3.right), b.normal);
                    }
                }
                h.m[i] = Matrix4x4.TRS(b.at, b.turn, b.size);
            }
        }
    }

    public void Draw(Camera cam)
    {
        if (heaps == null) return;
        var all = new Bounds(cam.transform.position, Vector3.one * 600);
        foreach (var h in heaps)
        {
            if (h.used == 0) continue;
            bool clear = h.mat == glass;
            Graphics.RenderMeshInstanced(new RenderParams(h.mat) { camera = cam, worldBounds = all, receiveShadows = !clear, shadowCastingMode = clear ? ShadowCastingMode.Off : ShadowCastingMode.On }, h.mesh, 0, h.m, h.used);
        }
    }
    // for checks: how many of a kind there are, and how many of them lie still
    public (int all, int still, float low) Count(Kind kind)
    {
        if (heaps == null) return default;
        int n = 0, s = 0;
        float low = 99;
        var h = heaps[(int)kind];
        for (int i = 0; i < h.used; i++) if (h.bit[i].used) { n++; if (h.bit[i].lies) { s++; low = Mathf.Min(low, h.bit[i].at.y); } }
        return (n, s, low);
    }
}
