using System.Collections.Generic;
using UnityEngine;

// A British number plate: 520 by 111 mm, white in front and yellow behind, with the letters the law wants (blender/plate.py drew them).
// The number is one that could be given out today: two letters for where it was registered, two figures for the half year, and three
// letters. Every player has their own, and keeps it.
public class Plate : MonoBehaviour
{
    public const int Wide = 1560, High = 333, Glyph = 150, Tall = 237, MarkHigh = 18;
    const float W = .520f, H = .111f, Thick = .004f;
    const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    // the first letter says where: not every one is in use (DVLA's list); I, Q and Z never stand in the first two, I and Q nowhere
    const string Places = "ABCDEFGHKLMNOPRSVWY", Second = "ABCDEFGHJKLMNOPRSTUVWXY", Any = "ABCDEFGHJKLMNOPRSTUVWXYZ";
    public Renderer front, back;
    // under what name its number is kept: every vehicle has its own
    public string key = "plate";
    public string Number { get; private set; }
    Texture2D ink;
    static byte[] font;

    // the figures for cars first registered at that time: the year from March on, fifty more from September
    public static int Age(System.DateTime d) => d.Month >= 9 ? d.Year % 100 + 50 : d.Month >= 3 ? d.Year % 100 : (d.Year - 1) % 100 + 50;
    public static string New(System.DateTime d, System.Random dice)
    {
        char Of(string s) => s[dice.Next(s.Length)];
        return $"{Of(Places)}{Of(Second)}{Age(d):00} {Of(Any)}{Of(Any)}{Of(Any)}";
    }
    // is it a number of today's kind (AB12 CDE)
    public static bool Good(string n)
    {
        if (n == null || n.Length != 8 || n[4] != ' ') return false;
        for (int i = 0; i < 8; i++)
        {
            if (i == 4) continue;
            if (i is 2 or 3 ? !char.IsDigit(n[i]) : Any.IndexOf(n[i]) < 0) return false;
        }
        return true;
    }

