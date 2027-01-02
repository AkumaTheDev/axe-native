using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;

// The shape of the endless forest: how high the ground is anywhere, where every tree grows, and where the places are. All of it
// comes from the coordinates alone, so the same spot is always the same. All of it may be asked on any thread at once.
public static class Land
{
    public const float Chunk = 16, TreeCell = 16f / 3;
    public enum Place { None, Shop, Fort, Lookout, Warehouse, Store, Yard, Two, Dippin, King, Street, Room }
    public class Spot { public Place place; public Vector2 at; public Vector2 half; public int turn; public float height, edge = Edge; public long id; }

    // numbers that look like chance but are always the same for the same seed
    public struct Dice
    {
        uint s;
        public Dice(int a, int b, int c) { s = (uint)(a * 73856093 ^ b * 19349663 ^ c * 83492791) ^ 0x9E3779B9; for (int i = 0; i < 4; i++) Next(); }
        uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; if (s == 0) s = 1; return s; }
        public float One => (Next() & 0xFFFFFF) / 16777216f;
        public float In(float a, float b) => a + (b - a) * One;
        public int Of(int n) => (int)(Next() % (uint)n);
        public Vector2 Round(float r) { float a = One * 6.2831853f, d = r * Mathf.Sqrt(One); return new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d); }
    }

    public static float Noise(float x, float z, float f, float ox, float oz) => Mathf.PerlinNoise(x * f + ox + 1000, z * f + oz + 1000);

    // only its broad swells: a road follows these and is cut through the rest
    public static float Broad(float x, float z)
    {
        float far = Mathf.SmoothStep(0, 1, (Mathf.Sqrt(x * x + z * z) - 18) / 60);
        return ((Noise(x, z, .0105f, 3.3f, 7.7f) - .5f) * 17 + (Noise(x, z, .031f, 11.1f, 2.2f) - .5f) * 1.5f) * far;
    }
    static float Wild(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        float far = Mathf.SmoothStep(0, 1, (r - 18) / 60);
        return (Noise(x, z, .0105f, 3.3f, 7.7f) - .5f) * 17 * far
             + (Noise(x, z, .031f, 11.1f, 2.2f) - .5f) * 4.5f * far
             + (Noise(x, z, .09f, 40, 70) - .5f) * 2.4f * Mathf.Clamp01((r - 2) / 8)
             + (Noise(x, z, .6f, 9, 3) - .5f) * .14f * Mathf.Clamp01(r / 2);
    }

    // the places: one in most squares of the forest this wide, those round the start always the same
    const float Square = 104, Edge = 13;
    static readonly ConcurrentDictionary<long, Spot> spots = new ConcurrentDictionary<long, Spot>();
    public static long Key(int a, int b) => (long)a << 32 | (uint)b;

    // the dispensary's door, straight ahead of where he starts
    public static readonly Vector2 Door = new Vector2(.4f, 21);
    // the open corner of its plot before the door
    public static bool Yard(Spot s, float x, float z) => x > s.at.x + 5.7f && z < s.at.y - 5f;

    public static readonly Vector2 Yards = new Vector2(.4f, -30.5f);
    // the two places the first road passes close by: it runs at their height there (Roads.Level), and that is one and the same for both, or the
    // road fell 63 cm between them and the pavements before the shop and the store with it
    public static readonly Vector2 Shop = Door + new Vector2(-6.62f, 4.39f), ShopHalf = new Vector2(12.7f, 10.7f), WareHalf = new Vector2(7.7f, 11.2f);
    public static readonly float WareHeight = Wild(Yards.x, Yards.y), ShopHeight = WareHeight;
    // the clothes store, across the road from the dispensary's door, its front to the road and a pavement before it as wide as a street of shops
    // has (Paving.cs). Its bank is short: the fort stands close behind it
    public static readonly Spot Store = new Spot { place = Place.Store, at = new Vector2(33.1f, Roads.Crossing), half = new Vector2(7.5f, 7.7f), turn = 90, height = ShopHeight, edge = 5.5f, id = Key(1 << 20, 0) };
    // the fenced yard the warehouse stands in (blender/yard.py): from the road to well into the wood, a way in at its south and one out at its north
    public static readonly Spot Grounds = new Spot { place = Place.Yard, at = new Vector2(-11.5f, -32), half = new Vector2(22.5f, 28), turn = 0, height = WareHeight, edge = 11, id = Key(1 << 20, 1) };
    // the second Zabubus shop: a corner house by the crossroads far up the road (blender/two.py), its doors to the crossing; paving goes from it
    // to both roads (Paving.cs). The roads run level past it, a kerb's height under it
    public static readonly Vector2 TwoAt = new Vector2(-129.4f, 712.8f), TwoHalf = new Vector2(16.5f, 12.7f);
    // (their floors a hand's breadth over the road: as high as a footway is behind its kerb, so that the paving from there to their doors lies level)
    public static readonly float TwoRoad = Roads.Low(TwoAt), TwoFloor = TwoRoad + .045f;
    public static readonly Spot Two = new Spot { place = Place.Two, at = TwoAt, half = TwoHalf, turn = 0, height = TwoFloor, edge = 12, id = Key(1 << 20, 2) };
    // Dippin' Donuts (blender/dn.py): across the road from it, at the same crossroads, its doors and its name to that road
    public static readonly Vector2 DipAt = new Vector2(-132.5f, 664f), DipHalf = new Vector2(13f, 14.5f);
    public static readonly Spot Dip = new Spot { place = Place.Dippin, at = DipAt, half = DipHalf, turn = 0, height = TwoFloor, edge = 12, id = Key(1 << 20, 3) };
    // Schizo King, the burger place (blender/king.py): the fourth corner of those crossroads, its doors south to the road
    public static readonly Vector2 KingAt = new Vector2(-186, 715.7f), KingHalf = new Vector2(12.5f, 18);
    public static readonly Spot King = new Spot { place = Place.King, at = KingAt, half = KingHalf, turn = 180, height = TwoFloor, edge = 12, id = Key(1 << 20, 5) };
    // the high street (blender/street.py, High.cs): west of the same crossroads, one end at the road's footway, from there south. Its shops are places of their own
    public static readonly Vector2 StreetHalf = new Vector2(44, 64.9f), StreetAt = new Vector2(-232, Roads.South(-276, -188) - StreetHalf.y);
    public static readonly Spot Street = new Spot { place = Place.Street, at = StreetAt, half = StreetHalf, turn = 270, height = TwoFloor, edge = 12, id = Key(1 << 20, 4) };
    public const float Slab = .1f, WayIn = -50.5f, WayOut = -8.5f;
    // on one of its two ways to the road
    public static bool Way(float x, float z) => x > Grounds.at.x + Grounds.half.x - 1 && x < 14.2f && (Mathf.Abs(z - WayIn) < 4.6f || Mathf.Abs(z - WayOut) < 3.8f);
    // how far in front of its middle the warehouse's front wall stands
    public const float Front = 7.5f;

    static Spot At(int a, int b)
    {
        long k = Key(a, b);
        if (spots.TryGetValue(k, out var s)) return s;
        var d = new Dice(a, b, 77);
        s = new Spot { id = k, at = new Vector2(a * Square + d.In(-14, 14), b * Square + d.In(-14, 14)), turn = d.Of(4) * 90 };
        float roll = d.One;
        s.place = roll < .38f ? Place.Fort : roll < .72f ? Place.Lookout : Place.None;
        if (a == 0 && b == 0) { s.place = Place.Shop; s.at = Shop; s.turn = 90; }
        if (a == 1 && b == 0) { s.place = Place.Fort; s.at = new Vector2(58, 6); s.turn = 270; }
        if (a == -1 && b == 0) { s.place = Place.Lookout; s.at = new Vector2(-34, 9); s.turn = 0; }
        // the warehouse, straight behind where he starts, its doors towards him
        if (a == 0 && b == -1) { s.place = Place.Warehouse; s.at = Yards; s.turn = 180; }
        s.half = s.place == Place.Warehouse ? new Vector2(7.7f, 11.2f) : s.place == Place.Shop ? new Vector2(10.7f, 12.7f) : s.place == Place.Fort ? new Vector2(12.9f, 15.1f) : s.place == Place.Lookout ? new Vector2(1.2f, 4.4f) : Vector2.zero;
        if (s.turn % 180 != 0) s.half = new Vector2(s.half.y, s.half.x);
        // no place in the middle of a road: only the four round the start, and the road was led past those
        bool own = b == 0 && Mathf.Abs(a) < 2 || a == 0 && b == -1;
        if (!own && s.place != Place.None)
            for (int i = 0; i < 25 && s.place != Place.None; i++)
                if (Roads.Off(s.at.x + (i % 5 - 2) * .5f * s.half.x, s.at.y + (i / 5 - 2) * .5f * s.half.y) < 12 || Motorway.Off(s.at.x + (i % 5 - 2) * .5f * s.half.x, s.at.y + (i / 5 - 2) * .5f * s.half.y) < 34) s.place = Place.None;
        if (Mathf.Abs(s.at.x - TwoAt.x) < TwoHalf.x + s.half.x + 16 && Mathf.Abs(s.at.y - TwoAt.y) < TwoHalf.y + s.half.y + 16) s.place = Place.None;
        if (Mathf.Abs(s.at.x - DipAt.x) < DipHalf.x + s.half.x + 16 && Mathf.Abs(s.at.y - DipAt.y) < DipHalf.y + s.half.y + 16) s.place = Place.None;
        if (Mathf.Abs(s.at.x - KingAt.x) < KingHalf.x + s.half.x + 16 && Mathf.Abs(s.at.y - KingAt.y) < KingHalf.y + s.half.y + 16) s.place = Place.None;
        if (Mathf.Abs(s.at.x - StreetAt.x) < StreetHalf.x + s.half.x + 16 && Mathf.Abs(s.at.y - StreetAt.y) < StreetHalf.y + s.half.y + 16) s.place = Place.None;
        s.height = s.place == Place.Shop ? ShopHeight : Wild(s.at.x, s.at.y);
        return spots.GetOrAdd(k, s);
    }

    public static void Near(float x, float z, float reach, List<Spot> into)
    {
        into.Clear();
        int a0 = Mathf.FloorToInt((x - reach) / Square + .5f - .3f), a1 = Mathf.FloorToInt((x + reach) / Square + .5f + .3f), b0 = Mathf.FloorToInt((z - reach) / Square + .5f - .3f), b1 = Mathf.FloorToInt((z + reach) / Square + .5f + .3f);
        for (int b = b0 - 1; b <= b1 + 1; b++)
            for (int a = a0 - 1; a <= a1 + 1; a++)
            {
                var s = At(a, b);
                if (s.place != Place.None && Out(s, x, z) < reach) into.Add(s);
            }
        // (last: their own plots are quite level, whatever is near)
        if (Out(Grounds, x, z) < reach) into.Add(Grounds);
        if (Out(Store, x, z) < reach) into.Add(Store);
        if (Out(Two, x, z) < reach) into.Add(Two);
        if (Out(Dip, x, z) < reach) into.Add(Dip);
        if (Out(King, x, z) < reach) into.Add(King);
        if (Out(Street, x, z) < reach) into.Add(Street);
    }
    // how far outside a place's plot this is
    public static float Out(Spot s, float x, float z)
    {
        float dx = Mathf.Max(0, Mathf.Abs(x - s.at.x) - s.half.x), dz = Mathf.Max(0, Mathf.Abs(z - s.at.y) - s.half.y);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // the ground under a place is level, but a fort and a lookout keep a little of its roll
    public static float H(float x, float z, List<Spot> near, bool over = false)
    {
        float h = Wild(x, z), hold = 0;
        for (int i = 0; i < near.Count; i++)
        {
            var s = near[i];
            float o = Out(s, x, z);
            if (o >= s.edge) continue;
            float k = 1 - Mathf.SmoothStep(0, 1, o / s.edge), level = s.place == Place.Shop || s.place == Place.Warehouse || s.place == Place.Store || s.place == Place.Yard || s.place == Place.Two || s.place == Place.Dippin || s.place == Place.King || s.place == Place.Street ? 1 : .9f;
            // (before the store the ground comes up to its step)
            float to = s.place == Place.Store && x < s.at.x - 5.9f ? s.height + .078f : s.height;
            // (under the high street it lies deeper, or the soil shows through its paving from far off)
            if (s.place == Place.Street) to -= .12f * Mathf.SmoothStep(0, 1, Mathf.Min(s.half.x - Mathf.Abs(x - s.at.x), s.half.y - Mathf.Abs(z - s.at.y)) / 3);
            h = Mathf.Lerp(h, to, k * level);
            hold = Mathf.Max(hold, k);
        }
        // paving is laid level from the kerb to the doors, whatever the hill does, and the soil beside it comes up or down to it
        float paved = Roads.Paved(x, z);
        if (paved < 12)
        {
            bool own = false;
            for (int i = 0; i < near.Count; i++) own |= near[i].place >= Place.Shop && near[i].place != Place.Fort && near[i].place != Place.Lookout && Out(near[i], x, z) <= 0;
            if (!own) { float k = paved <= 0 ? 1 : 1 - Mathf.SmoothStep(0, 1, paved / 12); h = Mathf.Lerp(h, z > 400 ? TwoFloor : ShopHeight + (x < 17 ? .02f : .059f), k); hold = Mathf.Max(hold, k); }
        }
        return Roads.H(x, z, h, hold, over);
    }
    [System.ThreadStatic] static List<Spot> some;
    // the soil, and what one stands on: that, or the tarmac over it
    public static float Bare(float x, float z, bool over = false) { Near(x, z, Edge, some ??= new List<Spot>()); return H(x, z, some, over); }
    public static float H(float x, float z) => Bare(x, z) + Roads.Lift(x, z) + (Out(Grounds, x, z) <= 0 ? Slab : 0);

    // how thick the wood is: 0 a clearing, 1 forest
    public static float Wood(float x, float z)
    {
        float n = Noise(x, z, .021f, 55, 13);
        return Mathf.Clamp01((n - .27f) * 5);
    }

    public struct Tree { public bool here; public Vector2 at; public float size, yaw; public int kind; public long id; }
    [System.ThreadStatic] static List<Spot> around;
    // the one tree that may grow in each square of TreeCell
    public static Tree TreeAt(int i, int j)
    {
        var d = new Dice(i, j, 5);
        var t = new Tree { id = Key(i, j) };
        t.at = new Vector2((i + .5f) * TreeCell + d.In(-1.35f, 1.35f), (j + .5f) * TreeCell + d.In(-1.35f, 1.35f));
        t.size = d.In(.88f, 1.22f); t.yaw = Mathf.Min(3, (int)(d.One * 4)) * 90; t.kind = d.Of(4);
        float r = t.at.magnitude;
        t.here = d.One < .86f * Wood(t.at.x, t.at.y) + (r < 30 ? .25f : 0);
        // the clear ways from the start to the shop and to the warehouse, and the plots of the places
        if (!t.here || r < 3.6f || Mathf.Abs(t.at.x - .4f) < 2.3f && t.at.y > -21 && t.at.y < 24) { t.here = false; return t; }
        Near(t.at.x, t.at.y, 2.6f, around ??= new List<Spot>());
        if (around.Count > 0 || Way(t.at.x, t.at.y) || Roads.Off(t.at.x, t.at.y) < 2.3f || Roads.Paved(t.at.x, t.at.y) < 1.6f || Motorway.Led(t.at.x, t.at.y)) t.here = false;
        return t;
    }
}
