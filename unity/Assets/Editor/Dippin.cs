using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Dippin' Donuts, across the road from the second Zabubus shop (blender/dn.py): put together, its doors hung, its windows glazed, its staff
// behind the counter; and the checks of it. Its own axes are the world's: x to the east, z to the north, its middle at Land.DipAt, its doors north.
public static partial class Build
{
    static Cubemap diner;

    static Material DipMat(string key)
    {
        string t = key.Substring(3);
        bool clear = t is "glass" or "clear";
        var m = new Material(Load<Shader>("Shaders/" + (clear ? "Glass" : "Shop") + ".shader"));
        m.mainTexture = clear ? Tex("ware_glass") : Load<Texture2D>("Car/" + key + (t == "sign" ? ".png" : ".jpg"));
        m.SetTexture("_Room", diner);
        if (clear) return m;
        m.SetTexture("_LightTex", Load<Texture2D>("Car/dn_light.png"));
        void Polish(float gloss, float mirror) { m.SetFloat("_Gloss", gloss); m.SetFloat("_Mirror", mirror); }
        switch (t)
        {
            case "sign": m.SetFloat("_Cut", .4f); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest; Polish(.15f, 0); break;
            case "tile": case "paver": Polish(.55f, .05f); break;
            case "wood": case "panel": Polish(.42f, .04f); break;
            case "ceil": case "grass": Polish(.06f, 0); break;
            default: Polish(.32f, .03f); break;
        }
        return m;
    }

