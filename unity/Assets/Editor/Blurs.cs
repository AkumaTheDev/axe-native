using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

// What rushes by while he rides is drawn out and what goes along stays sharp; and a tree is the same tree near, further off and far away.
public static partial class Build
{
    static void Rushes()
    {
        Weapon(false);
        cat = who.tiger;
        cat.Setup();
        var (lane, yaw) = Lane(33, 1.6f);
        Set(lane, yaw, new Vector3(-1.5f, 0, .3f), 60);
        Climb();
        face = yaw;
        Go(95, 1);
        Quaternion q = Quaternion.Euler(9, cat.Yaw, 0);
        eye.fieldOfView = 60;
        eye.transform.SetPositionAndRotation(cat.At + Vector3.up * 2.05f - q * Vector3.forward * 5.7f, q);
        const int w = 1600, h = 720;
        Color32[] Take(string name, float much, Vector3 speed, Vector3 spin)
        {
            var t = Frozen(() => { Rush.Goes(him, cat); (Rush.Amount, Rush.Velocity, Rush.Spin) = (much, speed, spin); return Photo(w, h); });
            Rush.Amount = 0;
            if (name != null) File.WriteAllBytes(Path.Combine(shots, name + ".jpg"), t.EncodeToJPG(92));
            var c = t.GetPixels32();
            UnityEngine.Object.DestroyImmediate(t);
            return c;
        }
        float Off(Color32[] a, Color32[] b, float x0, float x1, float y0, float y1)
        {
            double sum = 0; int n = 0;
            for (int y = (int)(y0 * h); y < y1 * h; y++)
                for (int x = (int)(x0 * w); x < x1 * w; x++, n++) { var p = a[y * w + x]; var o = b[y * w + x]; sum += Mathf.Abs(p.r - o.r) + Mathf.Abs(p.g - o.g) + Mathf.Abs(p.b - o.b); }
            return (float)(sum / Mathf.Max(1, n) / 3);
        }
        Need(cat.Speed > Tiger.Gallop - .6f, $"the tiger is not at a gallop for the picture ({cat.Speed:0.0})");
        var sharp = Take("17-rush-off", 0, cat.Going, Vector3.zero);
        var still = Take(null, 1, Vector3.zero, Vector3.zero);
        var fast = Take("17-rush-on", 1, cat.Going, Vector3.zero);
        Take("17-rush-turning", 1, cat.Going, Vector3.up * 90);
        float same = Off(sharp, still, 0, 1, 0, 1);
        // the places on him and on the tiger
        float worst = 0;
        string where = "";
        foreach (var (name, at) in new[] { ("his head", Ik.Find(him.model, "head").position + Vector3.up * .15f), ("his back", Ik.Find(him.model, "chest").position), ("its rump", cat.At + Quaternion.Euler(0, cat.Yaw, 0) * new Vector3(0, 1.15f, -.6f)) })
        {
            Vector3 v = eye.WorldToViewportPoint(at);
            // (the camera is as wide as the screen; the picture as wide as its own)
            float x = .5f + (v.x - .5f) * eye.aspect / ((float)w / h), d = Off(sharp, fast, x - .012f, x + .012f, v.y - .02f, v.y + .02f);
            if (d > worst) { worst = d; where = name; }
        }
        float low = (Off(sharp, fast, 0, .25f, 0, .3f) + Off(sharp, fast, .75f, 1, 0, .3f)) / 2, all = Off(sharp, fast, 0, 1, 0, 1), sky = Off(sharp, fast, .4f, .6f, .9f, 1);
        Debug.Log($"AXE rush: standing {same:0.00}, on him and the tiger {worst:0.0} at most ({where}), the near ground {low:0.0}, everything {all:0.0}, above {sky:0.0} of 255");
        Need(same < .4f, $"the picture is blurred though nothing moves ({same:0.00})");
        Need(worst < 2.5f, $"{where} is blurred ({worst:0.0})");
        Need(low > 3, $"the ground does not rush by ({low:0.0})");
        // right past a trunk, the forest behind it: the place where a filter that does not know what is in front tears the picture
        var by = UnityEngine.Object.FindObjectsByType<ChopTree>(FindObjectsSortMode.None).Where(t => t.Stands && t.thick > .24f).OrderBy(t => (t.transform.position - cat.At).sqrMagnitude).First().transform;
        Vector3 ahead = Quaternion.Euler(0, cat.Yaw, 0) * Vector3.forward, beside = Quaternion.Euler(0, cat.Yaw, 0) * Vector3.right;
        for (int i = 0; i < 2; i++)
        {
            eye.transform.position = by.position - ahead * (i == 0 ? 2.6f : 5) - beside * (i == 0 ? 1.1f : 1.6f) + Vector3.up * 2;
            Take($"17-rush-tree-{i}-off", 0, cat.Going, Vector3.zero);
            Take($"17-rush-tree-{i}", 1, cat.Going, Vector3.zero);
        }
        Go(60);
        Alight();
        Same();
        Need(EditorGraphicsSettings.GetTierSettings(BuildTargetGroup.Android, UnityEngine.Rendering.GraphicsTier.Tier3).cascadedShadowMaps, "the phone's shadows are coarse");
    }

    // is a building behind it, as the camera sees it from far away: its bright walls would be measured along with the boughs
    static bool Before(Vector3 tree)
    {
        for (int d = 0; d <= 60; d += 10) { plots.Clear(); Land.Near(tree.x - d * .57f, tree.z + d * .82f, 10, plots); if (plots.Count > 0) return true; }
        return false;
    }

