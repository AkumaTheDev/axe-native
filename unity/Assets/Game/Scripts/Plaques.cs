using System.Collections.Generic;
using UnityEngine;

// What the roads are called: a plate on two short posts on either side of each road where it leaves a junction, as British councils put them
// up (blender/streets.py draws them: black letters 89 mm high on white).
public partial class Tarmac
{
    static readonly string[] Called = { "ARKASH AVENUE", "ELI BEN SASSON WAY", "SCHIZO STREET", "TIGER LANE", "ZABUBUS ROW", "AXE ROAD" };
    // how long each plate is (as streets.py tells)
    static readonly float[] Long = { 1.09f, 1.373f, 1.012f, .784f, .96f, .679f };
    const float PlateHigh = .152f, PlateTop = .95f;
    static int Named(bool east, int line) => line == 0 ? (east ? 1 : 0) : (east ? 4 : 2) + (line & 1);
    public static string Name(bool east, int line) => Called[Named(east, line)];
    static readonly Mesh[] plaques = new Mesh[6];

    // (faces +z, its back is black; u: across the sheet of 2048 by 1024, v: from its top)
    static Mesh Plaque(int which)
    {
        if (plaques[which]) return plaques[which];
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        Vector2 Plain(int c) => new Vector2(1964 / 2048f, 1 - (c * 340 + 170) / 1024f);
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 o, Vector2 from, Vector2 to)
        {
            int q = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int i = 0; i < 4; i++) n.Add(o);
            uv.Add(from); uv.Add(new Vector2(to.x, from.y)); uv.Add(new Vector2(from.x, to.y)); uv.Add(to);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), o) > 0) t.AddRange(new[] { q, q + 1, q + 2, q + 2, q + 1, q + 3 }); else t.AddRange(new[] { q + 1, q, q + 2, q + 1, q + 2, q + 3 });
        }
        // a box with its upright edges and its top taken off
        void Box(Vector3 mid, Vector3 size, float cut, Vector2 c)
        {
            float x = size.x / 2, z = size.z / 2, y0 = mid.y - size.y / 2, y1 = mid.y + size.y / 2;
            var rim = new[] { new Vector2(-x + cut, z), new Vector2(x - cut, z), new Vector2(x, z - cut), new Vector2(x, -z + cut), new Vector2(x - cut, -z), new Vector2(-x + cut, -z), new Vector2(-x, -z + cut), new Vector2(-x, z - cut) };
            Vector3 P(Vector2 p, float y, float k) => new Vector3(mid.x + p.x * k, y, mid.z + p.y * k);
            float small = 1 - cut / Mathf.Max(x, z);
            for (int i = 0; i < 8; i++)
            {
                Vector2 a = rim[i], b = rim[(i + 1) % 8], o = new Vector2(a.y - b.y, b.x - a.x).normalized;
                if (Vector2.Dot(o, a + b) < 0) o = -o;
                Face(P(a, y0, 1), P(b, y0, 1), P(a, y1 - cut, 1), P(b, y1 - cut, 1), new Vector3(o.x, 0, o.y), c, c);
                Face(P(a, y1 - cut, 1), P(b, y1 - cut, 1), P(a, y1, small), P(b, y1, small), new Vector3(o.x, 1, o.y).normalized, c, c);
                if (i % 2 == 0 && i < 4) Face(P(rim[i], y1, small), P(rim[i + 1], y1, small), P(rim[(i + 7) % 8], y1, small), P(rim[(i + 2) % 8], y1, small), Vector3.up, c, c);
            }
            Face(P(rim[7], y1, small), P(rim[2], y1, small), P(rim[6], y1, small), P(rim[3], y1, small), Vector3.up, c, c);
            Face(P(rim[6], y1, small), P(rim[3], y1, small), P(rim[5], y1, small), P(rim[4], y1, small), Vector3.up, c, c);
        }
        float w = Long[which], y = PlateTop - PlateHigh / 2;
        // two posts of black recycled plastic, the board behind, and the plate on it
        foreach (int s in new[] { -1, 1 }) Box(new Vector3(s * (w / 2 - .17f), (PlateTop + .03f - .4f) / 2, -.055f), new Vector3(.08f, PlateTop + .03f + .4f, .08f), .008f, Plain(0));
        Box(new Vector3(0, y, 0), new Vector3(w + .004f, PlateHigh + .004f, .03f), .003f, Plain(0));
        // (its left is his right: he looks at it)
        float top = 1 - (which * 170 + 5) / 1024f, low = top - PlateHigh * 1050 / 1024f, end = w * 1050 / 2048f;
        Face(new Vector3(w / 2, y + PlateHigh / 2, .0172f), new Vector3(-w / 2, y + PlateHigh / 2, .0172f), new Vector3(w / 2, y - PlateHigh / 2, .0172f), new Vector3(-w / 2, y - PlateHigh / 2, .0172f), Vector3.forward, new Vector2(0, top), new Vector2(end, low));
        var m = new Mesh { name = Called[which] };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateBounds(); m.RecalculateTangents();
        return plaques[which] = m;
    }

    public const float NamedAt = 9, NamedLit = 15;
    void Plaques(Transform on, int a, int b)
    {
        if (!names) return;
        Vector2 ring = Roads.Cross(a, b);
        foreach (var (east, s) in new[] { (false, -1), (false, 1), (true, -1), (true, 1) })
        {
            int line = east ? b : a, which = Named(east, line);
            float t = (east ? ring.x : ring.y) + s * (Roads.Size(ring) + (Roads.Lit(ring) ? NamedLit : NamedAt)), k = Roads.Slope(east, line, t);
            Vector2 mid = At_(east, line, t), way = (east ? new Vector2(1, k) : new Vector2(k, 1)).normalized * s, right = new Vector2(way.y, -way.x);
            foreach (int side in new[] { -1, 1 })
            {
                // behind the footway, along the road it names, its face to that road: so they stand in Britain
                Vector2 at = Roads.Aside(mid, right * side, Roads.Foot + .35f);
                // (on a wide pavement at its back, out of the way of those who walk there and of the bollards)
                for (int i = 0; i < 8 && Roads.Paved(at.x, at.y) < -.4f; i++) at += right * (side * .3f);
                var o = new GameObject("Street name", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
                o.transform.SetParent(on, false);
                Vector2 look = -right * side;
                o.transform.SetPositionAndRotation(new Vector3(at.x, Bed(at.x, at.y), at.y), Quaternion.LookRotation(new Vector3(look.x, 0, look.y)));
                o.GetComponent<MeshFilter>().sharedMesh = Plaque(which);
                o.GetComponent<MeshRenderer>().sharedMaterial = names;
                var c = o.GetComponent<BoxCollider>();
                c.center = new Vector3(0, PlateTop / 2, -.03f); c.size = new Vector3(Long[which], PlateTop, .12f);
            }
        }
    }
}
