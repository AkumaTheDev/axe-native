using UnityEngine;

// The mall, west of the crossroads by Dippin' Donuts (blender/mall.py): the open middle is a place like any other, with its car park to the
// road in the north; each of its eleven shops is a place of its own in it, there only while he is near, behind its own doors.
// Its own axes: x across, y from the open front to the back, z up, the ground floor at 0. On the land x goes to the west and y to the south.
public static class Mall
{
    public class Room { public string key; public Vector2 lo, hi, door; public float along, wide, floor; public Vector2[] staff; public Vector2 look; public Land.Spot spot; }
    const float Up = 5.6f, One = 1.68f, Two = 2.26f;
    // the middle of its yard, from the middle of its plot: behind it the building goes on 60 m, before it lie as many, and then the car park
    public const float Back = -18.5f;
    public static Vector2 On(float x, float y) => new Vector2(Land.MallAt.x - x, Land.MallAt.y + Back + 63 - y);
    public static Vector3 At(float x, float y, float z) { var p = On(x, y); return new Vector3(p.x, Land.Mall.height + .04f + z, p.y); }

    static Room R(string key, float x0, float x1, float y0, float y1, float dx, float dy, float along, float wide, float floor, float lx, float ly, params Vector2[] staff)
    {
        var r = new Room { key = key, lo = new Vector2(x0, y0), hi = new Vector2(x1, y1), door = new Vector2(dx, dy), along = along, wide = wide, floor = floor, look = new Vector2(lx, ly), staff = staff };
        return r;
    }
    static Vector2 P(float x, float y) => new Vector2(x, y);
    public static readonly Room[] Rooms = Made();
    static Room[] Made()
    {
        var all = new[]
        {
            R("foot", -53, -17.7f, 70, 90, -22.95f, 82.67f, 55, One, 0, 0, -1, P(-46.9f, 79.5f), P(-45, 79.5f)),
            R("gm", 17.4f, 53.5f, 70, 106, 22.95f, 82.67f, 125, One, 0, .7f, -.7f, P(22.45f, 91.7f), P(23.75f, 92.95f)),
            R("ice", 20.3f, 53.7f, 30, 43, 20.38f, 40.81f, 90, Two, 0, 0, -1, P(32, 37.6f), P(34, 37.6f)),
            R("dyor", 3.9f, 18, 89, 123, 8.426f, 94.126f, 155, 1.47f, 0, 0, -1, P(8.7f, 104), P(10.6f, 104)),
            R("sat", -18, -4.3f, 89, 123, -7.71f, 94.46f, 25, One, 0, 0, -1, P(-8.8f, 120.3f), P(-7, 120.3f)),
            R("moon", -41, -20.3f, 30, 43, -20.47f, 40.81f, 90, Two, 0, 1, 0, P(-33, 39.5f), P(-33, 41.5f)),
            R("nail", -41, -20.3f, 6, 30, -20.42f, 21.2f, 90, One, 0, 0, 1, P(-27.6f, 17.9f), P(-26.1f, 17.9f)),
            R("dip", -53, -25, 30, 47.3f, -25.04f, 40.48f, 90, Two, Up, 1, 0, P(-44.6f, 34.6f), P(-44.6f, 36.4f)),
            R("sfc", -50.4f, -22.5f, 67, 94, -27.76f, 86.47f, 55, One, Up, 1, 0, P(-46.9f, 80.9f), P(-46.9f, 87.56f)),
            R("bags", 0, 22.3f, 94, 123, 13.92f, 98.82f, 150, One, Up, 0, -1, P(13.7f, 112.95f), P(7.44f, 112.95f)),
            R("ape", 24.9f, 53.3f, 22.6f, 43, 24.90f, 40.48f, 90, Two, Up, -1, 0, P(41.25f, 40.35f), P(41.25f, 41.5f)),
        };
        for (int i = 0; i < all.Length; i++)
        {
            var r = all[i];
            r.spot = new Land.Spot { place = Land.Place.Room, at = On((r.lo.x + r.hi.x) / 2, (r.lo.y + r.hi.y) / 2), half = (r.hi - r.lo) / 2, height = Land.Mall.height, id = Land.Key(1 << 20, 10 + i), turn = 0 };
        }
        return all;
    }
    // the shop this spot lies in, on its floor or up to its ceiling
    public static Room In(Vector3 p)
    {
        float y = p.y - Land.Mall.height;
        foreach (var r in Rooms) if (Land.Out(r.spot, p.x, p.z) <= 0 && y > r.floor - .5f && y < r.floor + 5.3f) return r;
        return null;
    }
    // how near he must come before a shop is there, and how far he goes before it is gone again
    public const float Comes = 24, Goes = 40;
}
