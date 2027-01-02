using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The mall (blender/mall.py, Mall.cs): its open middle with the car park, and its eleven shops, each put together by itself: doors hung, staff behind
// the counter, goods that can be shot. All of them have the middle of the mall's yard for their origin, x to the west and z to the north.
public static partial class Build
{
    static readonly Dictionary<string, Cubemap> halls = new Dictionary<string, Cubemap>();
    static Cubemap Hall(string part)
    {
        if (halls.TryGetValue(part, out var c) && c) return c;
        c = new Cubemap(part == "mid" ? 256 : 128, TextureFormat.RGBA32, true) { name = "mall_" + part, filterMode = FilterMode.Trilinear };
        AssetDatabase.CreateAsset(c, Out + "mall_" + part + ".asset");
        return halls[part] = c;
    }

    static Material MallMat(string key)
    {
        string part = key.Split('_')[1], t = key.Substring(4 + part.Length);
        bool clear = t is "glass" or "clear";
        var m = new Material(Load<Shader>("Shaders/" + (clear ? "Glass" : "Shop") + ".shader"));
        m.mainTexture = clear ? Tex("ware_glass") : Load<Texture2D>("Car/" + (t.StartsWith("t_") ? "mlt_" + t.Substring(2) + ".jpg" : t == "window" ? "mlt_window.jpg" : key + (t == "sign" ? ".png" : ".jpg")));
        m.SetTexture("_Room", Hall(part));
        if (clear) return m;
        m.SetTexture("_LightTex", Load<Texture2D>("Car/ml_" + part + "_light.png"));
        void Polish(float gloss, float mirror) { m.SetFloat("_Gloss", gloss); m.SetFloat("_Mirror", mirror); }
        if (t == "sign") { m.SetFloat("_Cut", .4f); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest; Polish(.15f, 0); }
        else if (t == "window") Polish(.92f, .5f);
        else if (t.Contains("ceiling") || t.Contains("grass") || t.Contains("carpet") || t.Contains("hedge") || t.Contains("dirt") || t.Contains("tarmac")) Polish(.06f, 0);
        else if (t.Contains("floor") || t.Contains("tile") || t.Contains("wood") || t.Contains("parq") || t.Contains("marble")) Polish(part == "mid" ? .25f : .5f, part == "mid" ? .01f : .05f);
        else Polish(part == "mid" ? .18f : .3f, part == "mid" ? .01f : .03f);
        return m;
    }

    // a place in the mall's own axes, seen from the middle of its yard
    static Vector3 Hz(float x, float y, float z = 0) => new Vector3(-x, z, 63 - y);

    // two leaves of glass, each on its outer edge, opening away from him into the shop
    static void Hang(Transform root, MeshRenderer[] parts, string name, Vector2 mid, float along, float wide, float floor, Vector2 into, List<Transform> leaves, List<float> open)
    {
        float a = along * Mathf.Deg2Rad;
        Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        for (int i = 0; i < 2; i++)
        {
            var mine = parts.Where(r => r.name.StartsWith($"{name}_{"ab"[i]}_")).ToArray();
            if (mine.Length == 0) throw new Exception($"no leaf {name} {i} in {root.name}");
            Vector2 edge = mid + d * ((i == 0 ? -1 : 1) * (wide / 2 - .03f)), to = i == 0 ? d : -d;
            var post = new GameObject("Post").transform;
            post.SetParent(root, false);
            post.localPosition = Hz(edge.x, edge.y, floor);
            Vector3 along_ = new Vector3(-to.x, 0, -to.y);
            post.localRotation = Quaternion.LookRotation(Vector3.Cross(along_, Vector3.up), Vector3.up);
            var h = new GameObject("Door").transform;
            h.SetParent(post, false);
            foreach (var r in mine) r.transform.SetParent(h, true);
            float l = wide / 2 - .03f;
            var c = h.gameObject.AddComponent<BoxCollider>();
            c.center = new Vector3(l / 2, 1.24f, 0); c.size = new Vector3(l - .03f, 2.42f, .06f);
            var b = mine[0].bounds; foreach (var r in mine) b.Encapsulate(r.bounds);
            var w = new Bounds(h.TransformPoint(c.center), Vector3.zero);
            if ((b.center - w.center).magnitude > .12f) throw new Exception($"the leaf {name} {i} of {root.name} hangs {(b.center - w.center).magnitude:0.00} m beside its hinge: {b.center} and not {w.center}");
            leaves.Add(h);
            open.Add(Vector3.Dot(post.localRotation * Vector3.forward, new Vector3(-into.x, 0, -into.y)) > 0 ? -88 : 88);
        }
    }

