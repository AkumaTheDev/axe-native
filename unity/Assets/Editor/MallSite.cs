using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// What a shop from blender/mall.py and blender/king.py is put together with: its materials, its doors on their hinges, what is solid in it, its goods.
public static partial class Build
{
    static readonly Dictionary<string, Cubemap> halls = new Dictionary<string, Cubemap>();
    static Cubemap Hall(string part)
    {
        if (halls.TryGetValue(part, out var c) && c) return c;
        c = new Cubemap(part == "street" ? 256 : 128, TextureFormat.RGBA32, true) { name = "mall_" + part, filterMode = FilterMode.Trilinear };
        AssetDatabase.CreateAsset(c, Out + "mall_" + part + ".asset");
        return halls[part] = c;
    }

    // whose bumps each of the street's materials has
    static readonly Dictionary<string, string> Bricks = new Dictionary<string, string>
    {
        ["red"] = "red_brick", ["redold"] = "red_bricks_04", ["stock"] = "brick_wall_003", ["yellow"] = "brown_brick_02", ["factory"] = "factory_brick", ["bath"] = "sandstone_blocks_08",
        ["flags"] = "sandstone_blocks_08", ["slate"] = "roof_slates_03", ["clay"] = "roof_slates_03", ["render"] = "painted_plaster_wall", ["yard"] = "painted_plaster_wall", ["setts"] = "square_cobblestone",
    };
    static Material MallMat(string key)
    {
        string part = key.Split('_')[1], t = key.Substring(4 + part.Length);
        bool clear = t is "glass" or "clear";
        var m = new Material(Load<Shader>("Shaders/" + (clear ? "Glass" : "Shop") + ".shader"));
        m.mainTexture = clear ? Tex("ware_glass") : Load<Texture2D>("Car/" + (part == "street" ? key + (t.StartsWith("t_") ? ".jpg" : ".png") : t.StartsWith("t_") ? "mlt_" + t.Substring(2) + ".jpg" : t == "window" ? "mlt_window.jpg" : key + (t == "sign" ? ".png" : ".jpg")));
        m.SetTexture("_Room", Hall(part));
        if (clear) return m;
        if (part == "street")
        {
            // (all of it has its light in its corners)
            bool laid = t.StartsWith("t_");
            if (laid) m.SetTexture("_BumpMap", Load<Texture2D>("Car/st_" + Bricks[t.Substring(2).Split('_')[0]] + "_n.jpg"));
            m.SetFloat("_Gloss", t == "paint" ? .55f : t == "t_slate" ? .3f : t == "t_setts" || t == "t_flags" ? .2f : .1f);
            m.SetFloat("_Mirror", t == "paint" ? .04f : .01f);
            return m;
        }
        m.SetTexture("_LightTex", Load<Texture2D>("Car/ml_" + part + "_light.png"));
        void Polish(float gloss, float mirror) { m.SetFloat("_Gloss", gloss); m.SetFloat("_Mirror", mirror); }
        // (its pale tiles and walls burnt out under so many lamps)
        if (part == "king" && (t == "floor" || t == "wall")) m.SetFloat("_Lamp", t == "floor" ? .66f : .85f);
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

    // as many as there are, on as many trays as the file says
    static void Goods(Transform root, string model)
    {
        var names = ((GameObject)AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(Load<GameObject>("Car/" + model + ".fbx")))).GetComponentsInChildren<MeshFilter>().Select(f => f.name).ToArray();
        int trays = names.Select(n => n.Split('_')[1]).Distinct().Count(), things = names.Select(n => n.Split('_')[0]).Distinct().Count();
        Things(root, Vector3.zero, 0, model, things, trays, new (Vector3, Quaternion)[0]);
    }
}
