using System.Collections.Concurrent;
using UnityEngine;

// The roads of the endless forest: country roads that wind through it, one past the shop, and a roundabout wherever two of them meet. Like the
// rest of the land they come from the coordinates alone. Everything is a third larger than in Britain, as the car is.
public static class Roads
{
    // half the tarmac, the level strip beside it, and how far the ground takes to come back to its own height
    public const float Half = 4.35f, Verge = 1.4f, Ease = 15;
    // how far over the ground the tarmac lies; a kerb's height; the ring's outer edge and its island
    public const float Over = .03f, Kerb = .14f, Ring = 17.5f, Isle = 7.4f;
    const float West = 208, North = 312, First = 52, FirstZ = 58, Swing = 12.1f;

    static float Wave(int k, float t) { float p = k * 1.7f + .6f; return 9 * Mathf.Sin(t / 52 + p) + 3 * Mathf.Sin(t / 23 + p * 2.1f); }
    static float S(float x) { x = Mathf.Clamp01(x); return x * x * x * (x * (x * 6 - 15) + 10); }
    // the middle of a road: those that go north, and those that go east. The one past the shop comes close to where he starts
    public static float X(int a, float z)
    {
        float x = First + West * a + Wave(a, z);
        return a != 0 ? x : Mathf.Lerp(x, 17, S((z + 140) / 105) * S((150 - z) / 112));
    }
    public static float Z(int b, float x) => FirstZ + North * b + Wave(b * 7 + 3, x);
    public static float Middle(bool east, int k, float t) => east ? Z(k, t) : X(k, t);
    public static float Slope(bool east, int k, float t) => (Middle(east, k, t + .5f) - Middle(east, k, t - .5f));
    // which one is nearest
    public static int Line(bool east, float x, float z) => Mathf.RoundToInt(east ? (z - FirstZ) / North : (x - First) / West);

    // where a place is on a road: how far right of its middle, and the middle beside it. False when it is out of reach
    public struct Place { public float off, along; public Vector2 mid, way; public int line; public bool east; }
    public static bool On(bool east, float x, float z, float reach, out Place p)
    {
        p = new Place { east = east, line = Line(east, x, z) };
        float t = east ? x : z, side = east ? z : x;
        if (Mathf.Abs(side - (east ? FirstZ + North * p.line : First + West * p.line)) > Swing + reach * 1.2f + (!east && p.line == 0 ? 36 : 0)) return false;
        float m = Middle(east, p.line, t);
        if (Mathf.Abs(side - m) > reach * 1.35f) return false;
        float k = Slope(east, p.line, t), n = 1 / Mathf.Sqrt(1 + k * k), d = (side - m) * n;
        // the foot of the perpendicular
        t += d * n * k;
        m = Middle(east, p.line, t);
        p.along = t;
        p.mid = east ? new Vector2(t, m) : new Vector2(m, t);
        p.way = east ? new Vector2(n, k * n) : new Vector2(k * n, n);
        p.off = east ? -d : d;
        return Mathf.Abs(d) <= reach;
    }

