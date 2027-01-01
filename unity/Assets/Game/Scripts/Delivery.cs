using System.Collections.Generic;
using UnityEngine;

// The boxes in the shop and the places in the forest they go to. Picking up, carrying and putting down is 00's own (Moves.Carry,
// games/sandbox/carry.rs): the same button takes the nearest box before him and lets it go. Here is what 00 leaves to its world:
// a held box is stopped by walls, a loose one falls and lies; and the job: put one down in the light and it is paid.
public partial class Delivery : MonoBehaviour
{
    // weed weighs little: well under what he can lift (13 kg), so it keeps up with him when he turns
    public const float Edge = .34f, Half = Edge / 2, Mass = 5;
    // no nearer to the middle of him than this: swung round fast it goes round him, not through
    const float Clear = .114f;
    const float Near = 1.5f, Fresh = 12, Frozen = 26, Lost = 70;
    public Player player;
    public GameObject carton;
    public Material glow;

    // lie: which way up it lies, as a turn from standing on its bottom
    public class Crate { public Transform t; public Rigidbody body; public BoxCollider box; public Quaternion lie = Quaternion.identity; public int slot = -1; public bool moved, done, clear = true, hands; public Vector3 away;
        // in the boot of a car, or on its way there or back (Boot.cs)
        public Car home; public int berth; public float flies, long_, arc; public bool comes; public Vector3 from; public Quaternion turned; }
    public readonly List<Crate> all = new List<Crate>();
    public Crate Held { get; private set; }
    // the box his button would take now
    public Crate Offer { get; private set; }
    public bool On { get; private set; }
    public Vector3 Spot { get; private set; }
    public int Pay { get; private set; }
    public int Cash { get; private set; }
    // seconds since the last one was paid
    public float Since { get; private set; } = 99;
    public int Paid { get; private set; }
    int order;
    CapsuleCollider mover;
    Transform light_;
    readonly Collider[] touch = new Collider[24];
    readonly RaycastHit[] met = new RaycastHit[24];
    static readonly List<float> none = new List<float>();
    Moves M => player.body.moves;

    void Start() { order = PlayerPrefs.GetInt("orders", 0); Cash = PlayerPrefs.GetInt("cash", 0); }

    // ---- his button: true when it was for a box
    public bool Use()
    {
        if (Held != null) { if (setting <= 0 && M.Laden && Boots(true) == null && !Sets()) M.Release(); return true; }
        if (M.Holds) return false;
        // what lies before him first, then what lies in the boot
        var c = Find();
        return c != null ? Grabs(c) : Boots(true) != null;
    }
    bool Grabs(Crate c)
    {
        c.lie = Lying(c.t.rotation);
        if (M.Grab(new Moves.Load { at = c.t.position, turn = c.t.rotation * c.lie }, Half, Mass) != 0) return false;
        Held = c;
        Offer = null;
        lift = lifting = setting = 0;
        aside = c.away = Vector3.zero;
        c.slot = -1;
        c.moved = true;
        c.clear = false;
        c.t.gameObject.layer = 2;
        if (!c.body.isKinematic) { c.body.linearVelocity = c.body.angularVelocity = Vector3.zero; c.body.isKinematic = true; }
        c.body.interpolation = RigidbodyInterpolation.None;
        c.body.detectCollisions = false;
        if (!On) Order();
        return true;
    }

