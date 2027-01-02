using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Item = Greens.Item;

// The forest round him, made as he goes: squares of ground 16 m wide with everything that grows on them, solid near him, drawn as
// far as the mist lets him see, forgotten behind him. What a square holds comes from its place alone (Land.cs).
[DefaultExecutionOrder(-20)]
public partial class World : MonoBehaviour
{
    public static World Main;
    public Greens greens;
    public GameObject[] trees;
    public GameObject shop, fort, lookout, ware, store, yard, two, dip, mall, king;
    public GameObject[] rooms;
    public Material ground;
    public ParticleSystem spores;
    public Transform who;
    // where he starts, for the glow and the first plants
    const int Cells = 32, Seen = 4, Solid = 2, Tall = 2;
    const float Size = Land.Chunk, Cell = Size / Cells;

    class Square
    {
        public int x, z, id;
        public bool road;
        public GameObject body;
        // wide: with a quarter of the points, for far off
        public Mesh mesh, wide;
        public bool coarse;
        public float[] h;
        public Bounds box;
        // what stands on it or near it, and the look of its ground until the graphics chip has it
        public readonly List<Land.Spot> plots = new List<Land.Spot>();
        public Skin skin;
        public float lo, hi;
        // how many of its rocks are solid
        public int firmed;
        public List<Item> items = new List<Item>();
        public readonly List<Item> hard = new List<Item>();
        public readonly List<Land.Tree> trees = new List<Land.Tree>();
        public readonly List<float> treeY = new List<float>();
        public readonly List<Vector4> glow = new List<Vector4>();
        public readonly List<GameObject> solids = new List<GameObject>();
        public readonly List<ChopTree> live = new List<ChopTree>();
        public bool solid;
        // worked out beside the game, before he gets there
        public Task<float[]> firm;
        public int grown;
    }
    class FarBlock { public readonly List<Matrix4x4>[] at = new List<Matrix4x4>[16]; public Bounds box; public FarBlock() { for (int i = 0; i < 16; i++) at[i] = new List<Matrix4x4>(); } }

    readonly Dictionary<long, Square> squares = new Dictionary<long, Square>();
    readonly Dictionary<long, FarBlock> far = new Dictionary<long, FarBlock>();
    readonly Dictionary<long, Site> sites = new Dictionary<long, Site>();
    readonly HashSet<long> cut = new HashSet<long>();
    readonly List<Land.Spot> near = new List<Land.Spot>(), plots = new List<Land.Spot>();
    readonly List<long> gone = new List<long>();
    readonly List<float> rungs = new List<float>();
    readonly Plane[] view = new Plane[6];
    readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
    int ids = 1, cx = int.MaxValue, cz;
    Moves moves;
    Transform holder;
    Mesh apron;
    int apronX = int.MaxValue, apronZ;
    static int[] tris;
    static readonly int High = Shader.PropertyToID("_AxeHigh");
    float inside;

    void Awake() { Main = this; }
    // the dispensary, while he is anywhere near it
    public Site Ware { get { foreach (var s in sites.Values) if (s && s.ware) return s; return null; } }
    public MallYard Yard { get { return sites.TryGetValue(Land.Mall.id, out var s) && s ? s.GetComponent<MallYard>() : null; } }
    // the shop of the mall with this number, while it is there
    public Site Room(int k) => sites.TryGetValue(Mall.Rooms[k].spot.id, out var s) && s ? s : null;
    public Site Dip { get { foreach (var s in sites.Values) if (s && s.dip) return s; return null; } }
    public Site King { get { foreach (var s in sites.Values) if (s && s.king) return s; return null; } }
    public Site Two { get { foreach (var s in sites.Values) if (s && s.two) return s; return null; } }
    public Site Store { get { foreach (var s in sites.Values) if (s && s.store) return s; return null; } }
    public Site Shop { get { foreach (var s in sites.Values) if (s && s.shop) return s; return null; } }

    // the whole round of him at once: at the start, and for the check pictures
    public void Fill(Vector3 at, Moves m)
    {
        Main = this;
        moves = m;
        greens.Setup();
        if (!holder) { holder = new GameObject("Squares").transform; holder.SetParent(transform, false); }
        wides ??= System.Array.ConvertAll(greens.kinds, k => { var b = k.mesh[0].bounds; return new Vector2(b.extents.x + Mathf.Abs(b.center.x), b.extents.z + Mathf.Abs(b.center.z)).magnitude; });
        Centre(at);
        while (Work(at, true)) { }
        if (tarmac) tarmac.Lay(at, true);
        Apron(at, true);
        Physics.SyncTransforms();
    }