    static readonly ConcurrentDictionary<long, Vector2> rings = new ConcurrentDictionary<long, Vector2>();
    // (asked thousands of times a second: finding one that is known makes no rubbish)
    public static Vector2 Cross(int a, int b) => rings.TryGetValue(Land.Key(a, b), out var at) ? at : Crossed(a, b);
    static Vector2 Crossed(int a, int b)
    {
        float x = X(a, FirstZ + North * b), z = 0;
        for (int i = 0; i < 24; i++) { z = Z(b, x); x = X(a, z); }
        return rings.GetOrAdd(Land.Key(a, b), new Vector2(x, z));
    }
    // every other junction is a crossroads with traffic lights (the one by the shop keeps its roundabout): the same as a ring, but that its
    // middle is small and has no island. What is asked about a ring counts from its edge, so it is told as if it were as large as the others
    public const float Box = 8;
    public static bool Lit(int a, int b) => ((a + b) & 1) != 0;
    public static bool Lit(Vector2 mid) => Lit(Line(false, mid.x, mid.y), Line(true, mid.x, mid.y));
    public static float Size(Vector2 mid) => Lit(mid) ? Box : Ring;
    // the ways over its four roads, counted from the edge of its middle
    public const float Walk = 10.4f;
    // how far it is from the middle of the nearest roundabout
    public static float Round(float x, float z, out Vector2 mid)
    {
        int b = Line(true, x, z), a = Line(false, x, z);
        mid = Vector2.zero;
        if (Mathf.Abs(z - FirstZ - North * b) > Swing + 90) return 999;
        mid = Cross(a, b);
        return Mathf.Sqrt((x - mid.x) * (x - mid.x) + (z - mid.y) * (z - mid.y)) + (Lit(a, b) ? Ring - Box : 0);
    }
    // half the tarmac here: it opens like a trumpet towards a roundabout
    public static float Wide(float round) => Half + 2.4f * S((Ring + 13 - round) / 13);
    // (by the middle of the road beside a place, as its kerbs are laid: by the place itself the ground rose up to 35 cm beside the kerb)
    static float Beside(in Place p) => Round(p.mid.x, p.mid.y, out _);
    public static Vector2 At(bool east, int line, float t) { float m = Middle(east, line, t); return east ? new Vector2(t, m) : new Vector2(m, t); }
    // (painted: where its yellow lines run, on past where it is let down)
    // is there a kerb: round the roundabouts, and past the shop (0 to 1, let down at its ends)
    public static float Kerbed(bool east, int line, float along, float round, bool painted = false)
    {
        float k = Mathf.Clamp01((Ring + 24 - round) / 2);
        // (let down where one walks over by the lights)
        if (!painted && Mathf.Abs(round - Ring - Walk) < 2.6f && Lit(At(east, line, along))) return 1 - .92f * Mathf.Clamp01((2.6f - Mathf.Abs(round - Ring - Walk)) / 1.2f);
        // (and let down where the vans come out of the warehouse's yard)
        if (!east && line == 0 && Mathf.Abs(along - Land.WayOut) < 5.2f) return .08f + .92f * Mathf.Clamp01((Mathf.Abs(along - Land.WayOut) - 3.6f) / 1.4f);
        if (!east && line == 0) k = Mathf.Max(k, Mathf.Clamp01((along + 26) / 2) * Mathf.Clamp01((38 - along) / 2)) * (painted ? 1 : 1 - .92f * Mathf.Clamp01((2.6f - Mathf.Abs(along - Crossing)) / 1.2f));
        // (and as far along both its roads as the paving of the second shop goes: where the kerb ended before that, a strip of sunken soil lay open beside the slabs)
        if (east ? line == 2 : line == -1)
        {
            void Along(float from, float to) => k = Mathf.Max(k, Mathf.Clamp01((along - from) / 2) * Mathf.Clamp01((to - along) / 2));
            Along((east ? Land.TwoAt.x : Land.TwoAt.y) - 10, (east ? Land.TwoAt.x + Land.TwoHalf.x : Land.TwoAt.y + Land.TwoHalf.y) + 2.8f);
            // (and the donut shop's, across from it)
            // (and the mall's, along its car park; let down where one drives in and out)
            if (east) { Along(Land.MallAt.x - Land.MallHalf.x - 2.8f, Land.MallAt.x + Land.MallHalf.x + 2.8f); float way = Mathf.Abs(Mathf.Abs(along - Land.MallAt.x) - MallWay); if (!painted && way < 5.4f) k = Mathf.Min(k, .08f + .92f * Mathf.Clamp01((way - 4) / 1.4f)); }
            if (east) Along(Land.DipAt.x - 10, Land.DipAt.x + Land.DipHalf.x + 2.8f); else Along(Land.DipAt.y - Land.DipHalf.y - 2.8f, Land.DipAt.y + 10);
            // (and the burger place's)
            if (east) Along(Land.KingAt.x - Land.KingHalf.x - 2.8f, Land.KingAt.x + 10); else Along(Land.KingAt.y - 10, Land.KingAt.y + Land.KingHalf.y + 2.8f);
        }
        return k;
    }

