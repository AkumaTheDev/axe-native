using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Playing together, what can be checked without a second phone: the messages come out as they went in, and somebody else moves evenly over a
// line that is late, bunched and full of holes.
static partial class Build
{
    static void Lines()
    {
        var rnd = new System.Random(4);
        float R(float most) => (float)(rnd.NextDouble() * 2 - 1) * most;
        Quaternion Q() => new Quaternion(R(1), R(1), R(1), R(1)).normalized;
        float turnOff = 0, placeOff = 0; int size = 0;
        var w = new Wire(512); var r = new Wire(1);
        for (int k = 0; k < 400; k++)
        {
            var a = new Told { at = (uint)rnd.Next(), place = new Vector3(R(4000), R(300), R(4000)), speed = new Vector3(R(60), R(60), R(60)), yaw = R(180), item = k % 8, health = k % 101, hips = new Vector3(R(3), R(3), R(3)), held = Q(), heldAt = new Vector3(R(1), R(1), R(1)),
                has = k % 3 == 0 ? Told.Has.Car | Told.Has.Rides : k % 3 == 1 ? Told.Has.Tiger | Told.Has.Jet : 0, on = new Vector3(R(4000), R(300), R(4000)), onTurn = Q(), steer = R(1), revs = 4000 + R(3000), act = k % 5, open = k % 64, phase = .5f + R(.5f) };
            for (int i = 0; i < a.turn.Length; i++) a.turn[i] = Q();
            for (int i = 0; i < a.fingers.Length; i++) a.fingers[i] = .5f + R(.5f);
            w.Clear(); a.Write(w); size = Mathf.Max(size, w.n);
            var b = new Told();
            r.Read(w.b, 1, w.n - 1);
            Need(b.Read(r) && r.n == w.n, "a message does not come out whole");
            Need(b.at == a.at && b.has == a.has && b.item == a.item && b.health == a.health && ((a.has & Told.Has.Car) == 0 || b.open == a.open), "a message comes out as another");
            placeOff = Mathf.Max(placeOff, (a.place - b.place).magnitude, (a.hips - b.hips).magnitude);
            for (int i = 0; i < a.turn.Length; i++) { var x = a.turn[i]; var y = b.turn[i]; float s = Mathf.Sign(Quaternion.Dot(x, y)); turnOff = Mathf.Max(turnOff, new Vector4(x.x - y.x * s, x.y - y.y * s, x.z - y.z * s, x.w - y.w * s).magnitude * 2 * Mathf.Rad2Deg); }
            r.Read(w.b, 1, rnd.Next(w.n - 1));
            Need(!new Told().Read(r), "a message cut short is taken for a whole one");
        }
        Debug.Log($"AXE online: a moment is {size} bytes at most, off by {placeOff * 1000:0.0} mm and {turnOff:0.000} degrees");
        Need(size < 260 && placeOff < .0015f && turnOff < .02f, $"the messages lose too much: {size} bytes, {placeOff * 1000:0.0} mm, {turnOff:0.000} degrees");

        // somebody runs a winding way, and drives it at 30 m/s; what we see beside where he was, and how evenly he moves
        foreach (var (name, pace, shake, lost, most) in new[] { ("a good line", 7f, .008f, 0f, .12f), ("a phone line", 7f, .045f, .02f, .24f), ("a bad line", 7f, .12f, .06f, .4f), ("a car on a phone line", 30f, .045f, .02f, .24f) })
        {
            Vector3 Way(double t) => new Vector3((float)(pace * t), 0, 6 * Mathf.Sin((float)t * pace / 14));
            Vector3 Fast(double t) => new Vector3(pace, 0, 6 * pace / 14 * Mathf.Cos((float)t * pace / 14));
            var p = new Playback(); var see = new Told();
            var come = new List<(double when, double at)>();
            double free = 0;
            for (double t = 0; t < 40; t += .05)
            {
                if (rnd.NextDouble() < lost) free = Math.Max(free, t + .2);   // a hole: this and all after it wait for it to be sent again
                double when = Math.Max(free, t + .04 + Math.Pow(rnd.NextDouble(), 3) * shake * 2); free = when;
                come.Add((when, t));
            }
            int next = 0; Vector3 had = Vector3.zero, step = Vector3.zero;
            float behind = 0, jolt = 0, off = 0, n = 0, backs = 0;
            for (double now = .5; now < 40; now += 1 / 60.0)
            {
                while (next < come.Count && come[next].when <= now) { var t = come[next++].at; var m = p.Next(); m.at = (uint)Math.Round(t * 1000) + 777000; m.place = Way(t); m.speed = Fast(t); p.Took(now); }
                if (!p.Show(now, 1 / 60f, .05f, see)) continue;
                Vector3 s = see.place - had;
                if (now > 5)
                {
                    float d = (Way(now) - see.place).x / pace; behind += d; n++;
                    off = Mathf.Max(off, Mathf.Abs(see.place.z - Way(see.place.x / pace).z));
                    jolt = Mathf.Max(jolt, (s - step).magnitude / (pace / 60)); if (s.x < -.001f) backs++;
                }
                had = see.place; step = s;
            }
            Debug.Log($"AXE online: {name}: seen {behind / n * 1000:0} ms late, off his way by {off * 100:0} cm at most, a picture's step changes by {jolt * 100:0}% at most, {backs} times backwards");
            Need(behind / n < most && backs == 0 && off < .35f, $"over {name} he is seen {behind / n * 1000:0} ms late, {off * 100:0} cm off his way, {backs} times backwards");
        }
    }
}