    void Centre(Vector3 at)
    {
        int x = Mathf.FloorToInt(at.x / Size), z = Mathf.FloorToInt(at.z / Size);
        if (x == cx && z == cz) return;
        cx = x; cz = z;
        gone.Clear();
        foreach (var s in squares.Values)
        {
            int d = Mathf.Max(Mathf.Abs(s.x - cx), Mathf.Abs(s.z - cz));
            if (d > Solid + 1) Soften(s);
            if (d > Tall + 1 && s.grown > 0) { foreach (var t in s.live) if (t) Gone(t.gameObject); s.live.Clear(); s.grown = 0; }
            if (d > Seen + 1) { s.firm.Wait(); Gone(s.body); Gone(s.mesh); if (s.wide) Gone(s.wide); gone.Add(Land.Key(s.x, s.z)); Back(s); }
        }
        foreach (long k in gone) squares.Remove(k);
        gone.Clear();
        Unneeded();
        foreach (var f in far) if ((f.Value.box.center - at).magnitude > 420) gone.Add(f.Key);
        foreach (long k in gone) far.Remove(k);
        gone.Clear();
        foreach (var s in sites) if (!s.Value || (s.Key == Land.Mall.id ? Land.Out(Land.Mall, at.x, at.z) > 125 : s.Value.room == 0 && (s.Value.transform.position - at).magnitude > 150)) gone.Add(s.Key);
        for (int k = 0; k < Mall.Rooms.Length; k++) { var r = Mall.Rooms[k].spot; if (sites.ContainsKey(r.id) && Land.Out(r, at.x, at.z) > Mall.Goes) { gone.Add(r.id); var y = Yard; if (y) y.plugs[k].SetActive(true); } }
        foreach (long k in gone) { if (sites[k]) { if (moves != null) sites[k].Forget(moves); Gone(sites[k].gameObject); } sites.Remove(k); }
    }
    static void Gone(Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    // the next thing that is missing, the nearest first; false when nothing is
    string did;
    // (whole: all of it here and now, for the start and the check pictures; while he plays the squares are worked out beside the game)
    readonly Dictionary<long, Task<Square>> coming = new Dictionary<long, Task<Square>>();
    // those he has turned away from while they were worked out
    void Unneeded()
    {
        gone.Clear();
        foreach (var p in coming) if (p.Value.IsCompleted) { var s = p.Value.Result; if (Mathf.Max(Mathf.Abs(s.x - cx), Mathf.Abs(s.z - cz)) > Seen) gone.Add(p.Key); }
        foreach (long k in gone) coming.Remove(k);
        gone.Clear();
    }
    void Send(long k, int x, int z) => coming[k] = Task.Run(() => Plan(x, z));
    bool rush;
    bool Work(Vector3 at, bool whole)
    {
        if (coming.Count > 2) Unneeded();
        Land.Near(at.x, at.z, 95, near);
        foreach (var s in near)
        {
            if (!sites.ContainsKey(s.id)) { did = "building"; Build(s); return true; }
            did = "walls";
            if (moves != null && sites[s.id].Tell(moves)) return true;
        }
        // the mall's shops, each when he comes near it: first its floors, and then the board in its doorway goes
        if (Land.Out(Land.Mall, at.x, at.z) < Mall.Comes && Yard)
            for (int k = 0; k < Mall.Rooms.Length; k++)
            {
                var r = Mall.Rooms[k].spot;
                if (Land.Out(r, at.x, at.z) > Mall.Comes) continue;
                did = "room";
                if (!sites.TryGetValue(r.id, out var room))
                {
                    room = sites[r.id] = Instantiate(rooms[k], Mall.At(0, 63, 0), Quaternion.identity).GetComponent<Site>();
                    room.room = k + 1; room.id = ids++; room.spare = ids++;
                    return true;
                }
                if (moves != null && room.Tell(moves)) return true;
                if (Yard.plugs[k].activeSelf) Yard.plugs[k].SetActive(false);
            }
        for (int r = 0; r <= Seen; r++)
            for (int j = -r; j <= r; j++)
                for (int i = -r; i <= r; i++)
                {
                    if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != r) continue;
                    long k = Land.Key(cx + i, cz + j);
                    if (!squares.TryGetValue(k, out var s))
                    {
                        if (whole) { squares[k] = Make(k, cx + i, cz + j); return true; }
                        if (coming.TryGetValue(k, out var c)) { if (c.IsCompleted) { did = "square"; squares[k] = Make(k, cx + i, cz + j); return true; } }
                        else if (coming.Count < (rush ? 6 : 3)) Send(k, cx + i, cz + j);
                        continue;
                    }
                    if (r <= Solid && !s.solid) { if (!whole && !s.firm.IsCompleted) continue; did = "solid"; Harden(s); return true; }
                    if (r <= Solid && s.firmed < s.hard.Count) { did = "rock"; Rock(s); return true; }
                    if (r <= Tall && s.grown < s.trees.Count) { did = "tree"; Grow(s); return true; }
                }
        return false;
    }

    void Build(Land.Spot s)
    {
        var o = Instantiate(s.place == Land.Place.Shop ? shop : s.place == Land.Place.Fort ? fort : s.place == Land.Place.Warehouse ? ware : s.place == Land.Place.Yard ? yard : s.place == Land.Place.Store ? store : s.place == Land.Place.Two ? two : s.place == Land.Place.Dippin ? dip : s.place == Land.Place.Mall ? mall : s.place == Land.Place.King ? king : lookout, new Vector3(s.at.x, s.height + (s.place == Land.Place.Two || s.place == Land.Place.Dippin || s.place == Land.Place.King || s.place == Land.Place.Mall ? .04f : s.place == Land.Place.Yard || s.place == Land.Place.Shop || s.place == Land.Place.Warehouse || s.place == Land.Place.Store ? .1f : 0), s.at.y), Quaternion.Euler(0, s.turn, 0), transform);
        // (its plot's middle is not its yard's)
        if (s.place == Land.Place.Mall) o.transform.position = Mall.At(0, 63, 0);
        var site = sites[s.id] = o.GetComponent<Site>();
        site.id = ids++;
        site.spare = ids++;
    }

    // ---- a square of ground and all that grows on it
    static float Grid(float[] h, int i, int j) => h[(j + 1) * (Cells + 3) + i + 1];
    Square Make(long k, int x, int z)
    {
        var s = coming.TryGetValue(k, out var c) ? c.Result : Plan(x, z);
        coming.Remove(k);
        s.id = ids++;
        Raise(s);
        return s;
    }
    // all that can be worked out without touching the scene, on any thread
    Square Plan(int x, int z)
    {
        var s = new Square { x = x, z = z };
        if (old.TryTake(out var l)) s.items = l;
        var plots = s.plots;
        float x0 = x * Size, z0 = z * Size;
        s.road = Roads.Edge(x0 + Size / 2, z0 + Size / 2) < Size;
        Land.Near(x0 + Size / 2, z0 + Size / 2, Size + 15, plots);
        s.h = new float[(Cells + 3) * (Cells + 3)];
        for (int j = -1, q = 0; j <= Cells + 1; j++)
            for (int i = -1; i <= Cells + 1; i++) { float x_ = x0 + i * Cell, z_ = z0 + j * Cell; s.h[q++] = Land.H(x_, z_, plots) + (s.road ? Roads.Lift(x_, z_) : 0); }
        int t0x = x * 3 - 1, t0z = z * 3 - 1;
        var round = new Land.Tree[25];
        for (int j = 0; j < 5; j++)
            for (int i = 0; i < 5; i++)
            {
                var t = round[j * 5 + i] = Land.TreeAt(t0x + i, t0z + j);
                if (t.here && i > 0 && i < 4 && j > 0 && j < 4) { s.trees.Add(t); s.treeY.Add(Height(s, t.at.x, t.at.y)); }
            }
        Plant(s, round);
        // what is seen from farthest comes first, so drawing can stop early
        s.items.Sort((a, b) => b.reach.CompareTo(a.reach));
        Cover(s, round);
        return s;
    }
    // the long lists of the squares left behind are used again
    static readonly System.Collections.Concurrent.ConcurrentBag<List<Item>> old = new System.Collections.Concurrent.ConcurrentBag<List<Item>>();
    static void Back(Square s) { var l = s.items; s.items = null; l.Clear(); old.Add(l); }