    // the pavement by the shop (Paving.cs): from here to there along the road, and west of its kerb to behind the shop; the kerb is let down
    // at the crossing, straight across from the shop's door
    public const float PaveFrom = 10.8f, PaveTo = 37.2f, PaveWest = -19.8f, Crossing = 17.4f;
    public static readonly Vector2 PaveMid = new Vector2(-3, 24);
    // (looked up in a list that is made once: near the roundabout it follows the rounded corner)
    const float EdgeFrom = PaveFrom - 13, EdgeStep = .3f;
    static readonly System.Lazy<float[]> edges = new System.Lazy<float[]>(() =>
    {
        var e = new float[Mathf.CeilToInt((PaveTo + 13 - EdgeFrom) / EdgeStep) + 2];
        for (int i = 0; i < e.Length; i++)
        {
            float z = EdgeFrom + i * EdgeStep, x = X(0, z);
            x -= Wide(Round(x, z, out _));
            for (int k = 0; k < 6; k++) x += Off(x, z);
            e[i] = x;
        }
        return e;
    });
    // the one across the road, before the clothes store: from its kerb to the store's own step, and on along the road to the corner
    public const float FarFrom = 9.6f, FarTo = PaveTo, FarEast = 25.75f;
    public static readonly Vector2 FarMid = new Vector2(23.6f, 23);
    static readonly System.Lazy<float[]> fars = new System.Lazy<float[]>(() =>
    {
        var e = new float[Mathf.CeilToInt((PaveTo + 13 - EdgeFrom) / EdgeStep) + 2];
        for (int i = 0; i < e.Length; i++)
        {
            float z = EdgeFrom + i * EdgeStep, x = X(0, z);
            x += Wide(Round(x, z, out _));
            for (int k = 0; k < 6; k++) x -= Off(x, z);
            e[i] = x;
        }
        return e;
    });
    public static float FarEdge(float z) => Edge_(fars.Value, z);
    // how far back it goes: never less than a footway's width, where the road opens into the roundabout
    public static float FarBack(float z) => Mathf.Max(FarEast, FarEdge(z) + 3.2f);
    public static float PaveEdge(float z) => Edge_(edges.Value, z);
    static float Edge_(float[] e, float z)
    {
        float at = Mathf.Clamp((z - EdgeFrom) / EdgeStep, 0, e.Length - 1.001f);
        int i = (int)at;
        return Mathf.Lerp(e[i], e[i + 1], at - i);
    }
    // the one round the second Zabubus shop: from the footways of its two roads to the house
    static float Corner(float x, float z)
    {
        float Edge(bool east, int line, float t) { float m = Middle(east, line, t); return m + Wide(Round(east ? t : m, east ? m : t, out _)) + Foot; }
        return Mathf.Max(Mathf.Max(x - Land.TwoAt.x - Land.TwoHalf.x, z - Land.TwoAt.y - Land.TwoHalf.y), Mathf.Max(Edge(false, -1, z) - x, Edge(true, 2, x) - z));
    }
    // and the donut shop's, south of the same road
    static float Corner2(float x, float z)
    {
        float y = Middle(false, -1, z), m = Middle(true, 2, x), west = y + Wide(Round(y, z, out _)) + Foot, north = m - Wide(Round(x, m, out _)) - Foot;
        return Mathf.Max(Mathf.Max(x - Land.DipAt.x - Land.DipHalf.x, Land.DipAt.y - Land.DipHalf.y - z), Mathf.Max(west - x, z - north));
    }
    // and the burger place's, north of that road and west of the other
    static float Corner4(float x, float z)
    {
        float y = Middle(false, -1, z), m = Middle(true, 2, x), east = y - Wide(Round(y, z, out _)) - Foot, south = m + Wide(Round(x, m, out _)) + Foot;
        return Mathf.Max(Mathf.Max(Land.KingAt.x - Land.KingHalf.x - x, z - Land.KingAt.y - Land.KingHalf.y), Mathf.Max(x - east, south - z));
    }
    // where the way in and the way out of the mall's car park are, from its middle
    public const float MallWay = 36;
    // the south side of the road by the mall, behind its footway: as far south as it comes between these
    public static float South(float from, float to) { float z = 9999; for (float x = from; x <= to; x += 1) z = Mathf.Min(z, FootSouth(x)); return z - .5f; }
    public static float FootSouth(float x) { float m = Middle(true, 2, x); return m - Wide(Round(x, m, out _)) - Foot; }
    // the pavement before its car park
    static float Corner3(float x, float z) => Mathf.Max(Mathf.Abs(x - Land.MallAt.x) - Land.MallHalf.x, Mathf.Max(Land.MallAt.y + Land.MallHalf.y - z, z - FootSouth(x)));
    // how far outside it this is
    public static float Paved(float x, float z)
    {
        if (x > -310 && x < -90 && z > 625 && z < 750) return Mathf.Min(x > -190 ? Mathf.Min(Corner(x, z), Corner2(x, z)) : 99, x < -150 ? Mathf.Min(Corner3(x, z), Corner4(x, z)) : 99);
        if (z < FarFrom - 12 || z > PaveTo + 12 || x < PaveWest - 12 || x > 44) return 99;
        return Mathf.Min(Mathf.Max(Mathf.Max(PaveWest - x, x - PaveEdge(z)), Mathf.Max(PaveFrom - z, z - PaveTo)),
            Mathf.Max(Mathf.Max(FarEdge(z) - x, x - FarBack(z)), Mathf.Max(FarFrom - z, z - FarTo)));
    }

