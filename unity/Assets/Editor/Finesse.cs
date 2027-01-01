using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Lighter versions of what grows, for farther off. Each is photographed beside the real one from nearer and nearer, as large as a phone shows
// it, and is used only from where the two differ hardly more than one picture does from itself moved by half a point. (Exactly so much was
// needlessly strict: whole forests then differed a tenth of that, Swift.cs, and half the plants had no lighter version at all.)
public static partial class Build
{
    // points across a metre that is a metre away: 1200 lines high, a view of 52 degrees
    const float Points = 1200 / (2 * .4877f);
    static readonly float[] Away = { 3, 4.5f, 6.5f, 9, 12.5f, 17, 23, 31, 42 };

    // one of its versions as a mesh of its own, with everything the real one has
    static Mesh Alone(Mesh m, int level)
    {
        level = Mathf.Min(level, m.lodCount - 1);
        int[] all;
        using (var data = Mesh.AcquireReadOnlyMeshData(m))
        {
            int first = data[0].GetSubMesh(0).indexStart, n = data[0].GetSubMesh(0).indexCount;
            if (m.lodCount > 1) { var range = m.GetLod(0, level); first += (int)range.indexStart; n = (int)range.indexCount; }
            all = new int[n];
            if (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16) { var d = data[0].GetIndexData<ushort>(); for (int i = 0; i < n; i++) all[i] = d[first + i]; }
            else { var d = data[0].GetIndexData<int>(); for (int i = 0; i < n; i++) all[i] = d[first + i]; }
        }
        var use = all.Distinct().OrderBy(i => i).ToArray();
        var at = new Dictionary<int, int>();
        for (int i = 0; i < use.Length; i++) at[use[i]] = i;
        T[] Of<T>(T[] from) => use.Select(i => from[i]).ToArray();
        var p = new Mesh { name = m.name + "_" + level, indexFormat = m.indexFormat };
        var v = m.vertices;
        p.vertices = Of(v);
        if (m.normals.Length == v.Length) p.normals = Of(m.normals);
        if (m.tangents.Length == v.Length) p.tangents = Of(m.tangents);
        if (m.colors.Length == v.Length) p.colors = Of(m.colors);
        for (int c = 0; c < 4; c++)
        {
            var u = new List<Vector4>();
            m.GetUVs(c, u);
            if (u.Count == v.Length) p.SetUVs(c, use.Select(i => u[i]).ToList());
        }
        p.SetTriangles(all.Select(i => at[i]).ToArray(), 0);
        p.RecalculateBounds();
        return p;
    }

    // the lightest version by itself, for the blur's small picture
    static Mesh Plain(Mesh m, string name)
    {
        if (m.lodCount < 2) return null;
        var p = Alone(m, m.lodCount - 1);
        AssetDatabase.CreateAsset(p, $"{Out}{name}_plain.asset");
        return p;
    }

