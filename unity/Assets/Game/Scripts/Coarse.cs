using UnityEngine;

// The ground far off: every second point of it, and a hem hanging down all round, so that nothing shows between it and a finer neighbour.
public partial class World
{
    const int Half = Cells / 2;
    static int[] wides_;
    static Vector4[] wideTans;
    static Mesh Wide(Skin k)
    {
        const int n = Half + 1, all = n * n, rim = Half * 4, whole = Cells + 1;
        var v = new Vector3[all + rim]; var nor = new Vector3[all + rim]; var uv = new Vector2[all + rim]; var col = new Color32[all + rim];
        void Of(int to, int i, int j, float down) { int a = j * 2 * whole + i * 2; v[to] = k.v[a] + Vector3.down * down; nor[to] = k.nor[a]; uv[to] = k.uv[a]; col[to] = k.col[a]; }
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) Of(j * n + i, i, j, 0);
        // round the rim, one corner after the other
        static (int, int) Rim(int q) => (q / Half) switch { 0 => (q % Half, 0), 1 => (Half, q % Half), 2 => (Half - q % Half, Half), _ => (0, Half - q % Half) };
        for (int q = 0; q < rim; q++) { var (i, j) = Rim(q); Of(all + q, i, j, .4f); }
        if (wides_ == null)
        {
            var t = new int[Half * Half * 6 + rim * 12];
            int w = 0;
            for (int j = 0; j < Half; j++)
                for (int i = 0; i < Half; i++)
                {
                    int a = j * n + i;
                    t[w++] = a; t[w++] = a + n; t[w++] = a + 1; t[w++] = a + 1; t[w++] = a + n; t[w++] = a + n + 1;
                }
            for (int q = 0; q < rim; q++)
            {
                var (i, j) = Rim(q); var (x, z) = Rim((q + 1) % rim);
                int a = j * n + i, b = z * n + x, c = all + q, d = all + (q + 1) % rim;
                // seen from both sides
                t[w++] = a; t[w++] = b; t[w++] = c; t[w++] = b; t[w++] = d; t[w++] = c;
                t[w++] = a; t[w++] = c; t[w++] = b; t[w++] = b; t[w++] = c; t[w++] = d;
            }
            wides_ = t;
            wideTans = new Vector4[all + rim];
            for (int i = 0; i < wideTans.Length; i++) wideTans[i] = new Vector4(1, 0, 0, -1);
        }
        var m = new Mesh { name = "ground wide" };
        m.SetVertices(v); m.SetNormals(nor); m.SetTangents(wideTans); m.SetUVs(0, uv); m.SetColors(col);
        m.SetTriangles(wides_, 0, true);
        return m;
    }
}
