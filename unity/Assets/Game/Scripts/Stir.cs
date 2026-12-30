using UnityEngine;

// What passes through the plants bends them. Round the player lies a fine net of springs: legs part the grass, it swings back and comes to rest,
// and where a foot, a body or a tree came down it stays pressed and rises again slowly. The shaders of the plants read the net (Stir.cginc).
public class Stir
{
    // the net moves with him, and wraps round: a cell keeps its place in the arrays for as long as it is near
    const int N = 128, Mask = N - 1;
    const float Cell = .125f, Size = N * Cell;
    // the grass: about 1.7 swings a second, still after three or four; boughs are heavier. How long pressed grass takes to rise
    const float Quick = 10.5f, Loss = 3.4f, Slow = 7.2f, SlowLoss = 1.9f, Rise = 9, Most = 1.3f, Still = .002f;

    // how far it leans now (an angle), how fast that changes, and the lean it comes to rest at
    readonly Vector2[] lean = new Vector2[N * N], turn = new Vector2[N * N], rest = new Vector2[N * N];
    // the boughs: metres, metres a second, and how high up the push was
    readonly Vector3[] off = new Vector3[N * N], speed = new Vector3[N * N];
    readonly float[] high = new float[N * N];
    readonly bool[] low = new bool[N], up = new bool[N];
    readonly ushort[] lowMap = new ushort[N * N * 4], highMap = new ushort[N * N * 4];
    readonly Collider[] near = new Collider[128];
    Texture2D lowTex, highTex;
    int cx = int.MinValue, cz, beat;
    Body body;
    Transform hips, head;
    readonly Transform[] foot = new Transform[2];
    readonly Vector3[] was = new Vector3[10];
    static readonly int At = Shader.PropertyToID("_StirAt"), Low = Shader.PropertyToID("_StirLow"), High = Shader.PropertyToID("_StirHigh");

    static int Of(int x, int z) => (z & Mask) * N + (x & Mask);
    static int Cells(float v) => Mathf.FloorToInt(v / Cell);
    public Vector2 Lean(Vector3 p) => lean[Of(Cells(p.x), Cells(p.z))];
    public Vector2 Pressed(Vector3 p) => rest[Of(Cells(p.x), Cells(p.z))];
    public Vector3 Off(Vector3 p) => off[Of(Cells(p.x), Cells(p.z))];
    // how far anything is still bent that lies farther than this from there
    public float Restless(Vector3 from, float past)
    {
        float m = 0;
        for (int z = cz - N / 2; z < cz + N / 2; z++)
            for (int x = cx - N / 2; x < cx + N / 2; x++)
                if (new Vector2((x + .5f) * Cell - from.x, (z + .5f) * Cell - from.z).sqrMagnitude > past * past) { int i = Of(x, z); m = Mathf.Max(m, lean[i].magnitude + off[i].magnitude); }
        return m;
    }

    void Centre(Vector3 at)
    {
        int x = Cells(at.x), z = Cells(at.z);
        if (x == cx && z == cz) return;
        bool all = cx == int.MinValue || Mathf.Abs(x - cx) >= N || Mathf.Abs(z - cz) >= N;
        if (all) for (int i = 0; i < N * N; i++) Clear(i);
        else
        {
            // what comes into the net on one side was on the other
            for (int a = Mathf.Min(x, cx); a < Mathf.Max(x, cx); a++) for (int j = 0; j < N; j++) Clear(Of(a + N / 2, j));
            for (int a = Mathf.Min(z, cz); a < Mathf.Max(z, cz); a++) for (int i = 0; i < N; i++) Clear(Of(i, a + N / 2));
        }
        cx = x; cz = z;
        for (int j = 0; j < N; j++) low[j] = up[j] = true;
    }
    void Clear(int i) { lean[i] = turn[i] = rest[i] = Vector2.zero; off[i] = speed[i] = Vector3.zero; high[i] = 0; }

