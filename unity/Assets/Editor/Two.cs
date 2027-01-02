using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The second Zabubus shop, the corner house by the crossroads far up the road (blender/two.py): put together, its doors hung, its windows
// glazed; and the checks of it. Its own axes are the world's: x to the east, z to the north, its middle at Land.TwoAt, its doors south-west.
public static partial class Build
{
    static Cubemap parlour;

    static Material TwoMat(string key)
    {
        string t = key.Substring(4);
        bool clear = t is "glass" or "clear";
        // what glows round the neon names
        if (t == "halo") { var h = new Material(Load<Shader>("Shaders/Neon.shader")); h.mainTexture = Load<Texture2D>("Car/two_halo.png"); h.SetFloat("_Shine", 1.5f); return h; }
        var m = new Material(Load<Shader>("Shaders/" + (clear ? "Glass" : "Shop") + ".shader"));
        m.mainTexture = clear ? Tex("ware_glass") : t == "clad" ? Tex("drip_clad") : Load<Texture2D>("Car/" + key + ".jpg");
        m.SetTexture("_Room", parlour);
        if (clear) return m;
        // the light of its walls, floors and furniture is a picture of its own; what is small has it in its corners
        m.SetTexture("_LightTex", Load<Texture2D>("Car/two_light.png"));
        void Polish(float gloss, float mirror) { m.SetFloat("_Gloss", gloss); m.SetFloat("_Mirror", mirror); }
        switch (t)
        {
            case "floor": m.SetTexture("_BumpMap", Load<Texture2D>("Car/two_floor_n.jpg")); Polish(.62f, .05f); break;
            case "wood": Polish(.45f, .04f); break;
            case "clad": m.SetTexture("_BumpMap", Tex("drip_clad_n")); Polish(.35f, .03f); break;
            case "ceil": Polish(.08f, 0); break;
            default: Polish(.30f, .03f); break;
        }
        return m;
    }

    static GameObject Two()
    {
        parlour = new Cubemap(256, TextureFormat.RGBA32, true) { name = "parlour", filterMode = FilterMode.Trilinear };
        AssetDatabase.CreateAsset(parlour, Out + "parlour.asset");
        var root = new GameObject("two").transform;
        var o = Make("two", root, Vector3.zero, 180);
        PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var all = Whole(o);
        var parts = o.GetComponentsInChildren<MeshRenderer>();
        int count = o.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3);
        Debug.Log($"AXE two {all.min} to {all.max}, {count} triangles in {parts.Length} pieces");
        if (all.min.x < -Land.TwoHalf.x || all.max.x > Land.TwoHalf.x || all.min.z < -Land.TwoHalf.y || all.max.z > Land.TwoHalf.y) throw new Exception("the second shop is bigger than its plot");
        Bounds Of(string n) { var r = parts.FirstOrDefault(x => x.name.StartsWith(n)); return r ? r.bounds : throw new Exception("no " + n + " in the second shop"); }
        if (Of("door_a").center.x > -7 || Of("door_a").center.z < Of("door_b").center.z) throw new Exception("the second shop stands the wrong way round");
        // the house itself throws shadows, what is in it does not: its light is in its colours
        foreach (var r in parts) r.shadowCastingMode = !r.name.Contains("glass") && !r.name.Contains("halo") && new[] { "out_", "front_", "roof_", "names_", "door_" }.Any(r.name.StartsWith) && !r.name.StartsWith("names_in") ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;

        var solid = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Car/two_solid.fbx"));
        solid.transform.SetParent(root, false);
        solid.transform.rotation = Quaternion.Euler(0, 180, 0) * solid.transform.rotation;
        solid.name = "Solid";
        foreach (var f in solid.GetComponentsInChildren<MeshFilter>()) { f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; Object.DestroyImmediate(f.GetComponent<Renderer>()); }
        var plain = solid.GetComponentsInChildren<Collider>().First(c => c.name.Contains("block"));