    static (Site site, MeshRenderer[] parts, Transform root, GameObject model) Stands(string part, float step)
    {
        var root = new GameObject("mall_" + part).transform;
        var o = Make("ml_" + part, root, Vector3.zero, 0);
        PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var parts = o.GetComponentsInChildren<MeshRenderer>();
        var all = Whole(o);
        Debug.Log($"AXE mall {part}: {all.min} to {all.max}, {o.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3)} triangles in {parts.Length} pieces");
        foreach (var r in parts) r.shadowCastingMode = part == "mid" && (r.name.StartsWith("out_") || r.name.StartsWith("stairs_")) && !r.name.Contains("clear") ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
        // (glass in cases, rails and over the doors: no panes that break, see Glaze)
        foreach (var r in parts) if (r.sharedMaterial.shader.name == "Axe/Glass" && !r.name.StartsWith("door_")) r.name += "_fridge";
        var solid = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"Car/ml_{part}_solid.fbx"));
        solid.transform.SetParent(root, false);
        solid.name = "Solid";
        foreach (var f in solid.GetComponentsInChildren<MeshFilter>()) { f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; Object.DestroyImmediate(f.GetComponent<Renderer>()); }
        var plain = solid.GetComponentsInChildren<Collider>().First(c => c.name.Contains("block"));
        var s = root.gameObject.AddComponent<Site>();
        s.step = step;
        s.layers = Layers($"ml_{part}_layers", new[] { plain }, -.6f, s.step);
        Object.DestroyImmediate(plain.gameObject);
        return (s, parts, root, o);
    }

    static GameObject Finish(Transform root, string part, Vector3 eye, Vector3 half)
    {
        var at = Mall.At(0, 63, 0);
        root.SetPositionAndRotation(at, Quaternion.identity);
        var cube = Hall(part);
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.transform.position = root.TransformPoint(eye);
        cam.nearClipPlane = .1f; cam.farClipPlane = 120; cam.backgroundColor = Mist; cam.clearFlags = CameraClearFlags.SolidColor;
        if (!cam.RenderToCubemap(cube)) throw new Exception("no picture of the mall's " + part);
        cube.Apply(true);
        Object.DestroyImmediate(cam.gameObject);
        EditorUtility.SetDirty(cube);
        foreach (var m in mats.Where(m => m.Key.StartsWith($"ml_{part}_") && m.Value.shader.name == "Axe/Shop").Select(m => m.Value))
        {
            m.SetVector("_RoomAt", root.TransformPoint(eye));
            m.SetVector("_RoomHalf", half);
            EditorUtility.SetDirty(m);
        }
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return Prefab(root.gameObject, "mall_" + part);
    }

    // the open middle
    static GameObject Malls()
    {
        var (s, parts, root, o) = Stands("mid", .2f);
        s.small = parts.Where(r => r.name.StartsWith("fit")).ToArray<Renderer>();
        s.rooms = new Renderer[0];
        var y = root.gameObject.AddComponent<MallYard>();
        y.lanes = new Transform[4]; y.ups = new[] { true, false, true, false };
        for (int i = 0; i < 4; i++) y.lanes[i] = parts.First(r => r.name.StartsWith($"stairs_{i / 2}_{i % 2}")).transform;
        var leaves = new List<Transform>(); var open = new List<float>();
        for (int i = 0; i < 2; i++) Hang(root, parts, "door_" + i, new Vector2(i == 0 ? -2.62f : 2.58f, 123.4f), 0, 3.1f, 0, new Vector2(0, -1), leaves, open);
        var door = root.gameObject.AddComponent<Door>();
        door.near = 3.4f; door.leaf = leaves.ToArray(); door.open = open.ToArray();
        // what stands in a shop's doorway as long as there is no shop behind it
        var dark = new Material(Shader.Find("Unlit/Color")) { color = new Color(.035f, .04f, .045f) };
        AssetDatabase.CreateAsset(dark, Out + "mall_plug.mat");
        y.plugs = Mall.Rooms.Select(r =>
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = "Plug " + r.key;
            p.transform.SetParent(root, false);
            p.transform.localPosition = Hz(r.door.x, r.door.y, r.floor + 1.7f);
            float a = r.along * Mathf.Deg2Rad;
            p.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a)), Vector3.up), Vector3.up);
            p.transform.localScale = new Vector3(r.wide, 3.38f, .08f);
            p.GetComponent<Renderer>().sharedMaterial = dark;
            p.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return p;
        }).ToArray();
        Glaze(root, s, 4, 2.8f);
        return Finish(root, "mid", Hz(0, 45, 3), new Vector3(28, 9, 52));
    }

    // one of its shops
    static GameObject Shops(Mall.Room r)
    {
        var (s, parts, root, o) = Stands(r.key, .15f);
        s.small = parts.Where(p => p.name.StartsWith("fit")).ToArray<Renderer>();
        s.rooms = parts.Where(p => p.name.StartsWith("in_") || p.name.StartsWith("names_")).ToArray<Renderer>();
        var leaves = new List<Transform>(); var open = new List<float>();
        Vector2 mid = (r.lo + r.hi) / 2;
        Hang(root, parts, "door_0", r.door, r.along, r.wide, r.floor, (mid - r.door).normalized, leaves, open);
        var door = root.gameObject.AddComponent<Door>();
        door.near = 2.5f; door.leaf = leaves.ToArray(); door.open = open.ToArray();
        // its goods, each by itself
        if (System.IO.File.Exists("Assets/Game/Car/ml_" + r.key + "_loose.fbx") || AssetDatabase.FindAssets($"ml_{r.key}_loose").Length > 0)
        {
            Goods(root, "ml_" + r.key + "_loose");
            s.small = s.small.Concat(root.GetComponentInChildren<global::Loose>().sheets.Select(f => f.GetComponent<Renderer>())).ToArray();
        }
        // and who works there, looking over the counter
        var desk = new GameObject("Desk").transform;
        desk.SetParent(root, false);
        Vector3 to = new Vector3(-r.look.x, 0, -r.look.y).normalized;
        Vector2 half = (r.staff[0] + r.staff[1]) / 2;
        desk.localRotation = Quaternion.LookRotation(-to);
        desk.localPosition = Hz(half.x, half.y, r.floor + .002f) + to * Staff.Post;
        var staff = root.gameObject.AddComponent<Staff>();
        staff.desk = desk; staff.sells = false;
        staff.lane = Staff.Post + .22f; staff.leave = 11.2f; staff.gap = 3.45f;
        staff.posts = r.staff.Select(p => desk.InverseTransformPoint(root.TransformPoint(Hz(p.x, p.y, r.floor))).x).ToArray();
        staff.chairs = new Transform[2]; staff.laptops = new Transform[2];
        int first = Array.IndexOf(Mall.Rooms, r);
        staff.people = r.staff.Select((_, k) =>
        {
            var p = Someone((first + k) % 3 + 1, root);
            p.transform.localPosition = desk.localPosition + desk.localRotation * new Vector3(staff.posts[k], 0, Staff.Post);
            p.transform.localRotation = desk.localRotation * Quaternion.Euler(0, 180, 0);
            return p;
        }).ToArray();
        Glaze(root, s, 2, 2.8f);
        return Finish(root, r.key, Hz(mid.x, mid.y, r.floor + 1.8f), new Vector3((r.hi.x - r.lo.x) / 2, 2.2f, (r.hi.y - r.lo.y) / 2));
    }

    // as many as there are, on as many trays as the file says
    static void Goods(Transform root, string model)
    {
        var names = ((GameObject)AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(Load<GameObject>("Car/" + model + ".fbx")))).GetComponentsInChildren<MeshFilter>().Select(f => f.name).ToArray();
        int trays = names.Select(n => n.Split('_')[1]).Distinct().Count(), things = names.Select(n => n.Split('_')[0]).Distinct().Count();
        Things(root, Vector3.zero, 0, model, things, trays, new (Vector3, Quaternion)[0]);
    }
}