    // the cells of a round patch that lie in the net
    delegate void Each(int i, Vector2 away, float far);
    void Round(Vector3 at, float r, bool[] live, Each each)
    {
        for (int z = Mathf.Max(Cells(at.z - r), cz - N / 2); z <= Mathf.Min(Cells(at.z + r), cz + N / 2 - 1); z++)
        {
            bool any = false;
            for (int x = Mathf.Max(Cells(at.x - r), cx - N / 2); x <= Mathf.Min(Cells(at.x + r), cx + N / 2 - 1); x++)
            {
                var d = new Vector2((x + .5f) * Cell - at.x, (z + .5f) * Cell - at.z);
                float far = d.magnitude;
                if (far >= r) continue;
                any = true;
                each(Of(x, z), d, far);
            }
            if (any) live[z & Mask] = true;
        }
    }

    // something this wide goes through the grass: out of its way, and along with it; `press` of it stays down
    public void Brush(Vector3 at, Vector3 v, float r, float strong, float press, float dt)
    {
        if (strong <= 0 || dt <= 0) return;
        Vector2 along = Vector2.ClampMagnitude(new Vector2(v.x, v.z) * .25f, .8f);
        float soon = 1 - Mathf.Exp(-24 * dt), sink = press * (1 - Mathf.Exp(-14 * dt));
        Round(at, r, low, (i, d, far) =>
        {
            float k = Mathf.SmoothStep(0, 1, (1 - far / r) * 1.7f) * strong;
            Vector2 way = d / r + along;
            way = way.sqrMagnitude > .0004f ? way.normalized : Vector2.right;
            Vector2 to = way * (k * Most);
            if (Vector2.Dot(lean[i], way) < k * Most)
            {
                Vector2 now = Vector2.Lerp(lean[i], to, soon * Mathf.Clamp01(k * 3));
                turn[i] = Vector2.ClampMagnitude(Vector2.Lerp(turn[i], (now - lean[i]) / dt, .3f), 7);
                lean[i] = now;
            }
            rest[i] = Vector2.Lerp(rest[i], to, sink * k);
        });
    }

    // something this wide goes through the boughs
    public void Part(Vector3 at, Vector3 v, float r, float dt)
    {
        if (dt <= 0) return;
        Vector3 with = Vector3.ClampMagnitude(v * .05f, .22f);
        float soon = 1 - Mathf.Exp(-20 * dt);
        Round(at, r, up, (i, d, far) =>
        {
            if (off[i].sqrMagnitude < .0004f) high[i] = at.y; else high[i] = Mathf.Lerp(high[i], at.y, soon);
            float k = Mathf.Clamp01((1 - far / r) * 2.5f);
            Vector2 way = d / Mathf.Max(far, .02f) * Mathf.Min(r - far, .34f);
            Vector3 to = (new Vector3(way.x, 0, way.y) + with) * k, now = Vector3.Lerp(off[i], to, soon * k);
            speed[i] = Vector3.ClampMagnitude(Vector3.Lerp(speed[i], (now - off[i]) / dt, .3f), 4);
            off[i] = now;
        });
    }

    // wind from one point: the jet's, for as long as it blows
    void Blow(Vector3 at, float r, float strong, float dt)
    {
        float t = beat * .37f;
        Round(at, r, low, (i, d, far) =>
        {
            float k = 1 - far / r, gust = .65f + .35f * Mathf.Sin(t + far * 9 + d.x * 5);
            turn[i] += d / Mathf.Max(far, .05f) * (k * gust * strong * dt);
        });
    }

    // a burst: all of it is thrown outwards, and close by it stays down
    public void Blast(Vector3 at, float reach)
    {
        if (cx == int.MinValue) return;
        float over = at.y - Land.H(at.x, at.z), low_ = Mathf.Clamp01(1.4f - over / reach);
        reach *= 1.5f;
        Round(at, reach, low, (i, d, far) =>
        {
            float k = (1 - far / reach) * low_;
            Vector2 way = d / Mathf.Max(far, .05f);
            turn[i] += way * (13 * k);
            rest[i] = Vector2.Lerp(rest[i], way * Most, Mathf.Clamp01(k * 1.8f - .35f));
        });
        Round(at, reach, up, (i, d, far) =>
        {
            float k = 1 - far / reach;
            if (off[i].sqrMagnitude < .0004f) high[i] = at.y + .5f;
            speed[i] += new Vector3(d.x, far * .4f, d.y) / Mathf.Max(far, .05f) * (5 * k);
        });
    }

