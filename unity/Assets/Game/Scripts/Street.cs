using System.Collections.Generic;
using UnityEngine;

// What stands beside a London road, after the Traffic Signs Manual and TfL's Streetscape Guidance: street lights by turns on either side (slim
// grey columns eight metres high, half a metre behind the kerb), black bollards three metres apart along the pavement by the shop, and here and
// there a yellow speed camera with its sign before it and its white marks on the road. By day the lamps are off.
public partial class Tarmac
{
    public const float Lamps = 32, Bollards = 3;
    // the colours on the sheet of signs
    enum Tint { Yellow, Black, White, Dark, Lamp, Steel }
    static Vector2 Of(Tint c) => new Vector2(((int)c % 4 + .5f) / 16, .25f - ((int)c / 4 + .5f) / 16);
    static Mesh lamp, bollard, camera_;

    // a mesh put together of turned things and boxes
    class Work
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> t = new List<int>();
        void Tri(int a, int b, int c)
        {
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a] + n[b] + n[c]) < 0) (b, c) = (c, b);
            t.Add(a); t.Add(b); t.Add(c);
        }
        // round about an upright line: how far out at which height
        public void Turn(Vector3 at, int sides, Tint c, params (float r, float y)[] by)
        {
            for (int k = 0; k + 1 < by.Length; k++)
            {
                Vector2 way = new Vector2(by[k + 1].y - by[k].y, by[k].r - by[k + 1].r).normalized;
                int first = v.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * 2 * Mathf.PI / sides;
                    Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    for (int e = 0; e < 2; e++) { v.Add(at + d * by[k + e].r + Vector3.up * by[k + e].y); n.Add(d * way.x + Vector3.up * way.y); uv.Add(Of(c)); }
                }
                for (int i = 0; i < sides; i++)
                {
                    int q = first + i * 2;
                    if (by[k].r > 0) Tri(q, q + 2, q + 1);
                    if (by[k + 1].r > 0) Tri(q + 1, q + 2, q + 3);
                }
            }
        }
        // a box that may be narrower at its far end (+z) ; face: this picture of the sheet on its far end
        public void Box(Vector3 mid, Vector3 size, Tint c, float taper = 1, int face = -1, float lift = 0)
        {
            Vector3 P(int x, int y, int z) => mid + new Vector3(x * size.x / 2 * (z > 0 ? taper : 1), y * size.y / 2 * (z > 0 ? taper : 1) + (z > 0 ? lift : 0), z * size.z / 2);
            void Side(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 out_, bool pic)
            {
                int q = v.Count;
                foreach (var p in new[] { a, b, d, e }) { v.Add(p); n.Add(out_); }
                Vector2 o = new Vector2(face % 4, 3 - face / 4) * .25f;
                for (int i = 0; i < 4; i++) uv.Add(pic ? o + new Vector2(i % 2 == 0 ? .246f : .004f, i < 2 ? .004f : .246f) : Of(c));
                Tri(q, q + 1, q + 2); Tri(q + 2, q + 1, q + 3);
            }
            Side(P(-1, -1, 1), P(1, -1, 1), P(-1, 1, 1), P(1, 1, 1), Vector3.forward, face >= 0);
            Side(P(-1, -1, -1), P(1, -1, -1), P(-1, 1, -1), P(1, 1, -1), Vector3.back, false);
            Side(P(-1, 1, -1), P(1, 1, -1), P(-1, 1, 1), P(1, 1, 1), Vector3.up, false);
            Side(P(-1, -1, -1), P(1, -1, -1), P(-1, -1, 1), P(1, -1, 1), Vector3.down, false);
            Side(P(1, -1, -1), P(1, 1, -1), P(1, -1, 1), P(1, 1, 1), Vector3.right, false);
            Side(P(-1, -1, -1), P(-1, 1, -1), P(-1, -1, 1), P(-1, 1, 1), Vector3.left, false);
        }
        public Mesh Done(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    // (all face +z: the lamp over the road, the camera after the cars that have passed it)
    static Mesh Lamp()
    {
        var w = new Work();
        // its thick foot with the little door, the column that thins, the arm, the flat lantern with its glass below
        w.Turn(Vector3.zero, 12, Tint.Steel, (.10f, -.5f), (.10f, 1.25f), (.066f, 1.36f), (.038f, 7.9f), (.038f, 8.0f), (0, 8.02f));
        w.Box(new Vector3(0, .72f, .097f), new Vector3(.10f, .5f, .012f), Tint.Steel);
        w.Box(new Vector3(0, 7.93f, .38f), new Vector3(.055f, .055f, .76f), Tint.Steel, .9f, -1, .05f);
        w.Box(new Vector3(0, 8.0f, 1.03f), new Vector3(.27f, .085f, .62f), Tint.Steel, .72f, -1, .02f);
        w.Box(new Vector3(0, 7.954f, 1.0f), new Vector3(.21f, .012f, .44f), Tint.Lamp, .85f, -1, .015f);
        return w.Done("street light");
    }
    static Mesh Bollard()
    {
        var w = new Work();
        // cast iron, a metre high: foot, neck, rings, a round head, and the white band one sees at night
        w.Turn(Vector3.zero, 14, Tint.Black, (.115f, -.3f), (.115f, .10f), (.098f, .13f), (.082f, .17f), (.072f, .74f));
        w.Turn(Vector3.zero, 14, Tint.White, (.0745f, .74f), (.0735f, .82f));
        w.Turn(Vector3.zero, 14, Tint.Black, (.072f, .82f), (.088f, .835f), (.088f, .865f), (.070f, .88f), (.082f, .93f), (.074f, .975f), (.045f, 1.005f), (0, 1.015f));
        return w.Done("bollard");
    }
    static Mesh Camera_()
    {
        var w = new Work();
        w.Turn(Vector3.zero, 12, Tint.Steel, (.085f, -.5f), (.085f, 2.5f), (0, 2.5f));
        w.Box(new Vector3(0, 2.52f, 0), new Vector3(.3f, .05f, .34f), Tint.Steel);
        // the yellow house, a small roof over its windows
        w.Box(new Vector3(0, 2.9f, 0), new Vector3(.44f, .70f, .72f), Tint.Yellow, 1, 13);
        w.Box(new Vector3(0, 3.262f, .03f), new Vector3(.48f, .025f, .84f), Tint.Yellow);
        return w.Done("speed camera");
    }

    GameObject Stand_(Transform on, string name, Mesh mesh, Vector2 at, Vector2 faces, float thick, float high)
    {
        var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
        o.transform.SetParent(on, false);
        o.transform.SetPositionAndRotation(new Vector3(at.x, Bed(at.x, at.y), at.y), Quaternion.LookRotation(new Vector3(faces.x, 0, faces.y)));
        o.GetComponent<MeshFilter>().sharedMesh = mesh;
        o.GetComponent<MeshRenderer>().sharedMaterial = sign;
        var c = o.GetComponent<BoxCollider>();
        c.center = new Vector3(0, high / 2, 0);
        c.size = new Vector3(thick, high, thick);
        return o;
    }

    // where a camera stands on a length of road between two roundabouts, and for those who drive which way; 0: none there
    public static int Watched(bool east, int line, int here)
    {
        if (!east && line == 0 && here == 0) return 1;
        int h = (line * 73856093 ^ here * 19349663 ^ (east ? 83492791 : 0)) & 0x7fffffff;
        return h % 5 < 2 ? h % 2 == 0 ? 1 : -1 : 0;
    }
    // (metres before the roundabout it leads to)
    public const float Watch = 105, Told = 62;

    // where along the road a lamp stands (even ones on the right as it goes up): clear of the signs of the bends, which come every twelve
    // metres, and moved on from any other sign on its side
    public static float LampAt(bool east, int line, int i)
    {
        float t = i * Lamps - 6;
        int s = (i & 1) == 0 ? -1 : 1;
        for (int k = -1; k <= 1; k++)
        {
            int here = Roads.Line(!east, east ? t + k * 200 : 0, east ? 0 : t + k * 200);
            Vector2 ring = east ? Roads.Cross(here, line) : Roads.Cross(line, here);
            float c = east ? ring.x : ring.y, size = Roads.Size(ring);
            // (a crossroads: before its rounded corners and its lights, or behind them)
            if (Roads.Lit(ring) && Mathf.Abs(t - c) < size + Roads.Walk + 4.6f) return c + (t < c ? -1 : 1) * (size + Roads.Walk + 5);
            foreach (float o in new[] { -size - 66, -size - 1.8f, size + 21, -size - Watch, -size - Watch - Told })
                if (Mathf.Abs(t - (c + s * o)) < 2.2f) return c + s * o + (t < c + s * o ? -2.6f : 2.6f);
        }
        return !east && line == 0 && Mathf.Abs(t + 44) < 2.2f ? -47 : t;
    }

    // nothing else stands there
    static bool Free(Transform on, Vector2 at)
    {
        foreach (Transform o in on) if ((new Vector2(o.position.x, o.position.z) - at).sqrMagnitude < .8f) return false;
        return true;
    }

    void Street(Transform on, bool east, int line, float t0)
    {
        if (!lamp) { lamp = Lamp(); bollard = Bollard(); camera_ = Camera_(); }
        // side: 1 on the right of the way that goes up, -1 left of it
        bool Spot(float t, float side, float behind, out Vector2 at, out Vector2 in_)
        {
            float k = Roads.Slope(east, line, t);
            Vector2 mid = At_(east, line, t), right = (east ? new Vector2(k, -1) : new Vector2(1, -k)) / Mathf.Sqrt(1 + k * k);
            at = Roads.Aside(mid, right * side, behind);
            in_ = -side * right;
            return Roads.Off(at.x, at.y) > behind - .05f && Vector2.Distance(at, mid) < Roads.Half + 9;
        }
        for (int i = Mathf.FloorToInt(t0 / Lamps); i * Lamps < t0 + Length + 12; i++)
        {
            float t = LampAt(east, line, i);
            if (t < t0 || t >= t0 + Length) continue;
            if (Spot(t, (i & 1) == 0 ? 1 : -1, .6f, out var at, out var in_)) Stand_(on, "Street light", lamp, at, in_, .2f, 8);
        }
        if (east || line != 0) return;
        for (int i = Mathf.CeilToInt(t0 / Bollards); i * Bollards < t0 + Length; i++)
        {
            float z = i * Bollards;
            // the way over the road stays open, and so does the lamp's place
            if (z < Roads.PaveFrom + .5f || z > Roads.PaveTo - .5f || Mathf.Abs(z - Roads.Crossing) < 1.5f || Mathf.Abs(Mathf.Abs(z - Roads.Crossing) - PostAt) < .8f || Mathf.Abs(z - LampAt(false, 0, 1)) < 1.2f) continue;
            if (Spot(z, -1, .56f, out var at, out var in_) && Free(on, at)) Stand_(on, "Bollard", bollard, at, in_, .17f, 1);
        }
        // and across the road, before the clothes store
        for (int i = Mathf.CeilToInt(t0 / Bollards); i * Bollards < t0 + Length; i++)
        {
            float z = i * Bollards;
            if (z < Roads.FarFrom + .5f || z > Roads.FarTo - .5f || Mathf.Abs(z - Roads.Crossing) < 1.5f || Mathf.Abs(Mathf.Abs(z - Roads.Crossing) - PostAt) < .8f || Mathf.Abs(z - LampAt(false, 0, 0)) < 1.2f || Mathf.Abs(z - LampAt(false, 0, 2)) < 1.2f) continue;
            if (Spot(z, 1, .56f, out var at, out var in_) && Free(on, at)) Stand_(on, "Bollard", bollard, at, in_, .17f, 1);
        }
    }

    // the camera, and the white marks every two metres that its two pictures are measured by
    void Camera_(Transform on, bool east, int line, float t, int s)
    {
        float k = Roads.Slope(east, line, t);
        Vector2 way = (east ? new Vector2(1, k) : new Vector2(k, 1)) * (s / Mathf.Sqrt(1 + k * k)), left = new Vector2(-way.y, way.x), mid = At_(east, line, t);
        Vector2 at = mid + left * (Roads.Wide(Roads.Round(mid.x, mid.y, out _)) + 1.15f);
        if (Roads.Off(at.x, at.y) < .5f) return;
        var g_ = Stand_(on, "Speed camera", camera_, at, (way - left * .22f).normalized, .4f, 3.2f).AddComponent<Gatso>();
        g_.way = new Vector3(way.x, 0, way.y); g_.snap = snap;
        // (as far as the middle of the road)
        g_.wide = Vector2.Distance(at, mid) + .4f;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var i = new List<int>();
        for (int m = 0; m < 10; m++)
        {
            float a = t + s * (6 + m * 2), g = Roads.Slope(east, line, a);
            Vector2 go = (east ? new Vector2(1, g) : new Vector2(g, 1)) * (s / Mathf.Sqrt(1 + g * g)), side = new Vector2(-go.y, go.x), c = At_(east, line, a) + side * 2.2f;
            int q = v.Count;
            for (int e = 0; e < 4; e++)
            {
                Vector2 p = c + side * (e % 2 == 0 ? -.45f : .45f) + go * (e < 2 ? -.05f : .05f);
                v.Add(on.InverseTransformPoint(new Vector3(p.x, Bed(p.x, p.y) + Roads.Over + .012f, p.y))); n.Add(Vector3.up); uv.Add(Of(Tint.White));
            }
            i.AddRange(new[] { q, q + 1, q + 2, q + 2, q + 1, q + 3 });
        }
        if (Vector3.Cross(v[1] - v[0], v[2] - v[0]).y < 0) i.Reverse();
        var o = new GameObject("Marks", typeof(MeshFilter), typeof(MeshRenderer), typeof(Own));
        o.transform.SetParent(on, false);
        var mesh = new Mesh { name = "marks" };
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(i, 0); mesh.RecalculateBounds();
        o.GetComponent<MeshFilter>().sharedMesh = mesh;
        o.GetComponent<MeshRenderer>().sharedMaterial = sign;
        o.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
