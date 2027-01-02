using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The high street (blender/street_game.py, Parade.cs) put together: its eleven shops (blender/mall.py with STREET), each with its doors, its staff and its
// goods, and the street itself, with a picture of each shop behind its windows for as long as he is far from it.
public static partial class Build
{
    static readonly Dictionary<string, Texture2D> windows = new Dictionary<string, Texture2D>();
    // in a shop's own axes: x to the right as one comes in, y inwards
    static Vector3 Sz(float x, float y, float z = 0) => new Vector3(-x, z, -y);
    const float Behind = 1.75f, WindowHigh = 3.3f;

    static GameObject Highs(Transform root, string part, Vector3 at, float turn, Vector3 eye, Vector3 half)
    {
        root.SetPositionAndRotation(at, Quaternion.Euler(0, turn, 0));
        var cube = Hall(part);
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.transform.position = root.TransformPoint(eye);
        cam.nearClipPlane = .1f; cam.farClipPlane = 120; cam.backgroundColor = Mist; cam.clearFlags = CameraClearFlags.SolidColor;
        if (!cam.RenderToCubemap(cube)) throw new Exception("no picture of the high street's " + part);
        cube.Apply(true);
        Object.DestroyImmediate(cam.gameObject);
        EditorUtility.SetDirty(cube);
        foreach (var m in mats.Where(m => m.Key.StartsWith($"ml_{part}_") && m.Value.shader.name == "Axe/Shop").Select(m => m.Value))
        {
            m.SetVector("_RoomAt", root.TransformPoint(eye));
            // (turned a quarter: across is along)
            m.SetVector("_RoomHalf", new Vector3(half.z, half.y, half.x));
            EditorUtility.SetDirty(m);
        }
        var r = Parade.Rooms.FirstOrDefault(q => q.key == part);
        if (r != null) Window(root, r);
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return Prefab(root.gameObject, "high_" + part);
    }

