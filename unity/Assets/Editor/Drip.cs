using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The Schizodio store (blender/drip.py): put together, its windows glazed, its room photographed for what is polished; and the checks of it.
// Its own axes: x to the right as one walks in, z inwards, the front at z = -6.
public static partial class Build
{
    static Cubemap boutique;

    static Material DripMat(string key)
    {
        string t = key.Substring(5);
        string from = t switch { "floor" => "ware_floor", "slab" => "pave_diff", "wear" => "wear_sheet", "own" => "body", "lamp" => "ware_lamp", "glass" => "ware_glass", _ => key };
        var m = new Material(Load<Shader>("Shaders/" + (t == "glass" ? "Glass" : "Shop") + ".shader"));
        m.mainTexture = Tex(from) ?? throw new Exception("no texture " + from);
        m.SetTexture("_Room", boutique);
        if (t == "glass") return m;
        void Polish(float gloss, float mirror) { m.SetFloat("_Gloss", gloss); m.SetFloat("_Mirror", mirror); }
        if (Tex(key + "_n")) m.SetTexture("_BumpMap", Tex(key + "_n"));
        switch (t)
        {
            case "floor": m.SetTexture("_GlossTex", Tex("ware_floor_s")); Polish(.78f, .05f); break;
            case "slab": m.SetTexture("_BumpMap", Tex("pave_nor")); Polish(.12f, .01f); break;
            // outside: it does not mirror the room behind it
            case "clad": m.SetTexture("_Room", null); Polish(.12f, 0); break;
            case "wall": Polish(.22f, .02f); break;
            case "lamp": m.SetFloat("_Shine", 2.4f); break;
            case "sign": m.SetFloat("_Cut", .4f); m.SetFloat("_Pull", .01f); m.SetFloat("_Shine", 1.1f); m.SetOverrideTag("RenderType", "TransparentCutout"); Polish(.4f, .04f); break;
            case "wear": case "own": case "tees": m.SetFloat("_Cut", 0); Polish(.18f, .015f); break;
            default: Polish(.34f, .035f); break;
        }
        return m;
    }

    static GameObject Store()
    {
        boutique = new Cubemap(256, TextureFormat.RGBA32, true) { name = "boutique", filterMode = FilterMode.Trilinear };
        AssetDatabase.CreateAsset(boutique, Out + "boutique.asset");
        var root = new GameObject("store").transform;
        var o = Make("drip", root, Vector3.zero, 180);
        var all = Whole(o);
        Bounds Of(string n) { var r = o.GetComponentsInChildren<Renderer>().FirstOrDefault(x => x.name.StartsWith(n)); return r ? r.bounds : throw new Exception("no " + n + " in the store"); }
        Debug.Log($"AXE store {all.min} to {all.max}, trainers at {Of("left").center}, clothes at {Of("right").center}, panes at {Of("panes").center}");
        if (Of("left").center.x > -6 || Of("right").center.x < 6 || Of("panes").center.z > -5.9f) throw new Exception("the store stands the wrong way round");
        Vector2 half = new Vector2(Land.Store.half.y, Land.Store.half.x);
        if (all.min.x < -half.x || all.max.x > half.x || all.min.z < -half.y || all.max.z > half.y) throw new Exception("the store is bigger than its plot");
        Shadows(o, ShadowCastingMode.TwoSided);
        foreach (var r in o.GetComponentsInChildren<Renderer>()) if (r.name.Contains("glass") || r.name.Contains("sign") || r.name.StartsWith("lines") || r.name.Contains("lamp")) r.shadowCastingMode = ShadowCastingMode.Off;

        var solid = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Models/drip_solid.fbx"));
        solid.transform.SetParent(root, false);
        solid.transform.rotation = Quaternion.Euler(0, 180, 0) * solid.transform.rotation;
        solid.name = "Solid";
        foreach (var f in solid.GetComponentsInChildren<MeshFilter>())
        {
            f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            Object.DestroyImmediate(f.GetComponent<Renderer>());
        }
        var plain = solid.GetComponentsInChildren<Collider>().First(c => c.name.Contains("block"));
        // the shop windows are solid as long as their glass is whole
        var panes = new Collider[2];
        for (int i = 0; i < 2; i++)
        {
            var p = new GameObject("pane" + i, typeof(BoxCollider));
            p.transform.SetParent(root, false);
            p.transform.localPosition = new Vector3(i == 0 ? -4.5f : 4.5f, 1.81f, -6.08f);
            var c = p.GetComponent<BoxCollider>();
            c.size = new Vector3(4.1f, 3.38f, .16f);
            panes[i] = c;
        }
        var s = root.gameObject.AddComponent<Site>();
        s.store = true;
        s.layers = Layers("store_layers", new[] { plain }.Concat(panes).ToArray(), -.3f);
        s.broken = Layers("store_broken", new[] { plain }, -.3f);
        Object.DestroyImmediate(plain.gameObject);
        foreach (var p in panes) p.gameObject.layer = Glass.Stop;
        Glaze(root, s, 8);

        var spot = Land.Store;
        root.SetPositionAndRotation(new Vector3(spot.at.x, spot.height + .1f, spot.at.y), Quaternion.Euler(0, spot.turn, 0));
        Vector3 mid = root.TransformPoint(new Vector3(0, 2.25f, 0));
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.transform.position = root.TransformPoint(new Vector3(1.9f, 2.25f, .6f));
        cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.backgroundColor = Mist; cam.clearFlags = CameraClearFlags.SolidColor;
        if (!cam.RenderToCubemap(boutique)) throw new Exception("no picture of the store");
        boutique.Apply(true);
        Object.DestroyImmediate(cam.gameObject);
        EditorUtility.SetDirty(boutique);
        foreach (var m in mats.Where(m => m.Key.StartsWith("drip_") && m.Value.shader.name == "Axe/Shop").Select(m => m.Value))
        {
            m.SetVector("_RoomAt", mid);
            m.SetVector("_RoomHalf", new Vector3(6, 2.25f, 7.5f));
            EditorUtility.SetDirty(m);
        }
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return Prefab(root.gameObject, "store");
    }