    static void Finesse(IEnumerable<Greens.Kind> kinds)
    {
        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;
        var shadows = QualitySettings.shadows;
        QualitySettings.shadows = ShadowQuality.Disable;
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.42f, .45f, .40f);
        cam.cullingMask = 1 << 30;
        cam.nearClipPlane = .1f; cam.farClipPlane = 80;
        cam.allowHDR = false;
        string album = System.Environment.GetEnvironmentVariable("SHOTS") ?? "shots";
        System.IO.Directory.CreateDirectory(album);
        // what was found once is kept beside the code (finesse.txt: name, triangles, distances), and only measured again when the thing changes
        const string file = "Assets/Editor/finesse.txt";
        var known = System.IO.File.Exists(file) ? System.IO.File.ReadAllLines(file).Select(x => x.Split(' ')).Where(x => x.Length > 1).GroupBy(x => x[0]).ToDictionary(g => g.Key, g => g.Last()) : new Dictionary<string, string[]>();
        var words = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var k in kinds)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int whole = k.mesh.Sum(m => Greens.Count(m, 0)), photos = 0;
            if (known.TryGetValue(k.name, out var had) && had[1] == whole.ToString())
            {
                k.from = had.Skip(2).Select(x => float.Parse(x, words)).ToArray();
                if (k.mesh.Length == 1 && k.name.StartsWith("rock") || k.name.StartsWith("dead")) k.plain = Plain(k.mesh[0], k.name);
                continue;
            }
            var o = new GameObject("t") { layer = 30 };
            var rs = new List<MeshRenderer>();
            Bounds b = default;
            for (int i = 0; i < k.mesh.Length; i++)
            {
                var p = new GameObject("p", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 30 };
                p.transform.SetParent(o.transform, false);
                p.GetComponent<MeshFilter>().sharedMesh = k.mesh[i];
                var r = p.GetComponent<MeshRenderer>();
                r.sharedMaterial = k.mat[i];
                rs.Add(r);
                if (i == 0) b = r.bounds; else b.Encapsulate(r.bounds);
            }
            int levels = Mathf.Min(3, k.mesh.Max(m => m.lodCount) - 1);
            // each version as meshes of its own: what is photographed is then surely that one
            var versions = Enumerable.Range(0, levels + 1).Select(l => k.mesh.Select(m => Alone(m, l)).ToArray()).ToArray();
            for (int l = 0; l <= levels; l++) Need(versions[l].Sum(m => (int)m.GetIndexCount(0) / 3) == k.mesh.Sum(m => Greens.Count(m, l)), $"version {l} of {k.name} is not what it says");
            var from = new List<float>();
            string says = "";
            float half = b.extents.magnitude * 1.05f;
            Color32[] Take(float away, int level, float turn, float moved)
            {
                for (int i = 0; i < rs.Count; i++) rs[i].GetComponent<MeshFilter>().sharedMesh = versions[level][i];
                int n = Mathf.Clamp(Mathf.CeilToInt(half * 2 * Points / away), 8, 900);
                Quaternion q = Quaternion.Euler(12, turn, 0);
                cam.transform.SetPositionAndRotation(b.center - q * Vector3.forward * 40 + q * Vector3.right * (moved * away / Points), q);
                cam.orthographicSize = n * away / Points / 2; cam.aspect = 1;
                var rt = RenderTexture.GetTemporary(n, n, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 2);
                cam.targetTexture = rt;
                cam.Render(); photos++;
                RenderTexture.active = rt;
                var t = new Texture2D(n, n, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, n, n), 0, 0);
                cam.targetTexture = null; RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
                var c = t.GetPixels32();
                Object.DestroyImmediate(t);
                return c;
            }
            // how much two pictures differ where the plant is: point by point, and in squares of four by four, where a thinner or paler one shows
            var ground = (Color32)cam.backgroundColor;
            (float fine, float broad) Off(Color32[] x, Color32[] y)
            {
                int n = Mathf.RoundToInt(Mathf.Sqrt(x.Length)), on = 0, squares = 0;
                double s = 0, b4 = 0;
                bool Its(Color32 c) => Mathf.Abs(c.g - ground.g) + Mathf.Abs(c.r - ground.r) > 6;
                for (int v = 0; v < n; v += 4)
                    for (int u = 0; u < n; u += 4)
                    {
                        int d = 0, e = 0, many = 0, any = 0;
                        for (int j = v; j < Mathf.Min(n, v + 4); j++)
                            for (int i = u; i < Mathf.Min(n, u + 4); i++)
                            {
                                int q = j * n + i, dg = x[q].g - y[q].g, dr = x[q].r - y[q].r;
                                d += dg; e += dr; many++;
                                if (!Its(x[q]) && !Its(y[q])) continue;
                                any++; on++; s += dg * dg + dr * dr;
                            }
                        if (any == 0) continue;
                        squares++; b4 += (d * (double)d + e * (double)e) / (many * many);
                    }
                return (Mathf.Sqrt((float)(s / Mathf.Max(1, on))), Mathf.Sqrt((float)(b4 / Mathf.Max(1, squares))));
            }
            // the real one from there, and how much it differs from itself moved by half a point
            var seen = new Dictionary<(float, float), (Color32[] real, (float fine, float broad) still)>();
            (Color32[] real, (float fine, float broad) still) Real(float away, float turn)
            {
                if (!seen.TryGetValue((away, turn), out var s)) { var real = Take(away, 0, turn, 0); seen[(away, turn)] = s = (real, Off(real, Take(away, 0, turn, .5f))); }
                return s;
            }
            float most = 0;
            for (int l = 1; l <= levels; l++)
            {
                float good = 0;
                for (int a = Away.Length - 1; a >= 0; a--)
                {
                    if (from.Count > 0 && Away[a] < from[from.Count - 1]) break;
                    if (Away[a] > k.far * 1.4f) continue;
                    bool same = true;
                    float worst = 0;
                    foreach (float turn in new[] { 20f, 140f, 260f })
                    {
                        var (real, still) = Real(Away[a], turn);
                        var d = Off(real, Take(Away[a], l, turn, 0));
                        most = Mathf.Max(most, d.fine);
                        // (two of 255 steps is less than any eye or screen shows)
                        worst = Mathf.Max(worst, d.fine / Mathf.Max(still.fine, .01f) / 1.6f, d.broad / Mathf.Max(still.broad, 2) / 1.25f);
                        if (worst > 1) { same = false; break; }
                    }
                    if (!same) { says += $" (at {Away[a]} m {worst:0.0})"; break; }
                    good = Away[a];
                }
                if (good == 0) break;
                from.Add(good);
                says += $" {k.mesh.Sum(m => Greens.Count(m, l))} from {good} m";
            }
            k.from = from.ToArray();
            // a comparison that never sees a difference compares nothing
            Need(levels < 1 || most > .5f && Real(Away[2], 20).still.fine > .5f, $"the versions of {k.name} all look exactly the same: the comparison does not work");
            // to look at: the real one and each version side by side, from where it is first used
            if (k.name is "grass_1" or "clump_0" or "fern_02_1" or "fir_a" or "rock_moss_set_01_0" or "shroom_1" or "weed_a_near" or "tree0_far")
                for (int l = 1; l <= from.Count; l++)
                {
                    Color32[] x = Take(from[l - 1], 0, 20, 0), y = Take(from[l - 1], l, 20, 0);
                    int n = Mathf.RoundToInt(Mathf.Sqrt(x.Length));
                    var t = new Texture2D(n * 2, n, TextureFormat.RGB24, false);
                    t.SetPixels32(0, 0, n, n, x); t.SetPixels32(n, 0, n, n, y);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(album, $"92-{k.name}-{l}-from-{from[l - 1]}m.png"), t.EncodeToPNG());
                    Object.DestroyImmediate(t);
                }
            foreach (var v in versions) foreach (var m in v) Object.DestroyImmediate(m);
            if (k.mesh.Length == 1 && k.name.StartsWith("rock") || k.name.StartsWith("dead")) k.plain = Plain(k.mesh[0], k.name);
            Debug.Log($"AXE finesse {k.name}: {k.mesh.Sum(m => Greens.Count(m, 0))} triangles,{(says == "" ? " always" : says)}; {photos} photos in {clock.Elapsed.TotalSeconds:0.0} s");
            Debug.Log($"AXE FINESSE {k.name} {whole}{string.Concat(k.from.Select(x => " " + x.ToString(words)))}");
            Object.DestroyImmediate(o);
        }
        Object.DestroyImmediate(cam.gameObject);
        RenderSettings.fog = fog;
        QualitySettings.shadows = shadows;
    }
}
