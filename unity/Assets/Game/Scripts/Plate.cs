using UnityEngine;

// A British number plate: 520 by 111 mm, white in front and yellow behind, with the letters the law wants (blender/plate.py drew them).
// The number is one that could be given out today: two letters for where it was registered, two figures for the half year, and three
// letters. Every player has their own, and keeps it.
public class Plate : MonoBehaviour
{
    public const int Wide = 1040, High = 222, Glyph = 100, Tall = 158;
    const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    // the first letter says where: not every one is in use (DVLA's list); I, Q and Z never stand in the first two, I and Q nowhere
    const string Places = "ABCDEFGHKLMNOPRSVWY", Second = "ABCDEFGHJKLMNOPRSTUVWXY", Any = "ABCDEFGHJKLMNOPRSTUVWXYZ";
    public Renderer front, back;
    public string Number { get; private set; }
    Texture2D white, yellow;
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
        string n = PlayerPrefs.GetString("plate", "");
        if (!Good(n)) { n = New(System.DateTime.Now, new System.Random()); PlayerPrefs.SetString("plate", n); PlayerPrefs.Save(); }
        Say(n);
    }
    void OnDestroy() { Gone(white); Gone(yellow); }
    static void Gone(Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    public void Say(string n)
    {
        Number = n;
        Gone(white); Gone(yellow);
        Put(front, white = Draw(n, new Color32(236, 237, 232, 255)));
        Put(back, yellow = Draw(n, new Color32(246, 190, 0, 255)));
    }
    static void Put(Renderer r, Texture t) { var b = new MaterialPropertyBlock(); b.SetTexture("_MainTex", t); r.SetPropertyBlock(b); }

    // two points to the millimetre: letters 50 wide, 11 between them, 33 between the two halves
    public static Texture2D Draw(string n, Color32 ground)
    {
        font ??= Resources.Load<TextAsset>("plate").bytes;
        var p = new Color32[Wide * High];
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                // a dark line where the edge of the sheet is
                int e = Mathf.Min(Mathf.Min(x, Wide - 1 - x), Mathf.Min(y, High - 1 - y));
                p[y * Wide + x] = e < 3 ? new Color32((byte)(ground.r / 2), (byte)(ground.g / 2), (byte)(ground.b / 2), 255) : ground;
            }
        int all = -22;
        foreach (char c in n) all += c == ' ' ? 44 : Glyph + 22;
        int at = (Wide - all) / 2, foot = (High - Tall) / 2;
        foreach (char c in n)
        {
            if (c == ' ') { at += 44; continue; }
            int g = Letters.IndexOf(c) * Glyph * Tall;
            for (int y = 0; y < Tall; y++)
                for (int x = 0; x < Glyph; x++)
                {
                    int a = font[g + (Tall - 1 - y) * Glyph + x], q = (foot + y) * Wide + at + x;
                    if (a > 0) p[q] = Color32.Lerp(p[q], new Color32(9, 9, 10, 255), a / 255f);
                }
            at += Glyph + 22;
        }
        var t = new Texture2D(Wide, High, TextureFormat.RGBA32, true) { name = "plate " + n, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        t.SetPixels32(p);
        t.Apply(true, true);
        return t;
    }
}
