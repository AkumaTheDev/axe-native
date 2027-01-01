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
        // from how far off (m, for one of its own size) each of its lighter versions cannot be told from it: measured in pictures as fine as a
        // phone's (Editor/Finesse.cs)
        public float[] from = new float[0];
        // its lightest version by itself: for the blur's small picture (Relief.cs), which has no colours
        public Mesh plain;
        // how big it is round its foot
        public float round = 1;
        // how many versions lighter than itself what throws its shadow is
        public int shade;
    }
    public struct Item { public Matrix4x4 m; public float reach; public short kind; }

    public Kind[] kinds;
    [System.NonSerialized] public int grass, clump, fern, dry, fir, rock, stone, weed, shroom, tree, picture;
    const int Most = 480;
    // left out for a moment (to try what they cost)
    public static System.Func<string, bool> Hides;
    // everything at its finest, however far off (for the checks)
    public static bool Whole;
    // how many lines high the picture is drawn, of the 1200 the distances were measured for (Lens.cs): in a smaller one the lighter versions
    // cannot be told from the whole ones from nearer by
    public static float Lines = 1;
    // two heaps of each: those near enough for their shadow to be seen, and the rest; and those once more for each lighter version
    const int Levels = 4;
    Matrix4x4[][] at;
    int[] count;
    Camera cam;
    Bounds all;
    public int Drawn { get; private set; }
    public int Tris { get; private set; }
    public int Shade { get; private set; }
    // the same for each kind by itself, those whose shadow is drawn first (for the checks)
    [System.NonSerialized] public int[] each;

    public void Setup()
    {
        if (at != null) return;
        int Of(string n) { int i = System.Array.FindIndex(kinds, k => k.name == n); if (i < 0) throw new System.Exception("nothing called " + n); return i; }
        grass = Of("grass_0"); clump = Of("clump_0"); fern = Of("fern_02_0"); dry = Of("dry_0"); fir = Of("fir_a"); rock = Of("rock_moss_set_01_0"); stone = Of("rock_moss_set_02_0");
        weed = Of("weed_a_near"); shroom = Of("shroom_0"); tree = Of("tree0_far"); picture = Of("picture0");
        at = new Matrix4x4[kinds.Length * 2 * Levels][];
        for (int i = 0; i < at.Length; i++) if (i < kinds.Length * 2 || i / (kinds.Length * 2) <= kinds[i % kinds.Length].from.Length) at[i] = new Matrix4x4[Most];
        count = new int[at.Length];
        each = new int[at.Length];
    }

    public void Begin(Camera c)
    {
        cam = c;
        all = new Bounds(c.transform.position, Vector3.one * 700);
        Drawn = Tris = Shade = 0;
        System.Array.Clear(each, 0, each.Length);
    }

    void Put(int k, in Matrix4x4 m)
    {
        at[k][count[k]++] = m;
        if (count[k] == Most) Flush(k);
    }
    void Flush(int heap)
    {
        int n = count[heap], k = heap % kinds.Length, level = heap / (kinds.Length * 2);
        bool casts = heap / kinds.Length % 2 == 0;
        if (n == 0) return;
        count[heap] = 0;
        if (Hides != null && Hides(kinds[k].name)) return;
        var kind = kinds[k];
        bool throws = kind.shadow && casts;
        for (int i = 0; i < kind.mesh.Length; i++)
        {
            int last = kind.mesh[i].lodCount - 1, fine = Mathf.Min(level, last), plain = Whole ? fine : Mathf.Min(level + kind.shade, last);
            var p = new RenderParams(kind.mat[i]) { camera = cam, worldBounds = all, receiveShadows = true, forceMeshLod = fine, shadowCastingMode = throws && plain == fine ? ShadowCastingMode.On : ShadowCastingMode.Off };
            Graphics.RenderMeshInstanced(p, kind.mesh[i], 0, at[heap], n);
            // its shadow is as fine as a lighter version of it: a point of the shadow's picture is larger than what those leave out
            if (throws && plain != fine)
            {
                p.forceMeshLod = plain; p.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                Graphics.RenderMeshInstanced(p, kind.mesh[i], 0, at[heap], n);
            }
            int t = Count(kind.mesh[i], level) * n;
            Tris += t; each[heap] += t;
            if (throws) Shade += Count(kind.mesh[i], plain) * n;
        }
        Drawn += n;
    }
    public static int Count(Mesh m, int level) => m.lodCount < 2 ? (int)m.GetIndexCount(0) / 3 : (int)m.GetLod(0, Mathf.Min(level, m.lodCount - 1)).indexCount / 3;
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
            var use = kinds[as_];
            int level = 0;
            if (use.from.Length > 0 && !Whole)
            {
                // a larger one keeps its fineness farther off; and no two change at just the same distance
                float big = it.m.m00 * it.m.m00 + it.m.m10 * it.m.m10 + it.m.m20 * it.m.m20, odd = Mathf.Repeat(it.m.m03 * 7.3f + it.m.m23 * 3.7f, 1) * .3f + 1;
                while (level < use.from.Length && d > use.from[level] * use.from[level] * big * odd * Lines * Lines) level++;
            }
            Put(level * kinds.Length * 2 + (k.shadow && d > throws * throws ? as_ + kinds.Length : as_), it.m);
        }
    }
    public void Tree(int kind, in Matrix4x4 m, Plane[] view) { if (Sees(view, new Vector3(m.m03, m.m13 + 6, m.m23), 8)) Put(tree + kind, m); }
    // way: which of the four ways it stands (Land.TreeAt)
    public void Picture(int kind, int way, in Matrix4x4 m) => Put(picture + kind * 4 + way, m);
}
