using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The warehouse (blender/ware.py): put together, given its doors, its loose goods and the boxes he can take; and the checks of it. Its own
// axes: x to the right as one walks in, z inwards, the front wall at z = -7.5.
public static partial class Build
{
    static Cubemap hall;

    static Material WareMat(string key)
    {
        string t = key.Substring(5);
        var m = new Material(Load<Shader>("Shaders/" + (t == "glass" ? "Glass" : "Shop") + ".shader"));
        m.mainTexture = Tex(key) ?? throw new Exception("no texture " + key);
        m.SetTexture("_Room", hall);
        if (t == "glass") return m;
        void Polish(float gloss, float mirror) { m.SetFloat("_Gloss", gloss); m.SetFloat("_Mirror", mirror); }
        if (Tex(key + "_n")) m.SetTexture("_BumpMap", Tex(key + "_n"));
        switch (t)
        {
            case "floor": m.SetTexture("_GlossTex", Tex("ware_floor_s") ?? throw new Exception("no gloss for the floor")); Polish(.72f, .04f); break;
            case "clad": Polish(.35f, .03f); break;
            case "deck": Polish(.25f, .02f); break;
            case "wall": Polish(.22f, .02f); break;
            case "lamp": m.SetFloat("_Shine", 2.4f); break;
            case "sign": m.SetFloat("_Cut", .4f); m.SetFloat("_Pull", .01f); m.SetOverrideTag("RenderType", "TransparentCutout"); Polish(.4f, .04f); break;
            default: Polish(.30f, .03f); break;
        }
        return m;
    }

    static GameObject Warehouse()
    {
        hall = new Cubemap(256, TextureFormat.RGBA32, true) { name = "hall", filterMode = FilterMode.Trilinear };
        AssetDatabase.CreateAsset(hall, Out + "hall.asset");
        var root = new GameObject("ware").transform;
        var o = Make("ware", root, Vector3.zero, 180);
        Bounds Of(string n) { var r = o.GetComponentsInChildren<Renderer>().FirstOrDefault(x => x.name.StartsWith(n)); return r ? r.bounds : throw new Exception("no " + n + " in the warehouse"); }
        Bounds come = Of("curtain_in"), go = Of("curtain_out"), all = Whole(o);
        Debug.Log($"AXE warehouse {all.min} to {all.max}, doors at {come.center} and {go.center}");
        if ((come.center - new Vector3(-4, 1.5f, -7.58f)).magnitude > .05f || (go.center - new Vector3(3.2f, 1.5f, -7.58f)).magnitude > .05f) throw new Exception("the warehouse stands the wrong way round");
        if (all.min.z < -11.2f || all.max.z > 11.2f || all.max.x > 7.7f || all.min.x < -7.7f) throw new Exception("the warehouse is bigger than its plot");
        Shadows(o, ShadowCastingMode.TwoSided);
        foreach (var r in o.GetComponentsInChildren<Renderer>()) if (r.name.Contains("glass") || r.name.Contains("sign") || r.name.StartsWith("lines") || r.name.StartsWith("flat")) r.shadowCastingMode = ShadowCastingMode.Off;

        var solid = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Models/ware_solid.fbx"));
        solid.transform.SetParent(root, false);
        solid.transform.rotation = Quaternion.Euler(0, 180, 0) * solid.transform.rotation;
        solid.name = "Solid";
        foreach (var f in solid.GetComponentsInChildren<MeshFilter>())
        {
            f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            Object.DestroyImmediate(f.GetComponent<Renderer>());
        }
        var hard = solid.GetComponentsInChildren<Collider>();
        var plain = hard.First(c => c.name.Contains("block"));

        // the two roller doors
        foreach (var n in new[] { "curtain_in", "curtain_out" })
        {
            var f = o.GetComponentsInChildren<MeshFilter>().First(x => x.name.StartsWith(n));
            var b = f.GetComponent<Renderer>().bounds;
            var t = new GameObject("Roller", typeof(Roller), typeof(BoxCollider)).transform;
            t.SetParent(root, false);
            t.localPosition = new Vector3(b.center.x, 0, b.center.z);
            var to = t.worldToLocalMatrix * f.transform.localToWorldMatrix;
            var m = Object.Instantiate(f.sharedMesh);
            m.name = n;
            m.vertices = m.vertices.Select(p => to.MultiplyPoint3x4(p)).ToArray();
            m.normals = m.normals.Select(p => to.MultiplyVector(p).normalized).ToArray();
            m.RecalculateTangents(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, Out + n + ".asset");
            var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(t, false);
            g.GetComponent<MeshFilter>().sharedMesh = m;
            g.GetComponent<MeshRenderer>().sharedMaterial = f.GetComponent<Renderer>().sharedMaterial;
            g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            var c = t.GetComponent<BoxCollider>();
            c.center = new Vector3(0, 1.5f, 0); c.size = new Vector3(3.2f, 3, .06f);
            var r = t.GetComponent<Roller>();
            r.curtain = g.GetComponent<MeshFilter>(); r.solid = c;
            Object.DestroyImmediate(f.gameObject);
        }

        // what lies on tables, shelves and the belt; a laptop at each packing place and one in the office, their screens to who works there
        Quaternion away = Quaternion.LookRotation(Vector3.right);
        Things(root, Vector3.zero, 180, "ware_loose", 200, 36, new[] { (new Vector3(1.72f, .7705f, -.55f), away), (new Vector3(1.72f, .7705f, 2.15f), away), (new Vector3(1.72f, .7705f, 4.85f), away), (new Vector3(5.12f, .7505f, 9.02f), Quaternion.LookRotation(Vector3.back)) });
        var seat = Faced("chair_0", "Chair", root, false);
        seat.localPosition = new Vector3(5.12f, 0, 9.66f);
        seat.localRotation = Quaternion.LookRotation(Vector3.back);
        Under(seat, .62f);
        var box = seat.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0, .42f, 0); box.size = new Vector3(.44f, .84f, .46f);
        // four boxes ready to go, by the way out
        for (int k = 0; k < 4; k++)
        {
            var b = new GameObject("Stock" + k).transform;
            b.SetParent(root, false);
            b.localPosition = new Vector3(1.25f, Delivery.Half + .002f + (k == 3 ? Delivery.Edge + .002f : 0), k == 0 ? -6.7f : k == 1 ? -6.15f : k == 2 ? -5.6f : -6.13f);
            b.localRotation = Quaternion.Euler(0, 90 + (k == 0 ? 4 : k == 1 ? -3 : k == 2 ? 2 : 9), 0);
        }
        var s = root.gameObject.AddComponent<Site>();
        s.ware = true;
        s.layers = Layers("ware_layers", new[] { plain, box }, -.3f);
        Object.DestroyImmediate(plain.gameObject);
        Glaze(root, s, 11);

