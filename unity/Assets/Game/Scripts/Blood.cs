using System.Collections.Generic;
using UnityEngine;

// A flesh hit, as in dead (packages/client/src/render/blood.ts) and 00 (fx/blood.ts), with their numbers: a loose spray back at the shot, a
// bigger one out of the far side, a breath of mist; the wall behind and the floor below catch it as it arrives, a few drips come late, and
// a dead body leaves a pool that spreads and dries.
public class Blood : MonoBehaviour
{
    public Material stain, drop;
    public static Blood Main;
    const float Gravity = 16, Fly = 8, Wall = 4.5f, Down = 3.5f, Lift = .010f;
    const int Cap = 320, PoolCell = 7, Cells = 7;
    struct Due { public float at; public Vector3 pos, normal; public float size, alpha; }
    readonly List<Due> due = new List<Due>();
    readonly Vector3[] v = new Vector3[Cap * 4], n = new Vector3[Cap * 4];
    readonly Vector4[] t = new Vector4[Cap * 4], life = new Vector4[Cap * 4], corner = new Vector4[Cap * 4];
    readonly Vector2[] uv = new Vector2[Cap * 4];
    readonly Color[] c = new Color[Cap * 4];
    [System.NonSerialized] public ParticleSystem drops, mist;
    Mesh mesh;
    Material wet;
    float now;
    int next;
    bool dirty;
    public int Stains { get; private set; }
    static readonly RaycastHit[] met = new RaycastHit[16];

