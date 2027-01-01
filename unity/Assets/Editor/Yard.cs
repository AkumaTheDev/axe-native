using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The yard round the warehouse (blender/yard.py): put together, its two barriers hung, and the checks of it. Its own axes are the world's:
// x to the east, z to the north, its middle at Land.Grounds.
public static partial class Build
{
    static Material YardMat(string key)
    {
        string t = key.Substring(5);
        if (t is "mesh" or "wire") return new Material(Load<Shader>("Shaders/Wire.shader")) { mainTexture = Tex(key) ?? throw new Exception("no texture " + key) };
        string from = t switch { "floor" => "ware_floor", "tar" => "road_diff", "clad" => "ware_clad", "lamp" => "ware_lamp", "glass" => "ware_glass", _ => key };
        var m = new Material(Load<Shader>("Shaders/" + (t == "glass" ? "Glass" : "Shop") + ".shader"));
        m.mainTexture = Tex(from) ?? throw new Exception("no texture " + from);
        if (t == "glass") return m;
        // (out of doors: no room is mirrored in it)
        void Polish(float gloss) { m.SetFloat("_Gloss", gloss); m.SetFloat("_Mirror", 0); }
        switch (t)
        {
            case "tar": m.SetTexture("_BumpMap", Tex("road_nor")); Polish(.10f); break;
            case "floor": Polish(.16f); break;
            case "lamp": m.SetFloat("_Shine", 1.6f); break;
            case "sign": m.SetFloat("_Cut", .4f); m.SetFloat("_Pull", .01f); m.SetOverrideTag("RenderType", "TransparentCutout"); Polish(.14f); break;
            default: Polish(.26f); break;
        }
        return m;
    }

    static GameObject Yard()
    {
        var root = new GameObject("yard").transform;
        var o = Make("yard", root, Vector3.zero, 180);
        var all = Whole(o);
        Debug.Log($"AXE yard {all.min} to {all.max}");
        var land = Land.Grounds;
        // (the name by the road and the two ways on to it stand further east than all the rest)
        Bounds Of(string n) { var r = o.GetComponentsInChildren<Renderer>().FirstOrDefault(x => x.name.StartsWith(n)); return r ? r.bounds : throw new Exception("no " + n + " in the yard"); }
        if (Of("totem").center.x < 20 || Of("arm_in").center.z > 0 || Of("arm_out").center.z < 0) throw new Exception("the yard lies the wrong way round");
        Shadows(o, ShadowCastingMode.On);
        foreach (var r in o.GetComponentsInChildren<Renderer>())
            if (new[] { "ground", "paint", "fence", "flat", "signs" }.Any(r.name.StartsWith) || r.name.Contains("glass") || r.name.Contains("sign") || r.name.Contains("lamp")) r.shadowCastingMode = ShadowCastingMode.Off;

        var solid = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Models/yard_solid.fbx"));
        solid.transform.SetParent(root, false);
        solid.transform.rotation = Quaternion.Euler(0, 180, 0) * solid.transform.rotation;
        solid.name = "Solid";
        foreach (var f in solid.GetComponentsInChildren<MeshFilter>()) { f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; Object.DestroyImmediate(f.GetComponent<Renderer>()); }
        var plain = solid.GetComponentsInChildren<Collider>().First(c => c.name.Contains("block"));

        // the two arms, each hung in its box (only what is no longer tied to its file can be hung elsewhere)
        PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (var (n, hinge, lane, way) in new[] { ("arm_in", new Vector3(11.95f, 1, -14.43f), new Vector3(11.95f, 1, -18.5f), 1f), ("arm_out", new Vector3(18.9f, 1, 20.05f), new Vector3(18.9f, 1, 23.5f), -1f) })
        {
            var arm = new GameObject(n, typeof(Barrier)).transform;
            arm.SetParent(root, false);
            arm.localPosition = hinge;
            foreach (var f in o.GetComponentsInChildren<MeshFilter>().Where(x => x.name.StartsWith(n)).ToArray()) f.transform.SetParent(arm, true);
            var b = arm.GetComponent<Barrier>();
            b.lane = lane; b.axis = Vector3.right * way;
            if (arm.childCount == 0) throw new Exception("no arm for " + n);
        }

        var s = root.gameObject.AddComponent<Site>();
        s.step = .2f;
        s.layers = Layers("yard_layers", new[] { plain }, -.3f, s.step);
        Object.DestroyImmediate(plain.gameObject);
        return Prefab(root.gameObject, "yard");
    }

