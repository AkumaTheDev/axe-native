using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws everything that grows, thousands of plants in a few strokes: one stroke for all of a kind that is in view.
public class Greens : MonoBehaviour
{
    [System.Serializable]
    public class Kind
    {
        public string name;
        public Mesh[] mesh;
        public Material[] mat;
        public bool shadow;
        // and its shadow is seen up to here (all shadows end at 34 m: Film.cs)
        public float throws = 34;
        // drawn up to here; past `swap` as the plainer kind `low`
        public float far = 24, swap;
        public int low = -1;
        // how big it is round its foot
        public float round = 1;
    }
    public struct Item { public Matrix4x4 m; public float reach; public short kind; }

    public Kind[] kinds;
    [System.NonSerialized] public int grass, clump, fern, dry, fir, rock, stone, weed, shroom, tree, picture;
    const int Most = 480;
    // left out for a moment (Trial.cs)
    public static System.Func<string, bool> Hides;
    // two heaps of each: those near enough for their shadow to be seen, and the rest
    Matrix4x4[][] at;
    int[] count;
    Camera cam;
    Bounds all;
    public int Drawn { get; private set; }
    public int Tris { get; private set; }
    // the same for each kind by itself, those whose shadow is drawn first (for the checks)
    [System.NonSerialized] public int[] each;

    public void Setup()
    {
        if (at != null) return;
        int Of(string n) { int i = System.Array.FindIndex(kinds, k => k.name == n); if (i < 0) throw new System.Exception("nothing called " + n); return i; }
        grass = Of("grass_0"); clump = Of("clump_0"); fern = Of("fern_02_0"); dry = Of("dry_0"); fir = Of("fir_a"); rock = Of("rock_moss_set_01_0"); stone = Of("rock_moss_set_02_0");
        weed = Of("weed_a_near"); shroom = Of("shroom_0"); tree = Of("tree0_far"); picture = Of("picture0");
        at = new Matrix4x4[kinds.Length * 2][];
        for (int i = 0; i < at.Length; i++) at[i] = new Matrix4x4[Most];
        count = new int[kinds.Length * 2];
        each = new int[kinds.Length * 2];
    }

    public void Begin(Camera c)
    {
        cam = c;
        all = new Bounds(c.transform.position, Vector3.one * 700);
        Drawn = Tris = 0;
        System.Array.Clear(each, 0, each.Length);
    }

    void Put(int k, in Matrix4x4 m)
    {
        at[k][count[k]++] = m;
        if (count[k] == Most) Flush(k);
    }
    void Flush(int heap)
    {
        int n = count[heap], k = heap % kinds.Length;
        if (n == 0) return;
        count[heap] = 0;
        if (Hides != null && Hides(kinds[k].name)) return;
        var kind = kinds[k];
        for (int i = 0; i < kind.mesh.Length; i++)
        {
            var p = new RenderParams(kind.mat[i]) { camera = cam, worldBounds = all, receiveShadows = true, shadowCastingMode = kind.shadow && heap == k ? ShadowCastingMode.On : ShadowCastingMode.Off };
            Graphics.RenderMeshInstanced(p, kind.mesh[i], 0, at[heap], n);
            int t = (int)kind.mesh[i].GetIndexCount(0) / 3 * n;
            Tris += t; each[heap] += t;
        }
        Drawn += n;
    }
    public void End() { for (int k = 0; k < count.Length; k++) Flush(k); }

    static bool Sees(Plane[] view, Vector3 p, float r)
    {
        for (int i = 0; i < 4; i++) if (view[i].GetDistanceToPoint(p) < -r) return false;
        return true;
    }

    public void Add(List<Item> items, Vector3 eye, float nearest, Plane[] view)
    {
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            float x = it.m.m03 - eye.x, y = it.m.m13 - eye.y, z = it.m.m23 - eye.z, d = x * x + y * y + z * z;
            if (nearest * nearest > it.reach) return;
            if (d > it.reach) continue;
            var k = kinds[it.kind];
            // what throws a shadow is drawn a little past the edge of the view too
            if (!Sees(view, new Vector3(it.m.m03, it.m.m13 + k.round * .5f, it.m.m23), k.shadow && d < 400 ? k.round + 2.5f : k.round)) continue;
            int as_ = k.low >= 0 && d > k.swap * k.swap ? k.low : it.kind;
            float throws = k.throws + k.round;
            Put(k.shadow && d > throws * throws ? as_ + kinds.Length : as_, it.m);
        }
    }
    public void Tree(int kind, in Matrix4x4 m, Plane[] view) { if (Sees(view, new Vector3(m.m03, m.m13 + 6, m.m23), 8)) Put(tree + kind, m); }
    // way: which of the four ways it stands (Land.TreeAt)
    public void Picture(int kind, int way, in Matrix4x4 m) => Put(picture + kind * 4 + way, m);
}
