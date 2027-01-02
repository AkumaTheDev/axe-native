using System.Collections.Generic;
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

    // round the corner by the second Zabubus shop, from the back of both footways to the house's own paving: lines go out from that, turning
    // round its corner like a fan, each as far as the road
    // (and the same by the donut shop across the road, which has its road to the north: all of it mirrored)
    // (and by the burger place, which has its other road to the east)
    static Heap Round_(bool dip, bool king = false)
    {
        var h = New();
        var spot = king ? Land.King : dip ? Land.Dip : Land.Two;
        Vector2 mid = spot.at, half = spot.half, lo = -half, hi = half;
        float s = dip ? -1 : 1, e = king ? -1 : 1;
        Vector2 Out_(Vector2 p) => new Vector2(mid.x + e * p.x, mid.y + s * p.y);
        void Four(int a, int b, int c, int d) { if (dip || king) h.Quad(b, a, d, c); else h.Quad(a, b, c, d); }
        var start = new List<Vector2>(); var way = new List<Vector2>();
        int up_ = Mathf.RoundToInt((hi.y - lo.y) / .6f), on = Mathf.RoundToInt((hi.x - lo.x) / .6f);
        for (int i = 0; i < up_; i++) { start.Add(new Vector2(lo.x, Mathf.Lerp(hi.y, lo.y, i / (float)up_))); way.Add(Vector2.left); }
        for (int i = 0; i <= 15; i++) { float a = Mathf.PI * (1 + i / 30f); start.Add(lo); way.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a))); }
        for (int i = 1; i <= on; i++) { start.Add(new Vector2(Mathf.Lerp(lo.x, hi.x, i / (float)on), lo.y)); way.Add(Vector2.down); }
        const int Deep = 9;
        for (int i = 0; i < start.Count; i++)
        {
            float far = 0;
            for (int k = 0; k < 40; k++) { Vector2 q = Out_(start[i] + way[i] * far); float o = Roads.Off(q.x, q.y) - Roads.Foot + .02f; if (o < .01f) break; far += Mathf.Max(o * .8f, .01f); }
            for (int j = 0; j <= Deep; j++)
            {
                Vector2 p = Out_(start[i] + way[i] * (far * j / Deep));
                h.Add(new Vector3(p.x, Land.Bare(p.x, p.y) + .006f, p.y), Up(p.x, p.y), p, new Vector4(5, 99, 0, 1));
            }
            if (i == 0) continue;
            int a = (i - 1) * (Deep + 1), c = a + Deep + 1;
            for (int j = 0; j < Deep; j++) Four(a + j, c + j, a + j + 1, c + j + 1);
        }
        // and all round the house, flat
        float y = spot.height + .006f;
        float[] xs = king ? new[] { lo.x, -7.8f, -3, 3, 7.9f, hi.x } : dip ? new[] { lo.x, -6.6f, -3, 0, 6.2f, hi.x } : new[] { lo.x, -13.22f, -12.2f, -7.65f, 13.64f, hi.x }, zs = king ? new[] { lo.y, -7.3f, 0, 8, 15.9f, hi.y } : dip ? new[] { lo.y, -10.6f, -5, 0, 12.1f, hi.y } : new[] { lo.y, -9.6f, -9.32f, -3.98f, 9.73f, hi.y };
        void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int k = h.v.Count;
            foreach (var p in new[] { a, b, c, d }) h.Add(p, n, new Vector2(p.x, p.z), new Vector4(5, 99, 0, 1));
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0) h.Quad(k, k + 1, k + 2, k + 3); else h.Quad(k + 1, k, k + 3, k + 2);
        }
        Vector3 At(float x, float z, float under = 0) => new Vector3(mid.x + e * x, y - under, mid.y + s * z);
        for (int i = 0; i < 5; i++)
            for (int j = 0; j < 5; j++)
            {
                // (not under its floor)
                if (dip || king ? i is > 0 and < 4 && j is > 0 and < 4 : i is > 0 and < 4 && j == 3 || i == 3 && (j == 1 || j == 2)) continue;
                Flat(At(xs[i], zs[j]), At(xs[i], zs[j + 1]), At(xs[i + 1], zs[j]), At(xs[i + 1], zs[j + 1]), Vector3.up);
            }
        Flat(At(xs[0], zs[5]), At(xs[5], zs[5]), At(xs[0], zs[5], .3f), At(xs[5], zs[5], .3f), Vector3.forward * s);
        Flat(At(xs[5], zs[0]), At(xs[5], zs[5]), At(xs[5], zs[0], .3f), At(xs[5], zs[5], .3f), Vector3.right * e);
        // its two ends go down into the soil
        for (int end = 0; end < 2; end++)
            for (int j = 0; j < Deep; j++)
            {
                int a = (end == 0 ? 0 : (start.Count - 1) * (Deep + 1)) + j;
                Vector3 out_ = end == 0 ? Vector3.forward * s : Vector3.right * e, down = Vector3.up * .3f;
                int k = h.Add(h.v[a], out_, h.uv[a], h.what[a]); h.Add(h.v[a + 1], out_, h.uv[a + 1], h.what[a]); h.Add(h.v[a] - down, out_, h.uv[a], h.what[a]); h.Add(h.v[a + 1] - down, out_, h.uv[a + 1], h.what[a]);
                if (Vector3.Dot(Vector3.Cross(h.v[k + 1] - h.v[k], h.v[k + 2] - h.v[k]), out_) > 0) h.Quad(k, k + 1, k + 2, k + 3); else h.Quad(k + 1, k, k + 3, k + 2);
            }
        return Done(h, "pavement", new Vector3(mid.x, spot.height, mid.y));
    }

    // well inside the shop: its own floor lies over this
    static bool Hidden(Vector3 p)
    {
        const float In = 1.5f;
        Vector2 a = Land.Shop - Land.ShopHalf, b = Land.Shop + Land.ShopHalf;
        return p.x > a.x + In && p.x < b.x - In && p.z > a.y + In && p.z < b.y - In && !(p.x > Land.Shop.x + 5.7f - In && p.z < Land.Shop.y - 5 + In);
    }

    // before the high street, from its edge to the road's footway: one line after another, each as long as the road leaves room
    static Heap End_()
    {
        var h = New();
        const int Deep = 10;
        float y0 = Land.StreetAt.y + Land.StreetHalf.y;
        int on = Mathf.RoundToInt(Land.StreetHalf.x * 2 / .6f);
        for (int i = 0; i <= on; i++)
        {
            float x = Land.StreetAt.x - Land.StreetHalf.x + i * 2 * Land.StreetHalf.x / on, far = 0;
            for (int k = 0; k < 40; k++) { float o = Roads.Off(x, y0 + far) - Roads.Foot + .02f; if (o < .01f) break; far += Mathf.Max(o * .8f, .01f); }
            for (int j = 0; j <= Deep; j++) { float z = y0 + far * j / Deep; h.Add(new Vector3(x, Land.Bare(x, z) + .006f, z), Up(x, z), new Vector2(x, z), new Vector4(5, 99, 0, 1)); }
            if (i == 0) continue;
            int a = (i - 1) * (Deep + 1), c = a + Deep + 1;
            for (int j = 0; j < Deep; j++) h.Quad(a + j, a + j + 1, c + j, c + j + 1);
        }
        for (int end = 0; end < 2; end++)
            for (int j = 0; j < Deep; j++)
            {
                int a = (end == 0 ? 0 : on * (Deep + 1)) + j;
                Vector3 out_ = end == 0 ? Vector3.left : Vector3.right, down = Vector3.up * .3f;
                int k = h.Add(h.v[a], out_, h.uv[a], h.what[a]); h.Add(h.v[a + 1], out_, h.uv[a + 1], h.what[a]); h.Add(h.v[a] - down, out_, h.uv[a], h.what[a]); h.Add(h.v[a + 1] - down, out_, h.uv[a + 1], h.what[a]);
                if (Vector3.Dot(Vector3.Cross(h.v[k + 1] - h.v[k], h.v[k + 2] - h.v[k]), out_) > 0) h.Quad(k, k + 1, k + 2, k + 3); else h.Quad(k + 1, k, k + 3, k + 2);
            }
        return Done(h, "pavement", new Vector3(Land.StreetAt.x, Land.Street.height, y0));
    }
}