    // one of the staff has it in their hands; then it stands on the desk, for him to take
    public void Take(Crate c)
    {
        c.slot = -1;
        c.hands = true;
        c.body.isKinematic = true;
        c.body.interpolation = RigidbodyInterpolation.None;
        c.body.detectCollisions = false;
    }
    public void Give(Crate c)
    {
        c.hands = false;
        c.body.detectCollisions = true;
        c.body.isKinematic = false;
        c.body.linearVelocity = c.body.angularVelocity = Vector3.zero;
        c.body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    // the nearest before him that nothing stands on and nothing hides
    Crate Find()
    {
        Crate best = null;
        float least = float.MaxValue;
        Vector3 eye = player.transform.position + Vector3.up * .8f;
        foreach (var c in all)
        {
            Vector3 p = c.t.position;
            if (c.done || c.hands || c.home || (p - eye).sqrMagnitude > 9 || !M.Near(p, Half, out float gap) || gap >= least) continue;
            bool under = false;
            foreach (var o in all) { Vector3 d = o.t.position - p; under |= o != c && d.y > Half && d.y < Edge * 1.4f && new Vector2(d.x, d.z).magnitude < Edge * .9f; }
            if (under || Physics.Linecast(eye, p, out var h, Feet.World, QueryTriggerInteraction.Ignore) && h.collider != c.box && !Loose(h.collider)) continue;
            best = c;
            least = gap;
        }
        return best;
    }
    bool Loose(Collider k) { foreach (var c in all) if (c.box == k) return true; return false; }

    static readonly Vector3[] ways = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
    static Quaternion Lying(Quaternion q)
    {
        Vector3 best = Vector3.up;
        foreach (var w in ways) if ((q * w).y > (q * best).y + .01f) best = w;
        return best == Vector3.down ? Quaternion.AngleAxis(180, Vector3.right) : Quaternion.FromToRotation(Vector3.up, best);
    }

    // ---- each time he has moved: the box in his hands
    public void Follow(float dt)
    {
        var c = Held;
        if (c == null) return;
        // hands on a ledge, a wall or a rung have let go of it
        if (M.Holds && M.Laden) M.Release();
        var stage = M.Carrying;
        if (stage is Moves.Carry.Lift or Moves.Carry.Hold)
        {
            var b = M.Held;
            bool hit = false;
            Vector3 me = M.At, off = new Vector3(b.at.x - me.x, 0, b.at.z - me.z);
            Vector3 way = off.sqrMagnitude > 1e-6f ? off.normalized : Quaternion.Euler(0, M.Yaw, 0) * Vector3.forward, across = Quaternion.Inverse(b.turn) * way;
            // a corner reaches further than a side
            float clear = Clear + Half * (Mathf.Abs(across.x) + Mathf.Abs(across.y) + Mathf.Abs(across.z));
            // and beside him, before it has come round, his knees come up under it
            clear += .012f * Mathf.Sin(Mathf.Min(90, Vector3.Angle(way, Quaternion.Euler(0, M.Yaw, 0) * Vector3.forward)) * Mathf.Deg2Rad);
            if (off.magnitude < clear)
            {
                b.at += way * (clear - off.magnitude);
                b.speed -= way * Mathf.Min(0, Vector3.Dot(b.speed - M.Across, way));
                hit = true;
            }
            // coming up to a desk, a table or another box he raises it over that, and lowers it again behind it. 00 is not told: for it the
            // box is where its hands hold it
            Vector3 fore = Quaternion.Euler(0, M.Yaw, 0) * Vector3.forward;
            lift = Mathf.SmoothDamp(lift, Rise(b, fore, c.t.position), ref lifting, .09f, 4, dt);
            Vector3 bare = b.at;
            if (setting > 0)
            {
                // over its place, then down on it
                setting = Mathf.Min(1, setting + dt / .55f);
                float over = Ik.Smooth(Mathf.Min(1, setting / .65f)), down = Ik.Smooth(Mathf.Clamp01((setting - .65f) / .35f));
                Vector3 high = put + Vector3.up * .04f;
                b.at = Vector3.Lerp(Vector3.Lerp(bare + Vector3.up * lift + fore * (lift * .5f) + aside, high, over), put, down);
                b.turn = Quaternion.Slerp(b.turn, putTurn, over);
                Vector3 off2 = put - me;
                off2.y = 0;
                // he walked off with it after all
                if (off2.magnitude > .8f) { aside = b.at - bare - Vector3.up * lift - fore * (lift * .5f); setting = 0; }
                else if (setting >= 1)
                {
                    c.t.SetPositionAndRotation(put, putTurn * Quaternion.Inverse(c.lie));
                    setting = 0;
                    Free(c, Vector3.zero, Vector3.zero);
                    M.Box(new Moves.Load { at = put, turn = putTurn });
                    // until 00 has it there too
                    c.away = put - M.Held.at;
                    M.Release();
                    return;
                }
            }
            else
            {
                aside *= Mathf.Exp(-dt / .08f);
                // raised it is before his face: a little further off
                Vector3 more = Vector3.up * lift + fore * (lift * .5f) + aside;
                b.at += more;
                hit |= Stopped(c, ref b);
                var told = b;
                told.at -= more;
                // 00 lets go of what is further from its hands than .16 of a leg and half the box for a third of a second (they hold it .49 of
                // a leg before the hips and .13 above them, measured): what a desk keeps back it is not told, he pulls it after him
                Vector3 spot = M.Place(Moves.Pelvis) + fore * (.49f * Body.Leg) + Vector3.up * (.13f * Body.Leg), late = told.at - spot;
                if (stage == Moves.Carry.Hold && late.magnitude > .2f)
                {
                    told.at = spot + late.normalized * .2f;
                    aside += late - late.normalized * .2f;
                    hit = true;
                    // left behind for good
                    if (aside.magnitude > .8f) { M.Release(); aside = Vector3.zero; return; }
                }
                if (hit) M.Box(told);
            }
            c.t.SetPositionAndRotation(b.at, b.turn * Quaternion.Inverse(c.lie));
            c.away = b.at - M.Held.at;
        }
        else if (stage != Moves.Carry.Reach)
        {
            if (c.body.isKinematic) Free(c, M.Held.speed, M.Held.spin);
            c.away = Vector3.zero;
            if (stage == Moves.Carry.None) Held = null;
            else M.Box(new Moves.Load { at = c.t.position, turn = c.t.rotation * c.lie, speed = c.body.linearVelocity, spin = c.body.angularVelocity });
        }
        player.body.load = M.Laden || stage == Moves.Carry.Release ? c : null;
    }

    void Free(Crate c, Vector3 speed, Vector3 spin)
    {
        c.body.detectCollisions = true;
        c.body.isKinematic = false;
        c.body.linearVelocity = speed;
        c.body.angularVelocity = spin;
        c.body.interpolation = RigidbodyInterpolation.Interpolate;
        Physics.IgnoreCollision(c.box, Mover, true);
    }
    CapsuleCollider Mover => mover ? mover : mover = player.GetComponent<CapsuleCollider>();

    // how far it is raised, and what is left of a way aside; how far he is with setting it down, and where
    float lift, lifting, setting;
    Vector3 aside, put;
    Quaternion putTurn;
    public float Lift => lift;
    const float Highest = 1.02f;
    // the top of what stands under a box here, no higher than he reaches over his feet; false for nothing, a slope or somebody
    bool Top(Vector3 at, Quaternion turn, float size, float level, out float top)
    {
        top = 0;
        float feet = M.At.y;
        int n = Physics.BoxCastNonAlloc(new Vector3(at.x, feet + Highest + Half * 2, at.z), new Vector3(size, .01f, size), Vector3.down, met, turn, Highest + Half * 2 - .2f, Feet.World, QueryTriggerInteraction.Ignore);
        bool any = false;
        for (int i = 0; i < n; i++)
        {
            var h = met[i];
            if (h.distance <= 0 || h.normal.y < level || h.point.y > feet + Highest || Named.Ground(h.collider) || Person.Of(h.collider) != null) continue;
            if (!any || h.point.y > top) top = h.point.y;
            any = true;
        }
        return any;
    }
    static Quaternion Flat(Quaternion q) { Vector3 f = q * Vector3.forward; f.y = 0; return f.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(f); }
    float Rise(Moves.Load b, Vector3 fore, Vector3 now)
    {
        float most = 0, far = .16f + Mathf.Clamp(Vector3.Dot(M.Across, fore), 0, 3) * .2f;
        var turn = Flat(b.turn);
        for (int i = 0; i < 5; i++)
        {
            // where it is, where 00 holds it, and the way ahead
            Vector3 at = i == 0 ? now : b.at + fore * (far * (i - 1) / 3);
            if (Top(at, turn, Half * .97f, .8f, out float top)) most = Mathf.Max(most, top + Half + .035f - b.at.y);
        }
        return Mathf.Min(most, .6f);
    }
    // a level place for it before him, held up at all four corners, with room for it
    bool Sets()
    {
        if (M.Carrying != Moves.Carry.Hold) return false;
        Vector3 me = M.At, fore = Quaternion.Euler(0, M.Yaw, 0) * Vector3.forward;
        var turn = Flat(M.Held.turn);
        for (float far = .30f; far < .56f; far += .02f)
        {
            Vector3 at = me + fore * far;
            if (!Top(at, turn, Half * .9f, .97f, out float top) || top < me.y + .22f) continue;
            bool firm = true;
            for (int i = 0; i < 4 && firm; i++) firm = Top(at + turn * new Vector3(i < 2 ? -.12f : .12f, 0, i % 2 == 0 ? -.12f : .12f), turn, .01f, .97f, out float corner) && Mathf.Abs(corner - top) < .02f;
            at.y = top + Half + .003f;
            if (!firm || Physics.CheckBox(at + Vector3.up * .01f, Vector3.one * (Half - .005f), turn, Feet.World, QueryTriggerInteraction.Ignore)) continue;
            put = at;
            putTurn = turn;
            setting = 1e-4f;
            return true;
        }
        return false;
    }

    // he fell: it falls too
    public void Drop()
    {
        if (Held == null) return;
        var b = M.Held;
        M.Release();
        setting = 0;
        if (Held.body.isKinematic) Free(Held, b.speed, b.spin);
        Held = null;
        player.body.load = null;
    }

    // walls, floors and other boxes stop it; it slides along them
    bool Stopped(Crate c, ref Moves.Load b)
    {
        bool hit = false;
        Vector3 from = c.t.position, by = b.at - from;
        float far = by.magnitude;
        if (far > 1e-4f)
        {
            int n = Physics.BoxCastNonAlloc(from, Vector3.one * (Half * .7f), by / far, met, b.turn, far, Feet.World, QueryTriggerInteraction.Ignore);
            float least = far;
            for (int i = 0; i < n; i++) if (met[i].distance > 0) least = Mathf.Min(least, met[i].distance);
            if (least < far) { b.at = from + by / far * least; hit = true; }
        }
        for (int turn = 0; turn < 3; turn++)
        {
            int n = Physics.OverlapBoxNonAlloc(b.at, Vector3.one * (Half - .002f), touch, b.turn, Feet.World, QueryTriggerInteraction.Ignore);
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                var o = touch[i];
                if (!Physics.ComputePenetration(c.box, b.at, b.turn, o, o.transform.position, o.transform.rotation, out var way, out float deep) || deep < 1e-4f) continue;
                b.at += way * deep;
                float into = Vector3.Dot(b.speed, way);
                if (into < 0) b.speed -= way * into;
                any = hit = true;
            }
            if (!any) break;
        }
        return hit;
    }