        // the hall as it stands in the forest, photographed all round for what is polished
        var spot = Find(Land.Place.Warehouse, Land.Yards);
        root.SetPositionAndRotation(new Vector3(spot.at.x, spot.height + .1f, spot.at.y), Quaternion.Euler(0, spot.turn, 0));
        Vector3 mid = root.TransformPoint(new Vector3(.6f, 2.4f, 1.5f));
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.transform.position = mid;
        cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.backgroundColor = Mist; cam.clearFlags = CameraClearFlags.SolidColor;
        if (!cam.RenderToCubemap(hall)) throw new Exception("no picture of the warehouse");
        hall.Apply(true);
        Object.DestroyImmediate(cam.gameObject);
        EditorUtility.SetDirty(hall);
        foreach (var m in mats.Where(m => m.Key.StartsWith("ware_") && m.Value.shader.name == "Axe/Shop").Select(m => m.Value))
        {
            m.SetVector("_RoomAt", mid);
            m.SetVector("_RoomHalf", new Vector3(7.6f, 3.2f, 9));
            EditorUtility.SetDirty(m);
        }
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return Prefab(root.gameObject, "ware");
    }

    // ---- the checks
    static void Stored()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var spot = Find(Land.Place.Warehouse, Land.Yards);
        Transform t = him.transform;
        Vector3 W(float x, float y, float z) => In(spot, x, y + .1f, z);
        float Yaw(float a) => spot.turn + a;
        Vector3 Mine() => Quaternion.Euler(0, -spot.turn, 0) * (t.position - W(0, 0, 0));
        Weapon(false);
        Stand(new Vector3(0, H(0, -8), -8), 180);
        Play(30);
        var site = World.Main.Ware;
        Need(site, "there is no warehouse");
        if (!site) return;
        var rollers = site.GetComponentsInChildren<Roller>();
        Need(rollers.Length == 2, "the warehouse has not its two doors");
        void Doors(float to) { foreach (var r in rollers) r.Set(to); Physics.SyncTransforms(); }
        foreach (var r in site.GetComponentsInChildren<Rigidbody>()) r.Sleep();

        // shut, nobody runs through them
        Doors(0);
        Shot("60-ware-way", 0, 1.6f, -3.4f, 1.05f, 52, 1280, 592);
        Shot("60-ware-front", W(1.5f, 1.8f, -18), W(0, 2.4f, -7.5f), 60, 1280, 592);
        Shot("60-ware-corner", W(-3.5f, 8.5f, -19), W(1, 2, -2), 60, 1280, 592);
        foreach (var r in rollers)
        {
            Vector3 d = Quaternion.Euler(0, -spot.turn, 0) * (r.transform.position - W(0, 0, 0));
            foreach (int side in new[] { -1, 1 })
            {
                Stand(W(d.x + .3f, .02f, -7.58f + side * 3), Yaw(side < 0 ? 0 : 180));
                Play(90, 1, true);
                Need((Mine().z + 7.58f) * side > .1f, "he runs through a shut roller door");
            }
        }
        // and up they go: in by one, out by the other
        Doors(.5f);
        Shot("61-doors-half", W(-5.5f, 1.7f, -12.5f), W(-2, 1.5f, -7.5f), 60, 1280, 592);
        Doors(1);
        Stand(W(-4, .02f, -10.4f), Yaw(0));
        Go(360, .56f, false, i => false);
        Debug.Log($"AXE into the warehouse:{road} ends {Mine().x:0.0}, {Mine().y:0.00}, {Mine().z:0.0}");
        Need(Mine().z > -5, "he cannot walk into the warehouse");
        Need(Mathf.Abs(Mine().y) < .06f, "the warehouse's floor is not where it looks");
        Shot("61-ware-in", 0, 1.6f, -3.0f, 1.05f, 60, 1280, 592);
        Stand(W(4.3f, .02f, -3.0f), Yaw(180));
        Go(460, .56f, false, i => false);
        Need(Mine().z < -9, "he cannot walk out of the warehouse");
        // down both aisles, along the belt, and into the office
        foreach (var (name, x, z, to, aim) in new[] { ("the first aisle", -5.1f, -2.6f, 8f, 0f), ("the second aisle", -1.55f, -2.0f, 7.2f, 0f), ("the packers' way", .62f, -3.5f, 6.5f, 0f), ("the way by the machines", 4.6f, -3.8f, 5.6f, 0f), ("the office door", 4.8f, 4.6f, 7.6f, 0f) })
        {
            Stand(W(x, .02f, z), Yaw(aim));
            int took = 0;
            float aside = 0, up = 0;
            for (; took < 420 && Mine().z < to; took++) { Play(1, 1); aside = Mathf.Max(aside, Mathf.Abs(Mine().x - x)); up = Mathf.Max(up, Mathf.Abs(Mine().y)); }
            Debug.Log($"AXE {name}: from {z} to {Mine().z:0.0} in {took * Tick:0.0} s, {aside:0.00} aside, {up:0.00} up or down");
            Need(Mine().z >= to && aside < .25f && up < .06f, "he does not get through " + name);
        }

        // 00's rule: under any roof the jetpack does not light, however the button is worked; he jumps as high as anywhere, his head clear of the ceiling
        foreach (var (name, x, z, lid) in new[] { ("the roof", 4.6f, -3.2f, 5.7f), ("the office's ceiling", 3.6f, 7.8f, 2.5f) })
        {
            Stand(W(x, .02f, z), Yaw(0));
            Play(40);
            float high = 0;
            bool lit = false;
            void See(int i) { high = Mathf.Max(high, Mine().y); lit |= him.flight.thrust; }
            Go(100, 0, false, i => i < 80, See);
            string full = road;
            Go(140, 0, false, i => i < 4 || i > 9, See);
            Debug.Log($"AXE under {name} he jumps {high:0.00} m up, jetpack {(lit ? "on" : "off")}:{full} |{road}");
            Need(high > .3f && high < lid - 1.45f, "he does not jump as he should under " + name);
            Need(!lit, "the jetpack lights under " + name);
            Need(Mathf.Abs(Mine().y) < .06f, "he does not land again under " + name);
        }

        Stand(0, 0, 0);
        Play(40);
        float open = 0, floor = t.position.y;
        Go(240, 0, false, i => i < 4 || i > 9, i => open = Mathf.Max(open, t.position.y - floor));
        Debug.Log($"AXE the same outside takes him {open:0.0} m up:{road}");
        Need(open > 6, "he does not fly outside");

        // what one sees
        Doors(1);
        Shot("62-hall", W(-3.9f, 1.9f, -7.0f), W(0, 1.1f, 6), 75, 1280, 592);
        Shot("62-hall-b", W(5.6f, 2.0f, -6.6f), W(2, 1.0f, 6), 75, 1280, 592);
        Shot("62-hall-back", W(-1.6f, 2.2f, 10), W(0, 1.2f, -4), 75, 1280, 592);
        Shot("62-aisle", W(-5.1f, 1.5f, -2.6f), W(-5.0f, 1.2f, 6), 62, 1280, 592);
        Shot("62-aisle-2", W(-1.55f, 1.5f, -2.8f), W(-1.5f, 1.2f, 6), 62, 1280, 592);
        Shot("63-packing", W(.35f, 1.65f, -.6f), W(1.9f, .8f, 1.6f), 62, 1280, 592);
        Shot("63-laptop", W(1.05f, 1.25f, 2.15f), W(1.8f, .85f, 2.15f), 45, 1280, 592);
        Shot("63-machines", W(4.4f, 1.6f, -3.0f), W(6.5f, .9f, 1.2f), 62, 1280, 592);
        Shot("64-office-door", W(4.2f, 1.6f, 3.6f), W(4.8f, 1.2f, 8), 60, 1280, 592);
        Shot("64-office", W(4.8f, 1.6f, 6.7f), W(4.9f, .9f, 10), 72, 1280, 592);
        Shot("64-office-back", W(5.6f, 1.45f, 10.2f), W(4.9f, .8f, 8.4f), 66, 1280, 592);
        Stand(W(-1.55f, .02f, 1), Yaw(180));
        Play(20);
        Shot("65-he-in-aisle", 0, 1.6f, -3.0f, 1.05f, 60, 1280, 592);

        // the boxes by the way out: he takes one and puts it down
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        var d_ = who.boxes;
        Stand(W(2.3f, .02f, -5.0f), Yaw(-90));
        Turn(60);
        var mine = d_.all.Where(c => c.slot >= Delivery.Six).ToArray();
        Need(mine.Length == 4, $"there are {mine.Length} boxes to take in the warehouse");
        foreach (var c in mine) Need(Mathf.Abs(Vector3.Dot(c.t.up, Vector3.up)) > .99f && Sunk(c) < 4, "a box in the warehouse does not stand well");
        Need(mine.Any(c => c.t.position.y - W(0, 0, 0).y > .4f && Before(c, .52f)), "no box is offered to him in the warehouse");
        if (d_.Offer != null)
        {
            d_.Use();
            Turn(80);
            Need(d_.Held != null && him.moves.Carrying == Moves.Carry.Hold, "he does not lift the box");
            Shot("66-box", 1.9f, 1.2f, 1.6f, .6f, 48, 1280, 592);
            d_.Use();
            Turn(120);
            Need(d_.Held == null, "he does not put the box down");
        }

        // woken, nothing jumps off its shelf by itself; then a shot takes things off the table, a parcel off the belt
        var loose = site.GetComponentInChildren<global::Loose>();
        var lay = loose.all.Select(q => q.thing.transform.position).ToArray();
        foreach (int tray in loose.all.Select(q => q.tray).Distinct().ToArray()) loose.Wake(tray);
        for (int i = 0; i < 120; i++) Physics.Simulate(Tick);
        loose.Show();
        var off = loose.all.Select((q, i) => (q.thing.name, by: Vector3.Distance(q.thing.transform.position, lay[i]))).OrderByDescending(q => q.by).ToArray();
        Debug.Log("AXE woken in the warehouse, most moved: " + string.Join(", ", off.Take(8).Select(q => $"{q.name} {q.by * 1000:0} mm")));
        Need(off.All(q => q.by < (q.name.EndsWith("weed") ? .06f : .02f)), "things in the warehouse move when nothing hits them");
        Shot("66-woken", W(.35f, 1.65f, -.6f), W(1.9f, .8f, 1.6f), 62, 1280, 592);
        foreach (var kind in new[] { "tub", "phone", "parcel", "tech", "open" })
        {
            var p = loose.all.First(q => q.thing.name.EndsWith("_" + kind)).thing;
            var c = p.GetComponent<Collider>();
            Physics.SyncTransforms();
            Vector3 was = p.transform.position;
            Need(global::Loose.Shot(c, c.bounds.center, Quaternion.Euler(0, spot.turn, 0) * Vector3.left, 2), "not a loose thing: " + p.name);
            for (int i = 0; i < 60; i++) Physics.Simulate(Tick);
            loose.Show();
            Debug.Log($"AXE a shot moves {p.name} by {(p.transform.position - was).magnitude:0.00} m");
            Need((p.transform.position - was).magnitude > .03f, "a shot does not move the " + kind);
        }
        Shot("67-shot", W(.2f, 1.7f, -1.8f), W(2.0f, .5f, .4f), 65, 1280, 592);

        Physics.simulationMode = mode;

        Ram(site, spot, "__ware_", "the warehouse", -3, 3, -4, 5, 60);
        Debug.Log($"AXE all of the warehouse in {clock.Elapsed.TotalSeconds:0} s");
        Doors(0);
        Stand(0, 0, 0);
    }

    static void Ram(Site site, Land.Spot spot, string mark, string name, int a0, int a1, int b0, int b1, int least)
    {
        Transform t = him.transform;
        Vector3 W(float x, float y, float z) => In(spot, x, y + .1f, z);
        // he runs at everything from everywhere: nowhere through what can be seen
        var seen = new List<GameObject>();
        foreach (var f in site.GetComponentsInChildren<MeshFilter>().Where(f => f.name.Contains(mark) && f.gameObject.layer != global::Loose.Layer && !f.name.Contains("lines") && !f.name.Contains("lamp") && !f.name.Contains("halo")))
        {
            var g = new GameObject(f.name) { layer = 2 };
            g.transform.SetPositionAndRotation(f.transform.position, f.transform.rotation);
            g.transform.localScale = f.transform.lossyScale;
            g.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            seen.Add(g);
        }
        Physics.SyncTransforms();
        int runs = 0, through = 0, shut = 0;
        var where = new List<string>();
        for (int a = a0; a <= a1; a++)
            for (int b = b0; b <= b1; b++)
            {
                Vector3 from = W(a * 1.85f + .35f, .05f, b * 1.9f + .3f);
                if (Physics.CheckCapsule(from + Vector3.up * .5f, from + Vector3.up * 1.2f, .32f, Feet.World, QueryTriggerInteraction.Ignore)) continue;
                // nor from within a solid block, which a mesh does not notice by itself: from above one goes into more of them than comes out again
                if (mark is "__two_" or "__dn_")
                {
                    int into = 0;
                    for (int way = 0; way < 2; way++)
                    {
                        Vector3 p = from + Vector3.up * (way == 0 ? 14 : .5f), to_ = from + Vector3.up * (way == 0 ? .5f : 14);
                        for (int guard = 0; guard < 60 && Physics.Linecast(p, to_, out var h, Feet.World, QueryTriggerInteraction.Ignore); guard++) { into += way == 0 ? 1 : -1; p = h.point + (to_ - p).normalized * .002f; }
                    }
                    if (into > 0) { shut++; continue; }
                }
                // not from the inside of something hollow and closed, where nobody can be: its top is met from above, but not from below
                if (Physics.Linecast(from + Vector3.up * 3.1f, from + Vector3.up * .5f, out var top, Feet.World, QueryTriggerInteraction.Ignore) && !Physics.Raycast(from + Vector3.up * .5f, Vector3.up, top.point.y - from.y - .4f, Feet.World, QueryTriggerInteraction.Ignore)) { shut++; continue; }
                for (int k = 0; k < 4; k++)
                {
                    beat = Tick;
                    Stand(from, k * 90 + 11 + (a + b & 1) * 45);
                    bool slow = k % 2 == 1;
                    if (slow) beat = 1f / 20;
                    runs++;
                    Vector3 last = t.position;
                    for (int i = 0; i < (slow ? 24 : 65); i++)
                    {
                        Play(1, 1, true);
                        Vector3 now = t.position, by = now - last;
                        by.y = 0;
                        Physics.queriesHitBackfaces = true;
                        var met = by.magnitude < .001f ? null : Physics.RaycastAll(last + Vector3.up * .6f, by.normalized, by.magnitude, 1 << 2).Where(h => seen.Contains(h.collider.gameObject)).ToArray();
                        Physics.queriesHitBackfaces = false;
                        if (met != null && met.Length > 0) { through++; Vector3 q = Quaternion.Euler(0, -spot.turn, 0) * (met[0].point - W(0, 0, 0)); where.Add($"{met[0].collider.name}({q.x:0.0},{q.y:0.0},{q.z:0.0})"); break; }
                        last = now;
                    }
                }
            }
        beat = Tick;
        foreach (var g in seen) Object.DestroyImmediate(g);
        Debug.Log($"AXE ran at {name} {runs} times ({shut} places closed in), through it {through}: {string.Join(" ", where.Distinct().Take(14))}");
        Need(runs > least, name + "'s walls were not tried");
        Need(through == 0, "he walks through things in " + name);
    }
}
