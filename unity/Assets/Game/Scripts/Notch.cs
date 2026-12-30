using System.Collections.Generic;
using UnityEngine;

// What the axe has cut out of a trunk: a wedge open to the one who cuts. The bark leaves it out (Notch.cginc); here are its two faces, reaching
// out to the bark all round, and the fibres that tear when the last of the wood gives way. Everything in the tree's own metres.
public class Notch
{
    // the way out of it, how far along that way its tip lies from the middle, and how steeply it opens: the upper cut steep, the lower one flat
    public Vector3 way;
    public float tip, deep, cut;
    public const float Up = 1.0f, Low = .42f;
    readonly Mesh[] face = new Mesh[2];
    readonly Transform tree, top;

    public Notch(ChopTree of, Vector3 way, float round, float cut, Material wood)
    {
        tree = of.transform; top = of.top;
        this.way = way; this.cut = cut;
        tip = round;
        for (int i = 0; i < 2; i++)
        {
            var o = new GameObject("Notch", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            o.transform.SetParent(i == 0 ? tree : top, false);
            face[i] = new Mesh { name = "notch" };
            o.GetComponent<MeshFilter>().sharedMesh = face[i];
            o.GetComponent<MeshRenderer>().sharedMaterial = wood;
        }
    }
    public void End() { foreach (var m in face) Glass.Kill(m); }

    public Vector4 A => new Vector4(way.x, way.z, tip, 1);
    public Vector4 B => new Vector4(cut, Up, Low, 0);

    // the faces anew, after a blow; what they reach out to is asked of the trunk's own shape
    public void Shape(Collider[] low, Collider[] high, float round)
    {
        Vector3 side = Vector3.Cross(Vector3.up, way);
        const int N = 24, M = 5;
        for (int k = 0; k < 2; k++)
        {
            float slope = k == 0 ? -Low : Up;
            var on = k == 0 ? low : high;
            Vector3 along = (way + Vector3.up * slope).normalized, normal = Vector3.Cross(side, along) * (k == 0 ? -1 : 1);
            if (normal.y * (k == 0 ? 1 : -1) < 0) normal = -normal;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var f = new List<int>();
            int last = -1;
            for (int i = 0; i <= N; i++)
            {
                float a = -Mathf.Cos(i / (float)N * Mathf.PI) * round * 1.3f, far = round * 3.2f;
                Vector3 at = Vector3.up * cut + way * tip + side * a, from = at + along * far;
                float reach = -1;
                foreach (var c in on)
                {
                    Vector3 w0 = tree.TransformPoint(from), w1 = tree.TransformPoint(at);
                    if (c.Raycast(new Ray(w0, w1 - w0), out var h, (w1 - w0).magnitude)) reach = Mathf.Max(reach, far * (1 - h.distance / (w1 - w0).magnitude));
                }
                if (reach < .004f) { last = -1; continue; }
                int b = v.Count;
                for (int j = 0; j <= M; j++)
                {
                    // hewn, not sawn: each stroke left its own small step
                    float u = j / (float)M, rough = u * (1 - u) * .05f * Mathf.Sin(a * 61 + j * 2.4f) * Mathf.Min(reach, .2f);
                    v.Add(at + along * (reach * u + .004f * (j == M ? 1 : 0)) + normal * (rough - .001f));
                    n.Add((normal + along * .16f * Mathf.Sin(u * 17 + a * 23) + side * .14f * Mathf.Sin(a * 71 + u * 6)).normalized);
                }
                if (last >= 0) for (int j = 0; j < M; j++) { f.Add(last + j); f.Add(b + j); f.Add(b + j + 1); f.Add(last + j); f.Add(b + j + 1); f.Add(last + j + 1); }
                last = b;
            }
            var m = face[k];
            m.Clear();
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(f, 0);
            m.RecalculateBounds();
        }
    }
    public int Points => face[0].vertexCount + face[1].vertexCount;

    // the fibres of the last strip, torn: some stand on the stump, their fellows hang from the trunk
    public static void Torn(ChopTree of, List<Notch> cuts, float round, Material wood)
    {
        for (int k = 0; k < 2; k++)
        {
            var v = new List<Vector3>(); var f = new List<int>();
            for (int i = 0; i < 150 && v.Count < 40 * 6; i++)
            {
                Vector2 q = Random.insideUnitCircle * (round * .93f);
                Vector3 p = new Vector3(q.x, of.Low, q.y);
                bool gone = false;
                foreach (var c in cuts) gone |= Vector3.Dot(p, c.way) > c.tip - .006f;
                if (gone) continue;
                float tall = Random.Range(.02f, .06f) + Random.value * Random.value * .16f, wide = Random.Range(.006f, .02f);
                if (k == 1) tall *= -.7f;
                Vector3 a = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.right * wide, b = Vector3.Cross(a, Vector3.up) * .45f, end = p + new Vector3(Random.Range(-.02f, .02f), tall, Random.Range(-.02f, .02f));
                p.y -= Mathf.Sign(tall) * .01f;
                int s = v.Count;
                v.Add(p - a); v.Add(p + a); v.Add(end); v.Add(p - b); v.Add(p + b); v.Add(end);
                f.AddRange(new[] { s, s + 1, s + 2, s + 3, s + 4, s + 5 });
            }
            var m = new Mesh { name = "fibres" };
            m.SetVertices(v); m.SetTriangles(f, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            var o = new GameObject("Fibres", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            o.transform.SetParent(k == 0 ? of.transform : of.top, false);
            o.GetComponent<MeshFilter>().sharedMesh = m;
            o.GetComponent<MeshRenderer>().sharedMaterial = wood;
        }
    }
}
