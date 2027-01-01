using UnityEngine;

// The pavements by the shops, on both sides of the road: concrete slabs from the kerb to their walls and round into the doorway, laid across the way one walks with their
// joints staggered; where one crosses the road the kerb is let down and a strip of buff blisters lies behind it, as British law has it.
public partial class Tarmac
{
    public Material pave;

    static Heap Slabs()
    {
        var h = New();
        const float Row = .6f;
        const int Main = 24;
        // the last ones follow the kerb: its back, then the strip of blisters
        float[] by = { 1.21f, .69f, .35f, .17f };
        int rows = Mathf.RoundToInt((Roads.PaveTo - Roads.PaveFrom) / Row), cols = Main + by.Length;
        var at = new Vector3[(rows + 1) * (cols + 1)];
        var up = new Vector3[at.Length];
        for (int j = 0, q = 0; j <= rows; j++)
        {
            float z = Roads.PaveFrom + j * Row, kerb = Roads.PaveEdge(z);
            for (int i = 0; i <= cols; i++, q++)
            {
                float x = i <= Main ? Mathf.Lerp(Roads.PaveWest, kerb - 1.7f, i / (float)Main) : kerb - by[i - Main - 1];
                // (level with the kerb's top right up to its back)
                at[q] = new Vector3(x, Land.Bare(Mathf.Min(x, kerb - .36f), z) + .004f, z);
                up[q] = Up(Mathf.Min(x, kerb - .8f), z);
            }
        }
        int Put(int q, float blister) => h.Add(at[q], up[q], new Vector2(at[q].x, at[q].z), new Vector4(5, 99, blister, 1));
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
            {
                int a = j * (cols + 1) + i, c = a + cols + 1;
                if (Hidden(at[a]) && Hidden(at[a + 1]) && Hidden(at[c]) && Hidden(at[c + 1])) continue;
                float blister = i > Main && i < cols && Mathf.Abs(at[a].z + Row / 2 - Roads.Crossing) < 1.2f ? 1 : 0;
                h.Quad(Put(a, blister), Put(c, blister), Put(a + 1, blister), Put(c + 1, blister));
            }
        // where it ends it goes down into the soil
        void Skirt(int a, int b, Vector3 out_)
        {
            int k = Put(a, 0); Put(b, 0);
            for (int s = 0; s < 2; s++) h.Add(at[s == 0 ? a : b] - Vector3.up * .3f, out_, new Vector2(at[a].x, at[a].z), new Vector4(5, 99, 0, 1));
            if (Vector3.Dot(Vector3.Cross(h.v[k + 1] - h.v[k], h.v[k + 2] - h.v[k]), out_) > 0) h.Quad(k, k + 1, k + 2, k + 3); else h.Quad(k + 1, k, k + 3, k + 2);
        }
        for (int j = 0; j < rows; j++) Skirt(j * (cols + 1), (j + 1) * (cols + 1), Vector3.left);
        for (int i = 0; i < cols; i++) { Skirt(i, i + 1, Vector3.back); Skirt(rows * (cols + 1) + i, rows * (cols + 1) + i + 1, Vector3.forward); }
        return Done(h, "pavement", new Vector3(Roads.PaveMid.x, Land.ShopHeight, Roads.PaveMid.y));
    }

    // the same across the road, before the clothes store
    static Heap Across()
    {
        var h = New();
        const float Row = .6f;
        const int Main = 6;
        float[] by = { .17f, .35f, .69f, 1.21f, 1.7f };
        int rows = Mathf.RoundToInt((Roads.FarTo - Roads.FarFrom) / Row), cols = by.Length - 1 + Main;
        var at = new Vector3[(rows + 1) * (cols + 1)];
        var up = new Vector3[at.Length];
        for (int j = 0, q = 0; j <= rows; j++)
        {
            float z = Roads.FarFrom + j * Row, kerb = Roads.FarEdge(z), back = Roads.FarBack(z);
            for (int i = 0; i <= cols; i++, q++)
            {
                float x = i < by.Length ? kerb + by[i] : Mathf.Lerp(kerb + by[by.Length - 1], back, (i - by.Length + 1) / (float)Main);
                at[q] = new Vector3(x, Land.Bare(Mathf.Max(x, kerb + .36f), z) + .004f, z);
                up[q] = Up(Mathf.Max(x, kerb + .8f), z);
            }
        }
        int Put(int q, float blister) => h.Add(at[q], up[q], new Vector2(at[q].x, at[q].z), new Vector4(5, 99, blister, 1));
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
            {
                int a = j * (cols + 1) + i, c = a + cols + 1;
                float blister = i < 3 && Mathf.Abs(at[a].z + Row / 2 - Roads.Crossing) < 1.2f ? 1 : 0;
                h.Quad(Put(a, blister), Put(c, blister), Put(a + 1, blister), Put(c + 1, blister));
            }
        void Skirt(int a, int b, Vector3 out_)
        {
            int k = Put(a, 0); Put(b, 0);
            for (int s = 0; s < 2; s++) h.Add(at[s == 0 ? a : b] - Vector3.up * .3f, out_, new Vector2(at[a].x, at[a].z), new Vector4(5, 99, 0, 1));
            if (Vector3.Dot(Vector3.Cross(h.v[k + 1] - h.v[k], h.v[k + 2] - h.v[k]), out_) > 0) h.Quad(k, k + 1, k + 2, k + 3); else h.Quad(k + 1, k, k + 3, k + 2);
        }
        for (int j = 0; j < rows; j++) Skirt(j * (cols + 1) + cols, (j + 1) * (cols + 1) + cols, Vector3.right);
        for (int i = 0; i < cols; i++) { Skirt(i, i + 1, Vector3.back); Skirt(rows * (cols + 1) + i, rows * (cols + 1) + i + 1, Vector3.forward); }
        return Done(h, "pavement", new Vector3(Roads.FarMid.x, Land.ShopHeight, Roads.FarMid.y));
    }

    // well inside the shop: its own floor lies over this
    static bool Hidden(Vector3 p)
    {
        const float In = 1.5f;
        Vector2 a = Land.Shop - Land.ShopHalf, b = Land.Shop + Land.ShopHalf;
        return p.x > a.x + In && p.x < b.x - In && p.z > a.y + In && p.z < b.y - In && !(p.x > Land.Shop.x + 5.7f - In && p.z < Land.Shop.y - 5 + In);
    }
}
