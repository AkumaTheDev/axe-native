using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

// The forest: ground, trees, young firs, rocks, ferns, grass and fallen branches.
public static partial class Build
{
    // things that darken the ground round them: place (x, z), reach
    static readonly List<Vector3> shade = new List<Vector3>();

    static float H(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        return (Mathf.PerlinNoise(x * .09f + 40, z * .09f + 70) - .5f) * 2.4f * Mathf.Clamp01((r - 2) / 8)
             + (Mathf.PerlinNoise(x * .6f + 9, z * .6f + 3) - .5f) * .14f * Mathf.Clamp01(r / 2)
             + Mathf.Max(0, r - 26) * .22f;
    }

    static Vector3 At(float x, float z, float sink = 0) => new Vector3(x, H(x, z) - sink, z);

    static void Ground()
    {
        const int n = 230;
        const float size = 100;
        var v = new Vector3[(n + 1) * (n + 1)];
        var uv = new Vector2[v.Length];
        var col = new Color[v.Length];
        var t = new int[n * n * 6];
        float Spread(float a) => a * Mathf.Pow(Mathf.Abs(a), .4f) * size / 2;
        for (int j = 0, i = 0; j <= n; j++)
            for (int k = 0; k <= n; k++, i++)
            {
                float x = Spread(k * 2f / n - 1), z = Spread(j * 2f / n - 1);
                v[i] = At(x, z);
                uv[i] = new Vector2(x, z) / 2.3f;
                float light = 1, litter = Mathf.PerlinNoise(x * .23f + 11, z * .23f + 31) * .75f + Mathf.PerlinNoise(x * .9f + 3, z * .9f + 7) * .25f;
                foreach (var s in shade)
                {
                    float d = Mathf.Sqrt((s.x - x) * (s.x - x) + (s.y - z) * (s.y - z)) / s.z;
                    if (d >= 1) continue;
                    light *= Mathf.Lerp(.42f, 1, Mathf.SmoothStep(0, 1, d));
                    litter += .35f * (1 - d);
                }
                col[i] = new Color(light, Mathf.Clamp01(litter), 0, 1);
            }
        for (int j = 0, q = 0; j < n; j++)
            for (int k = 0; k < n; k++)
            {
                int a = j * (n + 1) + k;
                foreach (int s in new[] { a, a + n + 1, a + 1, a + 1, a + n + 1, a + n + 2 }) t[q++] = s;
            }
        var m = new Mesh { name = "ground", indexFormat = IndexFormat.UInt32, vertices = v, uv = uv, colors = col, triangles = t };
        m.RecalculateNormals();
        m.RecalculateTangents();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, Out + "ground.asset");
        var o = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        o.transform.SetParent(world);
        o.GetComponent<MeshFilter>().sharedMesh = o.GetComponent<MeshCollider>().sharedMesh = m;
        o.GetComponent<MeshRenderer>().sharedMaterial = Mat("ground");
        o.isStatic = true;
    }

    static void Static(GameObject o)
    {
        foreach (var t in o.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    // the exact shape, so feet stand on it and paint lies on it
    static void Solid(GameObject o, string only = null)
    {
        foreach (var f in o.GetComponentsInChildren<MeshFilter>())
            if (only == null || f.GetComponent<Renderer>().sharedMaterial == Mat(only)) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
    }

    static void Shadows(GameObject o, ShadowCastingMode mode) { foreach (var r in o.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = mode; }

    // gone when it is this small on the screen
    static void Small(GameObject o, float share)
    {
        var g = o.AddComponent<LODGroup>();
        g.SetLODs(new[] { new LOD(share, o.GetComponentsInChildren<Renderer>()) });
        g.RecalculateBounds();
    }

    static void Tree(float x, float z)
    {
        int k = Random.Range(0, 4);
        float s = Random.Range(.88f, 1.2f), yaw = Random.value * 360;
        var o = new GameObject("Tree");
        o.transform.SetParent(world);
        o.transform.position = At(x, z);
        var low = Make($"tree{k}_base", o.transform, o.transform.position, yaw, s);
        var top = new GameObject("Top").transform;
        top.SetParent(o.transform, false);
        var high = Make($"tree{k}_top", top, o.transform.position, yaw, s);
        var far = Make($"tree{k}_far", top, o.transform.position, yaw, s);
        far.name = "far";
        foreach (Transform c in far.GetComponentsInChildren<Transform>()) c.name = "far " + c.name;
        Shadows(far, ShadowCastingMode.Off);
        Solid(low); Solid(high, "bark");
        var chop = o.AddComponent<ChopTree>();
        chop.top = top;
        chop.cut = .52f * s;
        // how thick the trunk is at the notch
        float widest = 0;
        foreach (var f in high.GetComponentsInChildren<MeshFilter>())
            foreach (var p in f.sharedMesh.vertices)
            {
                Vector3 w = f.transform.TransformPoint(p) - o.transform.position;
                if (Mathf.Abs(w.y - chop.cut) < .02f) widest = Mathf.Max(widest, new Vector2(w.x, w.z).magnitude);
            }
        if (widest < .1f || widest > .8f) throw new System.Exception($"tree {k} is {widest} thick at its cut");
        chop.thick = widest * .92f;
        var g = o.AddComponent<LODGroup>();
        g.SetLODs(new[]
        {
            new LOD(.56f, low.GetComponentsInChildren<Renderer>().Concat(high.GetComponentsInChildren<Renderer>()).ToArray()),
            new LOD(.0001f, far.GetComponentsInChildren<Renderer>()),
        });
        g.localReferencePoint = Vector3.up * 1.2f;
        // changes over about 25 m away
        g.size = 9;
        shade.Add(new Vector3(x, z, 1.15f * s));
    }

    static void Forest()
    {
        var trees = new List<Vector2>();
        for (int i = 0; i < 6000 && trees.Count < 72; i++)
        {
            var p = Random.insideUnitCircle * 26;
            if (p.magnitude < 3.6f || Mathf.Abs(p.x) < 1.5f && p.y > 0 && p.y < 15 || trees.Any(t => Vector2.Distance(t, p) < 2.9f)) continue;
            trees.Add(p);
            Tree(p.x, p.y);
        }
        for (int i = 0; i < 170; i++)
        {
            float a = Random.value * 6.283f, r = Mathf.Lerp(28, 47, Mathf.Sqrt(Random.value));
            var o = Make($"tree{Random.Range(0, 4)}_far", world, At(Mathf.Cos(a) * r, Mathf.Sin(a) * r, .05f), Random.value * 360, Random.Range(.85f, 1.3f), 2);
            o.name = "far";
            foreach (Transform c in o.GetComponentsInChildren<Transform>()) c.name = "far " + c.name;
            Shadows(o, ShadowCastingMode.Off);
        }
        bool Free(float x, float z, float d) => trees.All(t => Vector2.Distance(t, new Vector2(x, z)) > d);
        for (int i = 0; i < 130; i++)
        {
            var p = Random.insideUnitCircle * 34;
            if (p.magnitude < 5 || !Free(p.x, p.y, 1.1f)) continue;
            var o = Make(Random.value < .5f ? "fir_a" : "fir_b", world, At(p.x, p.y, .03f), Random.value * 360, Random.Range(.55f, 1.25f), 3);
            Small(o, .035f);
            shade.Add(new Vector3(p.x, p.y, .8f));
        }
        string[] big = { "rock_moss_set_01_0", "rock_moss_set_01_3", "rock_moss_set_01_4", "dead_tree_trunk_0" };
        string[] small = { "rock_moss_set_02_0", "rock_moss_set_02_1", "rock_moss_set_02_3", "rock_moss_set_02_4" };
        for (int i = 0; i < 78; i++)
        {
            var p = Random.insideUnitCircle * 28;
            bool b = i < 18;
            if (p.magnitude < (b ? 4.5f : 2.2f) || !Free(p.x, p.y, b ? 2 : .8f)) continue;
            var o = Make((b ? big : small)[Random.Range(0, 4)], world, At(p.x, p.y, b ? .1f : .05f), Random.value * 360, b ? Random.Range(.5f, 1f) : Random.Range(.15f, .6f), b ? 3 : 10);
            Static(o);
            Solid(o);
            shade.Add(new Vector3(p.x, p.y, b ? 1.3f : .4f));
        }
        for (int i = 0; i < 560; i++)
        {
            var p = Random.insideUnitCircle * 30;
            if (p.magnitude < 1.3f || Mathf.PerlinNoise(p.x * .2f + 5, p.y * .2f + 8) < .44f || !Free(p.x, p.y, .42f)) continue;
            var o = Make("fern_02_" + (Random.value < .7f ? Random.value < .5f ? 0 : 3 : Random.Range(1, 3)), world, At(p.x, p.y, .01f), Random.value * 360, Random.Range(.7f, 1.45f), 8);
            Small(o, .07f);
        }
        void Floor(string name, int kinds, int count, float reach, float from, float lo, float hi, float tilt, float share, System.Func<Vector2, bool> here)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Random.insideUnitCircle * reach;
                if (p.magnitude < from || !Free(p.x, p.y, .3f) || !here(p)) continue;
                var o = Make(name + Random.Range(0, kinds), world, At(p.x, p.y), Random.value * 360, Random.Range(lo, hi), tilt);
                Shadows(o, ShadowCastingMode.Off);
                Small(o, share);
            }
        }
        Floor("clump_", 2, 520, 22, .6f, .7f, 1.4f, 5, .028f, p => Mathf.PerlinNoise(p.x * .3f + 50, p.y * .3f) > .46f);
        Floor("grass_", 3, 2300, 24, .4f, .7f, 1.5f, 7, .026f, p => Mathf.PerlinNoise(p.x * .23f + 11, p.y * .23f + 31) + Random.value * .3f < .62f);
        Debug.Log($"AXE {world.GetComponentsInChildren<LODGroup>().Length} trees and plants");
        Floor("dry_", 3, 110, 22, 1, .7f, 1.4f, 2, .05f, p => true);
    }
}
