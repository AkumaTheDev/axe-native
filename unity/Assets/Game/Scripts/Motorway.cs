using System.Collections.Concurrent;
using UnityEngine;

// The M1: it runs north and south a hundred metres east of the shop, after the cross-section of CD 127 and a third larger, as the other roads
// are: on either side three lanes, a hard strip and a hard shoulder, between them the central reserve with its concrete barrier. It lies in a
// cutting, and the roads that go east cross it on bridges. At every fourth of them slip roads lead down to it. Tarmac is laid in Carriageway.cs.
public static class Motorway
{
    public const float Lane = 4.87f, Strip = .93f, Shoulder = 4.4f, Inner = 2.65f, Lanes = Inner + Strip, Outer = Lanes + 3 * Lane, Half = Outer + Shoulder, Verge = 2.4f;
    // how far under the road that crosses it, how steep its banks are, and how far off anything of it may be
    public const float Under = 7.4f, Bank = .5f, Reach = 105, Middle = 156, Fall = .018f;
    // the slip roads: half as wide, where they meet the other road, how long they are
    public const float Slip = 3.2f, Foot = 50, Long = 275;
    // a bridge: so many bays of 3.9 m to either side, and so far it reaches
    public const int Bays = 10;
    public const float End = Bays * 3.9f;
    const int Every = 4;

    static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    public static float X(float z) => Middle + 11 * Mathf.Sin(z / 260 + .7f) + 5 * Mathf.Sin(z / 118 + 2.1f);
    public static float Slope(float z) => 11 / 260f * Mathf.Cos(z / 260 + .7f) + 5 / 118f * Mathf.Cos(z / 118 + 2.1f);
    public static Vector2 At(float z, float off) { float k = Slope(z), n = 1 / Mathf.Sqrt(1 + k * k); return new Vector2(X(z) + off * n, z - off * n * k); }
    // how far right of its middle as one drives north, and where along it
    public static bool On(float x, float z, out float off, out float along)
    {
        off = along = 0;
        if (Mathf.Abs(x - Middle) > Reach) return false;
        float t = z, k = 0, n = 1;
        for (int i = 0; i < 2; i++) { k = Slope(t); n = 1 / Mathf.Sqrt(1 + k * k); t += ((x - X(t)) * k + (z - t)) * n * n; }
        k = Slope(t); n = 1 / Mathf.Sqrt(1 + k * k);
        off = ((x - X(t)) - (z - t) * k) * n;
        along = t;
        return true;
    }

    // ---- where the roads that go east cross it
    public struct Over { public Vector2 at; public float level; }
    static readonly ConcurrentDictionary<int, Over> overs = new ConcurrentDictionary<int, Over>();
    public static Over Cross(int b)
    {
        if (overs.TryGetValue(b, out var o)) return o;
        float z = Roads.Z(b, Middle), x = 0;
        for (int i = 0; i < 24; i++) { x = X(z); z = Roads.Z(b, x); }
        o.at = new Vector2(x, z);
        o.level = Roads.Level(o.at);
        return overs.GetOrAdd(b, o);
    }
    public static bool Junction(int b) => b % Every == 0;
    // how high it runs: under each bridge deep enough, and evenly from one to the next
    public static float Level(float z)
    {
        int b = Roads.Line(true, Middle, z);
        if (Cross(b).at.y > z) b--;
        var lo = Cross(b); var hi = Cross(b + 1);
        return Mathf.Lerp(lo.level, hi.level, Ease((z - lo.at.y - 40) / (hi.at.y - lo.at.y - 80))) - Under;
    }

    // ---- a slip road: side 1 east of it, -1 west; way 1 north of the bridge, -1 south of it. s: metres from the middle of the road above
    static readonly ConcurrentDictionary<long, Vector3> feet = new ConcurrentDictionary<long, Vector3>();
    // where it meets that road: x, z, height
    public static Vector3 FootOf(int b, int side)
    {
        long key = Land.Key(b, side);
        if (feet.TryGetValue(key, out var f)) return f;
        float z = Cross(b).at.y, x = 0;
        for (int i = 0; i < 24; i++) { x = At(z, side * Foot).x; float own = Roads.Z(b, x); z += own - At(z, side * Foot).y; }
        return feet.GetOrAdd(key, new Vector3(x, z, Roads.Level(new Vector2(x, Roads.Z(b, x)))));
    }
    public static float OffOf(float s) => Mathf.Lerp(Foot, Outer + Slip, Ease((s - 15) / (Long - 15)));
    // it opens in a curve to the road above
    public static float HalfOf(float s) { float e = Mathf.Clamp01((s - Roads.Half) / 7); return Slip + 7 * (1 - Mathf.Sqrt(Mathf.Max(0, 1 - (1 - e) * (1 - e)))); }
    public static float HeightOf(float s, float foot, float z) => Mathf.Lerp(Level(z) - (Half - Inner) * Fall, foot, Ease((OffOf(s) - 26) / (Foot - 26)));
    // the slip this place is nearest to: how far from its middle, and where along it
    public static bool Slips(float off, float along, out int b, out int side, out int way, out float s, out float e)
    {
        b = Roads.Line(true, Middle, along); side = off < 0 ? -1 : 1; way = 1; s = e = 0;
        // (between two junctions the nearer one)
        b = Mathf.RoundToInt(b / (float)Every) * Every;
        if (Mathf.Abs(along - Cross(b).at.y) > Long + 30) return false;
        s = along - FootOf(b, side).y;
        // (its foot is told by its own z; along the motorway that is a little further on)
        if (s < 0) { way = -1; s = -s; }
        if (s > Long) return false;
        e = Mathf.Abs(off) - OffOf(s);
        return true;
    }