    void Awake() { Ready(); }
    public void Ready()
    {
        Main = this;
        if (mesh) return;
        drops = System("Blood drops", Gravity, 1.45f, 400);
        mist = System("Blood mist", .4f, 3.5f, 80);
        var o = new GameObject("Blood", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
        mesh = new Mesh { name = "blood" };
        mesh.MarkDynamic();
        var tri = new int[Cap * 6];
        for (int i = 0; i < Cap; i++) for (int k = 0; k < 6; k++) tri[i * 6 + k] = i * 4 + new[] { 0, 1, 2, 0, 2, 3 }[k];
        Give();
        mesh.triangles = tri;
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        o.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = o.GetComponent<MeshRenderer>();
        r.sharedMaterial = wet = new Material(stain) { mainTexture = Atlas() };
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void Give() { mesh.vertices = v; mesh.normals = n; mesh.tangents = t; mesh.uv = uv; mesh.SetUVs(1, life); mesh.SetUVs(2, corner); mesh.colors = c; }

    ParticleSystem System(string name, float gravity, float grow, int most)
    {
        var o = new GameObject(name, typeof(ParticleSystem)) { layer = 2 };
        var ps = o.GetComponent<ParticleSystem>();
        ps.Stop();
        var m = ps.main;
        m.loop = m.playOnAwake = false;
        m.gravityModifier = gravity / Mathf.Abs(Physics.gravity.y);
        m.maxParticles = most;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = ps.emission; e.enabled = false;
        var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, grow));
        var f = ps.colorOverLifetime;
        f.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(1, .55f), new GradientAlphaKey(0, 1) });
        f.color = g;
        var r = o.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = drop;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.maxParticleSize = 2;
        return ps;
    }

    static readonly Color Fresh = new Color(.541f, .102f, .063f), Dark = new Color(.329f, .063f, .039f);
    static void Spit(ParticleSystem p, Vector3 at, Vector3 vel, float life, float size, float alpha)
    {
        var k = Color.Lerp(Fresh, Dark, Random.value);
        k.a = alpha;
        p.Emit(new ParticleSystem.EmitParams { position = at, velocity = vel, startLifetime = life, startSize = size, startColor = k }, 1);
    }

    // what stands still under or behind a wound; bodies and loose things catch nothing
    static bool Probe(Vector3 from, Vector3 way, float far, out RaycastHit best)
    {
        best = default;
        float least = far + 1;
        int k = Physics.RaycastNonAlloc(from, way, met, far, Feet.World, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < k; i++) if (met[i].distance < least && met[i].distance > 0 && !met[i].collider.attachedRigidbody && !met[i].collider.GetComponentInParent<Person>()) { best = met[i]; least = best.distance; }
        return least <= far;
    }

    public void Wound(Vector3 at, Vector3 dir, float scale = 1)
    {
        Ready();
        dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.forward;
        Vector3 a = Vector3.Cross(dir, Mathf.Abs(dir.y) < .99f ? Vector3.up : Vector3.right).normalized, b = Vector3.Cross(dir, a);
        Vector3 Any(float k) => new Vector3(Random.value - .5f, Random.value - .5f, Random.value - .5f) * k;
        for (int i = 0; i < Mathf.RoundToInt(10 * scale); i++) Spit(drops, at, -dir * Random.Range(1.5f, 3.5f) + Any(2.2f) + Vector3.up * .3f, Random.Range(.3f, .6f), Random.Range(.028f, .07f), .88f);
        for (int i = 0; i < Mathf.RoundToInt(18 * scale); i++)
            Spit(drops, at, (dir + a * ((Random.value - .5f) * .9f) + b * ((Random.value - .5f) * .9f)) * Random.Range(3.5f, 8) + Vector3.up * .3f, Random.Range(.3f, .6f), Random.Range(.028f, .07f), .88f);
        for (int i = 0; i < 3; i++) Spit(mist, at + Any(.12f), new Vector3(dir.x * .7f, .25f, dir.z * .7f) + Any(.3f), Random.Range(.6f, .8f), Random.Range(.16f, .24f), .13f);

        // the wall behind
        if (Probe(at + dir * .06f, dir, Wall, out var w))
        {
            float when = Vector3.Distance(w.point, at) / Fly;
            Later(when, w.point, w.normal, Random.Range(.25f, .5f) * scale, .8f);
            Vector3 p = Vector3.Cross(Mathf.Abs(w.normal.y) > .99f ? Vector3.right : Vector3.up, w.normal).normalized, q = Vector3.Cross(w.normal, p);
            for (int i = 0; i < 2; i++)
            {
                float turn = Random.value * 6.2832f, r = Random.Range(.14f, .34f);
                Later(when + Random.Range(.02f, .08f), w.point + (p * Mathf.Cos(turn) + q * Mathf.Sin(turn)) * r, w.normal, Random.Range(.08f, .18f) * scale, .7f);
            }
        }
        // the floor: with the spray along the shot, then late drips close by
        float line = Mathf.Atan2(dir.z, dir.x);
        for (int i = 0; i < 5; i++)
        {
            bool late = i >= 3;
            float turn = late ? Random.value * 6.2832f : line + (Random.value - .5f) * 2.4f, r = late ? Random.Range(.05f, .5f) : Random.Range(.05f, .85f);
            if (!Probe(at + new Vector3(Mathf.Cos(turn) * r, 0, Mathf.Sin(turn) * r), Vector3.down, Down, out var f)) continue;
            Later(Mathf.Sqrt(2 * f.distance / Gravity) + (late ? Random.Range(.7f, 2) : Random.Range(0, .15f)), f.point, f.normal, Random.Range(.07f, .16f) * scale, late ? .6f : .75f);
        }
    }
    void Later(float after, Vector3 pos, Vector3 normal, float size, float alpha) { if (due.Count < 200) due.Add(new Due { at = now + after, pos = pos, normal = normal, size = size, alpha = alpha }); }

    // what a body leaves where it lies
    public void Pool(Vector3 at)
    {
        Ready();
        if (Probe(at + Vector3.up * .3f, Vector3.down, Down, out var f)) Lay(f.point, f.normal, Random.Range(.7f, 1.2f), .9f, PoolCell, 480, 60, .18f, 8, 90, .004f);
    }

    void Lay(Vector3 at, Vector3 up, float size, float alpha, int cell, float lasts, float fade, float start, float dry, float dried, float over)
    {
        Vector3 a = Vector3.Cross(up, Mathf.Abs(up.y) < .99f ? Vector3.up : Vector3.right).normalized;
        a = Quaternion.AngleAxis(Random.value * 360, up) * a;
        for (int k = 0; k < 4; k++)
        {
            int i = next * 4 + k;
            float x = k == 0 || k == 3 ? 0 : 1, y = k < 2 ? 0 : 1;
            v[i] = at + up * (Lift + over);
            n[i] = up;
            t[i] = new Vector4(a.x, a.y, a.z, 1);
            uv[i] = new Vector2((cell % 4 + x) / 4, (cell / 4 + y) / 2);
            life[i] = new Vector4(now, lasts, fade, alpha);
            corner[i] = new Vector4((x - .5f) * size, (y - .5f) * size, dry, dried);
            c[i] = new Color(start, 0, 0, 1);
        }
        next = (next + 1) % Cap;
        Stains++;
        dirty = true;
    }

    void LateUpdate() { Tick(Time.deltaTime); }
    public void Tick(float dt)
    {
        now += dt;
        for (int i = due.Count - 1; i >= 0; i--)
        {
            var d = due[i];
            if (now < d.at) continue;
            due.RemoveAt(i);
            Lay(d.pos, d.normal, d.size, d.alpha, Random.Range(0, Cells), 240, 25, 1, 4, 40, 0);
        }
        if (dirty) { Give(); dirty = false; }
        if (wet) wet.SetFloat("_Now", now);
    }

    // dead's splatter shapes, drawn by its own rule and its own dice
    static Texture2D Atlas()
    {
        const int Cell = 64, W = 256, H = 128;
        const float R = Cell / 2 - 3;
        var px = new Color32[W * H];
        for (int cell = 0; cell < 8; cell++)
        {
            uint s = (uint)(0xb10d + cell * 7919);
            float Dice()
            {
                unchecked
                {
                    s += 0x9e3779b9;
                    uint q = s ^ (s >> 16);
                    q *= 0x21f0aaad; q ^= q >> 15; q *= 0x735a2d97; q ^= q >> 15;
                    return q / 4294967296f;
                }
            }
            var blobs = new List<Vector3>();
            void Put(int count, float d0, float d1, float r0, float r1)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = Dice() * 6.2831853f, d = (d0 + Dice() * d1) * R;
                    blobs.Add(new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, Mathf.Min((r0 + Dice() * r1) * R, R - d)));
                }
            }
            if (cell == PoolCell) { Put(7, 0, .42f, .3f, .3f); Put(5, .6f, .3f, .05f, .09f); }
            else { Put(4 + (int)(Dice() * 4), 0, .3f, .14f, .2f); Put(8 + (int)(Dice() * 8), .45f, .48f, .025f, .06f); }
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    var p = new Vector2(x + .5f - Cell / 2, y + .5f - Cell / 2);
                    float a = 0;
                    foreach (var b in blobs) a = Mathf.Max(a, Mathf.Clamp01((b.z - Vector2.Distance(p, b)) / 1.8f));
                    px[(cell / 4 * Cell + y) * W + cell % 4 * Cell + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
        }
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "blood", wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