        // the two leaves of its door, each hung a hand's breadth in from its outer edge, so that it stands clear of its post when it is open; they open
        // inwards, and what is solid of them ends over the floor (their frames reach 8 cm into it)
        const float In_ = .045f, Over_ = .012f;
        var door = root.gameObject.AddComponent<Door>();
        door.near = 2.9f;
        door.leaf = new Transform[2]; door.open = new float[2];
        for (int i = 0; i < 2; i++)
        {
            string n = i == 0 ? "door_a" : "door_b";
            var mine = parts.Where(r => r.name.StartsWith(n)).ToArray();
            var b = mine[0].bounds;
            foreach (var r in mine) b.Encapsulate(r.bounds);
            var h = door.leaf[i] = new GameObject("Door").transform;
            h.SetParent(root, false);
            h.localPosition = new Vector3(b.center.x, 0, i == 0 ? b.max.z - In_ : b.min.z + In_);
            door.open[i] = i == 0 ? -90 : 90;
            foreach (var r in mine) r.transform.SetParent(h, true);
            var c = h.gameObject.AddComponent<BoxCollider>();
            var firm = b; firm.SetMinMax(new Vector3(b.min.x, Mathf.Max(b.min.y, Over_), b.min.z), b.max);
            c.center = h.InverseTransformPoint(firm.center); c.size = new Vector3(.06f, firm.size.y, firm.size.z);
            Debug.Log($"AXE two: leaf {n} {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} at {h.localPosition}");
            if (b.size.z > 1.1f || b.size.y < 1.7f || b.min.y > .1f) throw new Exception("a door of the second shop is not as big as it should be");
        }

        // its windows are solid as long as their glass is whole
        var panes = new List<Collider>();
        var glass = o.GetComponentsInChildren<MeshFilter>().First(f => f.name.StartsWith("panes"));
        {
            var v = glass.sharedMesh.vertices; var t = glass.sharedMesh.triangles; var to = glass.transform.localToWorldMatrix;
            for (int i = 0; i + 5 < t.Length; i += 6)
            {
                var b = new Bounds(to.MultiplyPoint3x4(v[t[i]]), Vector3.zero);
                for (int k = 1; k < 6; k++) b.Encapsulate(to.MultiplyPoint3x4(v[t[i + k]]));
                var p = new GameObject("pane" + i / 6, typeof(BoxCollider));
                p.transform.SetParent(root, false);
                p.transform.localPosition = b.center;
                var c = p.GetComponent<BoxCollider>();
                c.size = b.size + new Vector3(.08f, .1f, .08f);
                panes.Add(c);
            }
        }
        var s = root.gameObject.AddComponent<Site>();
        s.two = true;
        s.step = .15f;
        s.layers = Layers("two_layers", new[] { plain }.Concat(panes).ToArray(), -.3f, s.step);
        s.broken = Layers("two_broken", new[] { plain }, -.3f, s.step);
        // what is small in there cannot be made out from across the road
        s.small = parts.Where(r => r.name.StartsWith("goods") || r.name.StartsWith("round")).ToArray<Renderer>();
        s.rooms = parts.Where(r => r.name.StartsWith("in_") || r.name.StartsWith("names_in")).ToArray<Renderer>();
        Object.DestroyImmediate(plain.gameObject);
        // its goods, each by itself
        Things(root, Vector3.zero, 180, "two_loose", 580, 91, new (Vector3, Quaternion)[0]);
        s.small = s.small.Concat(root.GetComponentInChildren<global::Loose>().sheets.Select(f => f.GetComponent<Renderer>())).ToArray();
        // and who works there: three behind the long counter, who look to the door
        var desk = new GameObject("Desk").transform;
        desk.SetParent(root, false);
        desk.localRotation = Quaternion.LookRotation(Vector3.right);
        desk.localPosition = new Vector3(4.0f - Staff.Post, .002f, -1);
        var staff = root.gameObject.AddComponent<Staff>();
        staff.desk = desk;
        staff.sells = false;
        staff.lane = 13.35f; staff.leave = 11.4f;
        staff.posts = new[] { 1.75f, 3.2f, 5.05f };
        staff.chairs = new Transform[3]; staff.laptops = new Transform[3];
        staff.people = new Person[3];
        for (int k = 0; k < 3; k++)
        {
            var p = staff.people[k] = Someone(k + 1, root);
            p.transform.localPosition = desk.localPosition + desk.localRotation * new Vector3(staff.posts[k], 0, Staff.Post);
            p.transform.localRotation = desk.localRotation * Quaternion.Euler(0, 180, 0);
        }
        foreach (var p in panes) p.gameObject.layer = Glass.Stop;
        foreach (var r in parts.Where(r => r.name.Contains("two_clear"))) r.name += "_fridge";       // (jars and counters: no panes that break, see Glaze)
        Glaze(root, s, 12, 2.8f);