    static GameObject Dippin()
    {
        diner = new Cubemap(256, TextureFormat.RGBA32, true) { name = "diner", filterMode = FilterMode.Trilinear };
        AssetDatabase.CreateAsset(diner, Out + "diner.asset");
        var root = new GameObject("dippin").transform;
        var o = Make("dn", root, Vector3.zero, 180);
        PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var all = Whole(o);
        var parts = o.GetComponentsInChildren<MeshRenderer>();
        Debug.Log($"AXE dippin {all.min} to {all.max}, {o.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3)} triangles in {parts.Length} pieces");
        if (all.min.x < -Land.DipHalf.x || all.max.x > Land.DipHalf.x || all.min.z < -Land.DipHalf.y || all.max.z > Land.DipHalf.y) throw new Exception("the donut shop is bigger than its plot");
        foreach (var r in parts) r.shadowCastingMode = !r.name.Contains("glass") && !r.name.Contains("clear") && new[] { "out_", "roof_", "names_", "door_" }.Any(r.name.StartsWith) ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;

        var solid = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Car/dn_solid.fbx"));
        solid.transform.SetParent(root, false);
        solid.transform.rotation = Quaternion.Euler(0, 180, 0) * solid.transform.rotation;
        solid.name = "Solid";
        foreach (var f in solid.GetComponentsInChildren<MeshFilter>()) { f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; Object.DestroyImmediate(f.GetComponent<Renderer>()); }
        var plain = solid.GetComponentsInChildren<Collider>().First(c => c.name.Contains("block"));

        // two leaves at the front and one at the side, each on its outer edge, opening inwards
        const float Over_ = .012f;
        var door = root.gameObject.AddComponent<Door>();
        door.near = 2.9f;
        door.leaf = new Transform[3]; door.open = new float[3];
        for (int i = 0; i < 3; i++)
        {
            string n = "door_" + "abc"[i];
            var mine = parts.Where(r => r.name.StartsWith(n)).ToArray();
            if (mine.Length == 0) throw new Exception("no " + n + " in the donut shop");
            var b = mine[0].bounds;
            foreach (var r in mine) b.Encapsulate(r.bounds);
            bool side = i == 2;
            var h = door.leaf[i] = new GameObject("Door").transform;
            h.SetParent(root, false);
            h.localPosition = side ? new Vector3(b.center.x, 0, b.min.z + .045f) : new Vector3(i == 0 ? b.min.x + .045f : b.max.x - .045f, 0, b.center.z);
            door.open[i] = i == 0 ? 90 : -90;
            foreach (var r in mine) r.transform.SetParent(h, true);
            var c = h.gameObject.AddComponent<BoxCollider>();
            var firm = b; firm.SetMinMax(new Vector3(b.min.x, Mathf.Max(b.min.y, Over_), b.min.z), b.max);
            c.center = h.InverseTransformPoint(firm.center);
            c.size = side ? new Vector3(.06f, firm.size.y, firm.size.z) : new Vector3(firm.size.x, firm.size.y, .06f);
            Debug.Log($"AXE dippin: leaf {n} {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} at {h.localPosition}");
            if (Mathf.Max(b.size.x, b.size.z) > 1.35f || b.size.y < 1.9f || b.min.y > .1f) throw new Exception("a door of the donut shop is not as big as it should be");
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
        s.dip = true;
        s.step = .15f;
        s.layers = Layers("dn_layers", new[] { plain }.Concat(panes).ToArray(), -.3f, s.step);
        s.broken = Layers("dn_broken", new[] { plain }, -.3f, s.step);
        s.small = parts.Where(r => r.name.StartsWith("fit")).ToArray<Renderer>();
        s.rooms = parts.Where(r => r.name.StartsWith("in_")).ToArray<Renderer>();
        Object.DestroyImmediate(plain.gameObject);
        // its donuts, cups and trays, each by itself
        Things(root, Vector3.zero, 180, "dn_loose", 280, 45, new (Vector3, Quaternion)[0]);
        s.small = s.small.Concat(root.GetComponentInChildren<global::Loose>().sheets.Select(f => f.GetComponent<Renderer>())).ToArray();
        // and who works there: one at each till and one between them, between the counter and the racks
        var desk = new GameObject("Desk").transform;
        desk.SetParent(root, false);
        desk.localRotation = Quaternion.LookRotation(Vector3.back);
        desk.localPosition = new Vector3(0, .002f, -.08f + Staff.Post);
        var staff = root.gameObject.AddComponent<Staff>();
        staff.desk = desk;
        staff.sells = false;
        staff.lane = Staff.Post + .22f; staff.leave = 11.2f; staff.gap = 3.45f;
        staff.posts = new[] { .73f, -1.1f, -2.95f };
        staff.chairs = new Transform[3]; staff.laptops = new Transform[3];
        staff.people = new Person[3];
        for (int k = 0; k < 3; k++)
        {
            var p = staff.people[k] = Someone(k + 1, root);
            p.transform.localPosition = desk.localPosition + desk.localRotation * new Vector3(staff.posts[k], 0, Staff.Post);
            p.transform.localRotation = desk.localRotation * Quaternion.Euler(0, 180, 0);
        }
        foreach (var p in panes) p.gameObject.layer = Glass.Stop;
        foreach (var r in parts.Where(r => r.name.StartsWith("fit") && r.name.Contains("dn_clear"))) r.name += "_fridge";       // (the glass of ovens and machines: no panes that break, see Glaze)
        Glaze(root, s, panes.Count + 6, 2.8f);

        var spot = Land.Dip;
        root.SetPositionAndRotation(new Vector3(spot.at.x, spot.height + .036f, spot.at.y), Quaternion.identity);
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.transform.position = root.TransformPoint(new Vector3(.6f, 1.9f, 6.5f));
        cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.backgroundColor = Mist; cam.clearFlags = CameraClearFlags.SolidColor;
        if (!cam.RenderToCubemap(diner)) throw new Exception("no picture of the donut shop");
        diner.Apply(true);
        Object.DestroyImmediate(cam.gameObject);
        EditorUtility.SetDirty(diner);
        foreach (var m in mats.Where(m => m.Key.StartsWith("dn_") && m.Value.shader.name == "Axe/Shop").Select(m => m.Value))
        {
            m.SetVector("_RoomAt", root.TransformPoint(new Vector3(-.25f, 1.75f, 4.5f)));
            m.SetVector("_RoomHalf", new Vector3(6.8f, 1.75f, 6.6f));
            EditorUtility.SetDirty(m);
        }
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return Prefab(root.gameObject, "dippin");
    }

    // ---- the checks
    static void Dipped()
    {
        var spot = Land.Dip;
        Transform t = him.transform;
        Vector3 W(float x, float y, float z) => In(spot, x, y + .036f, z);
        Vector3 Mine() => t.position - W(0, 0, 0);
        Weapon(false);
        Stand(W(2, 0, 13.5f), 180);
        Play(30);
        var site = World.Main.Dip;
        Need(site, "there is no donut shop");
        if (!site) return;
        float road = 99, high = -9, low = 9;
        for (float x = -13; x <= 13; x += .5f) for (float z = -14.5f; z <= 14.5f; z += .5f) { var p = W(x, 0, z); road = Mathf.Min(road, Roads.Off(p.x, p.z)); float g = Land.Bare(p.x, p.z) - p.y; high = Mathf.Max(high, g); low = Mathf.Min(low, g); }
        Debug.Log($"AXE dippin: {road:0.0} m from the nearest road, the ground {low * 100:0.0} to {high * 100:0.0} cm over its floor");
        Need(road > 1.5f, $"the donut shop stands in the road: {road:0.0} m");
        Need(high < -.02f && low > -.08f, $"the ground does not lie level under the donut shop: {low:0.000} to {high:0.000}");
        // the pavement before it and beside it: whole, and no step in it
        int holes = 0; float step = 0; Vector2 worst = default;
        for (int k = 0; k < 34; k++)
        {
            Vector2 a = k < 18 ? new Vector2(-11 + k * 1.3f, 13.2f) : new Vector2(-9.5f, 12 - (k - 18) * 1.6f), dir = k < 18 ? Vector2.up : Vector2.left;
            float last = float.NaN;
            for (float r = 0; r < 14; r += .15f)
            {
                var p = W(a.x + dir.x * r, 3, a.y + dir.y * r);
                if (Roads.Off(p.x, p.z) < .2f) break;
                if (!Physics.Raycast(p, Vector3.down, out var h, 6, ~(1 << 2), QueryTriggerInteraction.Ignore)) { holes++; continue; }
                if (h.normal.y < .9f || h.point.y > p.y - 2.5f) { last = float.NaN; continue; }
                if (!float.IsNaN(last) && Mathf.Abs(h.point.y - last) > step) { step = Mathf.Abs(h.point.y - last); worst = new Vector2(p.x, p.z) - spot.at; }
                last = h.point.y;
            }
        }
        Debug.Log($"AXE dippin: pavement with {holes} holes, the biggest step {step * 1000:0} mm at {worst}");
        Need(holes == 0 && step < .06f, $"the pavement by the donut shop is not whole: {holes} holes, a step of {step:0.00} m at {worst}");
        foreach (var (name, a, b, lens) in new[] { ("front", W(6, 2.2f, 27), W(-.5f, 2.6f, 10), 62f), ("cross", W(-24, 5, 32), W(-2, 2, 8), 58f), ("east", W(24, 3, 8), W(6, 2, -2), 62f), ("back", W(18, 7, -26), W(0, 2, -4), 62f), ("both", W(20, 9, 8), W(-4, 1, 44), 66f) })
            Shot("99-dip-" + name, a, b, lens, 1400, 760);

        // in at the doors; shut they hold him, open they stand clear of everything
        var door = site.GetComponent<Door>();
        foreach (var (name, a, yaw, inside) in new[] { ("front", new Vector2(1.5f, 13), 180f, new Func<Vector3, bool>(m => m.z < 9.6f)), ("side", new Vector2(9.2f, 2.2f), 270f, new Func<Vector3, bool>(m => m.x < 5.4f)) })
        {
            door.Set(0); Physics.SyncTransforms();
            Stand(W(a.x, .02f, a.y), yaw);
            Play(260, .8f);
            Need(!inside(Mine()), $"he walks through the donut shop's shut {name} door: {Mine()}");
            door.Set(1); Physics.SyncTransforms();
            Stand(W(a.x, .02f, a.y), yaw);
            for (int i = 0; i < 420 && !inside(Mine()); i++) Play(1, .8f);
            Debug.Log($"AXE dippin: in at the {name} door he ends {Mine()}");
            Need(inside(Mine()) && Mathf.Abs(Mine().y) < .05f, $"he does not come in at the donut shop's {name} door: {Mine()}");
        }
        foreach (float open in new[] { 0, .3f, .6f, 1 })
        {
            door.Set(open);
            Physics.SyncTransforms();
            foreach (var l in door.leaf)
            {
                var c = l.GetComponent<BoxCollider>();
                foreach (var hit in Physics.OverlapBox(l.TransformPoint(c.center), c.size / 2 - new Vector3(.03f, .03f, .03f), l.rotation, Feet.World, QueryTriggerInteraction.Ignore))
                    if (hit != c && hit.name != "Ground" && !hit.transform.IsChildOf(him.transform)) Need(false, $"a door of the donut shop goes through {hit.name} at {open:0.0}, {l.localPosition}");
            }
        }
        Shot("99-dip-doors", W(3.5f, 1.7f, 15), W(1.8f, 1.1f, 10.8f), 55, 1400, 760);
        door.Set(0);
        // its windows hold him, from within
        foreach (var (x, z, yaw) in new[] { (4.6f, 8.6f, 0f), (5.0f, 6.0f, 90f), (-5.0f, 8.6f, 270f) })
        {
            Stand(W(x, .02f, z), yaw);
            Play(80, 1, true);
            Need(Mine().z < 11.4f && Mine().x < 6.9f && Mine().x > -7.4f, $"he runs through a window of the donut shop: {Mine()}");
        }
        // round it
        foreach (var (name, a, b) in new[] { ("to the counter", new Vector2(2.0f, 9.5f), new Vector2(2.0f, 2.3f)), ("behind the counter", new Vector2(-3.45f, 2.4f), new Vector2(-3.45f, -.3f)), ("along the counter", new Vector2(-2.6f, -.1f), new Vector2(5.5f, -.1f)), ("along the kitchen", new Vector2(-1.8f, -4.0f), new Vector2(2.6f, -4.0f)) })
        {
            Vector2 d = b - a;
            Stand(W(a.x, .02f, a.y), Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
            float reach = 0;
            for (int i = 0; i < 500 && reach < d.magnitude - .1f; i++) { Play(1, 1); var m = Mine(); reach = Vector2.Dot(new Vector2(m.x, m.z) - a, d.normalized); }
            Need(reach > d.magnitude - .45f && Mathf.Abs(Mine().y) < .05f, $"he does not get {name} of the donut shop: {Mine()}");
        }
        foreach (var (name, a, b, lens) in new[] { ("in", W(1.1f, 1.7f, 10.2f), W(-1, 1.3f, 0), 74f), ("seats", W(-6, 1.7f, 10), W(4, 1.1f, 4), 74f), ("kitchen", W(4.4f, 1.7f, -2.2f), W(-3.5f, 1, -5), 74f), ("donuts", W(-.4f, 1.6f, -.4f), W(1.2f, 1, -2), 70f), ("pepe", W(1.5f, 1.7f, 2.6f), W(6.4f, 2.6f, 4), 70f), ("toilets", W(-4.0f, 1.7f, -8.4f), W(-1.5f, 1, -12), 74f) })
            Shot("99-dip-in-" + name, a, b, lens, 1400, 760);
        // its roof carries him, everywhere on it
        foreach (var (x, z) in new[] { (-5f, 8f), (5f, 8f), (0f, 4f), (-5f, -2f), (5f, -4f), (0f, -9f), (-5f, -11f), (5f, -11f) })
        {
            Stand(W(x, 6.2f, z), 0);
            Play(150);
            Need(Mine().y > 4.2f && Mine().y < 4.8f, $"he falls through the donut shop's roof at {x}, {z}: {Mine()}");
        }
        Stand(W(0, 4.4f, 2), 60);
        Play(20);
        Shot("99-dip-roof", W(-6.5f, 6.4f, -3), W(3, 4, 5), 66, 1400, 760);

        // who works there
        Stand(W(1.5f, .02f, 3.2f), 180);
        var staff = site.GetComponent<Staff>();
        for (int i = 0; i < 90; i++) { staff.Tick(Fixed); staff.Show(Fixed); }
        Need(staff.people.Length == 3 && staff.people.All(p => p.Ready && !p.Down && Mathf.Abs(p.At.y - W(0, 0, 0).y) < .05f), "the donut shop's staff are not there");
        foreach (var p in staff.people)
        {
            var hit = Physics.OverlapCapsule(p.At + Vector3.up * .3f, p.At + Vector3.up * 1.0f, .16f, Feet.World, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !Person.Of(c));
            Need(!hit, $"{p.name} of the donut shop stands in {(hit ? hit.name : "")}");
        }
        Shot("99-dip-staff", W(1.2f, 1.6f, 4.4f), W(.6f, 1.2f, -.5f), 62, 1400, 760);

        // its goods: nothing moves when it is woken, and what is shot goes
        {
            var mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            var loose = site.GetComponentInChildren<global::Loose>();
            var lay = loose.all.Select(q => q.thing.transform.position).ToArray();
            foreach (int tray in loose.all.Select(q => q.tray).Distinct().ToArray()) loose.Wake(tray);
            for (int i = 0; i < 120; i++) Physics.Simulate(Tick);
            loose.Show();
            var off = loose.all.Select((q, i) => (q.thing.name, by: Vector3.Distance(q.thing.transform.position, lay[i]), at: lay[i] - W(0, 0, 0))).OrderByDescending(q => q.by).ToArray();
            Debug.Log($"AXE woken in the donut shop: {off.Length} things, {off.Count(q => q.by > .03f)} moved more than 3 cm; most: " + string.Join(", ", off.Take(24).Select(q => $"{q.name} {q.by * 1000:0} mm {q.at}")));
            Need(off.Count(q => q.by > .05f) == 0, $"{off.Count(q => q.by > .05f)} things in the donut shop move when nothing hits them");
            int went = 0, shot = 0;
            foreach (var q in loose.all.Where((_, i) => i % 7 == 0))
            {
                var c = q.thing.GetComponent<Collider>();
                Physics.SyncTransforms();
                Vector3 was = q.thing.transform.position, way = W(.5f, 1, -.3f) - was;
                way.y = 0;
                shot++;
                Need(global::Loose.Shot(c, c.bounds.center, way.normalized, 2), "not a loose thing: " + q.thing.name);
                for (int i = 0; i < 40; i++) Physics.Simulate(Tick);
                if ((q.thing.transform.position - was).magnitude > .03f) went++;
            }
            loose.Show();
            Debug.Log($"AXE dippin: {went} of {shot} things went when they were shot");
            Need(went > shot * .9f, $"only {went} of {shot} things in the donut shop can be shot off their places");
            Shot("99-dip-shot", W(-.4f, 1.6f, -.4f), W(1.2f, .8f, -2), 70, 1400, 760);
            Physics.simulationMode = mode;
        }
        Ram(site, spot, "__dn_", "the donut shop", -4, 4, -3, 4, 40);
        Stand(0, 0, 0);
        Play(20);
    }
}
