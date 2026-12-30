using System.Collections.Generic;
using UnityEngine;

// Paint on what is alive: people and the tiger. A ball is stopped by the skin as it is drawn at that moment, not by a rough shape round it,
// and the blot is made of that very skin: the same triangles with the same bones, so it bends and runs with whoever wears it.
public static class Flesh
{
    // a skin's own points, once for all who have the same one
    class Hide { public Vector3[] v, n; public int[] f; public BoneWeight[] w; }
    class Coat { public SkinnedMeshRenderer skin, paint; public Mesh mesh, now; public int frame = -1; public Vector3[] at; public Bounds box; public readonly List<int> first = new List<int>();
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector4> t = new List<Vector4>(); public readonly List<Vector2> uv = new List<Vector2>(), own = new List<Vector2>(); public readonly List<BoneWeight> w = new List<BoneWeight>(); public readonly List<int> f = new List<int>(), many = new List<int>(); }
    static readonly Dictionary<Mesh, Hide> hides = new Dictionary<Mesh, Hide>();
    static readonly Dictionary<SkinnedMeshRenderer, Coat> coats = new Dictionary<SkinnedMeshRenderer, Coat>();
    const int Most = 26;
    public struct Met { public SkinnedMeshRenderer skin; public Person who; public int face; public float far; public Vector3 at, normal; }

    static Hide Of(Mesh m)
    {
        if (hides.TryGetValue(m, out var h)) return h;
        return hides[m] = new Hide { v = m.vertices, n = m.normals, f = m.triangles, w = m.boneWeights };
    }
    static Coat Of(SkinnedMeshRenderer s)
    {
        if (coats.TryGetValue(s, out var c)) return c;
        return coats[s] = new Coat { skin = s };
    }
    // where every point of it is right now
    static void Now(Coat c)
    {
        if (c.frame == Time.frameCount && Application.isPlaying) return;
        c.frame = Time.frameCount;
        if (!c.now) c.now = new Mesh { name = "pose" };
        c.skin.BakeMesh(c.now, true);
        var v = c.now.vertices;
        // (baked without its own scale, so only its place and turn are left)
        var to = Matrix4x4.TRS(c.skin.transform.position, c.skin.transform.rotation, Vector3.one);
        var lo = Vector3.one * 1e9f; var hi = -lo;
        for (int i = 0; i < v.Length; i++) { v[i] = to.MultiplyPoint3x4(v[i]); lo = Vector3.Min(lo, v[i]); hi = Vector3.Max(hi, v[i]); }
        c.at = v;
        c.box = new Bounds((lo + hi) / 2, hi - lo);
    }

    // who can be painted, with room round them for the whole reach of their limbs
    static IEnumerable<(SkinnedMeshRenderer skin, Person who, Vector3 mid, float round)> Everyone()
    {
        foreach (var p in Person.all) if (p && p.Ready && p.skin.enabled && p.Dissolved < .3f) yield return (p.skin, p, p.Middle, 1.5f);
        var t = Player.Main ? Player.Main.tiger : null;
        if (t && t.skin && t.skin.enabled) yield return (t.skin, null, t.At + Vector3.up * 1.1f, 2.9f);
    }

    public static bool Ray(Vector3 from, Vector3 way, float far, out Met best)
    {
        best = default;
        bool any = false;
        foreach (var (skin, who, mid, round) in Everyone())
        {
            Vector3 to = mid - from;
            float along = Mathf.Clamp(Vector3.Dot(to, way), 0, far);
            if ((to - way * along).sqrMagnitude > round * round) continue;
            var c = Of(skin);
            Now(c);
            if (!c.box.IntersectRay(new Ray(from, way), out float near) || near > far) continue;
            var f = Of(skin.sharedMesh).f;
            var v = c.at;
            for (int i = 0; i < f.Length; i += 3)
            {
                Vector3 a = v[f[i]], e1 = v[f[i + 1]] - a, e2 = v[f[i + 2]] - a, p = Vector3.Cross(way, e2);
                float det = Vector3.Dot(e1, p);
                // only what faces the shot
                if (det < 1e-9f) continue;
                Vector3 s = from - a;
                float u = Vector3.Dot(s, p);
                if (u < 0 || u > det) continue;
                Vector3 q = Vector3.Cross(s, e1);
                float w = Vector3.Dot(way, q);
                if (w < 0 || u + w > det) continue;
                float t = Vector3.Dot(e2, q) / det;
                if (t < 0 || t > far) continue;
                far = t;
                any = true;
                best = new Met { skin = skin, who = who, face = i, far = t, at = from + way * t, normal = Vector3.Cross(e1, e2).normalized };
            }
        }
        return any;
    }