    // what is painted beside the left lane: Outer an edge line, 0 a broken one where one may leave or join, and more than Outer how far out the
    // slip road's own line has come: between the two are chevrons
    public static float Gore(int side, float along)
    {
        int b = Mathf.RoundToInt(Roads.Line(true, Middle, along) / (float)Every) * Every;
        float s = Mathf.Abs(along - FootOf(b, side).y);
        return s > Long + 55 || s < 60 ? Outer : s > Long - 26 ? 0 : Mathf.Min(Half + .6f, OffOf(s) - Slip);
    }

    // ---- the ground: h is how high it would be without it
    static float Cut(float h, float level, float beyond, float steep) => beyond <= 0 ? level : Mathf.Clamp(h, level - beyond * steep, level + beyond * steep);
    public static float H(float x, float z, float h)
    {
        if (!On(x, z, out float off, out float along)) return h;
        float a = Mathf.Abs(off), level = Level(along), wild = h;
        if (a < Half + Verge + 60) h = Cut(h, level - Mathf.Clamp(a - Inner, 0, Half - Inner) * Fall, a - Half - Verge, Bank);
        // at the ends of a bridge the bank comes up to the road, as wide as the bridge, and falls away under it and to its sides; where the
        // bridge lies on its wall there is a step down
        if (a > End - 16 && h < wild)
        {
            Across(x, z, out float beside, out float under);
            float aside = Mathf.Max(0, beside - 9.8f);
            under = Mathf.Max(0, under);
            h = Mathf.Max(h, wild - .67f * Mathf.Sqrt(aside * aside + under * under) - 1.2f * Mathf.Clamp01((under - 1.3f) / .7f));
        }
        if (a > Half + .2f && Slips(off, along, out int b, out int side, out _, out float s, out float e) && s > Roads.Half + Roads.Verge)
        {
            float half = HalfOf(s) + 1, y = HeightOf(s, FootOf(b, side).z, along), d = Mathf.Abs(e) - half;
            // near the road above it lies as that road's own edge does, as far out as the bank at the bridge's end is wide
            float w = Ease((s - 13) / 10);
            if (d < 40) h = Mathf.Lerp(h, Cut(h, y, d, .7f), w);
        }
        return h;
    }
    // how far outside its tarmac this is
    public static float Off(float x, float z)
    {
        if (!On(x, z, out float off, out float along)) return 99;
        float o = Mathf.Abs(off) - Half;
        if (o > 0 && Slips(off, along, out _, out _, out _, out float s, out float e)) o = Mathf.Min(o, Mathf.Abs(e) - HalfOf(s));
        return o;
    }
    // is this where a road goes over it: from one end of the bridge to the other
    // the banks at its ends, with the rails that lead to it: no tree stands there
    public static bool Led(float x, float z)
    {
        if (Mathf.Abs(x - Middle) > Reach) return false;
        Across(x, z, out float beside, out float under);
        return under > -22 && beside < 11.5f;
    }
    public static bool Spans(float x, float z)
    {
        if (Mathf.Abs(x - Middle) >= Reach) return false;
        Across(x, z, out _, out float under);
        return under > 0;
    }
    // how far beside the middle of the road that crosses there, and how far inside the end of its bridge: measured square to that road, as the
    // bridge ends, for it may cross at a slant
    static void Across(float x, float z, out float beside, out float under)
    {
        int c = Roads.Line(true, x, z);
        float at = x;
        for (int i = 0; i < 2; i++) { float s = Roads.Slope(true, c, at); at += ((x - at) + (z - Roads.Z(c, at)) * s) / (1 + s * s); }
        float dx = x - at, dz = z - Roads.Z(c, at);
        beside = Mathf.Sqrt(dx * dx + dz * dz);
        under = End - Mathf.Abs(at - Cross(c).at.x);
    }
}
