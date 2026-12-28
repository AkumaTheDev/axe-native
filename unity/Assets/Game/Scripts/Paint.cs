using System.Collections.Generic;
using UnityEngine;

// Paint that stays where it lands (00's apps/client/src/paint.rs): a blot head on, a streak when the ball glances, laid
// over the real shape of the bark, rock or ground it struck, and moving with it: a felled tree falls with its paint on.
public class Paint : MonoBehaviour
{
    public Material wet;
    public ParticleSystem spray;
    const float Blot = .06f;
    const int Grid = 13, PerSurface = 45, MaxSurfaces = 160;
    class Surface { public Transform on; public Mesh mesh; public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector4> t = new List<Vector4>(); public List<Vector2> uv = new List<Vector2>(); public List<int> f = new List<int>(); public int next; }
    readonly Dictionary<Transform, Surface> surfaces = new Dictionary<Transform, Surface>();
    readonly Queue<Transform> order = new Queue<Transform>();

    public void Hit(RaycastHit hit, Vector3 dir)
    {
        Vector3 n = Vector3.Dot(hit.normal, dir) > 0 ? -hit.normal : hit.normal;
        Burst(hit.point, n, dir);
        float headOn = Mathf.Clamp01(-Vector3.Dot(dir, n)), smear = Mathf.Min(1 / Mathf.Max(headOn, .25f), 4);
        bool streak = smear > 1.7f;
        Vector3 u = Vector3.ProjectOnPlane(dir, n);
        u = u.magnitude < .05f || !streak ? Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized : u.normalized;
        float turn = streak ? Random.Range(-.4f, .4f) / smear : Random.value * 6.283f;
        u = Quaternion.AngleAxis(turn * Mathf.Rad2Deg, n) * u;
        Vector3 w = Vector3.Cross(n, u);
        float big = Blot * Random.Range(.8f, 1.25f), half = big * (streak ? 4.4f : 2.9f);
        Vector3 mid = hit.point + (streak ? u * (big * 2.4f) : Vector3.zero);
        int cell = Random.Range(0, 4);
        Vector2 uv0 = new Vector2(cell * .25f, streak ? 0 : .5f);

        Transform on = hit.collider.transform;
        if (!surfaces.TryGetValue(on, out var s) || !s.on)
        {
            var o = new GameObject("Paint", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            o.transform.SetParent(on, false);
            s = surfaces[on] = new Surface { on = on, mesh = new Mesh { name = "paint" } };
            s.mesh.MarkDynamic();
            o.GetComponent<MeshFilter>().sharedMesh = s.mesh;
            var r = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = wet;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            order.Enqueue(on);
            if (order.Count > MaxSurfaces) { var old = order.Dequeue(); if (old && surfaces.TryGetValue(old, out var gone)) { surfaces.Remove(old); var p = old.Find("Paint"); if (p) Destroy(p.gameObject); Destroy(gone.mesh); } }
        }
        // the sheet is pressed onto the surface point by point
        int b = s.next * Grid * Grid;
        bool add = s.v.Count < (s.next + 1) * Grid * Grid;
        for (int j = 0; j < Grid; j++)
            for (int i = 0; i < Grid; i++)
            {
                float a = i / (Grid - 1f), c = j / (Grid - 1f);
                Vector3 flat = mid + u * ((a * 2 - 1) * half) + w * ((c * 2 - 1) * half), at = flat, nn = n;
                if (hit.collider.Raycast(new Ray(flat + n * half, -n), out var h, half * 2.2f) && Vector3.Dot(h.normal, n) > .1f) { at = h.point; nn = h.normal; }
                else
                {
                    // past the edge of a trunk or a rock: fold round towards the middle
                    Vector3 inwards = Vector3.Lerp(flat, hit.point, .45f);
                    if (hit.collider.Raycast(new Ray(inwards + n * half, -n), out h, half * 2.2f)) { at = h.point; nn = h.normal; }
                    else at = hit.point;
                }
                at += nn * .005f;
                Vector3 lp = on.InverseTransformPoint(at), ln = on.InverseTransformDirection(nn), lt = on.InverseTransformDirection(Vector3.ProjectOnPlane(u, nn).normalized);
                var tan = new Vector4(lt.x, lt.y, lt.z, -1);
                var uv = uv0 + new Vector2(a * .25f, c * .5f);
                if (add) { s.v.Add(lp); s.n.Add(ln); s.t.Add(tan); s.uv.Add(uv); }
                else { int k = b + j * Grid + i; s.v[k] = lp; s.n[k] = ln; s.t[k] = tan; s.uv[k] = uv; }
            }
        if (add)
            for (int j = 0; j < Grid - 1; j++)
                for (int i = 0; i < Grid - 1; i++)
                {
                    int k = b + j * Grid + i;
                    s.f.Add(k); s.f.Add(k + 1); s.f.Add(k + Grid);
                    s.f.Add(k + 1); s.f.Add(k + Grid + 1); s.f.Add(k + Grid);
                }
        s.next = (s.next + 1) % PerSurface;
        s.mesh.SetVertices(s.v);
        s.mesh.SetNormals(s.n);
        s.mesh.SetTangents(s.t);
        s.mesh.SetUVs(0, s.uv);
        if (add) s.mesh.SetTriangles(s.f, 0);
        s.mesh.RecalculateBounds();
    }

    // droplets thrown off the surface
    void Burst(Vector3 at, Vector3 n, Vector3 dir)
    {
        Vector3 bounce = Vector3.Reflect(dir, n), u = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(n, u);
        int count = Random.Range(9, 15);
        for (int i = 0; i < count; i++)
        {
            float a = Random.value * 6.283f;
            Vector3 way = (bounce * .55f + n * .6f + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * Random.Range(.2f, .9f)).normalized;
            spray.Emit(new ParticleSystem.EmitParams { position = at + n * .01f, velocity = way * Random.Range(1.4f, 3.6f), startSize = Random.Range(.014f, .032f), startLifetime = Random.Range(.22f, .45f) }, 1);
        }
    }
}
