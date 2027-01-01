using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// What stands in rows beside and over the roads (barriers, rails, bridges): pieces three metres long, each bent along the way it follows, so that
// neighbours share one edge and no gap opens in a bend or over a crest. They are worked out beside the game and handed over one fineness at a time.
public partial class Tarmac
{
    // one piece: where it begins and ends, and which way the row runs at either end
    public struct Link { public Vector3 a, b, da, db; }

    class Shape { public Vector3[] v, n; public Vector4[] t; public Vector2[] uv; public Color32[] c; public int[] i; public int at, it; }
    Shape[] shapes;
    // (read once: a mesh hands out a copy every time it is asked)
    Shape Shaped(int k)
    {
        shapes ??= new Shape[kit.Length];
        if (shapes[k] != null) return shapes[k];
        var m = kit[k];
        return shapes[k] = new Shape { v = m.vertices, n = m.normals, t = m.tangents, uv = m.uv, c = m.colors32, i = m.triangles };
    }

    // a place of a piece as it was drawn (x along it, y up, z to the left) where the row has it
    public static Vector3 Bend(in Link l, Vector3 p, out Vector3 ahead, out Vector3 up, out Vector3 left)
    {
        float f = p.x / 3 + .5f;
        ahead = Vector3.LerpUnclamped(l.da, l.db, f).normalized;
        left = Vector3.Cross(ahead, Vector3.up).normalized;
        up = Vector3.Cross(left, ahead);
        return Vector3.LerpUnclamped(l.a, l.b, f) + up * (p.y * Big) + left * (p.z * Big);
    }

    // (a row's lists are large, and what is thrown away has to be swept up while he drives: they are used over and over. at, it: how much of them is)
    static readonly System.Collections.Concurrent.ConcurrentBag<Shape> spare = new System.Collections.Concurrent.ConcurrentBag<Shape>();
    static Shape Sized(int n, int m)
    {
        if (!spare.TryTake(out var s)) s = new Shape { v = new Vector3[0], i = new int[0] };
        if (s.v.Length < n) { int k = Mathf.NextPowerOfTwo(n); s.v = new Vector3[k]; s.n = new Vector3[k]; s.t = new Vector4[k]; s.uv = new Vector2[k]; s.c = new Color32[k]; }
        if (s.i.Length < m) s.i = new int[Mathf.NextPowerOfTwo(m)];
        s.at = n; s.it = m;
        return s;
    }

    static Shape Bent(Shape s, Link[] at, Vector3 from)
    {
        int n = s.v.Length, m = s.i.Length;
        var o = Sized(n * at.Length, m * at.Length);
        bool lean = s.t.Length == n, hue = s.c.Length == n;
        if (!lean) Array.Clear(o.t, 0, o.at);
        if (!hue) Array.Clear(o.c, 0, o.at);
        for (int k = 0; k < at.Length; k++)
        {
            int q = k * n;
            for (int j = 0; j < n; j++)
            {
                o.v[q + j] = Bend(at[k], s.v[j], out var x, out var y, out var z) - from;
                Vector3 e = s.n[j];
                o.n[q + j] = x * e.x + y * e.y + z * e.z;
                if (lean) { Vector4 t = s.t[j]; Vector3 g = x * t.x + y * t.y + z * t.z; o.t[q + j] = new Vector4(g.x, g.y, g.z, t.w); }
                if (hue) o.c[q + j] = s.c[j];
            }
            Array.Copy(s.uv, 0, o.uv, q, n);
            for (int j = 0; j < m; j++) o.i[k * m + j] = s.i[j] + q;
        }
        return o;
    }

    class Rowed { public GameObject on; public Spent own; public MeshFilter[] to; public LODGroup group; public Task<Shape>[] made; public int next = 2; }
    readonly Queue<Rowed> rows = new Queue<Rowed>();

    // what is heavy to put up comes after the road itself, a step a picture; all of it at once where somebody is set down
    readonly Queue<(GameObject on, string what, Action put)> after = new Queue<(GameObject, string, Action)>();
    bool whole;
    // (what the last step was, for the log of slow pictures)
    public string Step = "road";
    // (for the checks: every step by itself, how long it took and how often rubbish was swept in it)
    public List<(string what, double ms, int swept)> Diary;
    void Then(GameObject on, string what, Action put) { if (whole) put(); else after.Enqueue((on, what, put)); }

    // where everything goes is worked out beside the game (nothing of Unity's may be touched there), and only put up in it, one thing after another
    readonly Queue<(GameObject on, string what, Task<List<Action>> made)> soon = new Queue<(GameObject, string, Task<List<Action>>)>();
    void Soon(GameObject on, string what, Action<List<Action>> plan)
    {
        List<Action> All() { var l = new List<Action>(); plan(l); return l; }
        if (whole) foreach (var put in All()) put();
        else soon.Enqueue((on, what, Task.Run(All)));
    }