    // u: the way the streak runs, w: across it; half: half the sheet's edge (m); cell: which of the pictures
    public static void Blot(Met m, Vector3 mid, Vector3 u, Vector3 w, float half, Vector2 cell, Material wet)
    {
        var c = Of(m.skin);
        var h = Of(m.skin.sharedMesh);
        Now(c);
        if (!c.paint)
        {
            var o = new GameObject("Paint", typeof(SkinnedMeshRenderer)) { layer = 2 };
            o.transform.SetParent(m.skin.transform, false);
            c.paint = o.GetComponent<SkinnedMeshRenderer>();
            c.mesh = new Mesh { name = "paint" };
            c.paint.bones = m.skin.bones; c.paint.rootBone = m.skin.rootBone;
            c.paint.quality = SkinQuality.Bone4;
            c.paint.updateWhenOffscreen = true;
            c.paint.sharedMaterial = wet;
            c.paint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // the oldest makes room
        if (c.many.Count >= Most) Shed(c);
        Vector3 n = Vector3.Cross(u, w).normalized;
        if (Vector3.Dot(n, m.normal) < 0) n = -n;
        // how long a metre is in the skin's own measure
        float own = 0, real = 0;
        for (int k = 0; k < 3; k++) { int a = h.f[m.face + k], b = h.f[m.face + (k + 1) % 3]; own += (h.v[a] - h.v[b]).magnitude; real += (c.at[a] - c.at[b]).magnitude; }
        float lift = .0035f * own / Mathf.Max(real, 1e-6f);
        var have = new Dictionary<int, int>();
        int start = c.v.Count, faces = c.f.Count;
        int Put(int i)
        {
            if (have.TryGetValue(i, out int k)) return k;
            Vector3 d = c.at[i] - mid;
            var q = new Vector2(Vector3.Dot(d, u) / (2 * half) + .5f, Vector3.Dot(d, w) / (2 * half) + .5f);
            c.v.Add(h.v[i] + h.n[i].normalized * lift); c.n.Add(h.n[i]); c.t.Add(default); c.w.Add(h.w[i]);
            c.own.Add(q); c.uv.Add(cell + new Vector2(q.x * .25f, q.y * .5f));
            return have[i] = c.v.Count - 1;
        }
        float reach = half * 1.5f;
        for (int i = 0; i < h.f.Length; i += 3)
        {
            int a = h.f[i], b = h.f[i + 1], d = h.f[i + 2];
            Vector3 p = c.at[a] - mid, q = c.at[b] - mid, r = c.at[d] - mid;
            if (p.sqrMagnitude > reach * reach && q.sqrMagnitude > reach * reach && r.sqrMagnitude > reach * reach) continue;
            float x0 = Mathf.Min(Vector3.Dot(p, u), Mathf.Min(Vector3.Dot(q, u), Vector3.Dot(r, u))), x1 = Mathf.Max(Vector3.Dot(p, u), Mathf.Max(Vector3.Dot(q, u), Vector3.Dot(r, u)));
            float y0 = Mathf.Min(Vector3.Dot(p, w), Mathf.Min(Vector3.Dot(q, w), Vector3.Dot(r, w))), y1 = Mathf.Max(Vector3.Dot(p, w), Mathf.Max(Vector3.Dot(q, w), Vector3.Dot(r, w)));
            if (x0 > half || x1 < -half || y0 > half || y1 < -half) continue;
            // what is turned away, or lies far behind, like the other arm, stays clean
            if (Vector3.Dot(Vector3.Cross(q - p, r - p).normalized, n) < .12f || Mathf.Abs(Vector3.Dot(p + q + r, n)) > 3 * half * 1.3f) continue;
            c.f.Add(Put(a)); c.f.Add(Put(b)); c.f.Add(Put(d));
        }
        // which way the picture lies on the skin, for the shine of the paint
        for (int i = faces; i < c.f.Count; i += 3)
        {
            int a = c.f[i], b = c.f[i + 1], d = c.f[i + 2];
            Vector3 e1 = c.v[b] - c.v[a], e2 = c.v[d] - c.v[a];
            Vector2 s = c.own[b] - c.own[a], t = c.own[d] - c.own[a];
            float det = s.x * t.y - t.x * s.y;
            if (Mathf.Abs(det) < 1e-9f) continue;
            Vector4 way = (e1 * t.y - e2 * s.y) / det;
            for (int k = 0; k < 3; k++) c.t[c.f[i + k]] += way;
        }
        for (int i = start; i < c.v.Count; i++) { Vector3 t = Vector3.ProjectOnPlane(c.t[i], c.n[i]).normalized; c.t[i] = new Vector4(t.x, t.y, t.z, -1); }
        c.many.Add(c.v.Count - start);
        c.first.Add(c.f.Count - faces);
        Give(c);
    }
    static void Shed(Coat c)
    {
        int v = c.many[0], f = c.first[0];
        c.many.RemoveAt(0); c.first.RemoveAt(0);
        c.v.RemoveRange(0, v); c.n.RemoveRange(0, v); c.t.RemoveRange(0, v); c.w.RemoveRange(0, v); c.uv.RemoveRange(0, v); c.own.RemoveRange(0, v);
        c.f.RemoveRange(0, f);
        for (int i = 0; i < c.f.Count; i++) c.f[i] -= v;
    }
    static void Give(Coat c)
    {
        var m = c.mesh;
        m.Clear();
        if (c.v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(c.v); m.SetNormals(c.n); m.SetTangents(c.t); m.SetUVs(0, c.uv); m.SetUVs(1, c.own);
        m.boneWeights = c.w.ToArray();
        m.bindposes = c.skin.sharedMesh.bindposes;
        m.SetTriangles(c.f, 0);
        m.RecalculateBounds();
        c.paint.sharedMesh = m;
        c.paint.localBounds = c.skin.localBounds;
    }
    // fresh clothes: he comes back another day
    public static void Wash(SkinnedMeshRenderer s)
    {
        if (!coats.TryGetValue(s, out var c) || !c.paint) return;
        c.v.Clear(); c.n.Clear(); c.t.Clear(); c.w.Clear(); c.uv.Clear(); c.own.Clear(); c.f.Clear(); c.many.Clear(); c.first.Clear();
        c.mesh.Clear();
    }
    public static void Hide_(SkinnedMeshRenderer s, bool on) { if (coats.TryGetValue(s, out var c) && c.paint) c.paint.enabled = !on; }
    public static void Forget(SkinnedMeshRenderer s) { if (!coats.TryGetValue(s, out var c)) return; coats.Remove(s); Glass.Kill(c.mesh); Glass.Kill(c.now); }
    // for checks: how many blots are on it, and how far (mm) the paint is at most from the skin as it stands now
    public static int Blots(SkinnedMeshRenderer s) => coats.TryGetValue(s, out var c) ? c.many.Count : 0;
    public static float Loose(SkinnedMeshRenderer s)
    {
        if (!coats.TryGetValue(s, out var c) || !c.paint) return 99;
        c.frame = -1;
        Now(c);
        var m = new Mesh();
        c.paint.BakeMesh(m, true);
        var to = Matrix4x4.TRS(c.paint.transform.position, c.paint.transform.rotation, Vector3.one);
        float worst = 0;
        foreach (var p in m.vertices)
        {
            Vector3 q = to.MultiplyPoint3x4(p);
            float least = 99;
            foreach (var a in c.at) least = Mathf.Min(least, (a - q).sqrMagnitude);
            worst = Mathf.Max(worst, least);
        }
        Glass.Kill(m);
        return Mathf.Sqrt(worst) * 1000;
    }
}