    // the shop as it is seen through its window from the middle of the street, on a board a step behind the glass
    static void Window(Transform root, Parade.Room r)
    {
        const int Wide = 1024, Tall = 256;
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.transform.SetPositionAndRotation(root.TransformPoint(Sz(0, -7, 1.7f)), Quaternion.LookRotation(root.TransformDirection(Sz(0, 1)), Vector3.up));
        cam.backgroundColor = new Color(.05f, .05f, .055f); cam.clearFlags = CameraClearFlags.SolidColor;
        float n = 7 + Behind;
        cam.projectionMatrix = Matrix4x4.Frustum(-r.wide / 2, r.wide / 2, -1.7f, WindowHigh - 1.7f, n, 70);
        var t = new RenderTexture(Wide, Tall, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        cam.targetTexture = t;
        cam.Render();
        var was = RenderTexture.active;
        RenderTexture.active = t;
        var p = new Texture2D(Wide, Tall, TextureFormat.RGBA32, true) { name = "window_" + r.key, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        p.ReadPixels(new Rect(0, 0, Wide, Tall), 0, 0);
        p.Apply(true);
        RenderTexture.active = was;
        cam.targetTexture = null;
        Object.DestroyImmediate(cam.gameObject);
        Object.DestroyImmediate(t);
        var c = p.GetPixels32(3);
        float mean = c.Average(q => (q.r + q.g + q.b) / 765f);
        Debug.Log($"AXE high street: the window of {r.key} is {mean:0.00} bright");
        if (mean < .03f) throw new Exception("nothing is seen in the window of " + r.key);
        EditorUtility.CompressTexture(p, TextureFormat.ASTC_6x6, TextureCompressionQuality.Normal);
        AssetDatabase.CreateAsset(p, Out + p.name + ".asset");
        windows[r.key] = p;
    }

    // one of its shops
    static GameObject HighShop(Parade.Room r)
    {
        var (s, parts, root, o) = Stands(r.key, .15f);
        var all = Whole(o);
        if (all.min.y < -.6f || all.max.z > .35f || all.min.z < -r.deep - .6f || all.min.x < -r.x1 - .6f || all.max.x > -r.x0 + .6f) throw new Exception($"the shop {r.key} does not lie as the table has it: {all.min} to {all.max}");
        s.small = parts.Where(p => p.name.StartsWith("fit")).ToArray<Renderer>();
        s.rooms = parts.Where(p => p.name.StartsWith("in_") || p.name.StartsWith("names_")).ToArray<Renderer>();
        var leaves = new List<Transform>(); var open = new List<float>();
        Hang(root, parts, "door_0", new Vector2(0, 1.195f + 63), 0, 1.76f, 0, new Vector2(0, 1), leaves, open);
        var door = root.gameObject.AddComponent<Door>();
        door.near = 2.5f; door.leaf = leaves.ToArray(); door.open = open.ToArray();
        // its goods, each by itself
        if (AssetDatabase.FindAssets($"ml_{r.key}_loose").Length > 0)
        {
            Goods(root, "ml_" + r.key + "_loose");
            s.small = s.small.Concat(root.GetComponentInChildren<global::Loose>().sheets.Select(f => f.GetComponent<Renderer>())).ToArray();
        }
        // and who works there, looking over the counter
        var desk = new GameObject("Desk").transform;
        desk.SetParent(root, false);
        Vector3 to = Sz(r.look.x, r.look.y).normalized;
        Vector2 half = (r.staff[0] + r.staff[1]) / 2;
        desk.localRotation = Quaternion.LookRotation(-to);
        desk.localPosition = Sz(half.x, half.y, .002f) + to * Staff.Post;
        var staff = root.gameObject.AddComponent<Staff>();
        staff.desk = desk; staff.sells = false;
        staff.lane = Staff.Post + .22f; staff.leave = 11.2f; staff.gap = 3.45f;
        staff.posts = r.staff.Select(p => desk.InverseTransformPoint(root.TransformPoint(Sz(p.x, p.y))).x).ToArray();
        staff.chairs = new Transform[2]; staff.laptops = new Transform[2];
        int first = Array.IndexOf(Parade.Rooms, r);
        staff.people = r.staff.Select((_, k) =>
        {
            var p = Someone((first + k) % 3 + 1, root);
            p.transform.localPosition = desk.localPosition + desk.localRotation * new Vector3(staff.posts[k], 0, Staff.Post);
            p.transform.localRotation = desk.localRotation * Quaternion.Euler(0, 180, 0);
            return p;
        }).ToArray();
        Glaze(root, s, 2, 2.8f);
        return Highs(root, r.key, r.On(0, 0), r.Turn, Sz((r.x0 + r.x1) / 2, r.deep / 2, 1.8f), new Vector3((r.x1 - r.x0) / 2, 2.6f, r.deep / 2));
    }

    // the street: its houses, its lamps and benches
    static GameObject HighStreet()
    {
        var (s, parts, root, o) = Stands("street", .2f);
        var all = Whole(o);
        if (all.min.x < -Land.StreetHalf.y - .3f || all.max.x > Land.StreetHalf.y + .3f || all.min.z < -Land.StreetHalf.x - .3f || all.max.z > Land.StreetHalf.x + .3f) throw new Exception($"the high street is bigger than its plot: {all.min} to {all.max}");
        foreach (var r in parts) if (r.name.StartsWith("out_") || r.name.StartsWith("tree_")) r.shadowCastingMode = ShadowCastingMode.TwoSided;
        var y = root.gameObject.AddComponent<HighYard>();
        y.fine = parts.Where(r => r.name.StartsWith("fine_")).ToArray<Renderer>();
        y.along = y.fine.Select(r => -64.9f + 25.96f * (r.name[5] - '0' + .5f)).ToArray();
        Debug.Log($"AXE high street: {y.fine.Sum(r => r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3)} triangles of it only from near by");
        y.plugs = Parade.Rooms.Select(r =>
        {
            var m = new Material(Load<Shader>("Shaders/Shop.shader")) { name = "window_" + r.key, mainTexture = windows[r.key] };
            m.SetFloat("_Gloss", 0); m.SetFloat("_Mirror", 0); m.SetFloat("_Cull", 0);
            AssetDatabase.CreateAsset(m, Out + m.name + ".mat");
            var q = new Mesh { name = "window_" + r.key };
            float w = r.wide / 2;
            q.SetVertices(new[] { Sz(-w, Behind), Sz(w, Behind), Sz(w, Behind, WindowHigh), Sz(-w, Behind, WindowHigh) });
            q.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            q.SetNormals(Enumerable.Repeat(Vector3.forward, 4).ToArray());
            q.SetTangents(Enumerable.Repeat(new Vector4(-1, 0, 0, 1), 4).ToArray());
            // (half: lit as it is, and by its corners)
            q.SetColors(Enumerable.Repeat(new Color(.5f, .5f, .5f, 1), 4).ToArray());
            q.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            q.RecalculateBounds();
            AssetDatabase.CreateAsset(q, Out + q.name + "_board.asset");
            var p = new GameObject("Window " + r.key, typeof(MeshFilter), typeof(MeshRenderer));
            p.transform.SetParent(root, false);
            p.transform.localPosition = Sz(r.at, r.east ? Parade.Line : -Parade.Line);
            p.transform.localRotation = Quaternion.Euler(0, r.east ? 0 : 180, 0);
            p.GetComponent<MeshFilter>().sharedMesh = q;
            var d = p.GetComponent<MeshRenderer>();
            d.sharedMaterial = m; d.shadowCastingMode = ShadowCastingMode.Off;
            // (nobody walks into a shop that is not there yet)
            var c = p.AddComponent<BoxCollider>();
            c.center = Sz(0, Behind, 1.7f); c.size = new Vector3(r.wide, 3.4f, .1f);
            return p;
        }).ToArray();
        Glaze(root, s, 0, 2.8f);
        return Highs(root, "street", Parade.On(0, 0), Land.Street.turn, Sz(0, 0, 3), Vector3.zero);
    }
}