    // as much of that as a picture has room for; false when there is nothing to do yet
    const double Room = 1.5;
    bool Later()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        bool any = false;
        while (One()) { any = true; if (!whole && clock.Elapsed.TotalMilliseconds > Room) break; }
        return any;
    }
    bool One()
    {
        while (soon.Count > 0 && (whole || soon.Peek().made.IsCompleted))
        {
            var (on, what, made) = soon.Dequeue();
            foreach (var put in made.GetAwaiter().GetResult()) after.Enqueue((on, what, put));
        }
        while (after.Count > 0)
        {
            var a = after.Dequeue();
            if (!a.on) continue;
            Step = a.what;
            if (Diary == null) { a.put(); return true; }
            var c = System.Diagnostics.Stopwatch.StartNew();
            int g = GC.CollectionCount(0);
            a.put();
            Diary.Add((a.what + " " + a.put.Method.Name, c.Elapsed.TotalMilliseconds, GC.CollectionCount(0) - g));
            return true;
        }
        while (rows.Count > 0)
        {
            var r = rows.Peek();
            if (!r.on) { rows.Dequeue(); continue; }
            if (!whole && !r.made[r.next].IsCompleted) return false;
            Step = "row";
            // (the two that are seen from afar are small: both at once)
            var c_ = System.Diagnostics.Stopwatch.StartNew();
            int g_ = GC.CollectionCount(0);
            do Hand(r, r.next, r.made[r.next].GetAwaiter().GetResult()); while (--r.next > 0 && (whole || r.made[r.next].IsCompleted));
            Diary?.Add(("row " + r.on.name, c_.Elapsed.TotalMilliseconds, GC.CollectionCount(0) - g_));
            if (r.next < 0) rows.Dequeue();
            return true;
        }
        return false;
    }
    static void Hand(Rowed r, int i, Shape s)
    {
        var m = new Mesh { name = r.on.name + " row" };
        if (s.at > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(s.v, 0, s.at); m.SetNormals(s.n, 0, s.at); m.SetTangents(s.t, 0, s.at); m.SetUVs(0, s.uv, 0, s.at); m.SetColors(s.c, 0, s.at);
        m.SetTriangles(s.i, 0, s.it, 0);
        spare.Add(s);
        r.own.meshes.Add(m);
        r.to[i].sharedMesh = m;
        r.group.RecalculateBounds();
    }

    static Quaternion Turn_(Vector3 a, Vector3 b) => Quaternion.LookRotation(b - a) * Quaternion.Euler(0, -90, 0);

    // many of one kind in a row are one thing to draw; what stops somebody is as long as they are together
    void Row(Transform on, Kit what, List<Link> of, Vector3 mid, Vector3 size, float near, float far, float end, bool solid = true)
    {
        if (of.Count == 0) return;
        var at = of.ToArray();
        Vector3 from = at[0].a;
        var o = new GameObject(what.ToString(), typeof(LODGroup), typeof(Spent));
        o.transform.SetParent(on, false);
        o.transform.position = from;
        var r = new Rowed { on = o, own = o.GetComponent<Spent>(), to = new MeshFilter[3], group = o.GetComponent<LODGroup>(), made = new Task<Shape>[3] };
        var lods = new LOD[3];
        for (int i = 0; i < 3; i++)
        {
            var d = new GameObject("lod" + i, typeof(MeshFilter), typeof(MeshRenderer));
            d.transform.SetParent(o.transform, false);
            r.to[i] = d.GetComponent<MeshFilter>();
            var s = Shaped((int)what * 3 + i);
            r.made[i] = Task.Run(() => Bent(s, at, from));
            var e = d.GetComponent<MeshRenderer>();
            e.sharedMaterial = works;
            if (i == 2) e.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lods[i] = new LOD(i == 0 ? near : i == 1 ? far : end, new Renderer[] { e });
        }
        r.group.SetLODs(lods);
        rows.Enqueue(r);
        for (int k = 0; solid && k < at.Length;)
        {
            int n = k;
            while (n + 1 < at.Length && (at[n + 1].a - at[n].b).sqrMagnitude < .01f) n++;
            var c = new GameObject("solid", typeof(BoxCollider));
            c.transform.SetParent(o.transform, false);
            c.transform.SetPositionAndRotation((at[k].a + at[n].b) / 2, Turn_(at[k].a, at[n].b));
            var x = c.GetComponent<BoxCollider>();
            x.center = mid * Big; x.size = new Vector3(Vector3.Distance(at[k].a, at[n].b), size.y * Big, size.z * Big);
            k = n + 1;
        }
    }
}
