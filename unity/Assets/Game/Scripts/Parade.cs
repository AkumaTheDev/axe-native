using System.Collections.Generic;
using UnityEngine;

// The high street, west of the crossroads by Dippin' Donuts (blender/street.py): eleven houses in two rows, people walk in the middle. The street is a
// place like any other; each shop in it is one of its own (blender/mall.py with STREET), there only while he is near, behind its own doors.
// The street's own axes: x along it from its end by the road, y over to the east, z up. A shop's: x to the right as one comes in, y inwards, from the
// middle of its front.
public static class Parade
{
    public class Room
    {
        public string key; public float at, wide, x0, x1, deep; public bool east; public Vector2[] staff; public Vector2 look; public Land.Spot spot;
        public float Turn => east ? 270 : 90;
        // a spot in it, on the land
        public Vector3 On(float x, float y, float z = 0) => east ? Parade.On(at + x, Line + y, z) : Parade.On(at - x, -Line - y, z);
    }
    // from the middle of the street to the fronts
    public const float Line = 7.5f;
    public static Vector3 On(float x, float y, float z = 0) => new Vector3(Land.StreetAt.x + y, Land.Street.height + .04f + z, Land.StreetAt.y - x);
    static Vector2 P(float x, float y) => new Vector2(x, y);
    static Room R(string key, bool east, float at, float wide, float x0, float x1, float deep, float lx, float ly, params Vector2[] staff) => new Room { key = key, east = east, at = at, wide = wide, x0 = x0, x1 = x1, deep = deep, look = new Vector2(lx, ly), staff = staff };
    public static readonly Room[] Rooms = Made();
    static Room[] Made()
    {
        var all = new[]
        {
            R("gm", true, -39.9f, 34, -23.5f, 16.9f, 24, .94f, .32f, P(-16.12f, 5.73f), P(-16.66f, 7.45f)),
            R("ice", true, -15.9f, 14, -6.9f, 6.6f, 34.8f, 1, 0, P(-1.27f, 13.11f), P(-1.27f, 15.11f)),
            R("sat", true, -1.9f, 14, -6.9f, 6.9f, 34, 0, -1, P(2.4f, 31.24f), P(4.2f, 31.24f)),
            R("bags", true, 16.2f, 22.2f, -10.85f, 10.85f, 29.7f, 0, -1, P(2.56f, 19.29f), P(-3.7f, 19.26f)),
            R("dip", true, 34.2f, 13.8f, -6.7f, 10.7f, 29.9f, 0, -1, P(-2.01f, 20.98f), P(-.21f, 20.97f)),
            R("ape", false, -46.5f, 20.8f, -10.1f, 10.1f, 30, 0, -1, P(-7.6f, 17.73f), P(-8.75f, 17.73f)),
            R("nail", false, -23.7f, 24.8f, -12.5f, 11.9f, 23.9f, 1, 0, P(-.55f, 8.65f), P(-.55f, 7.15f)),
            R("moon", false, -4.5f, 13.6f, -6.3f, 6.7f, 22.3f, 0, -1, P(2.94f, 14.05f), P(4.94f, 14.05f)),
            R("foot", false, 12.5f, 20.4f, -9.95f, 9.95f, 35.6f, -1, 0, P(-.24f, 29.14f), P(-.24f, 27.24f)),
            R("dyor", false, 29.8f, 14.2f, -6.7f, 6.7f, 34.3f, 0, -1, P(-2.21f, 15.05f), P(-.31f, 15.05f)),
            R("sfc", false, 45.9f, 18, -17.5f, 9.3f, 31.2f, 0, -1, P(-3.75f, 24.61f), P(2.91f, 24.62f)),
        };
        for (int i = 0; i < all.Length; i++)
        {
            var r = all[i];
            Vector3 a = r.On(r.x0, 0), b = r.On(r.x1, r.deep), m = (a + b) / 2;
            r.spot = new Land.Spot { place = Land.Place.Room, at = new Vector2(m.x, m.z), half = new Vector2(Mathf.Abs(a.x - b.x), Mathf.Abs(a.z - b.z)) / 2, height = Land.Street.height, id = Land.Key(1 << 20, 10 + i), turn = 0 };
        }
        return all;
    }
    // the shop this spot lies in, from its floor to its ceiling
    public static Room In(Vector3 p)
    {
        float y = p.y - Land.Street.height;
        if (y < -.5f || y > 5.4f) return null;
        foreach (var r in Rooms) if (Land.Out(r.spot, p.x, p.z) <= 0) return r;
        return null;
    }
    // how near he must come before a shop is there, and how far he goes before it is gone again
    public const float Comes = 22, Goes = 36;
}
