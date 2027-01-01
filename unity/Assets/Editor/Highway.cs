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

        // what it costs to draw from the middle lane: how many things, how many triangles, each as it is at its distance
        {
            Vector3 from = On(x.at.y - 110, north, 1.6f), ahead = (On(x.at.y - 60, north, 1.6f) - from).normalized;
            int things = 0; long three = 0;
            foreach (var g in tar.GetComponentsInChildren<LODGroup>())
            {
                Vector3 to = g.transform.TransformPoint(g.localReferencePoint) - from;
                float big = g.size * g.transform.lossyScale.y / (2 * Mathf.Max(1, to.magnitude) * Mathf.Tan(30 * Mathf.Deg2Rad));
                if (Vector3.Dot(to, ahead) < -g.size) continue;
                foreach (var l in g.GetLODs()) if (big >= l.screenRelativeTransitionHeight) { foreach (var r in l.renderers) { things++; three += r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3; } break; }
            }
            Debug.Log($"AXE motorway: from its middle lane {things} things with {three / 1000}k triangles stand about");
            Need(three < 150000 && things < 220, $"the motorway is {things} things with {three / 1000}k triangles to draw");
        }
        // what stands over the lanes before an exit, looked at by those who drive there, and the exit itself, both ways
        foreach (int s in new[] { -1, 1 })
        {
            float t = Motorway.Cross(s).at.y + s * 20, d = -s;
            World.Main.Fill(On(t - d * 30, s * (Motorway.Lanes + 1.5f * Motorway.Lane), 0), him.moves);
            tar.Lay(On(t - d * 30, 0, 0), true);
            string n = s < 0 ? "north" : "south";
            Shot("73-gantry-" + n, On(t - d * 34, s * (Motorway.Lanes + 1.5f * Motorway.Lane), 2.2f), On(t, s * (Motorway.Lanes + 1.8f * Motorway.Lane), 7.5f), 54, 1600, 900);
            Shot("73-gantry-near-" + n, On(t - d * 15, s * (Motorway.Lanes + 1.9f * Motorway.Lane), 3), On(t, s * (Motorway.Lanes + 2.1f * Motorway.Lane), 10), 56, 1600, 900);
            var gantry = tar.GetComponentsInChildren<LODGroup>().Where(g => g.name == "Gantry").OrderBy(g => Mathf.Abs(g.transform.position.z - t)).First();
            var lanes = tar.GetComponentsInChildren<LODGroup>().Where(g => g.name == "Lane" && (g.transform.position - gantry.transform.position).magnitude < 20).ToArray();
            Need(Mathf.Abs(gantry.transform.position.z - t) < 2 && lanes.Length == 4, $"at the exit to the {n} there are {lanes.Length} signals over the lanes");
            // (the road bends: before and behind are as it runs there)
            Vector3 drive = On(t + d, 0, 0) - On(t, 0, 0); drive.y = 0; drive.Normalize();
            foreach (var l in lanes)
            {
                float looks = Vector3.Dot(l.transform.forward, -drive), before = Vector3.Dot(l.transform.position - gantry.transform.position, -drive);
                Need(looks > .98f && before > .8f, $"a signal hangs behind its gantry or looks the wrong way ({n}): {looks:0.00}, {before:0.00} m before it");
            }
            float e = Motorway.Cross(0).at.y - d * (Motorway.Long - 40);
            World.Main.Fill(On(e - d * 40, s * (Motorway.Half - 4), 0), him.moves);
            tar.Lay(On(e - d * 40, 0, 0), true);
            Shot("74-exit-" + n, On(e - d * 70, s * (Motorway.Outer - 2), 3.4f), On(e, s * (Motorway.Outer + 3), 0), 54, 1600, 900);
            Shot("74-exit-high-" + n, On(e - d * 50, s * (Motorway.Outer - 8), 22), On(e + d * 20, s * (Motorway.Outer + 5), 0), 58, 1600, 900);
            float f = Motorway.FootOf(0, s).y;
            World.Main.Fill(On(f - d * 30, s * (Motorway.Half - 4), 0), him.moves);
            tar.Lay(On(f - d * 30, 0, 0), true);
            Shot("75-slip-top-" + n, On(f - d * 62, s * 40, 9), On(f - d * 8, s * 40, 0), 60, 1600, 900);
            Shot("75-bank-" + n, On(f - d * 50, s * (Motorway.Half - 6), 3), On(f, s * (Motorway.Half + 10), 4), 60, 1600, 900);
        }
        World.Main.Fill(On(x.at.y - 60, north, 0), him.moves);
        tar.Lay(On(x.at.y - 60, north, 0), true);
        // up and down it: what is left behind is given back
        {
            int Meshes() => Resources.FindObjectsOfTypeAll<Mesh>().Length;
            var counts = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 4; i++)
            {
                foreach (float z in new[] { x.at.y + 900, x.at.y - 60 }) { World.Main.Fill(On(z, north, 0), him.moves); tar.Lay(On(z, north, 0), true); }
                counts.Add(Meshes());
            }
            Debug.Log("AXE motorway: shapes held after each time there and back: " + string.Join(", ", counts));
        }
        // put up a little at a time, as in the game, it is the same as all at once; and how long the longest of those times is
        {
            Vector3 here = On(x.at.y - 60, north, 0), away = On(x.at.y + 900, north, 0);
            string All() => string.Join(", ", tar.GetComponentsInChildren<Transform>(true).GroupBy(o => o.name).OrderBy(g => g.Key, System.StringComparer.Ordinal).Select(g => $"{g.Key} {g.Count()}"));
            tar.Lay(away, true); tar.Lay(here, true);
            string once = All();
            tar.Lay(away, true);
            var took = new System.Collections.Generic.Dictionary<string, double>();
            int idle = 0, times = 0;
            tar.Diary = new System.Collections.Generic.List<(string what, double ms, int swept)>();
            for (; idle < 200 && times < 20000; times++)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                bool did = tar.Lay(here, false);
                double ms = clock.Elapsed.TotalMilliseconds;
                if (did) { idle = 0; took[tar.Step] = System.Math.Max(ms, took.TryGetValue(tar.Step, out var t_) ? t_ : 0); } else { idle++; System.Threading.Thread.Sleep(2); }
            }
            string steps = All();
            foreach (var d in tar.Diary.OrderByDescending(p => p.ms).Take(14)) Debug.Log($"AXE step: {d.ms:0.0} ms, swept {d.swept}: {d.what}");
            foreach (var d in tar.Diary.GroupBy(p => p.what).OrderByDescending(g => g.Average(p => p.ms)).Take(12)) Debug.Log($"AXE steps of a kind: {d.Average(p => p.ms):0.0} ms on average, {d.Count()} of them, {d.Sum(p => p.swept)} sweeps: {d.Key}");
            tar.Diary = null;
            Debug.Log($"AXE motorway: laid in {times - idle} steps, the longest: {string.Join(", ", took.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value:0.0} ms"))}");
            Need(steps == once, $"laid step by step there stands something else than all at once: {steps} | {once}");
        }
        Physics.SyncTransforms();

        // the bridges: every bay begins where the last one ended, over their whole width; at either end the soil comes up to the road, and nothing of
        // the bridge stands over the road
        {
            float open_ = 0, drop = 0, jut = -9;
            foreach (int b in new[] { -1, near, 1, 2 })
            {
                var at = Motorway.Cross(b).at;
                Vector3 Mid(float e) { float mz = Roads.Z(b, e); return new Vector3(e, Land.Bare(e, mz, true) + Roads.Over - .01f, mz); }
                Vector3 Goes(float e) => (Mid(e + .5f) - Mid(e - .5f)).normalized;
                var links = Enumerable.Range(-Motorway.Bays, Motorway.Bays * 2).Select(j => { float e0 = at.x + j * 3.9f, e1 = e0 + 3.9f; return new Tarmac.Link { a = Mid(e0), b = Mid(e1), da = Goes(e0), db = Goes(e1) }; }).ToArray();
                for (int j = 1; j < links.Length; j++)
                    foreach (var c in new[] { new Vector2(.3f, 6.4f), new Vector2(-1, 6.4f), new Vector2(.3f, -6.4f), new Vector2(-1, -6.4f) })
                        open_ = Mathf.Max(open_, (Tarmac.Bend(links[j - 1], new Vector3(1.5f, c.x, c.y), out _, out _, out _) - Tarmac.Bend(links[j], new Vector3(-1.5f, c.x, c.y), out _, out _, out _)).magnitude);
                foreach (int g in new[] { -1, 1 })
                {
                    float e = at.x + g * (Motorway.End + .2f), k = Roads.Slope(true, b, e), n = 1 / Mathf.Sqrt(1 + k * k);
                    for (float s = -8; s <= 8; s += .5f) drop = Mathf.Max(drop, Mathf.Abs(Land.Bare(e - s * k * n, Roads.Z(b, e) + s * n) - Land.Bare(e - s * k * n, Roads.Z(b, e) + s * n, true)));
                }
                // whatever is drawn of it over the tarmac itself
                World.Main.Fill(Mid(at.x), him.moves);
                tar.Lay(Mid(at.x), true);
                var span = tar.GetComponentsInChildren<Transform>().First(o => o.name == "Bridge" && Mathf.Abs(o.position.z - at.y) < 1);
                foreach (var f in span.GetComponentsInChildren<MeshFilter>())
                {
                    var v = f.sharedMesh.vertices; var t = f.sharedMesh.triangles;
                    for (int i = 0; i < t.Length; i += 3)
                        for (int q = 0; q < 4; q++)
                        {
                            Vector3 p = f.transform.TransformPoint(q < 3 ? (v[t[i + q]] + v[t[i + (q + 1) % 3]]) / 2 : (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3);
                            float k = Roads.Slope(true, b, p.x);
                            if (Mathf.Abs(p.x - at.x) < Motorway.End + 1 && Mathf.Abs(p.z - Roads.Z(b, p.x)) / Mathf.Sqrt(1 + k * k) < Roads.Half) jut = Mathf.Max(jut, p.y - Land.Bare(p.x, p.z, true) - Roads.Over);
                        }
                }
                if (b != near && b != 1) continue;
                string n_ = b == near ? "a" : "b";
                foreach (int g in new[] { -1, 1 })
                {
                    string m_ = n_ + (g < 0 ? "-west" : "-east");
                    Vector3 end_ = Mid(at.x + g * Motorway.End), out_ = Mid(at.x + g * (Motorway.End + 12)), in_ = Mid(at.x + g * (Motorway.End - 10));
                    World.Main.Fill(end_, him.moves);
                    tar.Lay(end_, true);
                    Shot("76-end-" + m_, out_ + Vector3.up * 5.5f, in_, 62, 1600, 760);
                    Shot("76-end-side-" + m_, end_ + new Vector3(g * 5, 2.2f, -15), end_ + new Vector3(-g * 5, -.6f, 0), 60, 1600, 760);
                    Shot("76-end-under-" + m_, Mid(at.x + g * 20) + new Vector3(0, -4.6f, -9), end_ - Vector3.up * 2.5f, 60, 1600, 760);
                }
                Shot("76-joints-" + n_, Mid(at.x - 9) + new Vector3(0, 5, 3), Mid(at.x + 2) + new Vector3(0, 0, -6), 60, 1600, 760);
            }
            Debug.Log($"AXE bridge: its bays part by {open_ * 1000:0.0} mm at most, the soil at its ends is {drop * 1000:0} mm off the road, {jut * 1000:0} mm of it stand over the tarmac");
            Need(open_ < .002f, $"the bays of a bridge part by {open_ * 1000:0} mm");
            Need(drop < .05f, $"at the end of a bridge the ground is {drop:0.00} m off the road");
            Need(jut < -.005f, $"something of a bridge stands {jut * 1000:0} mm over its road");
        }

        // over the bridge on foot, from bank to bank, never through it
        {
            float a = x.at.x - 34;
            Vector3 p = new Vector3(a, Land.Bare(a, Roads.Z(near, a), true), Roads.Z(near, a));
            World.Main.Fill(p, him.moves);
            him.moves.Place(p, 90); face = 90;
            tar.Bridges(him.moves);
            him.moves.Place(p, 90);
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
            tar.Bridges(him.moves);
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