    // how far outside the tarmac this is; below nothing on it, 99 where no road is near
    public static float Off(float x, float z)
    {
        float r = Round(x, z, out _), m = Motorway.Off(x, z);
        return Mathf.Min(m, r < Isle ? Isle - r : Mathf.Max(Isle - r, Mouth(x, z)));
    }

    // where a road runs into a ring, or into another road, the corner between them is rounded: this far before it their edges leave their own line
    public const float Bow = 7;
    // two edges in one: how far outside, and which way out lies
    static Vector3 Join(Vector3 a, Vector3 b)
    {
        if (a.x > b.x) (a, b) = (b, a);
        float h = Bow - (b.x - a.x);
        if (h <= 0) return a;
        float w = h / (2 * Bow);
        return new Vector3(a.x - h * h / (4 * Bow), Mathf.Lerp(a.y, b.y, w), Mathf.Lerp(a.z, b.z, w));
    }
    // how far outside the tarmac, as if the ring had no island; sharp: before its corners are rounded
    public static float Mouth(float x, float z, bool sharp = false)
    {
        float r = Round(x, z, out var mid), least = r > 90 ? 99 : r - Ring;
        float far = Mathf.Max(.001f, Mathf.Sqrt((x - mid.x) * (x - mid.x) + (z - mid.y) * (z - mid.y)));
        Vector3 ring = r > 90 ? new Vector3(99, 0, 0) : new Vector3(r - Ring, (x - mid.x) / far, (z - mid.y) / far), road = default;
        bool any = false;
        for (int k = 0; k < 2; k++)
        {
            if (!On(k == 1, x, z, 34, out var p)) continue;
            float s = p.off > 0 ? 1 : -1;
            var one = new Vector3(Mathf.Abs(p.off) - Wide(Beside(p)), p.way.y * s, -p.way.x * s);
            least = Mathf.Min(least, one.x);
            road = any ? Join(road, one) : one;
            any = true;
        }
        if (sharp) return least;
        if (any) ring = r > 90 ? road : Join(ring, road);
        return ring.x > 0 ? ring.x / Mathf.Max(.3f, Mathf.Sqrt(ring.y * ring.y + ring.z * ring.z)) : ring.x;
    }
    // the way out of it
    public static Vector2 Out(Vector2 p) { const float e = .05f; return new Vector2(Mouth(p.x + e, p.y) - Mouth(p.x - e, p.y), Mouth(p.x, p.y + e) - Mouth(p.x, p.y - e)).normalized; }
    // a place beside the road, this far behind its edge, also where that is rounded
    public static Vector2 Aside(Vector2 mid, Vector2 outward, float behind)
    {
        Vector2 at = mid + outward * (Wide(Round(mid.x, mid.y, out _)) + behind);
        for (int i = 0; i < 10; i++) { float o = Off(at.x, at.y); if (o > behind - .01f) break; at += outward * (behind - o); }
        return at;
    }

    // the lie of the land without its small humps: that is how a road runs
    // (the mean of its swells 34 m and 60 m about: no hill is steeper than a road may be)
    public static float Low(Vector2 p)
    {
        float s = Land.Broad(p.x, p.y);
        for (int i = 0; i < 6; i++) { float a = i * 1.0472f, r = (i & 1) == 0 ? 34 : 60; s += Land.Broad(p.x + Mathf.Cos(a) * r, p.y + Mathf.Sin(a) * r); }
        return s / 7;
    }

