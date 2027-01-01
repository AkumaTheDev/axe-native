using UnityEngine;
using UnityEngine.Rendering;

// What the car's tyres leave behind: black rubber where they slide on tarmac, ruts in the soil, brown prints for a while when they come back
// on to the road; and the soil that spinning and sliding wheels throw up.
public class Tracks : MonoBehaviour
{
    public Material mark;
    public ParticleSystem clods, dust;
    const int Long = 220;
    const float Wide = .135f * Car.Big;
    Mesh mesh;
    GameObject body;
    readonly Vector3[] v = new Vector3[4 * Long * 4];
    readonly Color32[] c = new Color32[4 * Long * 4];
    readonly Vector2[] uv = new Vector2[4 * Long * 4];
    struct Foot { public bool on; public Vector3 at, left, right; public Color32 was; public float way, mud, owed, owedDust; public int next; }
    readonly Foot[] feet = new Foot[4];
    // for the checks: how many marks were made, and how much was thrown
    public int Made { get; private set; }
    public int Thrown { get; private set; }

    void Setup()
    {
        if (mesh) return;
        mesh = new Mesh { name = "tracks", indexFormat = IndexFormat.UInt32 };
        mesh.MarkDynamic();
        var t = new int[4 * Long * 6];
        for (int i = 0; i < 4 * Long; i++) { int a = i * 4, q = i * 6; t[q] = a; t[q + 1] = a + 2; t[q + 2] = a + 1; t[q + 3] = a + 1; t[q + 4] = a + 2; t[q + 5] = a + 3; }
        mesh.vertices = v; mesh.colors32 = c; mesh.uv = uv; mesh.SetTriangles(t, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        body = new GameObject("Tracks", typeof(MeshFilter), typeof(MeshRenderer));
        body.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = body.GetComponent<MeshRenderer>();
        r.sharedMaterial = mark;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }
    void OnDestroy() { if (!mesh) return; if (Application.isPlaying) { Destroy(mesh); Destroy(body); } else { DestroyImmediate(mesh); DestroyImmediate(body); } }

    public void Show(Car car, float dt)
    {
        if (dt <= 0 || !mark || car.body.isKinematic) return;
        Setup();
        bool changed = false;
        Vector3 up = car.transform.up;
        for (int i = 0; i < 4; i++)
        {
            var t = car.tyres[i];
            ref var f = ref feet[i];
            bool road = t.Grounded && Tarmac.Is(t.hit.collider), soil = t.Grounded && !road && Named.Ground(t.hit.collider);
            if (!road && !soil || t.load < 500) { f.on = false; continue; }
            Vector3 at = t.hit.point, n = t.hit.normal, ahead = Vector3.ProjectOnPlane(Quaternion.AngleAxis(t.turn, up) * car.transform.forward, n).normalized, side = Vector3.Cross(n, ahead);
            Vector3 go = car.body.GetPointVelocity(at);
            float along = Vector3.Dot(go, ahead), fast = go.magnitude, press = Mathf.Clamp(t.load / (car.Mass * 9.81f / 4), .3f, 1.7f), slides = fast < .3f && Mathf.Abs(t.spin) < 1 ? 0 : t.Slides;
            // a rolling tyre always slips a little; what is over that leaves rubber
            float black = Mathf.InverseLerp(1.1f, 5, slides) * press, rut = Mathf.Clamp01(.62f + .5f * Mathf.InverseLerp(.6f, 4, slides)) * Mathf.Min(1, press);
            f.mud = soil ? Mathf.MoveTowards(f.mud, 1, fast * dt / 4) : Mathf.MoveTowards(f.mud, 0, Mathf.Max(fast, Mathf.Abs(t.spin * car.Round)) * dt / 28);
            // red: rubber or soil; alpha: how strong
            float a = soil ? rut : Mathf.Max(black, f.mud * f.mud * .55f);
            var col = new Color32((byte)(soil || f.mud * .5f > black ? 255 : 0), 0, 0, (byte)(Mathf.Clamp01(a) * 235));
            if (a < .02f) f.on = false;
            else
            {
                Vector3 p = at + n * .012f;
                // the mark lies across the way it goes, as wide as the tyre is that way
                Vector3 d = f.on ? p - f.at : ahead;
                float far = d.magnitude, step = .22f + fast * .018f;
                if (!f.on || far > step)
                {
                    if (far > 1e-4f) d /= far;
                    Vector3 across = Vector3.Cross(n, d);
                    if (Vector3.Dot(across, side) < 0) across = -across;
                    float w = Wide * (1 + .45f * (1 - Mathf.Abs(Vector3.Dot(across, side))));
                    Vector3 l = p - across * w, r = p + across * w;
                    if (f.on && far < step + 4)
                    {
                        int q = (i * Long + f.next) * 4;
                        v[q] = f.left; v[q + 1] = f.right; v[q + 2] = l; v[q + 3] = r;
                        c[q] = c[q + 1] = f.was; c[q + 2] = c[q + 3] = col;
                        uv[q] = new Vector2(0, f.way); uv[q + 1] = new Vector2(1, f.way); uv[q + 2] = new Vector2(0, f.way + far); uv[q + 3] = new Vector2(1, f.way + far);
                        f.next = (f.next + 1) % Long;
                        f.way = (f.way + far) % 512;
                        Made++;
                        changed = true;
                    }
                    f.on = true; f.at = p; f.left = l; f.right = r; f.was = col;
                }
            }
            if (soil || f.mud > .25f) Throw(car, ref f, t, at, n, ahead, side, go, along, fast, slides, soil ? 1 : f.mud * .35f, dt);
        }
        if (changed) { mesh.vertices = v; mesh.colors32 = c; mesh.uv = uv; }
        // (in the editor nothing moves by itself)
        if (!Application.isPlaying) { clods.Simulate(dt, false, false, false); dust.Simulate(dt, false, false, false); }
    }

    // clods go the way the rubber drags them: backwards from a spinning wheel, sideways from one that slides; a little always flies from fast ones
    void Throw(Car car, ref Foot f, Tyre t, Vector3 at, Vector3 n, Vector3 ahead, Vector3 side, Vector3 go, float along, float fast, float slides, float much, float dt)
    {
        float spins = t.spin * car.Round - along, across = Vector3.Dot(go, side);
        float hard = Mathf.InverseLerp(.7f, 5, slides), rolls = Mathf.InverseLerp(5, 28, fast);
        f.owed += (hard * 190 + rolls * 26) * much * dt;
        f.owedDust += (hard * 22 + rolls * 9) * much * dt;
        Vector3 drag = Vector3.ClampMagnitude(-ahead * (spins * .55f) + side * (across * .45f), 9), behind = at - ahead * (car.Round * .55f) + n * .05f;
        for (int guard = 0; f.owed > 1 && guard < 5; f.owed--, guard++)
        {
            float s = Random.value;
            clods.Emit(new ParticleSystem.EmitParams
            {
                position = behind + side * Random.Range(-Wide, Wide),
                velocity = go * Random.Range(.25f, .6f) + drag * Random.Range(.4f, 1.1f) + n * Random.Range(1f, 2.4f + 2.6f * hard) + Random.insideUnitSphere * .7f,
                startSize3D = new Vector3(Random.Range(.6f, 1.3f), Random.Range(.4f, .9f), Random.Range(.6f, 1.2f)) * Mathf.Lerp(.016f, .085f, s * s * s),
                rotation3D = Random.insideUnitSphere * 180, angularVelocity3D = Random.insideUnitSphere * 500,
                startLifetime = Random.Range(.5f, 1.1f),
            }, 1);
            Thrown++;
        }
        for (int guard = 0; f.owedDust > 1 && guard < 2; f.owedDust--, guard++)
            dust.Emit(new ParticleSystem.EmitParams
            {
                position = behind + Random.insideUnitSphere * .1f, velocity = go * .22f + drag * .25f + n * Random.Range(.3f, 1.1f),
                startSize = Random.Range(.16f, .34f), startLifetime = Random.Range(.7f, 1.5f), rotation = Random.value * 360,
                startColor = new Color(.40f, .31f, .22f, .30f + .40f * hard),
            }, 1);
        f.owed = Mathf.Min(f.owed, 3); f.owedDust = Mathf.Min(f.owedDust, 2);
    }
}
