using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The game's own camera, looked through from all round wherever it is tight: against the tiger, on it with its back to a wall, in corners and
// under a roof, beside people and the car. Nobody may ever be seen from the inside, on the skin as it really is at that moment, and the
// camera may not be in a wall nor behind one.
public static partial class Build
{
    class Bared { public SkinnedMeshRenderer r; public Vector3[] v; public int[] f; public string who; }
    static readonly List<Bared> baked = new List<Bared>();
    static readonly Dictionary<Mesh, int[]> whole = new Dictionary<Mesh, int[]>();
    static FollowCam view;
    static readonly List<GameObject> walls = new List<GameObject>();
    static int looks, innards, walled, unseen, raised;
    static string firstBad, blind = "";

    static void Bake_()
    {
        foreach (var b in baked) b.v = null;
        baked.Clear();
        void Add(SkinnedMeshRenderer r, string who)
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) return;
            if (!whole.TryGetValue(r.sharedMesh, out var f))
            {
                f = r.sharedMesh.triangles;
                // the tiger's hide without its whiskers and cheek hairs, which are single sheets
                if (cat && r == cat.skin) { if (isHide == null || isHide.Length != r.sharedMesh.vertexCount) Hide(); var all = f; f = Enumerable.Range(0, f.Length / 3).Where(i => isHide[all[i * 3]]).SelectMany(i => new[] { all[i * 3], all[i * 3 + 1], all[i * 3 + 2] }).ToArray(); }
                whole[r.sharedMesh] = f;
            }
            var m = new Mesh();
            r.BakeMesh(m, true);
            var v = m.vertices;
            UnityEngine.Object.DestroyImmediate(m);
            var to = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
            for (int i = 0; i < v.Length; i++) v[i] = to.MultiplyPoint3x4(v[i]);
            baked.Add(new Bared { r = r, v = v, f = f, who = who });
        }
        Add(him.skin, "himself");
        if (cat) Add(cat.skin, "the tiger");
        foreach (var p in Person.all) if (p && p.Ready && (p.At - him.transform.position).sqrMagnitude < 64) Add(p.skin, "somebody");
    }

    // whose inside is seen through this lens, or nobody's
    static string Inside(Vector3 from, Quaternion turn)
    {
        const float Far = 1.3f;
        var a = new List<Vector3>(); var e1 = new List<Vector3>(); var e2 = new List<Vector3>(); var of = new List<string>();
        foreach (var b in baked)
        {
            if (b.r.forceRenderingOff) continue;
            for (int i = 0; i < b.f.Length; i += 3)
            {
                Vector3 p = b.v[b.f[i]];
                float x = p.x - from.x, y = p.y - from.y, z = p.z - from.z;
                if (x * x + y * y + z * z > Far * Far) continue;
                a.Add(p); e1.Add(b.v[b.f[i + 1]] - p); e2.Add(b.v[b.f[i + 2]] - p); of.Add(b.who);
            }
        }
        if (a.Count == 0) return null;
        int backs = 0;
        string who = null;
        for (int j = -1; j <= 1; j++)
            for (int i = -2; i <= 2; i++)
            {
                Vector3 local = new Vector3(i * .475f * 1.085f, j * .9f * .488f, 1), way = turn * local;
                // what is nearer than this the lens cuts away
                float best = Far, least = .06f;
                bool back = false;
                string whose = null;
                for (int k = 0; k < a.Count; k++)
                {
                    Vector3 p = Vector3.Cross(way, e2[k]);
                    float det = Vector3.Dot(e1[k], p);
                    if (Mathf.Abs(det) < 1e-10f) continue;
                    Vector3 s = from - a[k];
                    float u = Vector3.Dot(s, p) / det;
                    if (u < 0 || u > 1) continue;
                    Vector3 q = Vector3.Cross(s, e1[k]);
                    float w = Vector3.Dot(way, q) / det;
                    if (w < 0 || u + w > 1) continue;
                    float t = Vector3.Dot(e2[k], q) / det;
                    if (t < least || t > best) continue;
                    best = t; back = det < 0; whose = of[k];
                }
                if (back) { backs++; who = whose; }
            }
        return backs >= 2 ? who : null;
    }

    static void Judge(string when)
    {
        looks++;
        Vector3 at = view.transform.position;
        string who = Inside(at, view.transform.rotation);
        int solid = him.car ? Feet.World & ~(1 << Car.Layer) : Feet.World;
        bool stuck = Physics.CheckSphere(at + view.transform.forward * .06f, .05f, solid, QueryTriggerInteraction.Ignore) || Physics.Linecast(view.Pivot, at, solid, QueryTriggerInteraction.Ignore);
        if (view.Hides > 0) { unseen++; blind += when.Substring(when.IndexOf(", turned") + 8).Replace(" tipped ", "") + " "; }
        if (view.Lift > .05f) raised++;
        if (who != null) innards++;
        if (stuck) walled++;
        if (who != null || stuck) firstBad ??= $"{when}: {(who != null ? "inside " + who : "in a wall")}, {(at - view.Pivot).magnitude:0.00} m away, gave way {view.Lift:0.0}, hides {view.Hides}";
    }
    static void Begin_() { looks = innards = walled = unseen = raised = 0; firstBad = null; blind = ""; }
    static void Say_(string when, float mayHide = .04f)
    {
        Debug.Log($"AXE view, {when}: {looks} looks, {innards} into a body, {walled} into a wall, {raised} raised, {unseen} with somebody hidden{(firstBad == null ? "" : "; first " + firstBad)}{(blind == "" ? "" : "; hidden at " + blind)}");
        Need(innards == 0, $"{when} the camera sees the inside of a body {innards} times in {looks}; {firstBad}");
        Need(walled == 0, $"{when} the camera is in a wall {walled} times in {looks}; {firstBad}");
        Need(unseen <= looks * mayHide, $"{when} somebody has to be hidden {unseen} times in {looks}");
    }
    static readonly float[] Tips = { -55, -30, -10, 9, 30, 58 };
    static void Around(string when, float yaw, bool armed = false, int turn = 30)
    {
        Physics.SyncTransforms();
        Bake_();
        foreach (float tip in Tips) for (int y = 0; y < 360; y += turn) { view.See(yaw + y, tip, armed, 0); Judge($"{when}, turned {y}, tipped {tip}"); }
    }
    static void Snap(string name, float yaw, float pitch, bool armed = false)
    {
        view.See(yaw, pitch, armed, 0);
        if (!Wanted(name)) return;
        eye.fieldOfView = 52;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, name + ".jpg"), Frozen(() => Photo(1280, 576)).EncodeToJPG(88));
    }
    // a wall that is `off` metres from `mid`, its face towards it
    static void Wall(Vector3 mid, float way, float off, float wide = 9, float high = 5)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.transform.rotation = Quaternion.Euler(0, way, 0);
        o.transform.position = mid + o.transform.forward * (off + .15f) + Vector3.up * (high / 2 - 1);
        o.transform.localScale = new Vector3(wide, high, .3f);
        o.GetComponent<Renderer>().sharedMaterial = Mat("fort_wall");
        walls.Add(o);
        Physics.SyncTransforms();
    }
    static void Roof(Vector3 mid, float up)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.transform.position = mid + Vector3.up * (up + .15f);
        o.transform.localScale = new Vector3(9, .3f, 9);
        o.GetComponent<Renderer>().sharedMaterial = Mat("fort_wall");
        walls.Add(o);
        Physics.SyncTransforms();
    }
    static void Pole(Vector3 at)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        o.transform.position = at + Vector3.up * 2;
        o.transform.localScale = new Vector3(.7f, 4, .7f);
        o.GetComponent<Renderer>().sharedMaterial = Mat("fort_wall");
        walls.Add(o);
        Physics.SyncTransforms();
    }
    static void Clear_() { foreach (var o in walls) UnityEngine.Object.DestroyImmediate(o); walls.Clear(); Physics.SyncTransforms(); }

    // everything close round something at `mid` that faces `yaw`: how far off a wall stands behind, beside and before it
    static void Pressed(string what, Vector3 mid, float yaw, float back, float beside, float before, float roof, bool armed = false)
    {
        var sets = new (string name, Action make)[]
        {
            ("its back to a wall", () => Wall(mid, yaw + 180, back)),
            ("a wall on the left", () => Wall(mid, yaw - 90, beside)),
            ("a wall on the right", () => Wall(mid, yaw + 90, beside)),
            ("a wall before it", () => Wall(mid, yaw, before)),
            ("a corner", () => { Wall(mid, yaw + 180, back); Wall(mid, yaw - 90, beside); }),
            ("an alley", () => { Wall(mid, yaw + 180, back); Wall(mid, yaw - 90, beside + .2f); Wall(mid, yaw + 90, beside + .2f); }),
            ("a wall askew", () => Wall(mid, yaw + 140, back)),
            ("a trunk behind", () => Pole(mid + Quaternion.Euler(0, yaw + 180, 0) * Vector3.forward * (back + .35f))),
            ("a roofed corner", () => { Wall(mid, yaw + 180, back + .4f); Wall(mid, yaw - 90, beside + .4f); Roof(mid, roof); }),
        };
        foreach (var (name, make) in sets)
        {
            Begin_();
            make();
            Around($"{what}, {name}", yaw, armed, 30);
            Say_($"{what}, {name}", name.StartsWith("a roofed") ? .3f : .04f);
            if (name == "its back to a wall" || name == "a corner") Snap($"90-{what.Replace(' ', '-')}-{(name == "a corner" ? "corner" : "wall")}", yaw, 9, armed);
            Clear_();
        }
    }

    static void Views()
    {
        Weapon(false);
        view = eye.GetComponent<FollowCam>();
        cat = who.tiger;
        cat.Setup();
        Player.Main = who;
        var (lane, yaw) = Lane(33, 1.6f);

        // on foot in the open nothing is different from before
        cat.Place(lane + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 25, yaw);
        Stand(lane.x, lane.z, yaw); Play(20);
        view.See(yaw, 9, false, 0);
        float far = (view.transform.position - view.Pivot).magnitude;
        Need(Mathf.Abs(far - view.distance) < .02f && view.Lift == 0 && view.Hides == 0, $"in the open the camera is {far:0.00} m behind him, raised {view.Lift:0}");
        Begin_(); Around("on foot in the open", yaw, false, 15); Say_("on foot in the open", 0);
        Pressed("on foot", him.moves.At, yaw, .32f, .32f, .4f, 2.1f);
        Weapon(true); Play(30);
        Begin_(); Around("armed in the open", yaw, true, 15); Say_("armed in the open", 0);
        Pressed("armed", him.moves.At, yaw, .32f, .32f, .4f, 2.1f, true);
        Weapon(false); Play(20);

        // close up against the tiger, all round it, turned to it and away from it; and he does not stand in it himself
        cat.Place(new Vector3(lane.x, H(lane.x, lane.z), lane.z), yaw);
        var mover = who.GetComponent<CapsuleCollider>();
        Begin_();
        float deep = 0;
        string where = "";
        Hide();
        for (int a = 0; a < 360; a += 30)
        {
            Vector3 out_ = Quaternion.Euler(0, yaw + a, 0) * Vector3.forward, p = cat.At;
            for (float r = .2f; r < 3.4f; r += .04f)
            {
                p = cat.At + out_ * r; p.y = H(p.x, p.z);
                if (!cat.Aside(mover, p, out _)) break;
            }
            Stand(p.x, p.z, yaw + a + (a % 60 == 0 ? 180 : 0));
            Play(12);
            var w = Pierce("beside");
            if (w.Count > 0 && w.Values.Max() > deep) { deep = w.Values.Max(); where = $"{a} degrees round it, {Say(w)}"; }
            Around($"beside the tiger at {a}", yaw + a);
            if (a % 90 == 0) Snap($"90-beside-tiger-{a}", yaw + a + 180, 9);
        }
        Say_("beside the tiger");
        Debug.Log($"AXE view: on foot against the tiger he is at most {deep * 1000:0} mm in it {where}");
        Need(deep < .04f, $"on foot he walks {deep * 1000:0} mm into the tiger, {where}");

        // the check itself: put into the tiger on purpose, it has to say so
        {
            Bake_();
            Vector3 chest = cat.bones.First(b => b.name == "c_spine_02").position;
            int told = 0;
            for (int y = 0; y < 360; y += 45) if (Inside(chest, Quaternion.Euler(5, yaw + y, 0)) == "the tiger") told++;
            Debug.Log($"AXE view: put inside the tiger on purpose, the check notices it {told} times in 8");
            Need(told == 8, $"the check does not see that the camera is in the tiger ({told} of 8)");
        }

        // getting on, sitting, pressed against things, galloping between the trees, getting off
        Set(lane, yaw, new Vector3(-1.5f, 0, .3f), 60);
        view.See(yaw + 20, 9, false, 0);
        Begin_();
        void Live(int i, float turned, float tip) { view.See(yaw + turned, tip, false, Tick); if (i % 3 == 0) { Bake_(); Judge("moving " + i); } }
        Climb(i => Live(i, 20 + i, 9));
        Say_("getting on", 0);
        Go(60);
        view.See(yaw, 9, false, 0);
        far = (view.transform.position - view.Pivot).magnitude;
        Need(Mathf.Abs(far - 5.7f) < .02f && view.Lift == 0 && view.Hides == 0, $"riding in the open the camera is {far:0.00} m behind, raised {view.Lift:0}");
        Begin_(); Around("riding in the open", yaw, false, 15); Say_("riding in the open", 0);
        Snap("90-riding-low", yaw + 10, -40);
        Pressed("riding", cat.At, yaw, 1.7f, .85f, 2.4f, 3.3f);
        Set2(lane, yaw);
        Begin_();
        view.See(yaw, 9, false, 0);
        Go(110, 1, each: i => Live(i, i * 1.5f, 9 - i * .4f));
        Go(110, 1, turn: 60, each: i => Live(i, 165 + i * 2, -35 + i * .8f));
        Say_("at a gallop", .02f);
        Set2(lane, yaw);
        view.See(yaw, 9, false, 0);
        Begin_();
        Alight(i => Live(i, i, 9));
        Say_("getting off", 0);

        // the people in the shop, near each of them
        var shop = Find(Land.Place.Shop, Vector2.zero);
        Stand(new Vector3(Land.Door.x + .2f, shop.height + .1f, Land.Door.y - 4), 0); Play(20);
        Attend(20);
        Begin_();
        int met = 0;
        foreach (var p in Person.all.Where(p => p && p.Ready && p.skin.enabled).ToArray())
        {
            for (int a = 0; a < 360; a += 90)
            {
                Vector3 at = p.At + Quaternion.Euler(0, p.Yaw + a, 0) * Vector3.forward * .62f;
                if (Physics.CheckCapsule(at + Vector3.up * .5f, at + Vector3.up * 1.2f, .2f, Feet.World, QueryTriggerInteraction.Ignore)) continue;
                Stand(at, p.Yaw + a + 180); him.Pose(Tick);
                met++;
                Around($"beside person {p.name} at {a}", p.Yaw + a, false, 45);
                if (met == 1) Snap("90-beside-person", p.Yaw + a, 9);
            }
        }
        Say_($"beside people, {met} places", .1f);

        Need(met > 0, "there is nobody to stand beside");
        if (who.car)
        {
            who.car.gameObject.SetActive(true);
            who.car.Setup();
            Physics.SyncTransforms();
            Begin_();
            for (int a = 0; a < 360; a += 45)
            {
                Vector3 d = Quaternion.Euler(0, a, 0) * new Vector3(1.45f, 0, 0), l = d.normalized * 3.6f;
                l.x = Mathf.Clamp(l.x, -1.6f, 1.6f); l.z = Mathf.Clamp(l.z, -3.4f, 3.4f);
                Vector3 at = who.car.transform.TransformPoint(l);
                Stand(at.x, at.z, who.car.Yaw); Play(4);
                Around($"beside the car at {a}", who.car.Yaw, false, 45);
            }
            Say_("beside the car");
            who.car.gameObject.SetActive(false);
        }
        view.See(0, 9, false, 0);
        Player.Main = null;
        Stand(0, 0, 0); Play(20);
    }

    // he sits in it (Drives.cs): the open road, and pressed in on every side
    static void CarViews()
    {
        view = eye.GetComponent<FollowCam>();
        float yaw = car_.Yaw;
        Begin_(); Around("driving in the open", yaw, false, 30); Say_("driving in the open", 0);
        Pressed("driving", car_.At, yaw, 3.3f, 1.5f, 3.3f, 3.2f);
        view.See(0, 9, false, 0);
    }
}
