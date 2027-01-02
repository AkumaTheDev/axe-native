using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Schizo King, the burger place on the fourth corner of the crossroads (blender/king.py): put together as the mall's shops are, its two pairs of doors
// hung, its windows glazed, its staff behind the tills; and the checks of it. The rooms' own axes: x along the front, y to the back, the doors at y = -23.3.
public static partial class Build
{
    const float KingX = 7.9f, KingY = -16;
    static Vector2 KingPlan(float x, float y) => new Vector2(x - KingX, y - KingY + 63);

    static GameObject King()
    {
        var (s, parts, root, o) = Stands("king", .15f);
        s.king = true;
        var all = Whole(o);
        if (all.min.x < -Land.KingHalf.x || all.max.x > Land.KingHalf.x || all.min.z < -Land.KingHalf.y || all.max.z > Land.KingHalf.y) throw new Exception($"the burger place is bigger than its plot: {all.min} to {all.max}");
        foreach (var r in parts) if ((r.name.StartsWith("out_") || r.name.StartsWith("names_") || r.name.StartsWith("door_")) && !r.name.Contains("clear")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        s.small = parts.Where(r => r.name.StartsWith("fit")).ToArray<Renderer>();
        s.rooms = parts.Where(r => r.name.StartsWith("in_")).ToArray<Renderer>();
        var leaves = new List<Transform>(); var open = new List<float>();
        Hang(root, parts, "door_0", KingPlan(7.815f, -23.2f), 0, 3.02f, 0, new Vector2(0, 1), leaves, open);
        Hang(root, parts, "door_1", KingPlan(15.73f, -11.935f), 90, 3.02f, 0, new Vector2(-1, 0), leaves, open);
        var door = root.gameObject.AddComponent<Door>();
        door.near = 2.9f; door.leaf = leaves.ToArray(); door.open = open.ToArray();
        Goods(root, "ml_king_loose");
        s.small = s.small.Concat(root.GetComponentInChildren<global::Loose>().sheets.Select(f => f.GetComponent<Renderer>())).ToArray();
        // one beside each till
        var desk = new GameObject("Desk").transform;
        desk.SetParent(root, false);
        desk.localRotation = Quaternion.LookRotation(Vector3.back);
        var mid = KingPlan(6.85f, KingStaff);
        desk.localPosition = Hz(mid.x, mid.y, .002f) + Vector3.forward * Staff.Post;
        var staff = root.gameObject.AddComponent<Staff>();
        staff.desk = desk; staff.sells = false;
        staff.lane = Staff.Post + .22f; staff.leave = 11.2f; staff.gap = 3.45f;
        staff.posts = new[] { 5.4f, 7.8f, 9.65f }.Select(x => { var p = KingPlan(x, KingStaff); return desk.InverseTransformPoint(root.TransformPoint(Hz(p.x, p.y))).x; }).ToArray();
        staff.chairs = new Transform[3]; staff.laptops = new Transform[3];
        staff.people = staff.posts.Select((x, k) =>
        {
            var p = Someone(k + 1, root);
            p.transform.localPosition = desk.localPosition + desk.localRotation * new Vector3(x, 0, Staff.Post);
            p.transform.localRotation = desk.localRotation * Quaternion.Euler(0, 180, 0);
            return p;
        }).ToArray();
        Glaze(root, s, 2, 2.8f);

        var spot = Land.King;
        root.SetPositionAndRotation(new Vector3(spot.at.x, spot.height + .036f, spot.at.y), Quaternion.Euler(0, spot.turn, 0));
        var cube = Hall("king");
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        var eye = KingPlan(7.8f, -15.6f);
        cam.transform.position = root.TransformPoint(Hz(eye.x, eye.y, 1.9f));
        cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.backgroundColor = Mist; cam.clearFlags = CameraClearFlags.SolidColor;
        if (!cam.RenderToCubemap(cube)) throw new Exception("no picture of the burger place");
        cube.Apply(true);
        Object.DestroyImmediate(cam.gameObject);
        EditorUtility.SetDirty(cube);
        foreach (var m in mats.Where(m => m.Key.StartsWith("ml_king_") && m.Value.shader.name == "Axe/Shop").Select(m => m.Value))
        {
            m.SetVector("_RoomAt", root.TransformPoint(Hz(eye.x, eye.y, 2)));
            m.SetVector("_RoomHalf", new Vector3(7.8f, 2.05f, 7));
            EditorUtility.SetDirty(m);
        }
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return Prefab(root.gameObject, "king");
    }
    // where they stand behind the counter
    const float KingStaff = -8.45f;

    // ---- the checks
    static void Kinged()
    {
        var spot = Land.King;
        Vector3 W(float x, float y, float z = 0) => In(spot, -(x - KingX), z + .036f, -(y - KingY));
        Transform t = him.transform;
        Vector3 Mine() { var p = Quaternion.Euler(0, -spot.turn, 0) * (t.position - In(spot, 0, .036f, 0)); return new Vector3(KingX - p.x, KingY - p.z, p.y); }
        float Yaw(float x, float y) { var d = W(x, y) - W(0, 0); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        Weapon(false);
        Stand(W(7.8f, -27, .02f), Yaw(0, 1));
        Play(30);
        var site = World.Main.King;
        Need(site, "there is no burger place");
        if (!site) return;
        float road = 99, high = -9, low = 9;
        for (float x = -4.5f; x <= 20.3f; x += .5f) for (float y = -33.9f; y <= 1.9f; y += .5f) { var p = W(x, y); road = Mathf.Min(road, Roads.Off(p.x, p.z)); float g = Land.Bare(p.x, p.z) - p.y; high = Mathf.Max(high, g); low = Mathf.Min(low, g); }
        Debug.Log($"AXE king: {road:0.0} m from the nearest road, the ground {low * 100:0.0} to {high * 100:0.0} cm over its floor");
        Need(road > 1.5f, $"the burger place stands in the road: {road:0.0} m");
        Need(high < -.02f && low > -.08f, $"the ground does not lie level under the burger place: {low:0.000} to {high:0.000}");
        // the paving before it and beside it, as far as both roads
        int holes = 0; float step = 0; Vector2 worst = default;
        for (int k = 0; k < 40; k++)
        {
            Vector2 a = k < 20 ? new Vector2(-4 + k * 1.2f, -27.5f) : new Vector2(18.6f, -25 + (k - 20) * 1.3f), dir = k < 20 ? Vector2.down : Vector2.right;
            float last = float.NaN;
            for (float r = 0; r < 26; r += .15f)
            {
                var p = W(a.x + dir.x * r, a.y + dir.y * r, 3);
                if (Roads.Off(p.x, p.z) < .2f) break;
                if (!Physics.Raycast(p, Vector3.down, out var h, 6, ~(1 << 2), QueryTriggerInteraction.Ignore)) { holes++; continue; }
                if (h.normal.y < .9f || h.point.y > p.y - 2.5f) { last = float.NaN; continue; }
                if (!float.IsNaN(last) && Mathf.Abs(h.point.y - last) > step) { step = Mathf.Abs(h.point.y - last); worst = a + dir * r; }
                last = h.point.y;
            }
        }
        Debug.Log($"AXE king: paving with {holes} holes, the biggest step {step * 1000:0} mm at {worst}");
        Need(holes == 0 && step < .06f, $"the paving by the burger place is not whole: {holes} holes, a step of {step:0.00} m at {worst}");
        foreach (var (name, a, b, lens) in new[] { ("front", W(3, -38, 2.2f), W(8, -20, 3.6f), 62f), ("corner", W(32, -40, 5), W(10, -16, 3), 60f), ("cross", W(44, -62, 9), W(8, -16, 3), 50f), ("side", W(30, -14, 2.4f), W(12, -12, 3), 62f), ("back", W(-14, 14, 8), W(8, -10, 2), 62f), ("left", W(-13, -24, 2.4f), W(4, -14, 3), 62f) })
            Shot("99-king-" + name, a, b, lens, 1400, 760);

        // in at both doors; shut they hold him
        var door = site.GetComponent<Door>();
        foreach (var (name, x, y, yaw, inside) in new[] { ("front", 7.1f, -25.4f, Yaw(0, 1), new Func<Vector3, bool>(m => m.y > -21.6f)), ("side", 17.9f, -11.2f, Yaw(-1, 0), new Func<Vector3, bool>(m => m.x < 14.1f)) })
        {
            door.Set(0); Physics.SyncTransforms();
            Stand(W(x, y, .02f), yaw);
            Play(260, .8f);
            Need(!inside(Mine()), $"he walks through the burger place's shut {name} door: {Mine()}");
            door.Set(1); Physics.SyncTransforms();
            Stand(W(x, y, .02f), yaw);
            for (int i = 0; i < 420 && !inside(Mine()); i++) Play(1, .8f);
            Debug.Log($"AXE king: in at the {name} door he ends {Mine()}");
            Need(inside(Mine()) && Mathf.Abs(Mine().z) < .06f, $"he does not come in at the burger place's {name} door: {Mine()}");
        }
        Shot("99-king-doors", W(5, -29, 1.7f), W(8, -23, 1.5f), 60, 1400, 760);
        door.Set(0);
        // its floor holds, wherever one can stand
        int stood = 0, fell = 0; Vector3 where = default;
        for (float x = .8f; x < 15.4f; x += 1.6f)
            for (float y = -22.6f; y < -.4f; y += 1.6f)
            {
                var p = W(x, y, 1.2f);
                if (Physics.CheckCapsule(p + Vector3.down * .7f, p + Vector3.up * .5f, .34f, Feet.World, QueryTriggerInteraction.Ignore)) continue;
                Stand(W(x, y, .05f), 0);
                Play(40);
                stood++;
                if (Mine().z < -.15f) { fell++; where = Mine(); }
            }
        Debug.Log($"AXE king: he stood at {stood} places and fell at {fell}");
        Need(stood > 25 && fell == 0, $"the floor of the burger place does not hold: {fell} of {stood} times he fell, {where}");
        foreach (var (name, x0, y0, x1, y1) in new[] { ("to the counter", 7.8f, -21.5f, 7.8f, -11f), ("to the toilets", 11.7f, -11.2f, 11.7f, -5.2f), ("behind the counter", 3.9f, -8.1f, 9.4f, -8.1f) })
        {
            Vector2 a = new Vector2(x0, y0), d = new Vector2(x1, y1) - a;
            Stand(W(x0, y0, .02f), Yaw(d.x, d.y));
            float reach = 0;
            for (int i = 0; i < 700 && reach < d.magnitude - .1f; i++) { Play(1, 1); var m = Mine(); reach = Vector2.Dot(new Vector2(m.x, m.y) - a, d.normalized); }
            Need(reach > d.magnitude - .6f && Mathf.Abs(Mine().z) < .06f, $"he does not get {name} of the burger place: {Mine()}");
        }
        foreach (var (name, a, b, lens) in new[] { ("in", W(7.8f, -22.3f, 1.7f), W(7.4f, -9.5f, 1.7f), 74f), ("seats", W(1, -11, 1.8f), W(9, -20, 1), 74f), ("seats2", W(14.9f, -11, 1.8f), W(6, -19, 1), 74f), ("kitchen", W(9.6f, -2, 1.8f), W(3, -3.4f, 1), 76f), ("food", W(5, -2.1f, 1.5f), W(4.8f, -3.3f, 1), 62f), ("toilets", W(13.2f, -8.8f, 1.7f), W(15.4f, -7.4f, 1), 76f), ("menus", W(6.8f, -14, 1.6f), W(6.8f, -9, 2.6f), 66f) })
            Shot("99-king-in-" + name, a, b, lens, 1400, 760);
        // its roof carries him
        foreach (var (x, y) in new[] { (3f, -18f), (9f, -10f), (12f, -4f), (6f, -6f) })
        {
            Stand(W(x, y, 11), 0);
            Play(200);
            Need(Mine().z > 4.2f, $"he falls through the burger place's roof at {x}, {y}: {Mine()}");
        }
        // who works there
        Stand(W(7.8f, -12.5f, .02f), Yaw(0, 1));
        var staff = site.GetComponent<Staff>();
        for (int i = 0; i < 90; i++) { staff.Tick(Fixed); staff.Show(Fixed); }
        Need(staff.people.Length == 3 && staff.people.All(p => p.Ready && !p.Down && Mathf.Abs(p.At.y - W(0, 0).y) < .06f), "the burger place's staff are not there");
        foreach (var p in staff.people)
        {
            var hit = Physics.OverlapCapsule(p.At + Vector3.up * .3f, p.At + Vector3.up * 1.0f, .16f, Feet.World, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !Person.Of(c));
            Need(!hit, $"{p.name} of the burger place stands in {(hit ? hit.name : "")}");
            Vector3 head = p.At + Vector3.up * 1.25f, eyes = head + (W(0, -2.6f, .25f) - W(0, 0));
            Need(!Physics.Linecast(eyes, head, out var wall, Feet.World, QueryTriggerInteraction.Ignore) || Person.Of(wall.collider), $"{p.name} of the burger place cannot be seen from before the counter: {(wall.collider ? wall.collider.name : "")}");
        }
        Shot("99-king-staff", W(6.9f, -12.8f, 1.6f), W(6.9f, -8.5f, 1.3f), 66, 1400, 760);
        // its food: nothing moves when it is woken, and what is shot goes
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        var loose = site.GetComponentInChildren<global::Loose>();
        var lay = loose.all.Select(q => q.thing.transform.position).ToArray();
        foreach (int tray in loose.all.Select(q => q.tray).Distinct().ToArray()) loose.Wake(tray);
        for (int i = 0; i < 120; i++) Physics.Simulate(Tick);
        loose.Show();
        var off = loose.all.Select((q, i) => (q.thing.name, by: Vector3.Distance(q.thing.transform.position, lay[i]))).OrderByDescending(q => q.by).ToArray();
        Debug.Log($"AXE king: {off.Length} loose, {off.Count(q => q.by > .05f)} moved by themselves; most: " + string.Join(", ", off.Take(12).Select(q => $"{q.name} {q.by * 1000:0} mm")));
        Need(off.Count(q => q.by > .05f) == 0, $"{off.Count(q => q.by > .05f)} things in the burger place move when nothing hits them");
        int went = 0, shot = 0;
        foreach (var q in loose.all.Where((_, i) => i % 5 == 0))
        {
            var c = q.thing.GetComponent<Collider>();
            Physics.SyncTransforms();
            Vector3 was = q.thing.transform.position, way = W(7, -5, 1) - was;
            way.y = 0;
            shot++;
            Need(global::Loose.Shot(c, c.bounds.center, way.normalized, 2), "not a loose thing: " + q.thing.name);
            for (int i = 0; i < 40; i++) Physics.Simulate(Tick);
            if ((q.thing.transform.position - was).magnitude > .03f) went++;
        }
        loose.Show();
        Debug.Log($"AXE king: {went} of {shot} things went when they were shot");
        Need(went > shot * .85f, $"only {went} of {shot} things in the burger place can be shot off their places");
        Physics.simulationMode = mode;
        Stand(0, 0, 0);
        Play(20);
    }
}