    // ---- the checks
    static void Dressed()
    {
        var spot = Land.Store;
        Transform t = him.transform;
        Vector3 W(float x, float y, float z) => In(spot, x, y + .1f, z);
        float Yaw(float a) => spot.turn + a;
        Vector3 Mine() => Quaternion.Euler(0, -spot.turn, 0) * (t.position - W(0, 0, 0));
        Weapon(false);
        Stand(W(0, 0, -12), Yaw(0));
        Play(30);
        var site = World.Main.Store;
        Need(site, "there is no clothes store");
        if (!site) return;
        Need(spot.at.x - spot.half.x - Roads.FarEdge(spot.at.y) > 4, "there is no room for a pavement before the store");
        foreach (var other in new[] { Land.Place.Fort, Land.Place.Shop })
        {
            var f = Find(other, spot.at);
            float x = Mathf.Abs(f.at.x - spot.at.x) - f.half.x - spot.half.x, z = Mathf.Abs(f.at.y - spot.at.y) - f.half.y - spot.half.y;
            Debug.Log($"AXE store: {Mathf.Max(x, z):0.0} m from the {other}, floor {spot.height + .1f:0.00}, the {other}'s {f.height:0.00}");
            Need(Mathf.Max(x, z) > 2, $"the store stands in the {other}");
        }
        // the ground does not come up through its floor nor leave it hanging
        float over = -9, under = 9;
        for (float x = -7; x <= 7; x += .5f) for (float z = -7.2f; z <= 6; z += .4f) { var p = W(x, 0, z); float g = Land.H(p.x, p.z) - p.y; over = Mathf.Max(over, g); under = Mathf.Min(under, g); }
        Need(over < -.02f && under > -.4f, $"the ground is {over * 100:0} to {under * 100:0} cm over the store's floor");

        // from the dispensary's pavement over the crossing and in
        Stand(11.4f, Roads.Crossing, 90);
        Play(20);
        Shot("80-store-over-road", 0, 1.6f, -3.4f, 1.05f, 60, 1280, 592);
        float high = 0;
        for (int i = 0; i < 900 && Mine().z < -4; i++) { Play(1, .8f); high = Mathf.Max(high, Mine().y); }
        Debug.Log($"AXE over the road into the store: ends {Mine().x:0.0}, {Mine().y:0.00}, {Mine().z:0.0}");
        Need(Mine().z > -4.2f && Mathf.Abs(Mine().y) < .06f, $"he cannot walk over the road into the store: {Mine()}");
        // its windows are solid
        foreach (float x in new[] { -5.4f, -3.4f, 3.4f, 5.4f })
        {
            Stand(W(x, .02f, -7), Yaw(0));
            Play(70, 1, true);
            Need(Mine().z < -5.9f, "he runs through the store's window");
        }
        // round it: to the trainers, the clothes, the till, the mirror
        foreach (var (name, x, z, x1, z1) in new[] { ("along the trainers", -5.6f, -4.4f, -5.6f, 2.6f), ("along the clothes", 6.2f, -4.4f, 6.2f, 2.2f), ("to the till", 1.9f, -4.4f, 1.9f, 2.9f), ("to the mirror", 5.3f, -3.8f, 5.3f, 2.4f) })
        {
            float way = Mathf.Atan2(x1 - x, z1 - z) * Mathf.Rad2Deg, aside = 0;
            Stand(W(x, .02f, z), Yaw(way));
            for (int i = 0; i < 480 && Mine().z < z1; i++) { Play(1, 1); aside = Mathf.Max(aside, Mathf.Abs(Mine().x - x)); }
            Need(Mine().z >= z1 && aside < .3f, $"he does not get through {name}: {Mine()}");
        }
        Player.Main = who;
        Stand(W(5.3f, .02f, 2.1f), Yaw(0));
        Play(10);
        Need(who.Fitting && who.FitHint(out _) == "Try on clothes", "before the mirror there is no word of trying clothes on");
        Shot("84-mirror", 0, 1.6f, -2.6f, 1.05f, 55, 1280, 592);
        Stand(W(0, .02f, -4.4f), Yaw(0));
        Play(10);
        Need(!who.Fitting, "he can try clothes on in the doorway");
        Player.Main = null;

        Need(!Physics.CheckBox(W(0, 1.5f, -9.2f), new Vector3(1.9f, 1, 2.2f), Quaternion.Euler(0, spot.turn, 0), Feet.World, QueryTriggerInteraction.Ignore), "something stands in front of the store's door");
        Shot("80-store-front", W(0, 1.9f, -15), W(0, 2.5f, -6), 62, 1280, 592);
        Shot("80-store-corner", W(-10.5f, 2.2f, -13.5f), W(0, 2.3f, -5), 62, 1280, 592);
        Shot("80-store-back", W(10, 4, 11), W(0, 2, 0), 62, 1280, 592);
        Shot("81-store-in", W(0, 1.75f, -5.4f), W(0, 1.4f, 4), 75, 1280, 592);
        Shot("81-store-back-to-door", W(-1.8f, 1.8f, 3.0f), W(0, 1.3f, -6), 75, 1280, 592);
        Shot("82-trainers", W(-3.2f, 1.6f, 2.4f), W(-7.2f, 1.4f, -2), 70, 1280, 592);
        Shot("82-trainers-close", W(-5.7f, 1.45f, -1.2f), W(-7.3f, 1.35f, -1.8f), 50, 1280, 592);
        Shot("83-clothes", W(3.6f, 1.6f, 1.9f), W(7.2f, 1.3f, -2), 70, 1280, 592);
        Shot("83-clothes-close", W(5.7f, 1.55f, -3.2f), W(7.2f, 1.4f, -4.0f), 50, 1280, 592);
        Stand(W(-5.6f, .02f, 1), Yaw(0));
        Play(10);
        Shot("83-figures", W(0, 1.5f, -4.6f), W(0, 1.2f, -2), 55, 1280, 592);
        Shot("84-till", W(1.2f, 1.6f, .8f), W(0, 1.4f, 5), 66, 1280, 592);
        Shot("84-caps", W(-3.2f, 1.6f, 2.4f), W(-5.2f, 1.5f, 6), 62, 1280, 592);

        // he runs at everything in it from everywhere
        Ram(site, spot, "__drip_", "the store", -3, 3, -2, 2, 30);
        Stand(0, 0, 0);
        Play(20);
    }
}