    // one tree in the same view, as it is near, in between, further off, and as the picture of itself
    static void Same()
    {
        var tree = UnityEngine.Object.FindObjectsByType<ChopTree>(FindObjectsSortMode.None).Where(t => t.Stands).OrderBy(t => Before(t.transform.position)).ThenBy(t => (t.transform.position - him.transform.position).sqrMagnitude).Skip(2).First();
        Vector3 at = tree.transform.position, from = at + new Vector3(9, 6, -13);
        bool fog = RenderSettings.fog;
        float bias = QualitySettings.lodBias;
        RenderSettings.fog = false;
        var others = UnityEngine.Object.FindObjectsByType<ChopTree>(FindObjectsSortMode.None).Where(t => t != tree).Select(t => t.gameObject).ToArray();
        foreach (var o in others) o.SetActive(false);
        Color32[] Take(string name)
        {
            eye.fieldOfView = 52; eye.transform.position = from; eye.transform.LookAt(at + Vector3.up * 6.5f);
            var t = Photo(500, 700);
            File.WriteAllBytes(Path.Combine(shots, name + ".jpg"), t.EncodeToJPG(92));
            var c = t.GetPixels32();
            UnityEngine.Object.DestroyImmediate(t);
            return c;
        }
        QualitySettings.lodBias = 100; var a = Take("16-tree-near");
        QualitySettings.lodBias = .02f; var b = Take("16-tree-further");
        QualitySettings.lodBias = bias; Take("16-tree-between");
        // far away: which of the pictures the world would show for it
        int kind = Enumerable.Range(0, 4).First(k => tree.name.StartsWith("tree" + k)), way = Mathf.RoundToInt(tree.transform.eulerAngles.y / 90) % 4;
        Need(Mathf.Abs(Mathf.DeltaAngle(tree.transform.eulerAngles.y, way * 90)) < .5f, "a tree stands in a way that has no picture");
        var g = World.Main.greens;
        var p = new GameObject("p", typeof(MeshFilter), typeof(MeshRenderer));
        p.transform.position = at; p.transform.localScale = tree.transform.localScale;
        p.GetComponent<MeshFilter>().sharedMesh = g.kinds[g.picture + kind * 4 + way].mesh[0];
        p.GetComponent<MeshRenderer>().sharedMaterial = g.kinds[g.picture].mat[0];
        tree.gameObject.SetActive(false);
        Take("16-tree-far");
        p.SetActive(false);
        var none = Take("16-tree-none");
        // where the one takes over from the other, as large as a glass would show it, with the mist: out there no shadows are drawn any more
        RenderSettings.fog = fog;
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.lodBias = .02f;
        Color32[] Out(string name)
        {
            eye.transform.position = at + new Vector3(31, 19, -45); eye.transform.LookAt(at + Vector3.up * 6.5f); eye.fieldOfView = 17;
            var t = Photo(500, 700);
            File.WriteAllBytes(Path.Combine(shots, name + ".jpg"), t.EncodeToJPG(92));
            var c = t.GetPixels32();
            UnityEngine.Object.DestroyImmediate(t);
            return c;
        }
        var empty = Out("16-out-none");
        tree.gameObject.SetActive(true);
        var real = Out("16-out-tree");
        tree.gameObject.SetActive(false);
        p.SetActive(true);
        var flat = Out("16-out-picture");
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.lodBias = bias;
        UnityEngine.Object.DestroyImmediate(p);
        tree.gameObject.SetActive(true);
        // how much of it is in both, how light the one is to the other, and how far apart they are, as a share of how much the tree stands out
        (float share, float light, float apart) Like(Color32[] x, Color32[] y, Color32[] no, int least)
        {
            int two = 0, one = 0, own = 0;
            long lx = 0, ly = 0, gap = 0, stands = 0;
            int Gap(Color32 u, Color32 v) => Mathf.Abs(u.r - v.r) + Mathf.Abs(u.g - v.g) + Mathf.Abs(u.b - v.b);
            bool On(Color32 u, Color32 v) => Gap(u, v) > least;
            for (int i = 0; i < x.Length; i++) { bool g1 = On(x[i], no[i]), g2 = On(y[i], no[i]); if (g1) { own++; stands += Gap(x[i], no[i]); } if (g1 || g2) { one++; gap += Gap(x[i], y[i]); } if (g1 && g2) { two++; lx += x[i].r + x[i].g + x[i].b; ly += y[i].r + y[i].g + y[i].b; } }
            return (two / (float)Mathf.Max(1, one), ly / (float)Mathf.Max(1, lx), gap / (float)Mathf.Max(1, one) / Mathf.Max(1, stands / (float)Mathf.Max(1, own)));
        }
        foreach (var o in others) o.SetActive(true);
        var (same, tone, _) = Like(a, b, none, 40);
        // (in the mist out there it stands out much less)
        var (away, dim, apart) = Like(real, flat, empty, 12);
        Debug.Log($"AXE tree {tree.name}: near and further off {same * 100:0} % the same, light {tone:0.00}; it and its picture {away * 100:0} %, light {dim:0.00}, {apart * 100:0} % apart of what it stands out by");
        Need(same > .72f, $"a tree changes its shape when he comes near (only {same * 100:0} % stay)");
        // (measured: 46 to 49 % for all four trees and before any background; in plain colour it went from 5 to 11 with what stood behind)
        Need(away > .5f && dim > .96f && dim < 1.04f && apart < .55f, $"a tree far away is not like its picture ({away * 100:0} %, light {dim:0.00}, {apart * 100:0} % apart)");
    }
}
