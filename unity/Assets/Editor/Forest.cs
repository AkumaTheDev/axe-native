using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// What the endless forest is made of (World.cs plants it): the trees to cut, and every plant and rock as one shape in its own size.
public static partial class Build
{
    static float H(float x, float z) => Land.H(x, z);
    static Vector3 At(float x, float z, float sink = 0) => new Vector3(x, H(x, z) - sink, z);

    // the exact shape, so feet stand on it and paint lies on it
    static void Solid(GameObject o, string only = null)
    {
        foreach (var f in o.GetComponentsInChildren<MeshFilter>())
            if (only == null || f.GetComponent<Renderer>().sharedMaterial == Mat(only)) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
    }

    static void Shadows(GameObject o, ShadowCastingMode mode) { foreach (var r in o.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = mode; }

    static GameObject Prefab(GameObject o, string name)
    {
        var p = PrefabUtility.SaveAsPrefabAsset(o, Out + name + ".prefab");
        Object.DestroyImmediate(o);
        return p ? p : throw new System.Exception("no prefab " + name);
    }

    static GameObject Tree(int k)
    {
        var o = new GameObject("Tree");
        var low = Make($"tree{k}_base", o.transform, Vector3.zero);
        var top = new GameObject("Top").transform;
        top.SetParent(o.transform, false);
        var high = Make($"tree{k}_top", top, Vector3.zero);
        var far = Make($"tree{k}_far", top, Vector3.zero);
        far.name = "far";
        foreach (Transform c in far.GetComponentsInChildren<Transform>()) c.name = "far " + c.name;
        Solid(low); Solid(high, "bark");
        var chop = o.AddComponent<ChopTree>();
        chop.top = top;
        chop.wood = Mat("wood");
        // the notch is worked out in the models' own metres
        foreach (var f in o.GetComponentsInChildren<MeshFilter>()) for (int i = 0; i < 16; i++) if (Mathf.Abs(f.transform.localToWorldMatrix[i] - Matrix4x4.identity[i]) > 1e-3f) throw new System.Exception($"{f.name} does not lie as it is drawn:\n{f.transform.localToWorldMatrix}");
        // how thick the trunk is at the notch
        float widest = 0;
        foreach (var f in high.GetComponentsInChildren<MeshFilter>())
            foreach (var p in f.sharedMesh.vertices)
            {
                Vector3 w = f.transform.TransformPoint(p);
                if (Mathf.Abs(w.y - chop.cut) < .02f) widest = Mathf.Max(widest, new Vector2(w.x, w.z).magnitude);
            }
        if (widest < .1f || widest > .8f) throw new System.Exception($"tree {k} is {widest} thick at its cut");
        chop.thick = widest * .92f;
        var g = o.AddComponent<LODGroup>();
        g.SetLODs(new[]
        {
            // over some metres both are there, each with some of its dots
            new LOD(.56f, low.GetComponentsInChildren<Renderer>().Concat(high.GetComponentsInChildren<Renderer>()).ToArray()) { fadeTransitionWidth = .22f },
            new LOD(.0001f, far.GetComponentsInChildren<Renderer>()),
        });
        g.fadeMode = LODFadeMode.CrossFade;
        g.localReferencePoint = Vector3.up * 1.2f;
        // changes over about 25 m away
        g.size = 9;
        return Prefab(o, "tree" + k);
    }

    // all of a model's pieces of one material as one mesh, just as it stands
    static Mesh[] Baked(GameObject o, string name, out Material[] with)
    {
        var parts = o.GetComponentsInChildren<MeshFilter>().GroupBy(f => f.GetComponent<Renderer>().sharedMaterial).ToArray();
        with = parts.Select(g => g.Key).ToArray();
        var all = new Mesh[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            var one = parts[i].Select(f => new CombineInstance { mesh = f.sharedMesh, transform = o.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray();
            var m = all[i] = new Mesh { name = name, indexFormat = one.Sum(c => c.mesh.vertexCount) > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.CombineMeshes(one, true, true);
            m.RecalculateBounds();
            MeshLodUtility.GenerateMeshLods(m, 3);
            AssetDatabase.CreateAsset(m, $"{Out}{name}_{i}.asset");
        }
        return all;
    }

    static Greens.Kind Kind(string model, float far, bool shadow)
    {
        var holder = new GameObject(model);
        Make(model, holder.transform, Vector3.zero);
        var k = new Greens.Kind { name = model, far = far, shadow = shadow, mesh = Baked(holder, model, out var with), mat = with };
        Object.DestroyImmediate(holder);
        k.round = k.mesh.Max(m => Mathf.Max(m.bounds.max.magnitude, m.bounds.min.magnitude)) * 1.25f;
        return k;
    }

    static void Forest()
    {
        var trees = Enumerable.Range(0, 4).Select(Tree).ToArray();
        var kinds = new List<Greens.Kind>();
        void Add(float far, bool shadow, params string[] names) { foreach (string n in names) kinds.Add(Kind(n, far, shadow)); }
        Add(17, false, "grass_0", "grass_1", "grass_2");
        Add(17, false, "clump_0", "clump_1");
        Add(30, true, "fern_02_0", "fern_02_1", "fern_02_2", "fern_02_3");
        Add(20, false, "dry_0", "dry_1", "dry_2");
        Add(62, true, "fir_a", "fir_b");
        Add(75, true, "rock_moss_set_01_0", "rock_moss_set_01_3", "rock_moss_set_01_4", "dead_tree_trunk_0");
        Add(32, true, "rock_moss_set_02_0", "rock_moss_set_02_1", "rock_moss_set_02_3", "rock_moss_set_02_4");
        Add(48, true, "weed_a_near", "weed_b_near", "weed_c_near", "weed_a_far", "weed_b_far", "weed_c_far");
        for (int i = 0; i < 3; i++) { var k = kinds[kinds.Count - 6 + i]; k.swap = 5; k.low = kinds.Count - 3 + i; }
        Add(34, false, "shroom_0", "shroom_1", "shroom_2", "shroom_3", "shroom_4");
        Add(999, false, "tree0_far", "tree1_far", "tree2_far", "tree3_far");
        Finesse(kinds);
        kinds.AddRange(Pictures());
        foreach (var k in kinds) k.throws = k.name.StartsWith("fern") ? 13 : k.name.StartsWith("weed") ? 17 : k.name.StartsWith("rock_moss_set_02") ? 15 : 34;
        foreach (var k in kinds) k.shade = k.name.StartsWith("rock") || k.name.StartsWith("dead") ? 1 : 2;
        Debug.Log("AXE plants: " + string.Join(", ", kinds.Select(k => $"{k.name} {k.mesh.Sum(m => (int)m.GetIndexCount(0) / 3)}")));

        var w = world.gameObject.AddComponent<World>();
        w.greens = world.gameObject.AddComponent<Greens>();
        w.greens.kinds = kinds.ToArray();
        w.trees = trees;
        w.ground = Mat("ground");
        w.tarmac = world.gameObject.AddComponent<Tarmac>();
        w.tarmac.road = Mat("road"); w.tarmac.pave = Mat("pave"); w.tarmac.sign = Mat("signs"); w.tarmac.snap = Mat("snap"); w.tarmac.signal = Mat("signals"); w.tarmac.names = Mat("streets"); w.tarmac.signals = Lights(); w.tarmac.works = Mat("works"); w.tarmac.kit = Works_();
        w.lookout = Lookout();
        w.fort = Fort();
        w.shop = Shop();
        w.ware = Warehouse();
        w.store = Store();
        w.two = Two();
        w.dip = Dippin();
        w.king = King();
        w.rooms = Parade.Rooms.Select(HighShop).ToArray();
        w.street = HighStreet();
        w.yard = Yard();
        w.spores = Bits("Spores", null, "spore", -.004f);
        w.spores.transform.SetParent(world, false);
        var main = w.spores.main;
        main.maxParticles = 260;
    }

    // ---- the far trees: each photographed from its four sides and from above, in the forest's own light, and that for each of the four ways
    // it may stand, so that a tree coming nearer neither turns nor changes its light
    static Greens.Kind[] Pictures()
    {
        // Free: so many rows at the top of each stay empty and unseen, or the foot of the one over it would show above the tip
        const int S = 512, W = 320, Side = 4096, Free = 16;
        var sheet = new Color32[Side * Side];
        var all = new Greens.Kind[16];
        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;
        // where they stand no shadows are drawn any more, on the real trees either
        var shadows = QualitySettings.shadows;
        QualitySettings.shadows = ShadowQuality.Disable;
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.cullingMask = 1 << 30;
        cam.nearClipPlane = .1f; cam.farClipPlane = 80;
        cam.allowHDR = false;
        for (int n16 = 0; n16 < 16; n16++)
        {
            // two columns of eight
            int k = n16 / 4, x0 = n16 / 8 * (Side / 2), y0 = n16 % 8 * S;
            var o = new GameObject("t");
            Make($"tree{k}_base", o.transform, Vector3.zero); Make($"tree{k}_top", o.transform, Vector3.zero);
            o.transform.rotation = Quaternion.Euler(0, n16 % 4 * 90, 0);
            Layer(o, 30);
            var rs = o.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float tall = (b.max.y + .1f) / (1 - (float)Free / S), wide = Mathf.Max(Mathf.Max(b.max.x, -b.min.x), Mathf.Max(b.max.z, -b.min.z));
            Color[] Take(int w, int h, float halfW, float halfH, Vector3 from, Quaternion turn)
            {
                cam.transform.SetPositionAndRotation(from, turn);
                cam.orthographicSize = halfH; cam.aspect = halfW / halfH;
                Color[] On(Color back)
                {
                    cam.backgroundColor = back;
                    var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    var t = new Texture2D(w, h, TextureFormat.RGB24, false);
                    t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    cam.targetTexture = null; RenderTexture.active = null;
                    rt.Release();
                    var c = t.GetPixels();
                    Object.DestroyImmediate(t);
                    return c;
                }
                // against black and against white: the difference is what lets the sky through
                Color[] dark = On(Color.black), light = On(Color.white);
                Vector3 sum = Vector3.zero;
                float n = 0;
                for (int i = 0; i < dark.Length; i++)
                {
                    float a = Mathf.Clamp01(1 - (light[i].g - dark[i].g));
                    dark[i].a = a;
                    if (a > .8f) { sum += new Vector3(dark[i].r, dark[i].g, dark[i].b); n++; }
                }
                sum /= Mathf.Max(1, n);
                for (int i = 0; i < dark.Length; i++) if (dark[i].a < .8f) dark[i] = Color.Lerp(new Color(sum.x, sum.y, sum.z, dark[i].a), new Color(dark[i].r / Mathf.Max(.3f, dark[i].a), dark[i].g / Mathf.Max(.3f, dark[i].a), dark[i].b / Mathf.Max(.3f, dark[i].a), dark[i].a), dark[i].a * 1.25f);
                if (n < 200) throw new System.Exception("no picture of tree " + k);
                return dark;
            }
            void Lay(Color[] c, int w, int x) { for (int j = 0; j < S; j++) for (int i = 0; i < w; i++) sheet[(y0 + j) * Side + x0 + x + i] = c[j * w + i]; }
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var nor = new List<Vector3>(); var tri = new List<int>();
            void Quad(Vector3 mid, Vector3 across, Vector3 up, Vector3 face, float u0, float u1, int top)
            {
                int i = v.Count;
                v.AddRange(new[] { mid - across - up, mid + across - up, mid - across + up, mid + across + up });
                float a = (x0 + u0) / Side, b = (x0 + u1) / Side, c = (float)y0 / Side, d = (float)(y0 + top) / Side;
                uv.AddRange(new[] { new Vector2(a, c), new Vector2(b, c), new Vector2(a, d), new Vector2(b, d) });
                for (int q = 0; q < 4; q++) nor.Add(face);
                tri.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
            for (int s = 0; s < 4; s++)
            {
                Quaternion q = Quaternion.Euler(0, s * 90, 0);
                Lay(Take(W, S, wide, tall / 2, new Vector3(0, tall / 2, 0) - q * Vector3.forward * 30, q), W, s * W);
                float seen = tall * (S - Free) / S / 2;
                Quad(new Vector3(0, seen, 0), q * Vector3.right * wide, Vector3.up * seen, q * Vector3.back, s * W, (s + 1) * W, S - Free);
            }
            Lay(Take(S, S, wide, wide, new Vector3(0, tall + 20, 0), Quaternion.Euler(90, 0, 0)), S, 4 * W);
            Quad(new Vector3(0, tall * .42f, 0), Vector3.right * wide, Vector3.forward * wide, Vector3.up, 4 * W, 4 * W + S, S);
            Object.DestroyImmediate(o);
            var m = new Mesh { name = "picture" + n16 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(nor); m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, $"{Out}picture{n16}.asset");
            all[n16] = new Greens.Kind { name = "picture" + n16, mesh = new[] { m }, far = 999, round = 8 };
        }
        Object.DestroyImmediate(cam.gameObject);
        RenderSettings.fog = fog;
        QualitySettings.shadows = shadows;
        var tex = new Texture2D(Side, Side, TextureFormat.RGBA32, false);
        tex.SetPixels32(sheet);
        System.IO.File.WriteAllBytes(Out + "pictures_diff.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(Out + "pictures_diff.png");
        foreach (var k in all) k.mat = new[] { Mat("picture") };
        return all;
    }
}
