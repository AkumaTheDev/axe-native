using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The forest once more, small and without colours, for Rush.cs: the ground, the trees, the rocks and the walls near the camera. The grass and
// the ferns are left out; they go with the ground they stand on.
public partial class World
{
    const float Near = 44;
    static readonly Matrix4x4[] many = new Matrix4x4[256];
    readonly List<Renderer> walls = new List<Renderer>();
    readonly List<int> wallsIn = new List<int>();
    int wallsOf = -1;
    // how much of it there was the last time (for the checks)
    public int Tris { get; private set; }
    static int WallTris(Renderer r, int i) => r.TryGetComponent(out MeshFilter f) && f.sharedMesh && i < f.sharedMesh.subMeshCount ? (int)f.sharedMesh.GetIndexCount(i) / 3 : 0;

    // the holes between the needles of a bough
    readonly Dictionary<Material, MaterialPropertyBlock> holes = new Dictionary<Material, MaterialPropertyBlock>();
    MaterialPropertyBlock Holes(Material of)
    {
        if (holes.TryGetValue(of, out var b)) return b;
        b = new MaterialPropertyBlock();
        bool leaf = of.HasProperty("_Cutoff") && of.mainTexture;
        b.SetTexture("_Cut", leaf ? of.mainTexture : Texture2D.whiteTexture);
        b.SetFloat("_Least", leaf ? of.GetFloat("_Cutoff") * .8f : 0);
        return holes[of] = b;
    }

    public void Relief(CommandBuffer to, Material mat, Camera cam)
    {
        Vector3 eye = cam.transform.position;
        Tris = 0;
        GeometryUtility.CalculateFrustumPlanes(cam, view);
        bool Sees(Vector3 p, float r) { for (int i = 0; i < 4; i++) if (view[i].GetDistanceToPoint(p) < -r) return false; return true; }
        foreach (var s in squares.Values)
            if (s.box.SqrDistance(eye) < Near * Near && GeometryUtility.TestPlanesAABB(view, s.box)) { var m = s.wide ? s.wide : s.mesh; to.DrawMesh(m, s.body.transform.localToWorldMatrix, mat, 0, 0); Tris += (int)m.GetIndexCount(0) / 3; }
        for (int kind = 0; kind < 4; kind++)
        {
            int n = 0;
            foreach (var s in squares.Values)
            {
                if (s.box.SqrDistance(eye) > Near * Near) continue;
                for (int i = 0; i < s.trees.Count && n < many.Length; i++)
                {
                    var t = s.trees[i];
                    var at = new Vector3(t.at.x, s.treeY[i], t.at.y);
                    if (t.kind == kind && !cut.Contains(t.id) && Sees(at + Vector3.up * 6, 8)) many[n++] = Matrix4x4.TRS(at, Quaternion.Euler(0, t.yaw, 0), Vector3.one * t.size);
                }
            }
            var k = greens.kinds[greens.tree + kind];
            if (n > 0) for (int i = 0; i < k.mesh.Length; i++) Tris += Greens.Count(k.mesh[i], 0) * n;
            if (n > 0) for (int i = 0; i < k.mesh.Length; i++) to.DrawMeshInstanced(k.mesh[i], 0, mat, 0, many, n, Holes(k.mat[Mathf.Min(i, k.mat.Length - 1)]));
        }
        foreach (var s in squares.Values)
        {
            if (s.box.SqrDistance(eye) > 26 * 26) continue;
            foreach (var it in s.hard) if (Sees(it.m.GetColumn(3), 3)) { var k = greens.kinds[it.kind]; var m = k.plain ? k.plain : k.mesh[0]; to.DrawMesh(m, it.m, mat, 0, 0); Tris += (int)m.GetIndexCount(0) / 3; }
        }
        // the large pieces of the buildings
        if (wallsOf != sites.Count)
        {
            wallsOf = sites.Count;
            walls.Clear(); wallsIn.Clear();
            foreach (var s in sites.Values) if (s) foreach (var r in s.GetComponentsInChildren<MeshRenderer>()) if (r.bounds.size.magnitude > 4) { walls.Add(r); wallsIn.Add(Rush.Pieces(r)); }
        }
        for (int w = 0; w < walls.Count; w++)
        {
            var r = walls[w];
            if (!r || !r.enabled) continue;
            var box = r.bounds;
            if (box.SqrDistance(eye) < Near * Near && GeometryUtility.TestPlanesAABB(view, box)) for (int i = 0; i < wallsIn[w]; i++) { to.DrawRenderer(r, mat, i, 0); Tris += WallTris(r, i); }
        }
    }
}