    // a felled tree comes down along this line
    public void Crash(Vector3 from, Vector3 along, float length)
    {
        if (cx == int.MinValue) return;
        for (float u = .6f; u < length; u += .4f)
        {
            Vector3 p = from + along * u;
            if (p.y - Land.H(p.x, p.z) < 1.6f) Brush(p, Vector3.zero, .75f, 1, 1, .3f);
        }
    }

    Vector3 Speed(int k, Vector3 at, float dt)
    {
        Vector3 d = at - was[k];
        was[k] = at;
        return d.sqrMagnitude > 1 ? Vector3.zero : Vector3.ClampMagnitude(d / dt, 9);
    }

    public void Tick(Transform who, float dt)
    {
        if (dt <= 0) return;
        dt = Mathf.Min(dt, .05f);
        if (!body)
        {
            body = who.GetComponent<Body>();
            hips = Ik.Find(body.model, "hips"); head = Ik.Find(body.model, "head");
            foot[0] = Ik.Find(body.model, "foot.L"); foot[1] = Ik.Find(body.model, "foot.R");
        }
        beat++;
        Centre(who.position);
        Him(dt);
        if (Tiger.Main) Cat(Tiger.Main, dt);
        if (beat % 3 == 0) Things(who.position, dt * 3);
        int n = Mathf.CeilToInt(dt * 61);
        for (int k = 0; k < n; k++) Swing(dt / n);
        Send();
    }

    void Him(float dt)
    {
        for (int k = 0; k < 2; k++)
        {
            Vector3 p = foot[k].position;
            float over = p.y - Land.H(p.x, p.z);
            Brush(p, Speed(k, p, dt), .3f, Mathf.Clamp01(1.7f - over / .3f), over < .16f ? .75f : .05f, dt);
        }
        Vector3 h = hips.position, v = Speed(2, h, dt);
        float up_ = h.y - Land.H(h.x, h.z);
        Brush(h, v, .48f, Mathf.Clamp01((1.25f - up_) / .5f) * .6f, body.Down ? .8f : .04f, dt);
        Part(Vector3.Lerp(h, head.position, .4f), v, .56f, dt);
        if (!body.Down && body.flight.thrust && up_ < 4) Blow(h, 2.4f, 80 * Mathf.Clamp01(1.25f - up_ / 4), dt);
        // the axe on its way down cuts through what grows there
        Vector3 a = body.arms.AxeHead, av = Speed(3, a, dt);
        if (!body.armed && !body.bare && !body.Down && (av - v).sqrMagnitude > 6) Brush(a, av, .26f, Mathf.Clamp01(1.8f - (a.y - Land.H(a.x, a.z)) / .5f), .1f, dt);
    }

    // the tiger: its paws tread the grass down, its body goes through the ferns and the boughs
    void Cat(Tiger t, float dt)
    {
        if ((t.At - hips.position).sqrMagnitude > Size * Size / 4) return;
        for (int k = 0; k < 4; k++)
        {
            Vector3 p = t.Toe(k), v = Speed(4 + k, p, dt);
            float over = p.y - Land.H(p.x, p.z);
            Brush(p, v, .30f * Tiger.Big, Mathf.Clamp01(1.7f - over / .45f), over < .18f ? .75f : .05f, dt);
        }
        for (int k = 0; k < 2; k++)
        {
            Vector3 p = t.At + t.frame.rotation * new Vector3(0, .62f, k == 0 ? .5f : -.4f) * Tiger.Big, v = Speed(8 + k, p, dt);
            Brush(p, v, .45f * Tiger.Big, Mathf.Clamp01((1.6f - (p.y - Land.H(p.x, p.z))) / .5f) * .6f, .04f, dt);
            Part(p, v, .55f * Tiger.Big, dt);
        }
    }