    void Start()
    {
        string n = PlayerPrefs.GetString(key, "");
        if (!Good(n)) { n = New(System.DateTime.Now, new System.Random()); PlayerPrefs.SetString(key, n); PlayerPrefs.Save(); }
        Say(n);
    }
    void OnDestroy() { Gone(ink); }
    static void Gone(Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    public void Say(string n)
    {
        Number = n;
        Gone(ink);
        ink = Draw(n);
        Put(front, ink, new Color32(240, 241, 238, 255));
        Put(back, ink, new Color32(255, 200, 0, 255));
    }
    static void Put(Renderer r, Texture t, Color ground)
    {
        var b = new MaterialPropertyBlock();
        b.SetTexture("_MainTex", t);
        b.SetVector("_Sheet", ground.linear);
        r.SetPropertyBlock(b);
    }

    // what is black on it, three points to the millimetre: letters 50 wide, 11 between them, 33 between the two halves, and the small mark
    // of the standard below on the right
    public static Texture2D Draw(string n)
    {
        font ??= Resources.Load<TextAsset>("plate").bytes;
        var p = new byte[Wide * High];
        void Stamp(int from, int wide, int high, int left, int foot, int strength)
        {
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    int q = (foot + y) * Wide + left + x, a = font[from + (high - 1 - y) * wide + x] * strength / 255;
                    if (a > p[q]) p[q] = (byte)a;
                }
        }
        int all = -33;
        foreach (char c in n) all += c == ' ' ? 66 : Glyph + 33;
        int at = (Wide - all) / 2;
        foreach (char c in n)
        {
            if (c == ' ') { at += 66; continue; }
            Stamp(Letters.IndexOf(c) * Glyph * Tall, Glyph, Tall, at, (High - Tall) / 2, 255);
            at += Glyph + 33;
        }
        Stamp(Letters.Length * Glyph * Tall, Glyph, MarkHigh, Wide - Glyph - 60, 14, 215);
        var t = new Texture2D(Wide, High, TextureFormat.R8, true, true) { name = "plate " + n, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
        t.SetPixelData(p, 0);
        t.Apply(true, true);
        return t;
    }

    // The sheet itself: 4 mm of plastic with round corners, bent as much as what it is fixed to, and a cap on each of its two screws.
    // Its back lies at 0 and it looks to -z. Colours: red where the print is, green on its edge, blue on the caps.
    public static Mesh Body(float bend)
    {
        const float r = .009f;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color32>(); var f = new List<int>();
        int Add(float x, float y, float z, Vector3 nor, Color32 col)
        {
            v.Add(new Vector3(x, y, z + bend * (x / (W / 2)) * (x / (W / 2)))); n.Add(nor.normalized); uv.Add(new Vector2(x / W + .5f, y / H + .5f)); c.Add(col);
            return v.Count - 1;
        }
        void Tri(int a, int b, int d)
        {
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]), n[a] + n[b] + n[d]) < 0) (b, d) = (d, b);
            f.Add(a); f.Add(b); f.Add(d);
        }
        Vector3 Face(float x) => new Vector3(bend * 2 * x / (W * W / 4), 0, -1);
        // from left to right: where it is cut, and how high it is there
        var cut = new List<Vector2>();
        for (int i = 0; i <= 5; i++) { float a = i * Mathf.PI / 10; cut.Add(new Vector2(-W / 2 + r - r * Mathf.Cos(a), H / 2 - r + r * Mathf.Sin(a))); }
        for (int i = 1; i < 12; i++) cut.Add(new Vector2(Mathf.Lerp(-W / 2 + r, W / 2 - r, i / 12f), H / 2));
        for (int i = 5; i >= 0; i--) cut.Add(new Vector2(-cut[i].x, cut[i].y));
        Color32 print = new Color32(255, 0, 0, 255), edge = new Color32(0, 255, 0, 255), cap = new Color32(0, 0, 255, 255), foot = new Color32(0, 0, 120, 255);
        for (int i = 0; i < cut.Count; i++)
        {
            Add(cut[i].x, -cut[i].y, -Thick, Face(cut[i].x), print);
            int t = Add(cut[i].x, cut[i].y, -Thick, Face(cut[i].x), print);
            if (i == 0) continue;
            Tri(t - 3, t - 2, t); Tri(t - 3, t, t - 1);
        }
        // its edge, all the way round
        var round = new List<Vector2>(cut);
        for (int i = cut.Count - 1; i >= 0; i--) round.Add(new Vector2(cut[i].x, -cut[i].y));
        for (int i = 0; i < round.Count; i++)
        {
            Vector2 a = round[i], b = round[(i + 1) % round.Count], o = new Vector2(a.y - b.y, b.x - a.x);
            if (o.sqrMagnitude < 1e-12f) continue;
            if (Vector2.Dot(o, a + b) < 0) o = -o;
            int k = Add(a.x, a.y, -Thick, o, edge);
            Add(b.x, b.y, -Thick, o, edge); Add(a.x, a.y, 0, o, edge); Add(b.x, b.y, 0, o, edge);
            Tri(k, k + 1, k + 3); Tri(k, k + 3, k + 2);
        }
        // the caps, in the margins left and right of the letters
        foreach (float x in new[] { -.2405f, .2405f })
        {
            int m = Add(x, 0, -Thick - .0026f, Vector3.back, cap);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI / 7, s = Mathf.Sin(a), q = Mathf.Cos(a);
                Add(x + q * .0048f, s * .0048f, -Thick - .0021f, new Vector3(q * .5f, s * .5f, -1), cap);
                Add(x + q * .0066f, s * .0066f, -Thick, new Vector3(q, s, -.35f), foot);
            }
            for (int i = 0; i < 14; i++)
            {
                int a = m + 1 + i * 2, b = m + 1 + (i + 1) % 14 * 2;
                Tri(m, a, b); Tri(a, a + 1, b + 1); Tri(a, b + 1, b);
            }
        }
        var mesh = new Mesh { name = "plate" };
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(f, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
