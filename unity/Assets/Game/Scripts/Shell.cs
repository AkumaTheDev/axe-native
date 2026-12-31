using System.Collections.Generic;
using UnityEngine;

// The room somebody's body takes up, for the camera: a box round what each bone carries of the skin, as it stands in this very picture.
// Made from the skin itself, so new clothes or a new animal need nothing measured by hand.
public class Shell
{
    // to: from the world into the box; half: how far it reaches there, with the room the lens needs
    public struct Cube { public Matrix4x4 to; public Vector3 half; public Shell of; public bool thick; }
    struct Box { public int bone; public Matrix4x4 to; public Vector3 half; }
    static readonly Dictionary<Mesh, Box[]> known = new Dictionary<Mesh, Box[]>();
    static readonly Dictionary<Component, Shell> all = new Dictionary<Component, Shell>();

    readonly Component of;
    readonly SkinnedMeshRenderer[] skins;
    readonly Transform[][] bones;
    readonly BoxCollider[] plain;
    readonly Renderer[] drawn;
    public bool Hidden { get; private set; }

    // but: what he only holds. root: under which everything of his is drawn
    public static Shell Of(Component of, Transform skin, Transform but = null)
    {
        if (all.TryGetValue(of, out var s) && s.of) return s;
        return all[of] = new Shell(of, skin, but);
    }
    Shell(Component of, Transform skin, Transform but)
    {
        this.of = of;
        var l = new List<SkinnedMeshRenderer>();
        foreach (var k in skin.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (k.transform != but && k.name != "Paint") l.Add(k);
        skins = l.ToArray();
        bones = System.Array.ConvertAll(skins, k => k.bones);
        plain = of is Car c ? Boxes(c) : new BoxCollider[0];
        drawn = of.GetComponentsInChildren<Renderer>(true);
    }
    static BoxCollider[] Boxes(Car c)
    {
        var l = new List<BoxCollider>(c.hull);
        foreach (var leaf in c.leaves) if (leaf.box) l.Add(leaf.box);
        return l.ToArray();
    }

    // where all of it is now, with this much room round it
    public void Add(List<Cube> into, float room)
    {
        for (int i = 0; i < skins.Length; i++)
        {
            var s = skins[i];
            if (!s || !s.enabled || !s.sharedMesh || !s.gameObject.activeInHierarchy) continue;
            foreach (var b in For(s.sharedMesh))
            {
                var t = bones[i][b.bone];
                if (t) Put(into, b.to * t.worldToLocalMatrix, b.half, room);
            }
        }
        foreach (var c in plain)
            if (c && c.gameObject.activeInHierarchy) Put(into, Matrix4x4.Translate(-c.center) * c.transform.worldToLocalMatrix, c.size / 2, room);
    }
    void Put(List<Cube> into, Matrix4x4 to, Vector3 half, float room)
    {
        // how long a metre is in each of its own ways
        Vector3 metre = new Vector3(((Vector3)to.GetRow(0)).magnitude, ((Vector3)to.GetRow(1)).magnitude, ((Vector3)to.GetRow(2)).magnitude);
        var wide = new Vector3(half.x / metre.x, half.y / metre.y, half.z / metre.z);
        float least = Mathf.Min(wide.x, Mathf.Min(wide.y, wide.z)), most = Mathf.Max(wide.x, Mathf.Max(wide.y, wide.z));
        into.Add(new Cube { to = to, half = half + metre * room, of = this, thick = least > .05f && most > .11f });
    }

    // for how much of a line it is in the box
    public static bool Cut(in Cube c, Vector3 from, Vector3 way, out float a, out float b)
    {
        Vector3 o = c.to.MultiplyPoint3x4(from), d = c.to.MultiplyVector(way);
        a = -1e9f; b = 1e9f;
        for (int k = 0; k < 3; k++)
        {
            if (Mathf.Abs(d[k]) < 1e-7f) { if (Mathf.Abs(o[k]) > c.half[k]) return false; continue; }
            float u = (-c.half[k] - o[k]) / d[k], v = (c.half[k] - o[k]) / d[k];
            if (u > v) (u, v) = (v, u);
            a = Mathf.Max(a, u); b = Mathf.Min(b, v);
        }
        return b > a && b > 0;
    }

    // gone from the picture altogether, and back
    public void Hide(bool on)
    {
        if (on == Hidden) return;
        Hidden = on;
        foreach (var r in drawn) if (r) r.forceRenderingOff = on;
        foreach (var s in skins) if (s) { var p = s.transform.Find("Paint"); if (p) p.GetComponent<Renderer>().forceRenderingOff = on; }
    }

    // ---- the boxes of a skin: for each bone the way round that makes its box smallest
    static Quaternion[] ways;
    static Box[] For(Mesh m)
    {
        if (known.TryGetValue(m, out var have)) return have;
        if (ways == null)
        {
            var l = new List<Quaternion>();
            for (int x = 0; x < 4; x++) for (int y = 0; y < 4; y++) for (int z = 0; z < 4; z++) l.Add(Quaternion.Euler(x * 22.5f, y * 22.5f, z * 22.5f));
            ways = l.ToArray();
        }
        Vector3[] v = m.vertices;
        BoneWeight[] w = m.boneWeights;
        Matrix4x4[] bind = m.bindposes;
        var on = new List<Vector3>[bind.Length];
        for (int i = 0; i < w.Length; i++)
        {
            void Give(int b, float k) { if (k >= .25f) (on[b] ??= new List<Vector3>()).Add(bind[b].MultiplyPoint3x4(v[i])); }
            Give(w[i].boneIndex0, w[i].weight0); Give(w[i].boneIndex1, w[i].weight1); Give(w[i].boneIndex2, w[i].weight2); Give(w[i].boneIndex3, w[i].weight3);
        }
        var boxes = new List<Box>();
        for (int b = 0; b < on.Length; b++)
        {
            if (on[b] == null) continue;
            float best = float.MaxValue;
            Box box = default;
            // which way round is found out on some of the points; the box is then made round them all
            int step = Mathf.Max(1, on[b].Count / 160);
            foreach (var q in ways)
            {
                Span(on[b], q, step, out var lo, out var hi);
                Vector3 d = hi - lo;
                float size = d.x * d.y + d.y * d.z + d.z * d.x;
                if (size >= best) continue;
                best = size;
                box.to = Matrix4x4.Rotate(q);
            }
            Span(on[b], box.to.rotation, 1, out var low, out var high);
            box.bone = b;
            box.half = (high - low) / 2;
            box.to = Matrix4x4.Translate(-(high + low) / 2) * box.to;
            boxes.Add(box);
        }
        return known[m] = boxes.ToArray();
    }
    static void Span(List<Vector3> p, Quaternion q, int step, out Vector3 lo, out Vector3 hi)
    {
        lo = Vector3.one * 1e9f; hi = -lo;
        for (int i = 0; i < p.Count; i += step) { Vector3 at = q * p[i]; lo = Vector3.Min(lo, at); hi = Vector3.Max(hi, at); }
    }
}