    // how high a road runs: with that, but level with the shop and the warehouse where it passes them, or its banks would reach in at their doors
    static float Away(Vector2 p, Vector2 at, Vector2 half) { float x = Mathf.Max(0, Mathf.Abs(p.x - at.x) - half.x), z = Mathf.Max(0, Mathf.Abs(p.y - at.y) - half.y); return Mathf.Sqrt(x * x + z * z); }
    public static float Level(Vector2 p)
    {
        float shop = 1 - S((Away(p, Land.Shop, Land.ShopHalf) - 24) / 55), ware = 1 - S((Away(p, Land.Grounds.at, Land.Grounds.half) - 10) / 32), two = 1 - S((Mathf.Min(Away(p, Land.MallAt, Land.MallHalf), Mathf.Min(Away(p, Land.KingAt, Land.KingHalf), Mathf.Min(Away(p, Land.TwoAt, Land.TwoHalf), Away(p, Land.DipAt, Land.DipHalf)))) - 14) / 60);
        if (shop >= 1 && ware <= 0) return Land.ShopHeight;
        float h = shop > 0 ? Mathf.Lerp(Low(p), Land.ShopHeight, shop) : Low(p);
        if (two > 0) h = Mathf.Lerp(h, Land.TwoRoad, two);
        return ware > 0 ? Mathf.Lerp(h, Land.WareHeight, ware) : h;
    }

    // the ground where a road runs: cut into the hill or banked up, a little higher in the middle so that the rain runs off
    // (hold: how much of this is a place's own level plot, which the road's banks leave alone)
    // (over: as it would be without the motorway, for the bridges that lead over that)
    public static float H(float x, float z, float wild, float hold, bool over = false)
    {
        float h = H_(x, z, wild, hold);
        return over ? h : Motorway.H(x, z, h);
    }
    static float H_(float x, float z, float wild, float hold)
    {
        const float Reach = Half + Verge + Ease + 3;
        float r = Round(x, z, out var mid), sum = 0, all = 0, most = 0, lift = 0, kerb = 1, beside = r < Ring + 22 ? Mouth(x, z) : 99;
        // (a place's plot begins behind the footway, also where that goes round a corner)
        float Bank(float beyond) => (1 - S(beyond / Ease)) * (1 - hold * S(Mathf.Min(beyond, beside - Verge) / 3));
        for (int k = 0; k < 2; k++)
        {
            if (!On(k == 1, x, z, Reach, out var p)) continue;
            float near = Beside(p), d = Mathf.Abs(p.off), half = Wide(near), w = Bank(d - half - Verge);
            if (w <= 0) continue;
            float high = Kerbed(p.east, p.line, p.along, near), edge = high * Kerb * S((Mathf.Min(beside, d - half) + .05f) / .35f);
            sum += Level(p.mid) * w * w; all += w * w;
            if (w > most) { most = w; kerb = high; lift = edge - Mathf.Min(d, half) * .018f; }
        }
        float level = all > 0 ? sum / all + lift : wild;
        if (r < Ring + 22)
        {
            // the ring lies level; its island is a low mound
            float w = (1 - S((r - Ring - 1) / 18)) * (1 - hold * S((Mathf.Min(r - Ring, beside) - 1) / 3)), own = Level(mid) - Half * .018f;
            if (r < Isle) own += Kerb * S((Isle - r + .05f) / .35f) + .45f * S((Isle - r) / Isle);
            else if (beside > 0) own += (Lit(mid) ? kerb : 1) * Kerb * S((beside + .05f) / .35f);
            level = all > 0 ? Mathf.Lerp(level, own, r < Ring ? 1 : w) : own;
            most = Mathf.Max(most, w);
        }
        return Mathf.Lerp(wild, level, most);
    }
    // how far outside all that is laid there: the tarmac, and behind a kerb its footway
    public const float Foot = 1.2f;
    public static float Edge(float x, float z)
    {
        float r = Round(x, z, out _), best = r > 90 ? 99 : r <= Isle ? Isle - r - Foot : r < Ring ? -Mathf.Min(r - Isle, Ring - r) : (r < Ring + 22 ? Mouth(x, z) : r - Ring) - Foot;
        if (r < Ring) return best;
        best = Mathf.Min(best, Mathf.Min(Paved(x, z), Motorway.Off(x, z) - .3f));
        for (int k = 0; k < 2; k++) if (On(k == 1, x, z, 30, out var p)) best = Mathf.Min(best, Mathf.Abs(p.off) - Wide(r = Beside(p)) - (Kerbed(p.east, p.line, p.along, r) > .02f ? Foot : .25f));
        return best;
    }
    // the tarmac lies this much over the ground, and the ground that is seen dips under it
    public static float Lift(float x, float z) => Off(x, z) < .05f ? Over : 0;
    public static float Sink(float x, float z) => Edge(x, z) < -.1f ? .08f : 0;
}