    // ---- the shop's stock, the lying boxes and the pay
    // the first six are the shop's, the others the warehouse's
    public const int Six = 6;
    readonly Transform[] slots = new Transform[Six + 4];
    readonly bool[] stocked = new bool[2];
    public void Tick(float dt)
    {
        Since += dt;
        Rides_(dt);
        Haul(dt);
        Vector3 me = player.transform.position;
        Site shop = player.world.Shop;
        Site ware = player.world.Ware;
        bool Here(int slot) => slot < Six ? shop : ware;
        if (shop && !slots[0]) for (int k = 0; k < Six; k++) slots[k] = shop.transform.Find("Stock" + k);
        if (ware && !slots[Six]) for (int k = Six; k < slots.Length; k++) slots[k] = ware.transform.Find("Stock" + (k - Six));
        for (int k = 0; k < slots.Length; k++)
        {
            if (!slots[k] || all.Exists(c => c.slot == k)) continue;
            // a new one is only put there while he is not looking on
            if (stocked[k < Six ? 0 : 1] && (slots[k].position - me).magnitude < Fresh) continue;
            var o = Instantiate(carton, slots[k].position, slots[k].rotation, player.world.transform);
            o.name = "Box";
            o.SetActive(true);
            all.Add(new Crate { t = o.transform, body = o.GetComponent<Rigidbody>(), box = o.GetComponent<BoxCollider>(), slot = k });
        }
        for (int w = 0; w < 2; w++) if (slots[w * Six]) stocked[w] = true;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var c = all[i];
            if (c == Held || c.home || c.hands && shop) continue;
            float far = (c.t.position - me).magnitude;
            if (c.slot >= 0 ? !Here(c.slot) : c.hands ? !shop : far > Lost || c.done && far > Frozen) { if (Application.isPlaying) Destroy(c.t.gameObject); else DestroyImmediate(c.t.gameObject); all.RemoveAt(i); continue; }
            if (c.slot >= 0) continue;
            // the ground far from him is not solid
            if (c.body.isKinematic != far > Frozen) c.body.isKinematic = far > Frozen;
            // put down at his feet it eases him back until he stands clear of it; then it is as solid to him as anything
            if (!c.clear)
            {
                if (!player.Down && Physics.ComputePenetration(Mover, me, Quaternion.identity, c.box, c.t.position, c.t.rotation, out var way, out float deep) && new Vector2(way.x, way.z).magnitude > .1f)
                    M.Push(new Vector3(way.x, 0, way.z).normalized * Mathf.Min(deep + .003f, 1.1f * dt));
                else
                {
                    c.clear = true;
                    c.t.gameObject.layer = 0;
                    Physics.IgnoreCollision(c.box, Mover, false);
                }
            }
            if (On && !c.done && !c.body.isKinematic && c.body.linearVelocity.magnitude < .2f && new Vector2(c.t.position.x - Spot.x, c.t.position.z - Spot.z).magnitude < Near && Mathf.Abs(c.t.position.y - Spot.y) < 1.2f) Pays(c);
        }
        for (int k = 0; k < slots.Length; k++) if (!Here(k)) { stocked[k < Six ? 0 : 1] = false; slots[k] = null; }
        // all that was taken is gone again: nothing to bring
        if (On && !all.Exists(c => c.moved && !c.done && !(c.home && Hauls(c.home)))) On = false;
        Offer = Held == null && !player.Down && !player.Rides && !M.Holds ? Find() : null;
        Shine();
    }

    void Pays(Crate c)
    {
        c.done = true;
        Cash += Paid = Pay;
        Since = 0;
        order++;
        if (Application.isPlaying) { PlayerPrefs.SetInt("orders", order); PlayerPrefs.SetInt("cash", Cash); PlayerPrefs.Save(); }
        On = false;
        if (all.Exists(o => o.moved && !o.done && !(o.home && Hauls(o.home)))) Order();
    }

    // where the next one goes: level open ground among the trees, a walk from the shop, never the same place twice running
    void Order()
    {
        On = true;
        for (int k = 0; ; k++)
        {
            var d = new Land.Dice(order, k, 31);
            float a = d.One * 6.2831853f, far = d.In(45, 95);
            Vector2 p = Land.Door + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * far;
            if (k < 200 && !Open(p)) continue;
            Spot = new Vector3(p.x, Land.H(p.x, p.y), p.y);
            // a dollar for each metre
            Pay = Mathf.RoundToInt(far / 5) * 5;
            break;
        }
        if (light_) { if (Application.isPlaying) Destroy(light_.gameObject); else DestroyImmediate(light_.gameObject); light_ = null; }
    }
    static readonly List<Land.Spot> plots = new List<Land.Spot>();
    static bool Open(Vector2 p)
    {
        Land.Near(p.x, p.y, 7, plots);
        if (plots.Count > 0) return false;
        float h = Land.H(p.x, p.y);
        for (int i = 0; i < 8; i++) if (Mathf.Abs(Land.H(p.x + Mathf.Cos(i * .785f) * 1.4f, p.y + Mathf.Sin(i * .785f) * 1.4f) - h) > .32f) return false;
        int x = Mathf.FloorToInt(p.x / Land.TreeCell), z = Mathf.FloorToInt(p.y / Land.TreeCell);
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++) { var t = Land.TreeAt(x + i, z + j); if (t.here && (t.at - p).magnitude < 2.4f) return false; }
        return true;
    }

    // ---- the light over the place: a ring lying on the ground and a tall soft column
    Transform Ring(Vector3 at, float near)
    {
        var o = new GameObject("Drop", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 }.transform;
        o.position = at;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
        const int N = 64;
        void Band(float r0, float y0, float a0, float r1, float y1, float a1, bool lies, float dims)
        {
            int s = v.Count;
            for (int i = 0; i <= N; i++)
            {
                float a = i * 6.2831853f / N, x = Mathf.Cos(a), z = Mathf.Sin(a);
                float G(float r) => lies ? Land.H(at.x + x * r, at.z + z * r) - at.y : 0;
                v.Add(new Vector3(x * r0, y0 + G(r0), z * r0)); v.Add(new Vector3(x * r1, y1 + G(r1), z * r1));
                n.Add(new Vector3(x, 0, z)); n.Add(new Vector3(x, 0, z));
                c.Add(new Color(dims, 1, 1, a0)); c.Add(new Color(dims, 1, 1, a1));
                if (i < N) { int q = s + i * 2; t.AddRange(new[] { q, q + 1, q + 2, q + 1, q + 3, q + 2 }); }
            }
        }
        Band(near - .16f, .05f, 0, near - .05f, .05f, 1, true, 0);
        Band(near - .05f, .05f, 1, near + .02f, .05f, 0, true, 0);
        Band(near - .05f, 0, .34f, near - .05f, 1.6f, .10f, true, 1);
        Band(near - .05f, 1.6f, .10f, near - .05f, 22, 0, false, 1);
        var shape = new Mesh { name = "Drop" };
        shape.SetVertices(v); shape.SetNormals(n); shape.SetColors(c); shape.SetTriangles(t, 0);
        shape.RecalculateBounds();
        o.GetComponent<MeshFilter>().sharedMesh = shape;
        var r = o.GetComponent<MeshRenderer>();
        r.sharedMaterial = glow;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return o;
    }
    void Shine()
    {
        if (On && !light_)
        {
            light_ = Ring(Spot, Near);
        }
        if (light_ && light_.gameObject.activeSelf != On) light_.gameObject.SetActive(On);
    }

    public float Away => new Vector2(Spot.x - player.transform.position.x, Spot.z - player.transform.position.z).magnitude;
    // what his button does now, and where to say it: over his head, which hides the box from behind
    const float Over = 1.86f;
    public string Hint(out Vector3 at)
    {
        at = Vector3.zero;
        if (Offer == null && !player.Rides && !player.Down && !M.Holds && Boots(false) is string boot) { at = player.transform.position + Vector3.up * Over; return boot; }
        if (Offer != null) { at = player.transform.position + Vector3.up * Over; return "Pick up"; }
        if (Held == null || M.Carrying != Moves.Carry.Hold || Cash > 0 && Away > Near) return null;
        at = player.transform.position + Vector3.up * Over;
        return "Put down";
    }
    public void NoLadders() => M.Ladders(none);
}