    // the real ground under a place of this square, on its very triangles
    static float Height(Square s, float x, float z)
    {
        float u = (x - s.x * Size) / Cell, v = (z - s.z * Size) / Cell;
        int i = Mathf.Clamp(Mathf.FloorToInt(u), -1, Cells), j = Mathf.Clamp(Mathf.FloorToInt(v), -1, Cells);
        u -= i; v -= j;
        float a = Grid(s.h, i, j), b = Grid(s.h, i + 1, j), c = Grid(s.h, i, j + 1), d = Grid(s.h, i + 1, j + 1);
        return u + v <= 1 ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1 - u) + (b - d) * (1 - v);
    }

    public Tarmac tarmac;
    // where the car stands and the way before it: from here to there no rock and no young fir (x, z, x, z)
    public Vector4 lane;
    float[] wides;
    float Wide(int kind) => wides[kind];
    bool InLane(float x, float z, float round)
    {
        Vector2 a = new Vector2(lane.x, lane.y), d = new Vector2(lane.z, lane.w) - a, p = new Vector2(x, z);
        if (d.sqrMagnitude < 1) return false;
        return (a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude) - p).magnitude < 1.6f + round;
    }

    void Plant(Square s, Land.Tree[] round)
    {
        var plots = s.plots;
        var d = new Land.Dice(s.x, s.z, 1);
        float x0 = s.x * Size, z0 = s.z * Size;
        bool Free(float x, float z, float r)
        {
            foreach (var t in round) if (t.here && (t.at.x - x) * (t.at.x - x) + (t.at.y - z) * (t.at.y - z) < r * r) return false;
            return true;
        }
        // 0 open forest, 1 the yard of a fort or under a lookout, 2 a shop's plot
        int Plot(float x, float z, float margin)
        {
            foreach (var p in plots)
            {
                float o = Land.Out(p, x, z); if (p.place == Land.Place.Warehouse || p.place == Land.Place.Store || p.place == Land.Place.Two || p.place == Land.Place.Dippin || p.place == Land.Place.King || p.place == Land.Place.Mall || p.place == Land.Place.Yard) { if (o <= margin || p.place == Land.Place.Yard && Land.Way(x, z)) return 2; continue; } if (p.place == Land.Place.Shop) { if (o <= margin && !Land.Yard(p, x, z)) return 2; continue; } if (o <= margin) return 1;
            }
            return 0;
        }
        void Put(int kind, float x, float z, float size, float tilt, float sink, bool hard = false, float thin = 1)
        {
            float y = Height(s, x, z) - sink;
            Vector3 up = Vector3.up;
            if (tilt < 0) { up = new Vector3(Height(s, x - .2f, z) - Height(s, x + .2f, z), .4f, Height(s, x, z - .2f) - Height(s, x, z + .2f)).normalized; tilt = -tilt; }
            var q = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(d.In(-tilt, tilt), d.One * 360, d.In(-tilt, tilt));
            bool wide = hard || kind == greens.fir || kind == greens.fir + 1;
            if (wide && InLane(x, z, Wide(kind) * size)) return;
            // nothing grows on a road, and nothing hard lies close to it
            if (s.road && Roads.Edge(x, z) < (wide ? .9f + Wide(kind) * size : .06f)) return;
            // (nor does anything with a stem grow through the rails at a bridge)
            if (wide && s.road && Motorway.Led(x, z)) return;
            float reach = greens.kinds[kind].far * thin * Mathf.Clamp(size, .6f, 1.4f);
            var it = new Item { kind = (short)kind, reach = reach * reach, m = Matrix4x4.TRS(new Vector3(x, y, z), q, Vector3.one * size) };
            s.items.Add(it);
            if (hard) s.hard.Add(it);
        }
        Vector2 Spot() => new Vector2(x0 + d.One * Size, z0 + d.One * Size);

        // young firs, rocks and fallen trunks
        for (int i = 0; i < 9; i++)
        {
            var p = Spot();
            if (p.magnitude < 5 || d.One > .35f + .65f * Land.Wood(p.x, p.y) || !Free(p.x, p.y, 1.1f) || Plot(p.x, p.y, .8f) > 0 || Way(p, 1.5f)) continue;
            Put(greens.fir + d.Of(2), p.x, p.y, d.In(.5f, 1.25f), 3, .03f);
        }
        for (int i = 0; i < 8; i++)
        {
            var p = Spot();
            bool big = i < 2;
            // now and then one as tall as he is, to climb
            bool huge = i == 0 && d.One < .4f;
            if (p.magnitude < (big ? 5 : 2.2f) || !Free(p.x, p.y, huge ? 2.3f : big ? 1.7f : .8f) || Plot(p.x, p.y, 1.8f) > 0 || Way(p, big ? 2.2f : .5f)) continue;
            Put(big ? greens.rock + (huge ? d.Of(3) : d.Of(4)) : greens.stone + d.Of(4), p.x, p.y, huge ? d.In(1.25f, 1.9f) : big ? d.In(.5f, 1f) : d.In(.15f, .6f), big ? 4 : 10, huge ? .25f : big ? .1f : .05f, true);
        }
        for (int i = 0; i < 7; i++)
        {
            var p = Spot();
            if (Free(p.x, p.y, .4f) && Plot(p.x, p.y, 0) < 2 && p.magnitude > 1) Put(greens.dry + d.Of(3), p.x, p.y, d.In(.7f, 1.4f), -2, 0);
        }

        // flowering cannabis: groves in the clearings, and planted ones by the start, the shop and in the forts
        void Grove(Vector2 mid, float r, int many)
        {
            for (int i = 0; i < many; i++)
            {
                Vector2 p = mid + new Vector2(Mathf.Cos(i * 2.39996f), Mathf.Sin(i * 2.39996f)) * (r * Mathf.Sqrt((i + .4f) / many)) + d.Round(.14f);
                if (p.x < x0 || p.x >= x0 + Size || p.y < z0 || p.y >= z0 + Size || !Free(p.x, p.y, .62f) || Plot(p.x, p.y, .2f) > 1) continue;
                Put(greens.weed + d.Of(3), p.x, p.y, d.In(.78f, 1.22f), 4, .02f);
            }
        }
        foreach (var g in First) if (g.x > x0 - 4 && g.x < x0 + Size + 4 && g.y > z0 - 4 && g.y < z0 + Size + 4) Grove(g, g.z, (int)g.w);
        foreach (var p in plots) if (p.place == Land.Place.Fort) { Vector3 o = Quaternion.Euler(0, p.turn, 0) * new Vector3(-3.2f, 0, -6); Grove(p.at + new Vector2(o.x, o.z), 1.9f, 9); }
        if (d.One < .30f) { var p = Spot(); if (p.magnitude > 12 && Plot(p.x, p.y, 3) == 0) Grove(p, d.In(1.4f, 3), 6 + d.Of(12)); }

        // mushrooms that glow, by the trees and in rings; their light lies on the ground round them
        void Ring(Vector2 mid, int kind, int many, float r)
        {
            for (int i = 0; i < many; i++)
            {
                Vector2 p = mid + d.Round(r);
                if (p.x < x0 + .2f || p.x >= x0 + Size - .2f || p.y < z0 + .2f || p.y >= z0 + Size - .2f || !Free(p.x, p.y, .5f) || Plot(p.x, p.y, .1f) > 1 || s.road && Roads.Edge(p.x, p.y) < .3f) continue;
                float size = d.In(.7f, 1.35f);
                Put(greens.shroom + kind, p.x, p.y, size, -4, .008f);
                s.glow.Add(new Vector4(p.x, p.y, 1.15f * size, kind));
            }
        }
        foreach (var g in Magic) Ring(new Vector2(g.x, g.y), (int)g.z, 3, .7f);
        foreach (var t in s.trees) if (d.One < .42f) Ring(t.at + new Vector2(d.In(-1, 1), d.In(-1, 1)).normalized * d.In(.62f, 1.1f) * t.size, d.Of(5), 1 + d.Of(3), .34f);
        for (int i = 0; i < 2; i++) Ring(Spot(), d.Of(5), 1 + d.Of(4), .6f);

        // ferns, clover, grass: thicker where it is damp
        for (int i = 0; i < 66; i++)
        {
            var p = Spot();
            if (p.magnitude < 1.3f || Land.Noise(p.x, p.y, .2f, 5, 8) < .46f || !Free(p.x, p.y, .42f) || Plot(p.x, p.y, .3f) > 1) continue;
            Put(greens.fern + (d.One < .7f ? d.One < .5f ? 0 : 3 : 1 + d.Of(2)), p.x, p.y, d.In(.7f, 1.45f), 8, .01f, false, d.In(.6f, 1));
        }
        for (int i = 0; i < 150; i++)
        {
            var p = Spot();
            if (p.magnitude < .6f || Land.Noise(p.x, p.y, .3f, 50, 0) < .47f || !Free(p.x, p.y, .3f) || Plot(p.x, p.y, .1f) > 1) continue;
            Put(greens.clump + d.Of(2), p.x, p.y, d.In(.7f, 1.4f), -5, 0, false, d.In(.5f, 1));
        }
        for (int i = 0; i < 860; i++)
        {
            var p = Spot();
            if (p.magnitude < .4f || Land.Noise(p.x, p.y, .23f, 11, 31) + d.One * .3f > .74f || !Free(p.x, p.y, .3f) || Plot(p.x, p.y, .1f) > 1) continue;
            Put(greens.grass + d.Of(3), p.x, p.y, d.In(.9f, 1.9f), -7, 0, false, d.In(.4f, 1));
        }
    }
    static bool Way(Vector2 p, float wide) => Mathf.Abs(p.x - .4f) < wide && p.y > -20 && p.y < 19;
    // x, z, how wide, how many
    static readonly Vector4[] First = { new Vector4(-5.2f, 7.5f, 1.9f, 9), new Vector4(6.4f, 11, 2.2f, 11), new Vector4(5.2f, 18.6f, 1.9f, 9), new Vector4(-8.5f, 13, 1.8f, 8) };
    static readonly Vector3[] Magic = { new Vector3(2.6f, 4.2f, 2), new Vector3(-2.7f, 3.4f, 3), new Vector3(3.4f, 8.6f, 0), new Vector3(-3.1f, 11.5f, 4), new Vector3(2.9f, 14.5f, 1) };
    // the colour each kind gives off, round the colour wheel (Ground.shader)
    static readonly float[] Hue = { .46f, .49f, .055f, .60f, .77f };

    void Cover(Square s, Land.Tree[] round)
    {
        const int n = Cells + 1;
        float x0 = s.x * Size, z0 = s.z * Size, lo = 1e9f, hi = -1e9f;
        if (!skins.TryTake(out var skin)) skin = new Skin();
        s.skin = skin;
        var v = skin.v; var nor = skin.nor; var uv = skin.uv; var col = skin.col;
        for (int j = 0, q = 0; j < n; j++)
            for (int i = 0; i < n; i++, q++)
            {
                float x = x0 + i * Cell, z = z0 + j * Cell, y = Grid(s.h, i, j);
                lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                v[q] = new Vector3(i * Cell, s.road ? y - Roads.Sink(x, z) : y, j * Cell);
                nor[q] = new Vector3(Grid(s.h, i - 1, j) - Grid(s.h, i + 1, j), 2 * Cell, Grid(s.h, i, j - 1) - Grid(s.h, i, j + 1)).normalized;
                uv[q] = new Vector2(x, z) / 2.3f;
                float light = 1, litter = Land.Noise(x, z, .23f, 11, 31) * .75f + Land.Noise(x, z, .9f, 3, 7) * .25f;
                foreach (var t in round)
                {
                    if (!t.here) continue;
                    float r = 1.15f * t.size, d = ((t.at.x - x) * (t.at.x - x) + (t.at.y - z) * (t.at.y - z)) / (r * r);
                    if (d >= 1) continue;
                    d = Mathf.Sqrt(d);
                    light *= Mathf.Lerp(.42f, 1, Mathf.SmoothStep(0, 1, d));
                    litter += .35f * (1 - d);
                }
                // the colour is that of the nearest ones even where their light has ended, or it would run through the rainbow at its edge
                float glow = 0, hue = 0, close = 1e9f;
                foreach (var g in s.glow)
                {
                    float d = Mathf.Sqrt((g.x - x) * (g.x - x) + (g.y - z) * (g.y - z)) / g.z;
                    if (d < close) { close = d; hue = Hue[(int)g.w]; }
                    if (d < 1) glow += (1 - d) * (1 - d) * .8f;
                }
                glow *= Mathf.Clamp01(Mathf.Min(Mathf.Min(i, n - 1 - i), Mathf.Min(j, n - 1 - j)) / 2.5f);
                col[q] = new Color(light, Mathf.Clamp01(litter), Mathf.Clamp01(glow), hue);
            }
        foreach (var it in s.hard)
        {
            float r = it.m.GetColumn(0).magnitude * 1.4f, px = it.m.m03 - x0, pz = it.m.m23 - z0;
            for (int j = Mathf.Max(0, (int)((pz - r) / Cell)); j <= Mathf.Min(Cells, (int)((pz + r) / Cell) + 1); j++)
                for (int i = Mathf.Max(0, (int)((px - r) / Cell)); i <= Mathf.Min(Cells, (int)((px + r) / Cell) + 1); i++)
                {
                    float e = Mathf.Sqrt((i * Cell - px) * (i * Cell - px) + (j * Cell - pz) * (j * Cell - pz)) / r;
                    if (e < 1) col[j * n + i].r = (byte)(col[j * n + i].r * Mathf.Lerp(.45f, 1, Mathf.SmoothStep(0, 1, e)));
                }
        }
        s.lo = lo; s.hi = hi;
    }
    // the ground's look, filled beside the game and used over and over
    class Skin
    {
        const int All = (Cells + 1) * (Cells + 1);
        public readonly Vector3[] v = new Vector3[All], nor = new Vector3[All];
        public readonly Vector2[] uv = new Vector2[All];
        public readonly Color32[] col = new Color32[All];
    }
    static readonly System.Collections.Concurrent.ConcurrentBag<Skin> skins = new System.Collections.Concurrent.ConcurrentBag<Skin>();
    static Vector4[] tans;

    // the square comes into the world
    void Raise(Square s)
    {
        const int n = Cells + 1;
        float x0 = s.x * Size, z0 = s.z * Size, lo = s.lo, hi = s.hi;
        if (tris == null)
        {
            tris = new int[Cells * Cells * 6];
            for (int j = 0, q = 0; j < Cells; j++)
                for (int i = 0; i < Cells; i++)
                {
                    int a = j * n + i;
                    tris[q++] = a; tris[q++] = a + n; tris[q++] = a + 1; tris[q++] = a + 1; tris[q++] = a + n; tris[q++] = a + n + 1;
                }
        }
        s.mesh = new Mesh { name = "ground" };
        if (tans == null) { tans = new Vector4[n * n]; for (int i = 0; i < tans.Length; i++) tans[i] = new Vector4(1, 0, 0, -1); }
        var k = s.skin;
        s.mesh.SetVertices(k.v); s.mesh.SetNormals(k.nor); s.mesh.SetTangents(tans); s.mesh.SetUVs(0, k.uv); s.mesh.SetColors(k.col);
        // (a road's square stays fine: its soil lies close under the tarmac)
        if (!s.road && s.plots.Count == 0) s.wide = Wide(k);
        s.skin = null; skins.Add(k);
        s.mesh.SetTriangles(tris, 0, false);
        s.box = new Bounds(new Vector3(x0 + Size / 2, (lo + hi) / 2 + 1, z0 + Size / 2), new Vector3(Size + 2, hi - lo + 5, Size + 2));
        s.mesh.bounds = new Bounds(new Vector3(Size / 2, (lo + hi) / 2, Size / 2), new Vector3(Size, hi - lo + .2f, Size));
        s.body = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer));
        s.body.transform.SetParent(holder, false);
        s.body.transform.position = new Vector3(x0, 0, z0);
        s.body.GetComponent<MeshFilter>().sharedMesh = s.mesh;
        var rend = s.body.GetComponent<MeshRenderer>();
        rend.sharedMaterial = ground;
        rend.shadowCastingMode = ShadowCastingMode.Off;
        Bake(s);
    }
    static void Bake(Square s)
    {
        var shape = s.mesh.GetEntityId();
        s.firm = Task.Run(() => { Physics.BakeMesh(shape, false); return Heights(s); });
    }

    // ---- solid: the ground and the rocks can be stood on, painted and shot
    const float Fine = .125f;
    const int Across = 131;
    static float[] Heights(Square s)
    {
        float x1 = (s.x + 1) * Size + Fine, z0 = s.z * Size - Fine;
        var h = new float[Across * Across];
        for (int j = 0, q = 0; j < Across; j++)
            for (int i = 0; i < Across; i++) h[q++] = Height(s, x1 - j * Fine, z0 + i * Fine);
        return h;
    }
    // is there solid ground under this place just now
    public bool Firm(Vector3 p) => squares.TryGetValue(Land.Key(Mathf.FloorToInt(p.x / Size), Mathf.FloorToInt(p.z / Size)), out var s) && s.solid;
    void Harden(Square s)
    {
        s.solid = true;
        var h = s.firm.Result;
        s.body.AddComponent<MeshCollider>().sharedMesh = s.mesh;
        moves?.Field(s.id, false, (s.x + 1) * Size + Fine, s.z * Size - Fine, Fine, Across, Across, h);
    }
    // one more of its rocks
    void Rock(Square s)
    {
        var it = s.hard[s.firmed++];
        var o = new GameObject("Rock", typeof(MeshCollider));
        o.transform.SetParent(holder, false);
        o.transform.SetPositionAndRotation(it.m.GetColumn(3), it.m.rotation);
        o.transform.localScale = Vector3.one * it.m.GetColumn(0).magnitude;
        var c = o.GetComponent<MeshCollider>();
        c.sharedMesh = greens.kinds[it.kind].mesh[0];
        s.solids.Add(o);
        if (moves != null) Feel(s, c);
    }
    void Feel(Square s, MeshCollider c, float most = float.MaxValue)
    {
        var b = c.bounds;
        if (b.size.y < .05f) return;
        float step = Mathf.Max(b.size.x, b.size.z) > 1.6f ? .1f : .07f;
        int nz = Mathf.CeilToInt(b.size.z / step) + 1, nx = Mathf.CeilToInt(b.size.x / step) + 1;
        var h = new float[nz * nx];
        for (int j = 0, q = 0; j < nx; j++)
            for (int i = 0; i < nz; i++) h[q++] = c.Raycast(new Ray(new Vector3(b.max.x - j * step, b.max.y + .5f, b.min.z + i * step), Vector3.down), out var hit, b.size.y + 1) && hit.point.y < most ? hit.point.y : float.NaN;
        moves.Field(s.id, false, b.max.x, b.min.z, step, nz, nx, h);
    }
    void Soften(Square s)
    {
        if (!s.solid) return;
        s.solid = false;
        moves?.Drop(s.id);
        Gone(s.body.GetComponent<MeshCollider>());
        foreach (var o in s.solids) Gone(o);
        s.solids.Clear();
        s.firmed = 0;
    }

    // one more of its trees stands up close: it can be cut and climbed
    void Grow(Square s)
    {
        var t = s.trees[s.grown];
        var o = Instantiate(trees[t.kind], new Vector3(t.at.x, s.treeY[s.grown], t.at.y), Quaternion.Euler(0, t.yaw, 0), holder);
        s.grown++;
        o.transform.localScale = Vector3.one * t.size;
        var c = o.GetComponent<ChopTree>();
        c.id = t.id;
        c.cut *= t.size;
        c.thick *= t.size;
        if (cut.Contains(t.id)) c.Stump();
        // he steps up on its roots; higher up it is a trunk and no floor
        if (moves != null) foreach (var m in o.GetComponentsInChildren<MeshCollider>()) if (!m.transform.IsChildOf(c.top)) Feel(s, m, s.treeY[s.grown - 1] + .3f);
        s.live.Add(c);
    }
    public void Fell(long id) { cut.Add(id); far.Clear(); next = null; }

    // ---- ladders in reach: the built ones, and in the air (or once on it) the trunk before him
    public void Ladders(Vector3 at, bool trunks)
    {
        rungs.Clear();
        foreach (var s in sites.Values) if (s) s.Ladders(at, rungs);
        if (trunks)
        {
            ChopTree best = null;
            float least = 1.1f;
            foreach (var s in squares.Values)
            {
                if (s.live.Count == 0 || Mathf.Abs(s.box.center.x - at.x) > Size || Mathf.Abs(s.box.center.z - at.z) > Size) continue;
                foreach (var t in s.live)
                {
                    if (!t || !t.Stands) continue;
                    Vector3 d = at - t.transform.position;
                    float off = new Vector2(d.x, d.z).magnitude - t.thick;
                    if (off < least && d.y > -1) { least = off; best = t; }
                }
            }
            if (best)
            {
                Vector3 foot = best.transform.position, way = at - foot;
                way.y = 0;
                way.Normalize();
                Moves.Ladder(rungs, foot + way * best.Round(at.y - foot.y + .6f), way, .3f, foot.y + .19f, foot.y + 8.4f * best.transform.localScale.y, .19f);
            }
        }
        moves.Ladders(rungs);
    }

    // ---- each frame
    void Update()
    {
        if (moves == null) return;
        Vector3 at = who.position;
        // in a car the world is made round where he will be in a moment; never so far on that the ground under him is not in the middle nine
        Car car = Player.Main ? Player.Main.body.car : null;
        Vector3 on = car && car.Driven ? Vector3.ClampMagnitude(Vector3.ProjectOnPlane(car.Going, Vector3.up) * .8f, Size * .92f) : Vector3.zero;
        long since = Shares.Clock;
        // (on foot the road is looked after in every third picture, in a car in every one, and further ahead the faster it goes)
        Vector3 road = car && car.Going.sqrMagnitude > 64 ? Vector3.ClampMagnitude(Vector3.ProjectOnPlane(car.Going, Vector3.up), 80) : Vector3.zero;
        Tend(at, on, road != Vector3.zero || Time.frameCount % 3 == 0, road);
        Spores(at);
        Shares.Add("world", since);
    }
    // the world made round him, as much of it as one picture has time for
    public void Tend(Vector3 at, Vector3 on, bool roads, Vector3 road = default)
    {
        at += on;
        rush = on.sqrMagnitude > 150;
        Centre(at);
        clock.Restart();
        // the ground he is about to stand on cannot wait; the rest a little at a time
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                long k = Land.Key(cx + i, cz + j);
                if (!squares.TryGetValue(k, out var s)) s = squares[k] = Make(k, cx + i, cz + j);
                if (!s.solid) Harden(s);
                while (s.firmed < s.hard.Count) Rock(s);
            }
        double had = clock.Elapsed.TotalMilliseconds;
        Speed.Took("ground", had);
        while (clock.Elapsed.TotalMilliseconds < (on.sqrMagnitude > 60 ? 3.2 : 2.2) && Work(at, false)) { double now = clock.Elapsed.TotalMilliseconds; Speed.Took(did, now - had); had = now; }
        at -= on;
        if (tarmac && roads)
        {
            double until = clock.Elapsed.TotalMilliseconds + (road == default ? 0 : 2);
            do { had = clock.Elapsed.TotalMilliseconds; if (!tarmac.Lay(at, false, road)) break; Speed.Took(tarmac.Step, clock.Elapsed.TotalMilliseconds - had); } while (clock.Elapsed.TotalMilliseconds < until);
        }
        Apron(at, false);
    }

    // how he and all that moves bends the plants
    public readonly Stir stir = new Stir();
    void LateUpdate()
    {
        if (moves == null) return;
        stir.Tick(who, Time.deltaTime);
        long since = Shares.Clock;
        if (Camera.main) Draw(Camera.main);
        Shares.Add("plants", since);
    }
    // near here, the plant of these kinds with the most of them round it, and no trunk, rock or wall in the way
    public bool Thick(Vector3 at, int kind, int many, System.Predicate<Vector3> good, out Vector3 found)
    {
        int most = 0;
        found = at;
        var all = new List<Vector3>();
        var stop = new List<Vector2>();
        foreach (var s in squares.Values)
        {
            foreach (var it in s.items) if (it.kind >= kind && it.kind < kind + many) all.Add(it.m.GetColumn(3));
            foreach (var t in s.trees) stop.Add(t.at);
            foreach (var it in s.hard) stop.Add(new Vector2(it.m.m03, it.m.m23));
        }
        foreach (var p in all)
        {
            if ((p - at).sqrMagnitude > 400) continue;
            var q = new Vector2(p.x, p.z);
            plots.Clear();
            Land.Near(p.x, p.z, 3.5f, plots);
            if (plots.Count > 0 || stop.Exists(t => (t - q).sqrMagnitude < 9)) continue;
            int n = 0;
            foreach (var o in all) if ((o - p).sqrMagnitude < .8f) n++;
            if (n > most && good(p)) { most = n; found = p; }
        }
        return most > 0;
    }

    // how far the mist lets one see, and what is drawn: farther from high up, where the mist lies below
    public void Draw(Camera cam)
    {
        Vector3 eye = cam.transform.position;
        float up = eye.y - Land.H(eye.x, eye.z), thin = Mathf.SmoothStep(0, 1, (up - 9) / 26);
        bool indoors = false;
        foreach (var s in near) if ((s.place == Land.Place.Two || s.place == Land.Place.Dippin || s.place == Land.Place.King || s.place == Land.Place.Mall) && sites.TryGetValue(s.id, out var two_) && two_) two_.Seen(Land.Out(s, eye.x, eye.z) + Mathf.Max(0, up - 8));
        // (the small things of the mall's shops only from their own floor)
        if (Land.Out(Land.Mall, eye.x, eye.z) < Mall.Goes)
            for (int k = 0; k < Mall.Rooms.Length; k++) { var r = Mall.Rooms[k]; if (sites.TryGetValue(r.spot.id, out var room) && room) { float over = eye.y - Land.Mall.height - r.floor; room.Seen(Land.Out(r.spot, eye.x, eye.z) + (over > -1 && over < 5.4f ? 0 : 30)); } }
        if (Mall.In(eye) != null) indoors = true;
        foreach (var s in near) if (s.place == Land.Place.Shop && Land.Out(s, eye.x, eye.z) <= 0 && up < 5 || s.place == Land.Place.Warehouse && Land.Out(s, eye.x, eye.z) <= 0 && eye.z < s.at.y + Land.Front && up < 5.7f || s.place == Land.Place.Store && Land.Out(s, eye.x, eye.z) <= 0 && eye.x > s.at.x - 6 && up < 4.6f || s.place == Land.Place.Two && Mathf.Abs(eye.x - s.at.x) < 13.4f && Mathf.Abs(eye.z - s.at.y) < 9.5f && !(eye.x < s.at.x - 7.7f && eye.z < s.at.y - 4) && up < 3.5f || s.place == Land.Place.Dippin && Mathf.Abs(eye.x - s.at.x + .25f) < 6.9f && eye.z < s.at.y + 11 && eye.z > s.at.y - 12.6f && up < 3.5f || s.place == Land.Place.King && Mathf.Abs(eye.x - s.at.x) < 7.9f && eye.z > s.at.y - 7.2f && eye.z < s.at.y + 15.9f && up < 4) indoors = true;
        inside = Application.isPlaying ? Mathf.MoveTowards(inside, indoors ? 1 : 0, Time.deltaTime / .5f) : indoors ? 1 : 0;
        float fog = Mathf.Lerp(Mathf.Lerp(.025f, .0056f, thin), .012f, inside), sees = Mathf.Min(270, 2.2f / fog);
        RenderSettings.fogDensity = fog;
        Shader.SetGlobalFloat(High, Mathf.SmoothStep(0, 1, (up - 7) / 14));
        cam.farClipPlane = 300;
        GeometryUtility.CalculateFrustumPlanes(cam, view);
        greens.Begin(cam);
        if (Litter.Main) Litter.Main.Draw(cam);
        foreach (var s in squares.Values)
        {
            float d = Mathf.Sqrt(s.box.SqrDistance(eye));
            if (d > sees) continue;
            bool inView = GeometryUtility.TestPlanesAABB(view, s.box);
            bool coarse = s.wide && !Greens.Whole && d > (s.coarse ? 43 : 46);
            if (coarse != s.coarse) { s.coarse = coarse; s.body.GetComponent<MeshFilter>().sharedMesh = coarse ? s.wide : s.mesh; }
            if (inView || d < 14) greens.Add(s.items, eye, d, view);
            // the trees that do not stand up close yet
            for (int i = s.grown; i < s.trees.Count; i++)
            {
                var t = s.trees[i];
                if (cut.Contains(t.id)) continue;
                greens.Tree(t.kind, Matrix4x4.TRS(new Vector3(t.at.x, s.treeY[i], t.at.y), Quaternion.Euler(0, t.yaw, 0), Vector3.one * t.size), view);
            }
        }
        if (sees > Seen * Size + 9) Beyond(eye, sees);
        greens.End();
    }

    // the forest past the squares: every tree in its true place, as a picture of itself
    Task<FarBlock> next;
    long nextKey;
    void Ask(long k, int x, int z)
    {
        var felled = new HashSet<long>(cut);
        nextKey = k;
        next = Task.Run(() => Block(x, z, felled));
    }
    const int wide = 4;
    static FarBlock Block(int x, int z, HashSet<long> felled)
    {
        var f = new FarBlock();
        float x0 = x * Size * wide, z0 = z * Size * wide, mid = Land.H(x0 + 32, z0 + 32);
        f.box = new Bounds(new Vector3(x0 + 32, mid + 6, z0 + 32), new Vector3(72, 40, 72));
        for (int b = 0; b < wide * 3; b++)
            for (int a = 0; a < wide * 3; a++)
            {
                var t = Land.TreeAt(x * wide * 3 + a, z * wide * 3 + b);
                if (t.here && !felled.Contains(t.id)) f.at[t.kind * 4 + (int)(t.yaw / 90)].Add(Matrix4x4.TRS(new Vector3(t.at.x, Land.H(t.at.x, t.at.y), t.at.y), Quaternion.identity, Vector3.one * t.size));
            }
        return f;
    }
    void Beyond(Vector3 eye, float sees)
    {
        if (next != null && next.IsCompleted) { far[nextKey] = next.Result; next = null; }
        int bx = Mathf.FloorToInt(eye.x / (Size * wide)), bz = Mathf.FloorToInt(eye.z / (Size * wide)), r = Mathf.CeilToInt(sees / (Size * wide));
        for (int j = -r; j <= r; j++)
            for (int i = -r; i <= r; i++)
            {
                long k = Land.Key(bx + i, bz + j);
                if (!far.TryGetValue(k, out var f))
                {
                    // one after the other, beside the game
                    if (Application.isPlaying) { if (next == null) Ask(k, bx + i, bz + j); continue; }
                    f = far[k] = Block(bx + i, bz + j, cut);
                }
                if (f.box.SqrDistance(eye) > sees * sees || !GeometryUtility.TestPlanesAABB(view, f.box)) continue;
                for (int kind = 0; kind < 16; kind++)
                    foreach (var m in f.at[kind])
                    {
                        // where a square is, its own trees stand
                        int x = Mathf.FloorToInt(m.m03 / Size) - cx, z = Mathf.FloorToInt(m.m23 / Size) - cz;
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) <= Seen && squares.ContainsKey(Land.Key(x + cx, z + cz))) continue;
                        greens.Picture(kind / 4, kind % 4, m);
                    }
            }
    }

    // the ground past the squares, coarse and a little lower, so it never shows through
    const int Wide_ = 73;
    class Sheet
    {
        public int x, z;
        public float lo = 1e9f, hi = -1e9f;
        public readonly Vector3[] v = new Vector3[Wide_ * Wide_], nor = new Vector3[Wide_ * Wide_];
        public readonly Vector2[] uv = new Vector2[Wide_ * Wide_];
        public readonly float[] h = new float[(Wide_ + 2) * (Wide_ + 2)];
    }
    readonly Sheet sheet = new Sheet();
    Task laying;
    // (over five thousand places: all that beside the game)
    static void Lay(Sheet s, Vector3 at)
    {
        const int n = Wide_, m = n + 2;
        const float step = 8;
        float X(int i) => s.x * 32 + (i - n / 2) * step;
        float Z(int j) => s.z * 32 + (j - n / 2) * step;
        for (int j = 0, q = 0; j < m; j++) for (int i = 0; i < m; i++) s.h[q++] = Land.H(X(i - 1), Z(j - 1));
        s.lo = 1e9f; s.hi = -1e9f;
        for (int j = 0, q = 0; j < n; j++)
            for (int i = 0; i < n; i++, q++)
            {
                float x = X(i), z = Z(j), d = Mathf.Max(Mathf.Abs(x - at.x), Mathf.Abs(z - at.z));
                int p = (j + 1) * m + i + 1;
                float y = s.h[p] - (d < 44 ? 6 : .55f);
                s.lo = Mathf.Min(s.lo, y); s.hi = Mathf.Max(s.hi, y);
                s.v[q] = new Vector3(x, y, z);
                s.nor[q] = new Vector3(s.h[p - 1] - s.h[p + 1], 2 * step, s.h[p - m] - s.h[p + m]).normalized;
                s.uv[q] = new Vector2(x, z) / 2.3f;
            }
    }
    void Apron(Vector3 at, bool whole)
    {
        const int n = Wide_;
        if (laying != null) { if (whole) laying.Wait(); if (!laying.IsCompleted) return; laying.GetAwaiter().GetResult(); laying = null; Spread(); }
        int ax = Mathf.RoundToInt(at.x / 32), az = Mathf.RoundToInt(at.z / 32);
        if (ax == apronX && az == apronZ) return;
        apronX = ax; apronZ = az;
        sheet.x = ax; sheet.z = az;
        if (whole || !apron) { Lay(sheet, at); Spread(); }
        else laying = Task.Run(() => Lay(sheet, at));
    }
    void Spread()
    {
        const int n = Wide_;
        bool first = !apron;
        if (first)
        {
            apron = new Mesh { name = "far ground" };
            apron.MarkDynamic();
            var o = new GameObject("Far ground", typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(holder, false);
            o.GetComponent<MeshFilter>().sharedMesh = apron;
            o.GetComponent<MeshRenderer>().sharedMaterial = ground;
            o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        apron.SetVertices(sheet.v); apron.SetNormals(sheet.nor); apron.SetUVs(0, sheet.uv);
        if (first)
        {
            var t = new int[(n - 1) * (n - 1) * 6];
            var col = new Color32[n * n];
            var tan = new Vector4[n * n];
            for (int i = 0; i < col.Length; i++) { col[i] = new Color(.72f, .5f, 0, 0); tan[i] = new Vector4(1, 0, 0, -1); }
            for (int j = 0, q = 0; j < n - 1; j++)
                for (int i = 0; i < n - 1; i++) { int a = j * n + i; t[q++] = a; t[q++] = a + n; t[q++] = a + 1; t[q++] = a + 1; t[q++] = a + n; t[q++] = a + n + 1; }
            apron.SetColors(col); apron.SetTangents(tan);
            apron.SetTriangles(t, 0, false);
        }
        Vector3 lo = sheet.v[0], hi = sheet.v[n * n - 1];
        apron.bounds = new Bounds(new Vector3((lo.x + hi.x) / 2, (sheet.lo + sheet.hi) / 2, (lo.z + hi.z) / 2), new Vector3(hi.x - lo.x, sheet.hi - sheet.lo + .2f, hi.z - lo.z));
    }

    // specks of light rise from the mushrooms near him
    float due;
    void Spores(Vector3 at)
    {
        if (!spores) return;
        due += Time.deltaTime * 34;
        for (int guard = 0; due > 1 && guard < 6; guard++, due--)
        {
            var s = squares[Land.Key(cx + Random.Range(-1, 2), cz + Random.Range(-1, 2))];
            if (s.glow.Count > 0) Spore(s, s.glow[Random.Range(0, s.glow.Count)]);
        }
    }
    void Spore(Square s, Vector4 g)
    {
        Vector2 p = Random.insideUnitCircle * .3f;
        Color c = Glow[(int)g.w];
        spores.Emit(new ParticleSystem.EmitParams { position = new Vector3(g.x + p.x, Height(s, g.x, g.y) + Random.Range(.08f, .3f), g.y + p.y), velocity = new Vector3(Random.Range(-.05f, .05f), Random.Range(.05f, .16f), Random.Range(-.05f, .05f)), startSize = Random.Range(.007f, .016f), startLifetime = Random.Range(2.5f, 5.5f), startColor = c }, 1);
    }
    static readonly Color[] Glow = { new Color(.35f, 1, .85f), new Color(.4f, .95f, 1), new Color(1, .55f, .35f), new Color(.45f, .6f, 1), new Color(.85f, .5f, 1) };
    // for the check pictures
    public void SporesNow() { foreach (var s in squares.Values) foreach (var g in s.glow) for (int i = 0; i < 3; i++) Spore(s, g); }
}
