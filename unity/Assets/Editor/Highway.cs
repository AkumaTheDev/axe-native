using System;
using System.Linq;
using UnityEngine;

// The M1: its models as they come in, and the checks of it: that bridges clear it, that one drives along it and walks over it.
public static partial class Build
{
    static Mesh[] Works_()
    {
        var all = Load<GameObject>("Models/motorway.fbx").GetComponentsInChildren<MeshFilter>();
        return new[] { "barrier", "bay", "pier", "seat", "gantry", "lane", "marker", "phone", "rail", "column", "north", "south", "exit0", "exit1", "j0", "j1", "j2", "j3", "j4", "j5", "camera", "count1", "count2", "count3", "start", "end" }.SelectMany(n => Enumerable.Range(0, 3).Select(k =>
            (all.FirstOrDefault(f => f.name == n + "_" + k) ?? throw new Exception($"no {n}_{k} for the motorway")).sharedMesh)).ToArray();
    }

    static void Highway()
    {
        if (!Ready()) return;
        var mode = Physics.simulationMode;
        Begin();
        Vector3 home = car_.At; float yaw = car_.Yaw;
        var tar = World.Main.tarmac;
        // the lie of it: clear under every bridge, never steep, its banks whole
        float least = 99, steep = 0;
        for (int b = -6; b <= 6; b++)
        {
            var c = Motorway.Cross(b);
            for (float off = -Motorway.Half; off <= Motorway.Half; off += 2)
            {
                Vector2 p = Motorway.At(c.at.y, off);
                least = Mathf.Min(least, Land.Bare(p.x, p.y, true) - .92f * 1.3f - Land.Bare(p.x, p.y));
            }
            for (float z = c.at.y; z < c.at.y + 300; z += 5) steep = Mathf.Max(steep, Mathf.Abs(Motorway.Level(z + 1) - Motorway.Level(z)));
        }
        Debug.Log($"AXE motorway: at least {least:0.00} m clear under the bridges, {steep * 100:0.0} in a hundred at the steepest");
        Need(least > 5.2f, $"only {least:0.00} m clear under a bridge");
        Need(steep < .06f, $"the motorway climbs {steep * 100:0.0} in a hundred");

        int near = Roads.Line(true, Motorway.Middle, 0);
        var x = Motorway.Cross(near);
        Vector3 On(float z, float off, float up) { Vector2 p = Motorway.At(z, off); return new Vector3(p.x, Land.Bare(p.x, p.y) + up, p.y); }
        float north = -(Motorway.Lanes + 1.5f * Motorway.Lane);
        // it is laid where he is: no hole in it from shoulder to shoulder
        World.Main.Fill(On(x.at.y - 60, north, 0), him.moves);
        Physics.SyncTransforms();
        int holes = 0, many = 0; float worst = 0;
        for (float z = x.at.y - 130; z < x.at.y + 20; z += .7f)
            for (float off = -Motorway.Half + .2f; off < Motorway.Half; off += .9f)
            {
                if (Mathf.Abs(off) < .6f) continue;
                Vector3 p = On(z, off, 2.5f);
                many++;
                var hit = Physics.RaycastAll(p, Vector3.down, 6, Feet.World, QueryTriggerInteraction.Ignore).Where(h => Tarmac.Is(h.collider)).ToArray();
                if (hit.Length == 0) { holes++; continue; }
                worst = Mathf.Max(worst, Mathf.Abs(hit.Min(h => h.distance) - 2.5f + Roads.Over));
            }
        Debug.Log($"AXE motorway: {many} places, {holes} holes, at most {worst * 1000:0} mm off its height");
        Need(holes == 0, $"{holes} holes in the motorway");
        Shot("70-m1-north", On(x.at.y - 120, north, 2.2f), On(x.at.y - 40, north, 2.6f), 52, 1600, 900);
        Shot("70-m1-bridge", On(x.at.y - 38, -Motorway.Half, 2), On(x.at.y, 0, 5.5f), 52, 1600, 900);
        Shot("70-m1-above", On(x.at.y - 75, -40, 32), On(x.at.y - 5, 0, 0), 56, 1600, 1000);
        Shot("70-m1-under", On(x.at.y - 14, north, 1.7f), On(x.at.y + 6, 0, 4.5f), 60, 1400, 900);
        Shot("70-m1-barrier", On(x.at.y - 46, -3.4f, 1.3f), On(x.at.y - 40, 0, .5f), 46, 1400, 800);

        // over the bridge on foot, from bank to bank, never through it
        {
            float a = x.at.x - 34;
            Vector3 p = new Vector3(a, Land.Bare(a, Roads.Z(near, a), true), Roads.Z(near, a));
            World.Main.Fill(p, him.moves);
            tar.Bridges(him.moves);
            him.moves.Place(p, 90); face = 90;
            float low = 99; int steps = 0;
            for (; steps < 2200 && him.moves.At.x < x.at.x + 30; steps++)
            {
                float k = Roads.Slope(true, near, him.moves.At.x), side = Roads.Z(near, him.moves.At.x) - him.moves.At.z;
                face = 90 - Mathf.Atan(k + side * .3f) * Mathf.Rad2Deg;
                Play(1, 1, true, false, false, _ => tar.Bridges(him.moves));
                Vector3 me = him.moves.At;
                low = Mathf.Min(low, me.y - Land.Bare(me.x, me.z, true));
                if (steps == 260) { Shot("71-on-bridge", me + new Vector3(-3.2f, 1.8f, -1.6f), me + Vector3.up * .8f, 55, 1400, 800); }
            }
            Debug.Log($"AXE motorway: over the bridge in {steps} steps, lowest {low:0.00} m against its road");
            Need(him.moves.At.x >= x.at.x + 30 && low > -.1f, $"he does not get over the bridge ({him.moves.At.x - x.at.x:0.0} m, lowest {low:0.00})");
            // and below it he stands on the motorway
            Vector3 u = On(x.at.y, north, 0);
            him.moves.Place(u, 0);
            face = 0;
            Play(40, 0, false, false, false, _ => tar.Bridges(him.moves));
            Need(Mathf.Abs(him.moves.At.y - u.y) < .15f, $"under the bridge he stands {him.moves.At.y - u.y:0.00} m over the motorway");
        }

        // by car up the middle lane
        Stand(home.x - 4, home.z - 6, 0);
        {
            float z0 = x.at.y - 250;
            Vector2 a = Motorway.At(z0, north), b = Motorway.At(z0 + 1, north);
            World.Main.Fill(On(z0, north, 0), him.moves);
            car_.Place(On(z0, north, .1f), Quaternion.LookRotation(new Vector3(b.x - a.x, 0, b.y - a.y)).eulerAngles.y);
            Roll(40);
            car_.Driven = true; car_.motor.Start(true);
            float jolt = 0, top = 0, off = 0; float last = 0; int i = 0;
            for (; i < 1500 && car_.At.z < x.at.y + 120; i++)
            {
                Vector2 aim = Motorway.At(car_.At.z + 14, north);
                Vector3 to = new Vector3(aim.x, car_.At.y, aim.y) - car_.At;
                float turn = Vector3.SignedAngle(car_.transform.forward, to, Vector3.up);
                Roll(1, car_.Speed < 31 ? 1 : 0, Mathf.Clamp(turn / 22, -1, 1));
                float up = car_.Going.y;
                if (i > 20) jolt = Mathf.Max(jolt, Mathf.Abs(up - last));
                last = up;
                top = Mathf.Max(top, car_.Speed);
                Motorway.On(car_.At.x, car_.At.z, out float o, out _);
                off = Mathf.Max(off, Mathf.Abs(o - north));
                if (i == 300) Shot("72-drive", car_.At - car_.transform.forward * 8 + Vector3.up * 3, car_.At + car_.transform.forward * 20 + Vector3.up, 55, 1600, 900);
            }
            Debug.Log($"AXE motorway: by car {car_.At.z - z0:0} m in {i} steps, {top * 2.23694f / Car.Big:0} mph at most, {off:0.00} m off its lane, jolts {jolt:0.00}");
            Need(car_.At.z >= x.at.y + 120 && off < 1.4f, "the car does not get along the motorway");
            Need(jolt < .8f, $"the motorway jolts the car by {jolt:0.00} m/s");
            car_.Driven = false; car_.motor.Start(false);
        }
        World.Main.Fill(home, him.moves);
        car_.Place(home, yaw);
        Stand(0, 0, 0);
        Physics.simulationMode = mode;
    }
}