    // ---- the checks: nobody walks through its fence, both ways in are open, a van gets in, round and out again, and it joins the road without a step
    static void Yarded()
    {
        var g = Land.Grounds;
        float floor = g.height + Land.Slab;
        Vector3 W(float x, float y, float z) => new Vector3(g.at.x + x, floor + y, g.at.y + z);
        Weapon(false);
        Stand(W(-4, .02f, 0), 0);
        Play(20);
        Vector3 Mine() => him.transform.position - W(0, 0, 0);
        Need(Mathf.Abs(Mine().y) < .05f, $"he does not stand on the yard but {Mine().y:0.00} off it");
        foreach (var (name, a, b) in new[] { ("in", W(36, 2.6f, -25), W(8, 1, -15)), ("out", W(37, 2.8f, 29), W(12, 1, 18)), ("start", W(11.5f, 1.7f, 33.5f), W(12.3f, 1.3f, 12)), ("west", W(-19, 3.2f, 24), W(0, .5f, -6)), ("hut", W(5.5f, 1.75f, -18.6f), W(9.6f, 1.4f, -12.6f)), ("crates", W(-7, 1.9f, -12), W(-15, 2, -24)), ("doors", W(3.0f, 2.0f, 25), W(13, 1.2f, 10)), ("above", W(34, 26, -44), W(0, 0, 0)), ("fence", W(-20.5f, 1.6f, -5), W(-22.2f, 1.4f, 3)) })
            Shot("98-yard-" + name, a, b, 60, 1400, 760);
        // every stretch of its fence
        int through = 0, tried = 0;
        for (int side = 0; side < 4; side++)
            for (float q = -.94f; q < .95f; q += .157f)
            {
                float x = side == 0 ? -20.6f : side == 1 ? 20.9f : q * 20, z = side > 1 ? (side == 2 ? -26.2f : 26.2f) : q * 26, aim = side == 0 ? -90 : side == 1 ? 90 : side == 2 ? 180 : 0;
                if (side == 1 && (z < -13.5f && z > -23.2f || z > 19.5f) || side == 3 && x > 10 && x < 15) continue;
                // (not where a container, a lorry's rail or a mast stands before it)
                if (Physics.CheckSphere(W(x, 1, z), .45f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                Stand(W(x, .02f, z), aim);
                Play(70, 1, true);
                tried++;
                Vector3 p = Mine();
                if (Mathf.Abs(p.x) > 22.45f || Mathf.Abs(p.z) > 27.95f) { through++; Debug.Log($"AXE yard: through the fence at {x:0.0}, {z:0.0} to {p}"); }
            }
        Debug.Log($"AXE yard: {tried} runs at its fence, {through} through it");
        Need(tried > 20 && through == 0, "the yard's fence does not hold him");
        // the little gate, and along the walkway to the doors
        Stand(W(12.3f, 0, 31.5f), 180);
        Play(460, 1);
        Need(Mine().z < 20 && Mathf.Abs(Mine().x - 12.3f) < 1.2f, $"he does not come in by the little gate: {Mine()}");
        // how the ways meet the road
        foreach (float z in new[] { -18.5f, 23.5f })
        {
            float last = float.NaN, step = 0; string where = "";
            for (float x = 20; x < 28; x += .1f)
            {
                if (!Physics.Raycast(W(x, 3, z), Vector3.down, out var h, 6, ~(1 << 2), QueryTriggerInteraction.Ignore)) { Need(false, $"there is a hole in the way at {x:0.0}, {z}"); break; }
                float y = h.point.y - floor;
                if (!float.IsNaN(last) && Mathf.Abs(y - last) > step) { step = Mathf.Abs(y - last); where = $"{x:0.0}"; }
                last = y;
            }
            Debug.Log($"AXE yard: on the way at {z} the biggest step is {step * 1000:0} mm, at {where}; the road lies {last:0.00} under the yard");
            Need(step < .05f, $"there is a step of {step:0.00} m in the yard's way at {z}");
        }
        // the barriers go up and down
        var arms = World.Main.GetComponentsInChildren<Barrier>().Concat(Object.FindObjectsByType<Barrier>(FindObjectsSortMode.None)).Distinct().ToArray();
        Need(arms.Length == 2, $"the yard has {arms.Length} barriers");
        foreach (var a in arms) a.Set(1);
        Shot("98-yard-arm-up", W(23.5f, 1.9f, -18.5f), W(10, 1.4f, -18), 60, 1400, 760);
        foreach (var a in arms) a.Set(0);
        Shot("98-yard-arm-down", W(23.5f, 1.9f, -18.5f), W(10, 1.4f, -18), 60, 1400, 760);
        foreach (var r in arms) Need(r.GetComponentsInChildren<Renderer>().Length > 0, "a barrier has no arm");

        if (who.cars.Length < 2) return;
        // the van: from the road in, round the west and up to the doors, and out, steered along the lanes
        var van = who.cars[1];
        van.gameObject.SetActive(true);
        var mode = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script;
        Vector3 home = van.At; float yaw = van.Yaw;
        foreach (var a in arms) a.Set(1);
        van.Place(W(31.5f, .5f, -24), 315);
        van.Driven = true; van.motor.Start(true);
        var lanes = new[] { new Vector2(25, -18.8f), new Vector2(16, -18.5f), new Vector2(4, -18.5f), new Vector2(-4, -14.5f), new Vector2(-5.5f, -4), new Vector2(-5.5f, 10), new Vector2(-3.5f, 19), new Vector2(4, 23.9f), new Vector2(14, 23.6f), new Vector2(24, 23.5f) };
        int at = 0, n = 0; float close = 99, fast = 0;
        for (; n < 60 * 90 && at < lanes.Length; n++)
        {
            Vector3 p = van.At, to = W(lanes[at].x, 0, lanes[at].y) - p; to.y = 0;
            if (to.magnitude < 3.2f) { at++; continue; }
            float off = Mathf.DeltaAngle(van.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), want = Mathf.Abs(off) > 20 ? 2.6f : 4.5f;
            van.Drive(Mathf.Clamp((want - van.Speed) * .5f, -.6f, .6f), Mathf.Clamp(off / 24, -1, 1), false);
            van.Tick(Fixed); Physics.Simulate(Fixed); van.Show(Fixed);
            fast = Mathf.Max(fast, van.Speed);
            if (n % 900 == 200) Shot($"98-yard-van-{n / 900}", van.At + Quaternion.Euler(0, van.Yaw, 0) * new Vector3(-4, 3.4f, -11), van.At + Vector3.up, 60, 1400, 760);
        }
        Debug.Log($"AXE yard: the van goes in, round and out in {n * Fixed:0} s, {at} of {lanes.Length} places reached, {fast:0.0} m/s at most, ends {van.At - W(0, 0, 0)}, upright {van.transform.up.y:0.00}");
        Need(at == lanes.Length, $"the van does not get round the yard: stuck before {(at < lanes.Length ? lanes[at].ToString() : "-")} at {van.At - W(0, 0, 0)}");
        van.Driven = false; van.motor.Start(false); van.Place(home, yaw);
        foreach (var a in arms) a.Set(0);
        Physics.simulationMode = mode;
        Stand(0, 0, 0);
    }
}
