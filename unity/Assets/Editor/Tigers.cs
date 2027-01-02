using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Puts the white tiger together from what blender/tiger.py wrote, and tries it out: he gets on from every side, walks, trots, gallops, leaps,
// goes up and down banks and into walls, and gets off; all the while no part of him may be in its hide and no paw may slide.
public static partial class Build
{
    static Tiger MakeTiger(Player p)
    {
        using var r = new BinaryReader(new MemoryStream(Load<TextAsset>("Models/tiger_mesh.bytes").bytes));
        float[] F(int n) { var v = new float[n]; for (int i = 0; i < n; i++) v[i] = r.ReadSingle(); return v; }
        var o = new GameObject("White tiger", typeof(Tiger));
        var t = o.GetComponent<Tiger>();
        t.frame = new GameObject("Frame").transform;
        t.frame.SetParent(o.transform, false);
        int count = r.ReadInt32();
        t.bones = new Transform[count];
        var bind = new Matrix4x4[count];
        for (int i = 0; i < count; i++)
        {
            var b = t.bones[i] = new GameObject(System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()))).transform;
            int up = r.ReadInt32();
            b.SetParent(up < 0 ? t.frame : t.bones[up], false);
            float[] v = F(7), m = F(16);
            b.localPosition = new Vector3(v[0], v[1], v[2]);
            b.localRotation = new Quaternion(v[3], v[4], v[5], v[6]).normalized;
            for (int k = 0; k < 16; k++) bind[i][k / 4, k % 4] = m[k];
        }
        int points = r.ReadInt32(), faces = r.ReadInt32();
        float[] at = F(points * 3), nor = F(points * 3), uv = F(points * 2);
        var with = new int[points * 4];
        for (int i = 0; i < with.Length; i++) with[i] = r.ReadInt32();
        float[] w = F(points * 4);
        var tri = new int[faces * 3];
        for (int i = 0; i < tri.Length; i++) tri[i] = r.ReadInt32();
        var mesh = new Mesh { name = "tiger" };
        mesh.vertices = Enumerable.Range(0, points).Select(i => new Vector3(at[i * 3], at[i * 3 + 1], at[i * 3 + 2])).ToArray();
        mesh.normals = Enumerable.Range(0, points).Select(i => new Vector3(nor[i * 3], nor[i * 3 + 1], nor[i * 3 + 2])).ToArray();
        mesh.uv = Enumerable.Range(0, points).Select(i => new Vector2(uv[i * 2], uv[i * 2 + 1])).ToArray();
        mesh.boneWeights = Enumerable.Range(0, points).Select(i => new BoneWeight
        {
            boneIndex0 = with[i * 4], boneIndex1 = with[i * 4 + 1], boneIndex2 = with[i * 4 + 2], boneIndex3 = with[i * 4 + 3],
            weight0 = w[i * 4], weight1 = w[i * 4 + 1], weight2 = w[i * 4 + 2], weight3 = w[i * 4 + 3],
        }).ToArray();
        mesh.bindposes = bind;
        mesh.triangles = tri;
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, Out + "tiger.asset");
        t.skin = new GameObject("Hide", typeof(SkinnedMeshRenderer)).GetComponent<SkinnedMeshRenderer>();
        t.skin.transform.SetParent(o.transform, false);
        t.skin.sharedMesh = mesh;
        t.skin.bones = t.bones;
        t.skin.rootBone = t.bones[0];
        t.skin.sharedMaterial = Mat("tiger");
        t.skin.quality = SkinQuality.Bone4;
        t.skin.updateWhenOffscreen = true;
        t.file = Load<TextAsset>("Resources/tiger/moves.bytes");
        SecondSeat(t, mesh);
        // what walls and trunks meet: its body, and him sitting on it
        t.trunk = o.AddComponent<CapsuleCollider>();
        t.trunk.isTrigger = true;
        t.trunk.direction = 2; t.trunk.center = new Vector3(0, .74f, .12f) * Tiger.Big; t.trunk.radius = .26f * Tiger.Big; t.trunk.height = 1.95f * Tiger.Big;
        t.sitter = o.AddComponent<CapsuleCollider>();
        t.sitter.isTrigger = true;
        t.sitter.center = new Vector3(0, 2.1f, .42f); t.sitter.radius = .32f; t.sitter.height = 1.05f;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = "Shade";
        q.transform.SetParent(o.transform, false);
        q.transform.localScale = new Vector3(.95f * Tiger.Big, 2.1f * Tiger.Big, 1);
        q.GetComponent<Renderer>().sharedMaterial = Mat("blob");
        q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        t.shade = q.transform;
        Layer(o, 2);
        // open ground in his sight when he starts
        for (float d = 4.2f; d < 11; d += .4f)
            for (int k = 0; k < 9; k++)
            {
                float a = (k % 2 == 0 ? 1 : -1) * (20 + (k + 1) / 2 * 7) * Mathf.Deg2Rad;
                Vector3 s = new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d);
                if (!Tiger.Open(s)) continue;
                o.transform.SetPositionAndRotation(At(s.x, s.z), Quaternion.Euler(0, Mathf.Atan2(-s.x, -s.z) * Mathf.Rad2Deg + 38, 0));
                p.tiger = t;
                Debug.Log($"AXE tiger: {points} points, {faces} triangles, {count} bones, waits at {o.transform.position}");
                return t;
            }
        throw new Exception("no place for the tiger");
    }

    static Tiger cat;
    // one 60th of a second on it, the real scripts and the stick as in the game
    static void Go(int steps, float push = 0, bool jump = false, Action<int> each = null, float turn = 0)
    {
        for (int i = 0; i < steps; i++)
        {
            face += turn * Tick;
            World.Main.Fill(cat.At, him.moves);
            him.look = Quaternion.Euler(6, face, 0) * Vector3.forward;
            if (who.Rides) who.Steer(new Vector2(0, push), face, jump, Tick);
            else cat.Go(Vector3.zero, 0, false, Tick);
            Physics.SyncTransforms();
            him.Pose(Tick);
            World.Main.stir.Tick(him.transform, Tick);
            alive.Swing(Tick);
            each?.Invoke(i);
        }
    }

    // ---- his skin against the hide
    static int[] hide;
    static Vector3[] hideN;
    static bool[] isHide;
    static string[] partOf;
    static readonly Dictionary<string, (float deep, string when, int many)> pierced = new Dictionary<string, (float, string, int)>();
    static Mesh catNow, himNow;
    static void Hide()
    {
        var m = cat.skin.sharedMesh;
        var v = m.vertices;
        var tri = m.triangles;
        // the hide is the largest piece that hangs together; the hairs of the cheeks and the whiskers are not in his way
        var weld = new Dictionary<Vector3Int, int>();
        var id = new int[v.Length];
        for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 100000); if (!weld.TryGetValue(k, out id[i])) weld[k] = id[i] = weld.Count; }
        var up = Enumerable.Range(0, weld.Count).ToArray();
        int Top(int a) { while (up[a] != a) a = up[a] = up[up[a]]; return a; }
        for (int i = 0; i < tri.Length; i += 3) { int a = Top(id[tri[i]]); up[Top(id[tri[i + 1]])] = a; up[Top(id[tri[i + 2]])] = Top(a); }
        var root = id.Select(Top).ToArray();
        int big = root.GroupBy(x => x).OrderByDescending(g => g.Count()).First().Key;
        isHide = root.Select(x => x == big).ToArray();
        hide = Enumerable.Range(0, v.Length).Where(i => isHide[i]).ToArray();
        string Part(string b) => b.StartsWith("upper_leg") ? "thigh" : b.StartsWith("lower_leg") ? "shin" : b.StartsWith("foot") || b.StartsWith("toes") ? "foot" : b.StartsWith("upper_arm") || b.StartsWith("lower_arm") ? "arm"
            : b.StartsWith("hand") || b.Contains("thumb") || b.Contains("index") || b.Contains("middle") || b.Contains("ring") || b.Contains("little") || b.Contains("pinky") ? "hand" : b == "hips" ? "hips" : b == "head" ? "head" : "body";
        var bones = him.skin.bones;
        partOf = him.skin.sharedMesh.boneWeights.Select(b => Part(bones[b.boneIndex0].name)).ToArray();
        catNow = new Mesh(); himNow = new Mesh();
    }

    // how deep each part of him is in it now (m)
    static Dictionary<string, float> Pierce(string when)
    {
        cat.skin.BakeMesh(catNow, true);
        him.skin.BakeMesh(himNow, true);
        Matrix4x4 a = cat.skin.transform.localToWorldMatrix, b = him.skin.transform.localToWorldMatrix;
        Vector3[] v = catNow.vertices, n = catNow.normals, h = himNow.vertices;
        const float Cell = .06f;
        var grid = new Dictionary<Vector3Int, List<int>>();
        Vector3Int C(Vector3 p) => Vector3Int.FloorToInt(p / Cell);
        foreach (int i in hide) { v[i] = a.MultiplyPoint3x4(v[i]); n[i] = a.MultiplyVector(n[i]).normalized; var c = C(v[i]); if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<int>(); l.Add(i); }
        var worst = new Dictionary<string, float>();
        var some = new List<(float d, int i)>();
        for (int k = 0; k < h.Length; k++)
        {
            Vector3 p = b.MultiplyPoint3x4(h[k]);
            var c = C(p);
            some.Clear();
            // the hide's points are up to 5 cm apart; deeper than this ring nothing gets without its neighbours showing it
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                if (grid.TryGetValue(c + new Vector3Int(x, y, z), out var l)) foreach (int i in l) some.Add(((v[i] - p).sqrMagnitude, i));
            if (some.Count < 3) continue;
            some.Sort((q, s) => q.d.CompareTo(s.d));
            // inside only if it is behind every one of the nearest points' faces
            float outside = -9;
            for (int j = 0; j < Mathf.Min(5, some.Count); j++) outside = Mathf.Max(outside, Vector3.Dot(p - v[some[j].i], n[some[j].i]));
            if (outside >= 0) continue;
            string part = partOf[k];
            worst[part] = Mathf.Max(worst.TryGetValue(part, out float was) ? was : 0, -outside);
        }
        foreach (var w in worst) if (!pierced.TryGetValue(w.Key, out var o) || o.deep < w.Value) pierced[w.Key] = (w.Value, when, 0);
        return worst;
    }
    static string Say(Dictionary<string, float> w) => w.Count == 0 ? "nothing" : string.Join(", ", w.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value * 1000:0} mm"));

    static void Beside(string name, float x, float y, float z, float up = .95f, float fov = 42, int w = 960, int h = 592)
    {
        Quaternion q = Quaternion.Euler(0, cat.Yaw, 0);
        // (the places were chosen when it was smaller)
        Shot(name, cat.At + q * new Vector3(x, y, z) * 1.38f, cat.At + Vector3.up * (up * 1.4f), fov, w, h);
    }

    // stands it and him somewhere, he on foot beside or behind it
    static void Set(Vector3 at, float yaw, Vector3 from, float turned)
    {
        if (who.seat != Player.Seat.None) throw new Exception("he is still on the tiger");
        cat.Place(new Vector3(at.x, H(at.x, at.z), at.z), yaw);
        Vector3 p = cat.At + Quaternion.Euler(0, yaw, 0) * from;
        Stand(p.x, p.z, yaw + turned);
        Play(10);
    }

    // all that can keep him from getting on
    static string Bars() => $"seat {who.seat}, trip {who.trip}, laden {who.Laden}, down {who.Down}, holds {him.moves.Holds}, he flies {him.flight.Airborne}, throws {him.moves.ThrowStage}, near {cat.Near(him.moves.At)}, "
        + $"it flies {cat.Airborne}, stage {him.moves.Stage}, he at {him.moves.At}, it at {cat.At}, ground {H(him.moves.At.x, him.moves.At.z):0.00}";

    // on his way to its side and up, step by step as Player does it
    static int Climb(Action<int> each = null)
    {
        string bars = Bars();
        Need(who.GetOn(), "he cannot get on the tiger: " + bars);
        int n = 0;
        for (; n < 240 && who.seat != Player.Seat.Sits && who.seat != Player.Seat.None; n++)
        {
            if (who.seat == Player.Seat.Goes)
            {
                World.Main.Fill(him.moves.At, him.moves);
                him.moves.Ask(Vector2.zero, face, 0, false, false, false, false, 0);
                who.Approach(him.moves, Tick);
                if (who.seat == Player.Seat.Goes)
                {
                    Vector3 was = him.moves.At;
                    him.moves.Step(Tick);
                    who.Keep(him.moves, was);
                    if (cat.Aside(who.GetComponent<CapsuleCollider>(), him.moves.At, out var aside)) { him.moves.Push(aside); him.moves.Step(0); }
                    him.flight.Read(him.moves);
                    him.transform.SetPositionAndRotation(him.moves.At, Quaternion.Euler(0, him.moves.Yaw, 0));
                    cat.Go(Vector3.zero, 0, false, Tick);
                    Physics.SyncTransforms();
                    him.Pose(Tick);
                    alive.Swing(Tick);
                    continue;
                }
            }
            Go(1);
            each?.Invoke(n);
        }
        Need(who.seat == Player.Seat.Sits, "he never gets up on the tiger: " + who.seat);
        return n;
    }
    static void Alight(Action<int> each = null)
    {
        Go(60);
        Need(who.GetOff(), "he cannot get off the tiger");
        for (int n = 0; n < 120 && who.seat != Player.Seat.None; n++) { Go(1); each?.Invoke(n); }
        Need(who.seat == Player.Seat.None && !him.mount && !cat.Rider, "he never gets off the tiger");
        Play(30);
        float g = Mathf.Min(him.feet.SoleGap(0), him.feet.SoleGap(1));
        Need(Mathf.Abs(g) < .03f, $"off the tiger his shoes are {g * 1000:0} mm off the ground");
    }

    // a level, open lane of this length: from where, and which way
    static (Vector3 at, float yaw) Lane(float length, float most)
    {
        for (int ring = 0; ring < 60; ring++)
            for (int k = 0; k < 24; k++)
            {
                float a = k * 15 * Mathf.Deg2Rad, r = 6 + ring * 2;
                Vector3 p = new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
                for (int d = 0; d < 8; d++)
                {
                    Vector3 way = Quaternion.Euler(0, d * 45, 0) * Vector3.forward;
                    bool good = true;
                    for (float u = 0; u <= length && good; u += 1.2f) good = Clear(p + way * u) && Roads.Edge(p.x + way.x * u, p.z + way.z * u) > 1.5f && Mathf.Abs(H(p.x + way.x * u, p.z + way.z * u) - H(p.x, p.z)) < most;
                    if (good) return (p, d * 45);
                }
            }
        throw new Exception("no open lane for the tiger");
    }
    static bool Clear(Vector3 p)
    {
        plots.Clear();
        Land.Near(p.x, p.z, 1.5f, plots);
        int i = Mathf.FloorToInt(p.x / Land.TreeCell), j = Mathf.FloorToInt(p.z / Land.TreeCell);
        for (int q = 0; q < 9; q++) { var t = Land.TreeAt(i + q % 3 - 1, j + q / 3 - 1); if (t.here && (t.at - new Vector2(p.x, p.z)).magnitude < 1.5f) return false; }
        return plots.Count == 0;
    }

    static void Tigers()
    {
        Weapon(false);
        cat = who.tiger;
        cat.Setup();
        Need(Tiger.Main == cat, "the tiger is not known");
        Hide();
        pierced.Clear();
        Go(60);
        Screen("92-tiger-start", new string[0], null, Vector2.zero);

        // standing: all four paws on the ground, a breath and a look round
        var (lane, yaw) = Lane(33, 1.6f);
        Set(lane, yaw, new Vector3(-1.5f, 0, .3f), 60);
        float off = 0, slid = 0;
        for (int i = 0; i < 240; i++) { Go(1); if (i > 60) for (int k = 0; k < 4; k++) { off = Mathf.Max(off, Mathf.Abs(cat.Gap(k))); slid = Mathf.Max(slid, cat.Slid(k)); } }
        Debug.Log($"AXE tiger stands: paws {off * 1000:0} mm off the ground, {slid * 1000:0} mm aside at most");
        Need(off < .018f, $"the standing tiger's paws are {off * 1000:0} mm off the ground");
        // and its knees are still: no flicking from one picture to the next
        {
            Transform Bone(string n) => cat.bones.First(b => b.name == n + "_00");
            var knees = new[] { "l_tibiaRibbon", "r_tibiaRibbon", "l_tibiaRibbonFront", "r_tibiaRibbonFront" }.Select(Bone).ToArray();
            var a = new Vector3[4]; var b_ = new Vector3[4];
            var flicks = new List<float>();
            for (int i = 0; i < 300; i++)
            {
                Go(1);
                float worst = 0;
                for (int k = 0; k < 4; k++) { Vector3 p = knees[k].position; if (i > 1) worst = Mathf.Max(worst, (p - 2 * a[k] + b_[k]).magnitude); b_[k] = a[k]; a[k] = p; }
                if (i > 1) flicks.Add(worst);
            }
            flicks.Sort();
            float often = flicks[(int)(flicks.Count * .9f)], most = flicks[flicks.Count - 1];
            Debug.Log($"AXE tiger stands: a knee flicks by {often * 1000:0.00} mm, {most * 1000:0.0} at most");
            Need(often < .0012f, $"the standing tiger's knee flicks by {often * 1000:0.0} mm with every picture");
        }
        Beside("92-tiger-a-side", 3, 1.1f, .2f, .6f); Beside("92-tiger-a-front", .9f, 1, 3, .6f); Beside("92-tiger-a-face", .5f, 1.1f, 2.1f, .95f, 26);

        // on and off, from each side and from behind and before it
        foreach (var (from, turned, name) in new[] { (new Vector3(-1.5f, 0, .3f), 60f, "left"), (new Vector3(1.4f, 0, -.3f), -80f, "right"), (new Vector3(-.4f, 0, -2.1f), 0f, "behind"), (new Vector3(.3f, 0, 2.15f), 180f, "before") })
        {
            Set(lane, yaw, from, turned);
            Need(who.TigerHint(out _) == "Ride", "no word that he can ride, from " + name);
            float deep = 0;
            string what = "";
            int shot = 0, steps = Climb(n =>
            {
                if (n % 3 == 0) { var w = Pierce("getting on from " + name); if (w.Count > 0 && w.Values.Max() > deep) { deep = w.Values.Max(); what = $"at {him.hop:0.00}: " + Say(w); } }
                if (name == "left" && him.hop > .12f + shot * .19f && shot < 5) Beside("92-tiger-b-on-" + shot++, -1.6f, 1.5f, 2.7f, .9f);
            });
            Debug.Log($"AXE tiger, on from {name} after {steps / 60f:0.00} s, deepest {what}");
            Need(deep < .045f, $"getting on from {name} he goes through the tiger ({deep * 1000:0} mm)");
            deep = 0; shot = 0;
            Alight(n =>
            {
                if (n % 3 == 0) { var w = Pierce("getting off"); if (w.Count > 0 && w.Values.Max() > deep) { deep = w.Values.Max(); what = $"at {him.hop:0.00}: " + Say(w); } }
                if (name == "left" && him.hop < .8f - shot * .3f && shot < 2) Beside("92-tiger-c-off-" + shot++, -1.6f, 1.5f, 2.7f, .9f);
            });
            Debug.Log($"AXE tiger, off again, deepest {what}");
            Need(deep < .045f, $"getting off he goes through the tiger ({deep * 1000:0} mm)");
            Vector3 d = him.moves.At - cat.At;
            Need(new Vector2(d.x, d.z).magnitude > .5f, "off the tiger he stands in it");
        }

        // the seat, and every pace
        pierced.Clear();
        Set(lane, yaw, new Vector3(-1.5f, 0, .3f), 60);
        Climb();
        Go(40, each: _ => Pierce("sitting"));
        string Still() => $"in the hide: {(pierced.Count == 0 ? "nothing" : string.Join(", ", pierced.OrderByDescending(p => p.Value.deep).Select(p => $"{p.Key} {p.Value.deep * 1000:0} mm ({p.Value.when})")))}";
        Debug.Log($"AXE tiger, sitting: hands {him.Pose_.Short * 1000:0} mm short, leaning {him.Pose_.Leans:0}, {Still()}");
        Beside("93-sit-side", 3, 1.4f, .3f); Beside("93-sit-left", -3, 1.4f, .3f); Beside("93-sit-front", .3f, 1.5f, 3.2f); Beside("93-sit-back", -.6f, 1.8f, -3); Beside("93-sit-quarter", 2, 1.6f, 2.2f);
        Beside("93-sit-hands", 1.1f, 1.7f, 1.4f, 1.15f, 26); Beside("93-sit-leg", 1.5f, .9f, .3f, .85f, 34); Beside("93-sit-top", .1f, 4, .1f, .9f);
        foreach (var (name, push, speed) in new[] { ("walk", .4f, Tiger.Walk), ("trot", .8f, Tiger.Trot), ("run", 1f, Tiger.Gallop) })
        {
            Set2(lane, yaw);
            Go(name == "run" ? 75 : 60, push);
            Need(Mathf.Abs(cat.Speed - speed) < .35f, $"at a {name} the tiger goes {cat.Speed:0.0} m/s, not {speed}");
            float worst = 0, slide = 0, gap = 0, reach = 0, bob = 0, low = 9;
            int held = 0, n = name == "run" ? 60 : 96;
            Vector3 from = cat.At;
            Go(n, push, each: i =>
            {
                if (i % 2 == 0) { var w = Pierce(name); if (w.Count > 0) worst = Mathf.Max(worst, w.Values.Max()); }
                reach = Mathf.Max(reach, him.Pose_.Short);
                float y = Ik.Find(him.model, "head").position.y - cat.At.y;
                bob = Mathf.Max(bob, y); low = Mathf.Min(low, y);
                for (int k = 0; k < 4; k++) if (cat.Stands(k)) { held++; slide = Mathf.Max(slide, cat.Slid(k)); gap = Mathf.Max(gap, Mathf.Abs(cat.Gap(k))); }
                if (i % 7 == 3 && i < 32) Beside($"94-{name}-{i / 7}", 3.1f, 1.2f, .4f);
                if (i == 40) { Beside($"94-{name}-front", .8f, 1.4f, 3.4f); Beside($"94-{name}-back", -.9f, 1.7f, -3.2f); }
            });
            Debug.Log($"AXE tiger at a {name}: {(cat.At - from).magnitude / (n * Tick):0.0} m/s, a standing paw slid {slide * 1000:0} mm and was {gap * 1000:0} mm off the ground at most ({held} paws), his head moves {(bob - low) * 100:0} cm up and down, hands {reach * 1000:0} mm short, in the hide {worst * 1000:0} mm");
            Need(slide < .03f, $"at a {name} the tiger's paws slide {slide * 1000:0} mm");
            Need(gap < .035f, $"at a {name} its paws are {gap * 1000:0} mm off the ground");
            Need(held > n / 3, $"at a {name} it hardly treads on the ground");
        }
        // turning at a gallop, both ways
        Set2(lane, yaw);
        Go(40, 1); Go(50, 1, turn: 70, each: i => { if (i % 3 == 0) Pierce("turning"); if (i == 30) Beside("94-turn", .6f, 1.5f, 3.6f); }); Go(50, .8f, turn: -90, each: i => { if (i % 3 == 0) Pierce("turning"); });

        // a leap from the gallop, and one from standing
        foreach (var (name, push, run) in new[] { ("leap", 1f, 60), ("hop", 0f, 20) })
        {
            Set2(lane, yaw);
            Go(run, push);
            Vector3 from = cat.At;
            float top = 0, air = 0, far = 0;
            Vector3 left = from;
            bool up = false, landed = false;
            Go(100, push, true, i =>
            {
                top = Mathf.Max(top, cat.At.y - H(cat.At.x, cat.At.z));
                if (cat.Airborne && !up && !landed) { up = true; left = cat.At; }
                if (up && !cat.Airborne) { up = false; landed = true; far = Vector3.ProjectOnPlane(cat.At - left, Vector3.up).magnitude; }
                if (up) air += Tick;
                if (i % 2 == 0) Pierce("the " + name);
                if (i % 9 == 4 && i < 68) Beside($"95-{name}-{i / 9}", 3.6f, 1.2f, .3f, 1);
            });
            Debug.Log($"AXE tiger's {name}: {top:0.00} m high, {far:0.0} m far, {air:0.00} s in the air");
            Need(landed && top > .7f && top < 2.5f, $"the tiger's {name} is {top:0.00} m high" + (landed ? "" : " and never ends"));
            if (push == 1) Need(far > 5, $"the tiger leaps only {far:0.0} m");
        }

        // the pounce and the roar
        Set2(lane, yaw);
        Go(20);
        Need(cat.Strike(), "the tiger does not strike");
        Go(98, each: i => { if (i % 2 == 0) Pierce("the strike"); if (i % 14 == 6) Beside($"96-strike-{i / 14}", 3.1f, 1.3f, .7f); });
        Need(cat.Doing == null, "the strike never ends");
        Go(30);
        Need(cat.Roar(), "the tiger does not roar");
        Go(208, each: i => { if (i % 4 == 0) Pierce("the roar"); if (i % 48 == 36) Beside($"96-roar-{i / 48}", 1.6f, 1.2f, 2.6f, .95f); });
        Need(cat.Doing == null, "the roar never ends");
        Alight();

        // banks, up and down
        int bank = 0;
        foreach (var b in Banks())
        {
            foreach (bool down in new[] { false, true })
            {
                Vector3 way = Quaternion.Euler(0, b.way, 0) * Vector3.forward, from = new Vector3(b.at.x, 0, b.at.y) + (down ? way * 8 : Vector3.zero);
                Set(from, down ? b.way + 180 : b.way, new Vector3(-1.2f, 0, 0), 0);
                if (who.seat == Player.Seat.None && !who.Mountable) { Debug.Log($"AXE tiger: no room to get on at bank {bank}"); continue; }
                Climb();
                float under = 0, gap = 0;
                Vector3 begin = cat.At;
                face = cat.Yaw;
                string how = $"bank {bank} {(down ? "down" : "up")}";
                for (int i = 0; i < 200 && (cat.At - begin).magnitude < 8.5f; i++)
                    Go(1, bank % 2 == 0 ? 1 : .8f, each: _ =>
                    {
                        under = Mathf.Max(under, H(cat.At.x, cat.At.z) - cat.At.y);
                        for (int k = 0; k < 4; k++) if (cat.Stands(k)) gap = Mathf.Max(gap, H(cat.Toe(k).x, cat.Toe(k).z) - cat.Toe(k).y);
                        if (i % 3 == 0) Pierce(how);
                        if (i == 30 || i == 42) { Vector3 side = Quaternion.Euler(0, cat.Yaw + 90, 0) * Vector3.forward; Shot($"97-{how.Replace(' ', '-')}-{i}", cat.At + side * 3.4f + Vector3.up * 1.2f, cat.At + Vector3.up * .9f, 44, 960, 592); }
                    });
                Debug.Log($"AXE tiger on {how}, {b.rise:0.0} m in 8: {(cat.At - begin).magnitude:0.0} m on, {under * 1000:0} mm under at most, a standing paw {gap * 1000:0} mm in");
                Need((cat.At - begin).magnitude > 5, $"the tiger gets stuck on {how}");
                Need(under < .38f && gap < .045f, $"the tiger goes into the hill ({how}: {under * 1000:0} mm, paw {gap * 1000:0} mm)");
                while (cat.Airborne) Go(1);
                Go(50);
                if (!who.GetOff()) { Go(60, .4f, turn: 60); Go(60); Need(who.GetOff(), "he cannot get off on " + how); }
                for (int n = 0; n < 120 && who.seat != Player.Seat.None; n++) Go(1);
                Play(20);
            }
            bank++;
        }

        // full tilt against the wall of the shop and against a trunk: it stops, and nothing of it is inside
        var shop = World.Main.Shop;
        Vector3 yard = new Vector3(Land.Door.x + 1, 0, 6);
        for (int k = 0; k < 3; k++)
        {
            Vector3 at = yard + new Vector3(k * 1.5f - 6, 0, 0);
            if (!Clear(at)) continue;
            Set(at, 0, new Vector3(-1.2f, 0, 0), 0);
            Climb();
            face = 0;
            Go(150, 1);
            float into = Into();
            Debug.Log($"AXE tiger against the shop {k}: ends at {cat.At}, {into * 1000:0} mm in something solid");
            if (k == 1) Beside("98-wall", 3, 2, -2.5f);
            Need(into < .06f, $"the tiger runs into a wall ({into * 1000:0} mm)");
            Need(cat.At.y - H(cat.At.x, cat.At.z) < 1.4f, $"the tiger runs up a wall ({cat.At})");
            Go(40, .4f, turn: 120); Go(60);
            if (!who.GetOff()) { who.Knock(Vector3.up); for (int n = 0; n < 400 && him.Down; n++) { Physics.Simulate(Tick); him.Step(true); } }
            for (int n = 0; n < 120 && who.seat != Player.Seat.None; n++) Go(1);
        }

        // left behind it stays where it is, however far he goes and however long
        Set(lane, yaw, new Vector3(-1.2f, 0, 0), 0);
        Vector3 stays = cat.At;
        foreach (float gap_ in new[] { 40f, 90f, 300f })
        {
            Stand(lane.x + gap_, lane.z + 20, 0);
            for (int n = 0; n < 300; n++) cat.Alone(Tick);
            float crept = Vector3.Distance(cat.At, stays);
            Debug.Log($"AXE tiger: left {gap_:0} m behind it moved {crept:0.00} m");
            Need(crept < .3f, $"the tiger does not stay where he left it: {crept:0.0} m, he was {gap_:0} m off");
        }

        // the screen while he rides
        Set(lane, yaw, new Vector3(-1.5f, 0, .3f), 60);
        Screen("99-ride-hint", new string[0], null, Vector2.zero);
        Climb();
        Go(50, 1);
        Need(who.Weapon == 5, "the attack button does not show the paw");
        var c = who.cam;
        Quaternion q = Quaternion.Euler(9, cat.Yaw, 0);
        if (Wanted("99-ride-play"))
        {
            eye.fieldOfView = 60;
            eye.transform.SetPositionAndRotation(cat.At + Vector3.up * 2.05f - q * Vector3.forward * 5.7f, q);
            File.WriteAllBytes(Path.Combine(shots, "99-ride-play.jpg"), Frozen(() => Photo(2400, 1080, () => who.hud.Paint(2400, 1080, 420, new string[0], new Vector2(420, 700), new Vector2(0, 1)))).EncodeToJPG(92));
        }
        Alight();
        Need(who.axe.enabled && who.Weapon == 0, "off the tiger he does not have his axe back");
        Debug.Log("AXE tiger, " + Still());
        // (his hands hold on in the fur: measured 27 to 34 mm in a turn at a gallop, by the lane it runs on)
        foreach (var p in pierced)
            Need(p.Value.deep < (p.Key == "head" || p.Key == "body" || p.Key == "arm" ? .012f : p.Key == "hand" ? .038f : .03f), $"his {p.Key} is {p.Value.deep * 1000:0} mm in the tiger ({p.Value.when})");
        Set(new Vector3(cat.At.x, 0, cat.At.z), 0, new Vector3(-1.5f, 0, 0), 0);
        Stand(0, 0, 0);
        Play(20);
    }

    // rides from the beginning of the lane again
    static void Set2(Vector3 at, float yaw)
    {
        cat.Place(new Vector3(at.x, H(at.x, at.z), at.z), yaw);
        face = yaw;
        Go(20);
    }

    // how deep its body or he is in anything solid
    static float Into()
    {
        float worst = 0;
        foreach (var c in new[] { cat.trunk, cat.sitter })
            foreach (var o in Physics.OverlapSphere(cat.At + Vector3.up, 2, Feet.World, QueryTriggerInteraction.Ignore))
                if (o.name != "Ground" && Physics.ComputePenetration(c, cat.transform.position, cat.transform.rotation, o, o.transform.position, o.transform.rotation, out var way, out float deep) && way.y < .72f) worst = Mathf.Max(worst, deep);
        return worst;
    }
}