    // whatever else falls, rolls or is thrown through it
    void Things(Vector3 at, float dt)
    {
        int n = Physics.OverlapSphereNonAlloc(at, Size / 2 - 1, near, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var b = near[i].attachedRigidbody;
            if (!b || b.isKinematic || b.IsSleeping()) continue;
            var box = near[i].bounds;
            Vector3 p = box.center;
            float over = box.min.y - Land.H(p.x, p.z);
            if (over < .5f) Brush(p, b.linearVelocity, Mathf.Clamp(Mathf.Max(box.extents.x, box.extents.z) + .1f, .16f, .8f), Mathf.Clamp01(1.3f - over / .4f), over < .1f ? .7f : .1f, dt);
        }
    }

    void Swing(float h)
    {
        float rise = Mathf.Exp(-h / Rise);
        for (int z = 0; z < N; z++)
        {
            if (low[z])
            {
                bool any = false;
                for (int i = z * N, e = i + N; i < e; i++)
                {
                    Vector2 p = lean[i], v = turn[i], r = rest[i];
                    if (p.x == 0 && p.y == 0 && v.x == 0 && v.y == 0 && r.x == 0 && r.y == 0) continue;
                    v += ((r - p) * (Quick * Quick) - v * Loss) * h;
                    p += v * h;
                    r *= rise;
                    if (p.sqrMagnitude < Still * Still && r.sqrMagnitude < Still * Still && v.sqrMagnitude < 100 * Still * Still) p = v = r = Vector2.zero; else any = true;
                    // no blade goes into the ground
                    if (p.sqrMagnitude > 2) { p = p.normalized * 1.414f; v *= .5f; }
                    lean[i] = p; turn[i] = v; rest[i] = r;
                }
                if (!any) { low[z] = false; Row(z, true); }
            }
            if (up[z])
            {
                bool any = false;
                for (int i = z * N, e = i + N; i < e; i++)
                {
                    Vector3 p = off[i], v = speed[i];
                    if (p.x == 0 && p.z == 0 && v.x == 0 && v.z == 0) continue;
                    v += (p * (-Slow * Slow) - v * SlowLoss) * h;
                    p += v * h;
                    if (p.sqrMagnitude < Still * Still && v.sqrMagnitude < 50 * Still * Still) p = v = Vector3.zero; else any = true;
                    off[i] = p; speed[i] = v;
                }
                if (!any) { up[z] = false; Row(z, false); }
            }
        }
    }

    bool lowNew, highNew;
    void Row(int z, bool ground)
    {
        for (int i = z * N, e = i + N; i < e; i++)
        {
            int q = i * 4;
            if (ground) { lowMap[q] = Mathf.FloatToHalf(lean[i].x); lowMap[q + 1] = Mathf.FloatToHalf(lean[i].y); }
            else { highMap[q] = Mathf.FloatToHalf(off[i].x); highMap[q + 1] = Mathf.FloatToHalf(off[i].y); highMap[q + 2] = Mathf.FloatToHalf(off[i].z); highMap[q + 3] = Mathf.FloatToHalf(high[i]); }
        }
        if (ground) lowNew = true; else highNew = true;
    }
    static Texture2D Map(string name) => new Texture2D(N, N, TextureFormat.RGBAHalf, false, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
    void Send()
    {
        if (!lowTex) { lowTex = Map("bent grass"); highTex = Map("bent boughs"); lowNew = highNew = true; }
        for (int z = 0; z < N; z++) { if (low[z]) Row(z, true); if (up[z]) Row(z, false); }
        if (lowNew) { lowTex.SetPixelData(lowMap, 0); lowTex.Apply(false); }
        if (highNew) { highTex.SetPixelData(highMap, 0); highTex.Apply(false); }
        lowNew = highNew = false;
        Shader.SetGlobalTexture(Low, lowTex);
        Shader.SetGlobalTexture(High, highTex);
        Shader.SetGlobalVector(At, new Vector4((cx + .5f) * Cell, (cz + .5f) * Cell, 1 / Size, Size / 2 - .25f));
    }
}
