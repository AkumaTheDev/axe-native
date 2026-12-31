using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Lighter versions of what grows, for farther off. Each is photographed beside the real one from nearer and nearer, as large as a phone shows
// it, and is used only from where the two differ no more than one picture does from itself moved by half a point.
public static partial class Build
{
    // points across a metre that is a metre away: 1200 lines high, a view of 52 degrees
    const float Points = 1200 / (2 * .4877f);
    static readonly float[] Away = { 3, 4.5f, 6.5f, 9, 12.5f, 17, 23, 31, 42 };

    // the lightest version by itself
    static Mesh Plain(Mesh m, string name)
    {
        if (m.lodCount < 2) return null;
        var range = m.GetLod(0, m.lodCount - 1);
        var all = new int[range.indexCount];
        using (var data = Mesh.AcquireReadOnlyMeshData(m))
        {
            int first = data[0].GetSubMesh(0).indexStart + (int)range.indexStart;
            if (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16) { var t = data[0].GetIndexData<ushort>(); for (int i = 0; i < all.Length; i++) all[i] = t[first + i]; }
            else { var t = data[0].GetIndexData<int>(); for (int i = 0; i < all.Length; i++) all[i] = t[first + i]; }
        }
        var use = all.Distinct().OrderBy(i => i).ToArray();
        var at = new Dictionary<int, int>();
        for (int i = 0; i < use.Length; i++) at[use[i]] = i;
        var v = m.vertices; var u = m.uv;
        var p = new Mesh { name = name + "_plain" };
        p.SetVertices(use.Select(i => v[i]).ToArray());
        if (u.Length == v.Length) p.SetUVs(0, use.Select(i => u[i]).ToArray());
        p.SetTriangles(all.Select(i => at[i]).ToArray(), 0);
        p.RecalculateBounds();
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
            var from = new List<float>();
            string says = "";
            float half = b.extents.magnitude * 1.05f;
            Color32[] Take(float away, int level, float turn, float moved)
            {
                foreach (var r in rs) r.forceMeshLod = (short)Mathf.Min(level, r.GetComponent<MeshFilter>().sharedMesh.lodCount - 1);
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
            float Off(Color32[] x, Color32[] y) { double s = 0; for (int i = 0; i < x.Length; i++) { int d = x[i].g - y[i].g, e = x[i].r - y[i].r; s += d * d + e * e; } return Mathf.Sqrt((float)(s / x.Length)); }
            // the real one from there, and how much it differs from itself moved by half a point
            var seen = new Dictionary<(float, float), (Color32[] real, float still)>();
            (Color32[] real, float still) Real(float away, float turn)
            {
                if (!seen.TryGetValue((away, turn), out var s)) { var real = Take(away, 0, turn, 0); seen[(away, turn)] = s = (real, Off(real, Take(away, 0, turn, .5f))); }
                return s;
            }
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
                        float d = Off(real, Take(Away[a], l, turn, 0));
                        worst = Mathf.Max(worst, d / Mathf.Max(still, .01f));
                        if (d > still) { same = false; break; }
                    }
                    if (!same) { says += $" (at {Away[a]} m {worst:0.0})"; break; }
                    good = Away[a];
                }
                if (good == 0) break;
                from.Add(good);
                says += $" {k.mesh.Sum(m => Greens.Count(m, l))} from {good} m";
            }
            k.from = from.ToArray();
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