        var spot = Land.Two;
        root.SetPositionAndRotation(new Vector3(spot.at.x, spot.height + .036f, spot.at.y), Quaternion.identity);
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.transform.position = root.TransformPoint(new Vector3(-2.6f, 1.9f, -2.2f));
        cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.backgroundColor = Mist; cam.clearFlags = CameraClearFlags.SolidColor;
        if (!cam.RenderToCubemap(parlour)) throw new Exception("no picture of the second shop");
        parlour.Apply(true);
        Object.DestroyImmediate(cam.gameObject);
        EditorUtility.SetDirty(parlour);
        foreach (var m in mats.Where(m => m.Key.StartsWith("two_") && m.Value.shader.name == "Axe/Shop").Select(m => m.Value))
        {
            m.SetVector("_RoomAt", root.TransformPoint(new Vector3(-3.5f, 1.75f, -.8f)));
            m.SetVector("_RoomHalf", new Vector3(8.8f, 1.75f, 8.6f));
            EditorUtility.SetDirty(m);
        }
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return Prefab(root.gameObject, "two");
    }

    // ---- the checks: it lies level between its roads, he walks over the pavement and in at its doors, round its tables and out again, and
    // nowhere through what is there
    static void Corner_()
    {
        var spot = Land.Two;
        Transform t = him.transform;
        Vector3 W(float x, float y, float z) => In(spot, x, y + .036f, z);
        Vector3 Mine() => t.position - W(0, 0, 0);
        Weapon(false);
        Stand(W(-11, 0, -7.5f), 50);
        Play(30);
        var site = World.Main.Two;
        Need(site, "there is no second shop");
        if (!site) return;
        float far = (spot.at - Land.Shop).magnitude, road = 99, high = -9, low = 9;
        for (float x = -16.5f; x <= 16.5f; x += .5f) for (float z = -12.7f; z <= 12.7f; z += .5f) { var p = W(x, 0, z); road = Mathf.Min(road, Roads.Off(p.x, p.z)); float g = Land.Bare(p.x, p.z) - p.y; high = Mathf.Max(high, g); low = Mathf.Min(low, g); }
        Debug.Log($"AXE two: {far:0} m from the first shop, {road:0.0} m from the nearest road, the ground {low * 100:0.0} to {high * 100:0.0} cm over its floor");
        Need(far > 500, "the second shop stands near the first");
        Need(road > 2.5f, "the second shop stands in the road");
        Need(high < -.02f && low > -.08f, "the ground does not lie level under the second shop");
        // the pavement: whole, and no step in it from the kerbs to the walls
        int holes = 0; float step = 0; Vector2 worst = default;
        for (int k = 0; k < 40; k++)
        {
            Vector2 a = k < 16 ? new Vector2(-14, 12 - k * 1.5f) : k < 24 ? new Vector2(-14, -11) : new Vector2(-14 + (k - 24) * 1.8f, -11), dir = k < 16 ? Vector2.left : k < 24 ? new Vector2(-Mathf.Cos((k - 16) * .2f), -Mathf.Sin((k - 16) * .2f)) : Vector2.down;
            float last = float.NaN;
            for (float r = 0; r < 14; r += .15f)
            {
                var p = W(a.x + dir.x * r, 3, a.y + dir.y * r);
                if (Roads.Off(p.x, p.z) < .2f) break;
                if (!Physics.Raycast(p, Vector3.down, out var h, 6, ~(1 << 2), QueryTriggerInteraction.Ignore)) { holes++; continue; }
                // (a lamp, a traffic light or a bin may stand there)
                if (h.normal.y < .9f || h.point.y > p.y - 2.5f) { last = float.NaN; continue; }
                if (!float.IsNaN(last) && Mathf.Abs(h.point.y - last) > step) { step = Mathf.Abs(h.point.y - last); worst = new Vector2(p.x, p.z) - spot.at; }
                last = h.point.y;
            }
        }
        Debug.Log($"AXE two: pavement with {holes} holes, the biggest step {step * 1000:0} mm at {worst}");
        Need(holes == 0 && step < .06f, $"the pavement by the second shop is not whole: {holes} holes, a step of {step:0.00} m at {worst}");

        foreach (var (name, a, b, lens) in new[] { ("cross", W(-34, 5.5f, -30), W(-3, 2, -3), 58f), ("front", W(-20, 2, -16), W(-6, 2.6f, -3), 62f), ("south", W(6, 2.2f, -20.5f), W(1, 2.6f, -6), 66f), ("west", W(-22, 2.2f, 10), W(-10, 2.4f, -3), 62f), ("back", W(24, 7, 22), W(0, 2, 0), 62f), ("above", W(-20, 24, -24), W(0, 0, 0), 60f) })
            Shot("99-two-" + name, a, b, lens, 1400, 760);

        // in at the doors; they swing clear of all that stands there, and stop a round when they are shut
        var door = site.GetComponent<Door>();
        // (shut they hold him; in the game they open by themselves when he comes near, here nothing does so)
        door.Set(0); Physics.SyncTransforms();
        Stand(W(-12, .02f, -5.5f), 90);
        Play(300, .8f);
        Need(Mine().x < -7.6f, $"he walks through the shut doors of the second shop: {Mine()}");
        door.Set(1); Physics.SyncTransforms();
        Stand(W(-12, .02f, -5.5f), 90);
        for (int i = 0; i < 420 && Mine().x < -4.5f; i++) Play(1, .8f);
        Debug.Log($"AXE two: in at the doors he ends {Mine()}");
        Need(Mine().x > -4.6f && Mathf.Abs(Mine().y) < .05f, $"he does not come in at the second shop's doors: {Mine()}");
        foreach (float open in new[] { 0, .3f, .6f, 1 })
        {
            door.Set(open);
            Physics.SyncTransforms();
            foreach (var l in door.leaf)
            {
                var c = l.GetComponent<BoxCollider>();
                foreach (var hit in Physics.OverlapBox(l.TransformPoint(c.center), c.size / 2 - new Vector3(.012f, .03f, .03f), l.rotation, Feet.World, QueryTriggerInteraction.Ignore))
                    if (hit != c && hit.name != "Ground" && !hit.transform.IsChildOf(him.transform)) Need(false, $"a door of the second shop goes through {hit.name} at {open:0.0}");
            }
            if (open is .6f or 1) Shot($"99-two-doors-{open * 10:0}", W(-11.2f, 1.7f, -7.6f), W(-7.4f, 1.1f, -5.5f), 55, 1400, 760);
        }
        Need(door.leaf.All(l => Mathf.DeltaAngle(0, l.localEulerAngles.y) * (l == door.leaf[0] ? -1 : 1) > 85), "a door of the second shop does not open all the way");
        door.Set(0);
        // its windows hold him
        foreach (var (x, z, yaw) in new[] { (-11.6f, -5.4f, 0f), (-10.4f, -5.4f, 0f), (-9f, -8.3f, 90f), (-5.5f, -11.2f, 0f), (-3.9f, -11.2f, 0f), (-2.4f, -11.2f, 0f) })
        {
            Stand(W(x, .02f, z), yaw);
            Play(80, 1, true);
            Need(yaw > 45 ? Mine().x < -7.6f : Mine().z < (z > -6 ? -4f : -9.2f), $"he runs through a window of the second shop: {Mine()}");
        }
        // round it
        foreach (var (name, a, b) in new[] { ("to the counter", new Vector2(-4.5f, -4.5f), new Vector2(1.6f, -4.5f)), ("behind the counter", new Vector2(4.1f, -2.2f), new Vector2(4.1f, -7.2f)), ("to the office", new Vector2(4.15f, -2), new Vector2(4.15f, 2)), ("to the shirts", new Vector2(-1.5f, -1.5f), new Vector2(-1.5f, 6.9f)), ("to the cabinets", new Vector2(-7.0f, 1.2f), new Vector2(-9.0f, 2.9f)) })
        {
            Vector2 d = b - a;
            Stand(W(a.x, .02f, a.y), Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
            float reach = 0;
            for (int i = 0; i < 500 && reach < d.magnitude - .1f; i++) { Play(1, 1); var m = Mine(); reach = Vector2.Dot(new Vector2(m.x, m.z) - a, d.normalized); }
            Need(reach > d.magnitude - .45f && Mathf.Abs(Mine().y) < .05f, $"he does not get {name} of the second shop: {Mine()}");
        }
        foreach (var (name, a, b, lens) in new[] { ("in", W(-7.0f, 1.65f, -5.5f), W(1, 1.5f, 0), 74f), ("counter", W(-1.2f, 1.65f, -6.6f), W(5, 1.2f, -3.6f), 70f), ("shirts", W(-1.2f, 1.6f, 2.2f), W(-2.6f, 1.2f, 8), 74f), ("office", W(6.9f, 1.6f, 1.2f), W(6.2f, 1, 5.5f), 74f), ("table", W(-4.6f, 1.45f, -.4f), W(-2.8f, .85f, 1.2f), 50f), ("doors", W(1.2f, 1.7f, 1.2f), W(-7.6f, 1.4f, -5.5f), 70f), ("roof", W(-4, 1.5f, -4.2f), W(-3, 3.6f, -1.2f), 74f), ("play", W(-11.4f, 1.7f, -6.6f), W(-5, 1.5f, -4.8f), 60f) })
            Shot("99-two-in-" + name, a, b, lens, 1400, 760);
        // its roof carries him, everywhere on it
        foreach (var (x, z) in new[] { (-12f, 2f), (-12f, 8f), (-6f, 0f), (0f, 8.6f), (1f, -8f), (8f, 1f), (12.6f, 8.6f), (12.6f, -8.4f), (-6.4f, -8.4f) })
        {
            Stand(W(x, 8, z), 0);
            Play(150);
            Need(Mine().y > 6.1f && Mine().y < 6.6f, $"he falls through the second shop's roof at {x}, {z}: {Mine()}");
        }
        Stand(W(-4, 6.3f, -4), 60);
        Play(20);
        Shot("99-two-roof", W(-8.2f, 8.2f, -7.2f), W(2, 5.8f, 2), 66, 1400, 760);

        // who works there
        Stand(W(-1.5f, .02f, -4.2f), 90);
        var staff = site.GetComponent<Staff>();
        for (int i = 0; i < 90; i++) { staff.Tick(Fixed); staff.Show(Fixed); }
        Need(staff.people.Length == 3 && staff.people.All(p => p.Ready && !p.Down && Mathf.Abs(p.At.y - W(0, 0, 0).y) < .05f), "the second shop's staff are not there");
        foreach (var p in staff.people)
        {
            var hit = Physics.OverlapCapsule(p.At + Vector3.up * .3f, p.At + Vector3.up * 1.0f, .16f, Feet.World, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !Person.Of(c));
            Need(!hit, $"{p.name} of the second shop stands in {(hit ? hit.name : "")}");
        }
        Shot("99-two-staff", W(-.6f, 1.6f, -6.4f), W(4.2f, 1.1f, -3.8f), 62, 1400, 760);
        Shot("99-two-neon", W(-1.5f, 1.7f, -4.5f), W(5.2f, 2.0f, -4.8f), 50, 1400, 760);
        Shot("99-two-ceiling", W(-7.0f, 1.5f, -4.2f), W(-3.2f, 3.4f, -2.2f), 70, 1400, 760);

        // its goods: nothing moves when it is woken, and what is shot goes
        {
            var mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            var loose = site.GetComponentInChildren<global::Loose>();
            var lay = loose.all.Select(q => q.thing.transform.position).ToArray();
            foreach (int tray in loose.all.Select(q => q.tray).Distinct().ToArray()) loose.Wake(tray);
            for (int i = 0; i < 120; i++) Physics.Simulate(Tick);
            loose.Show();
            var off = loose.all.Select((q, i) => (q.thing.name, by: Vector3.Distance(q.thing.transform.position, lay[i]), at: lay[i] - W(0, 0, 0), hung: q.thing.name.EndsWith("hung"))).OrderByDescending(q => q.by).ToArray();
            Debug.Log($"AXE woken in the second shop: {off.Length} things, {off.Count(q => q.by > .03f)} moved more than 3 cm; most: " + string.Join(", ", off.Take(24).Select(q => $"{q.name} {q.by * 1000:0} mm {q.at}")));
            Need(off.Count(q => !q.hung && q.by > .05f) == 0, "things in the second shop move when nothing hits them");
            Shot("99-two-woken", W(-1.2f, 1.65f, -6.6f), W(5, 1.2f, -3.6f), 70, 1400, 760);
            int went = 0, shot = 0;
            foreach (var q in loose.all.Where((_, i) => i % 9 == 0))
            {
                var c = q.thing.GetComponent<Collider>();
                Physics.SyncTransforms();
                Vector3 was = q.thing.transform.position, way = W(-4, 1, -2) - was;
                way.y = 0;
                shot++;
                Need(global::Loose.Shot(c, c.bounds.center, way.normalized, 2), "not a loose thing: " + q.thing.name);
                for (int i = 0; i < 40; i++) Physics.Simulate(Tick);
                if ((q.thing.transform.position - was).magnitude > .03f) went++;
            }
            loose.Show();
            Debug.Log($"AXE two: {went} of {shot} things went when they were shot");
            Need(went > shot * .9f, $"only {went} of {shot} things in the second shop can be shot off their places");
            Shot("99-two-shot", W(-1.2f, 1.65f, -6.6f), W(5, .9f, -3.6f), 70, 1400, 760);
            Physics.simulationMode = mode;
        }
        Ram(site, spot, "__two_", "the second shop", -5, 4, -4, 4, 40);
        Stand(0, 0, 0);
        Play(20);
    }
}
