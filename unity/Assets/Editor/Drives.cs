using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The car looked at from all sides, driven, and got into and out of, with the game's own scripts.
public static partial class Build
{
    static Car car_;
    const float Fixed = 1f / 60;
    // one 60th of a second of the car and him in it
    static void Roll(int steps, float go = 0, float steer = 0, bool hand = false, Action<int> each = null)
    {
        for (int i = 0; i < steps; i++)
        {
            World.Main.Fill(car_.At, him.moves);
            if (who.Aboard) { who.Wheel(steer, go, hand, Fixed); him.look = Quaternion.Euler(8, car_.Yaw, 0) * Vector3.forward; }
            else car_.Drive(go, steer, hand);
            car_.Tick(Fixed);
            Physics.Simulate(Fixed);
            Physics.SyncTransforms();
            car_.Show(Fixed);
            him.Pose(Fixed);
            alive.Swing(Fixed);
            each?.Invoke(i);
        }
    }
    // a lower gear is heard to go in only when he brakes: rolling out it changes down without a knock, and the engine's tone glides
    static void Gears(Vector3 home, float yaw)
    {
        var strip = Strip(new Vector3(home.x, home.y + 60, home.z + 2000), 4200, 40);
        foreach (bool brakes in new[] { false, true })
        {
            car_.Place(new Vector3(home.x, home.y + 60.6f, home.z), 0);
            car_.Driven = true; car_.motor.Start(true);
            Roll(100);
            int ups = 0, downs = 0, knocks = 0, upKnocks = 0, seen = car_.motor.Changes;
            float last = car_.Hear(Fixed), leap = 0;
            void Each(int i)
            {
                bool fresh = car_.motor.Changes != seen, down = car_.motor.Down;
                float h = car_.Hear(Fixed);
                if (fresh) { seen = car_.motor.Changes; if (down) { downs++; if (car_.Knocks) knocks++; } else { ups++; if (car_.Knocks) upKnocks++; } }
                if (ups > 0 && down) leap = Mathf.Max(leap, h - last);
                last = h;
            }
            Roll(420, 1, 0, false, Each);
            float fast = car_.Speed;
            leap = 0;
            int under = ups, knocked = upKnocks;
            float most = 0, before = car_.Hear(Fixed);
            void Tone(int i) { float h = car_.Hear(Fixed); most = Mathf.Max(most, h - before); before = h; Each(i); }
            for (int i = 0; i < 60 && car_.Speed > 4; i++) Roll(60, brakes ? -1 : 0, 0, false, Tone);
            Debug.Log($"AXE car: from {fast * 3.6f:0} km/h {(brakes ? "braking" : "rolling out")} it changes down {downs} times, {knocks} heard; its tone leaps {leap:0} turns a tick at most; {knocked} of {under} changes up are heard; after that it changes up {ups - under} times, {upKnocks - knocked} heard, and the tone rises by {most:0.0} at most");
            if (!brakes) Need(upKnocks == knocked && most < 1, $"rolling out, {upKnocks - knocked} changes up are heard and its tone rises by {most:0.0}");
            Need(car_.Standing == 4 && fast > 30, $"the car is not on its track: {car_.Standing} wheels, {fast * 3.6f:0} km/h");
            Need(under >= 2 && knocked == under, $"{knocked} of {under} changes up are heard");
            Need(downs >= 2 && knocks == (brakes ? downs : 0), $"{(brakes ? "braking" : "rolling out")}, {knocks} of {downs} changes down are heard");
            if (!brakes) Need(leap < 60, $"rolling out, the engine's tone leaps up by {leap:0} turns when it changes down");
        }
        UnityEngine.Object.DestroyImmediate(strip);
        car_.motor.Start(false); car_.Driven = false;
        car_.Place(home, yaw);
        Roll(100);
    }

    // on the hand brake the gas only turns the engine; its pipes smoke, and spit fire that is gone at once
    static void Pipes_(Vector3 home, float yaw)
    {
        var x = car_.exhaust;
        var rnd = UnityEngine.Random.state;
        UnityEngine.Random.InitState(5);
        car_.Driven = true; car_.motor.Start(true);
        Roll(120);
        int idle = x.Puffs;
        Roll(60);
        idle = x.Puffs - idle;
        CarShot("36-smoke-idle", -2.3f, .75f, -4.4f, 0, .1f, -2.3f, 44);
        Vector3 at = car_.At;
        int puffs = x.Puffs;
        float most = 0;
        Roll(60, 1, 0, true, i => most = Mathf.Max(most, car_.motor.Revs));
        puffs = x.Puffs - puffs;
        CarShot("36-smoke-gas", -2.3f, .75f, -4.4f, 0, .1f, -2.3f, 44);
        Need(most > 7000 && (car_.At - at).magnitude < .06f, $"on the hand brake it revs to {most:0} and moves {(car_.At - at).magnitude * 100:0} cm");
        Need(idle > 5 && puffs > idle, $"its pipes smoke with {idle} puffs in a second, with gas {puffs}");
        x.Spit(1); x.Spit(1);
        Roll(2, 0, 0, true);
        float burns = x.Fire;
        CarShot("36-backfire", -2.0f, .5f, -4.3f, 0, 0, -2.4f, 44);
        CarShot("36-backfire-side", -3.4f, .3f, -2.9f, 0, 0, -2.6f, 40);
        Roll(20, 0, 0, true);
        Debug.Log($"AXE car: on the hand brake {most:0} turns; {idle} puffs a second, {puffs} with gas; its pipes burn {burns:0.00}, a little later {x.Fire:0.00}");
        Need(burns > .3f && x.Fire == 0 && x.flames.All(f => !f.enabled), "the fire from its pipes does not come and go");
        car_.motor.Start(false); car_.Driven = false;
        UnityEngine.Random.state = rnd;
        car_.Place(home, yaw);
        Roll(60);
    }

    // lone bright points on the car, brighter than all that is two points about them: the sky in its thin rims (Car.shader)
    static void Dots(string where, float x, float y, float z, float tx, float ty, float tz)
    {
        const int w = 1600, h = 720;
        eye.transform.position = By(x, y, z); eye.transform.LookAt(By(tx, ty, tz)); eye.fieldOfView = 50;
        Color32[] Take(string name) { var t = Photo(w, h); if (name != null) System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, name + ".jpg"), t.EncodeToJPG(95)); var c = t.GetPixels32(); UnityEngine.Object.DestroyImmediate(t); return c; }
        var with = Take("36-dots-" + where.Split(' ')[0]);
        foreach (var r in car_.shell) r.enabled = false;
        var none = Take(null);
        foreach (var r in car_.shell) r.enabled = true;
        int Light(Color32 c) => (c.r * 3 + c.g * 6 + c.b) / 10;
        bool Its(int i) => Mathf.Abs(with[i].r - none[i].r) + Mathf.Abs(with[i].g - none[i].g) + Mathf.Abs(with[i].b - none[i].b) > 15;
        int dots = 0, its = 0;
        for (int v = 4; v < h - 4; v++)
            for (int u = 4; u < w - 4; u++)
            {
                int i = v * w + u, about = 0, top = 0, like = 0, l = Light(with[i]);
                if (!Its(i)) continue;
                its++;
                bool alone = true;
                for (int k = 0; k < 9 && alone; k++)
                {
                    if (k == 4) continue;
                    int a = k % 3 - 1, b = k / 3 - 1, j = i + a * 2 + b * 2 * w, far = Light(with[j]);
                    alone = Its(j); about += far; top = Mathf.Max(top, far);
                    if (Light(with[i + a + b * w]) > l - 22) like++;
                }
                if (alone && like <= 2 && l > about / 8 + 45 && l > top + 22) dots++;
            }
        Debug.Log($"AXE car, {where}: {dots} lone bright points in {its} ({dots * 1000f / Mathf.Max(1, its):0.0} in a thousand)");
        Need(dots * 1000f / Mathf.Max(1, its) < (where.StartsWith("before") ? 1.2f : .5f), $"rows of white dots stand on the car, {where}: {dots}");
    }
    static Vector3 By(float x, float y, float z) => car_.transform.TransformPoint(new Vector3(x, y, z) * Car.Big);
    static void CarShot(string name, float x, float y, float z, float ax, float ay, float az, float fov = 40, int w = 1200, int h = 760) => Shot(name, By(x, y, z), By(ax, ay, az), fov, w, h);
    static bool Ready()
    {
        car_ = who.car;
        if (!car_) { Need(false, "the car is not in the world"); return false; }
        car_.Setup();
        return true;
    }
    // a long strip that is flat and hard, away from everything, for the numbers
    static GameObject Strip(Vector3 at, float length, float wide)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name = "Strip";
        o.transform.localScale = new Vector3(wide, 1, length);
        o.transform.position = at + Vector3.down * .5f;
        o.layer = 0;
        Physics.SyncTransforms();
        return o;
    }

    static void Drives()
    {
        if (!Ready()) return;
        var mode = Physics.simulationMode;
        Begin();
        Vector3 home = car_.At;
        float yaw = car_.Yaw;
        Stand(home.x - 4, home.z - 6, 0);
        car_.Place(home, yaw);
        Roll(150);
        Vector3 rests = car_.At;
        Roll(60);
        Debug.Log($"AXE car: at rest on {car_.Standing} wheels, moves {(car_.At - rests).magnitude * 1000:0.0} mm in a second, leans {Vector3.Angle(car_.transform.up, Vector3.up):0.0}");
        Need(car_.Standing == 4 && (car_.At - rests).magnitude < .01f, "the car does not stand still");
        CarShot("36-car-front", 2.6f, 1.0f, 4.2f, 0, .3f, .3f);
        CarShot("36-car-back", -2.7f, 1.1f, -4.3f, 0, .3f, -.3f);
        CarShot("36-car-side", -5.4f, .8f, 0, 0, .3f, 0);
        CarShot("36-car-signs", .3f, .55f, 3.7f, 0, .2f, 2, 34);
        CarShot("36-car-signs-back", -.3f, .75f, -3.9f, 0, .3f, -2, 34);
        CarShot("36-car-glass", 2.5f, 1.5f, -2.6f, .5f, .45f, .2f, 46);
        CarShot("36-car-glass-side", 3.2f, .9f, .2f, .5f, .45f, 0, 40);
        CarShot("36-car-wheel", -2.3f, .1f, 2.0f, -.82f, -.06f, 1.45f, 30);
        // its number: one that could be given out in Britain today
        var plate = car_.GetComponent<Plate>();
        var dice = new System.Random(7);
        for (int i = 0; i < 500; i++) { string n = Plate.New(DateTime.Now.AddDays(i * 9), dice); if (!Plate.Good(n)) { Need(false, "a number plate reads " + n); break; } }
        Need(Plate.Age(new DateTime(2026, 12, 31)) == 76 && Plate.Age(new DateTime(2027, 2, 1)) == 76 && Plate.Age(new DateTime(2027, 3, 1)) == 27 && Plate.Age(new DateTime(2024, 9, 1)) == 74, "the plate's half year is wrong");
        plate.Say("SK76 RXV");
        CarShot("36-plate-back", -.5f, .7f, -3.6f, 0, .33f, -2.3f, 30);
        CarShot("36-plate-front", .5f, .5f, 3.7f, 0, .07f, 2.3f, 30);
        CarShot("36-exhausts", -.9f, .1f, -3.7f, 0, 0, -2.2f, 34);
        Dots("behind it", -1.1f, .55f, -3.9f, .2f, .15f, -2.2f); Dots("before it", 1.7f, .8f, 4.4f, 0, .2f, 1.6f); Dots("beside it", -3.6f, 1.0f, -1.6f, -.6f, .3f, 0);
        CarShot("36-paint", 2.2f, .9f, 1.6f, .7f, .3f, .3f, 34);
        Pipes_(home, yaw);
        Gears(home, yaw);
        CarShot("36-behind", 0, 1.35f, -5.7f, 0, .4f, 0, 62);
        CarShot("36-car-far", 9, 2.4f, 13, 0, .3f, 0, 40);
        foreach (Car.Part p in Enum.GetValues(typeof(Car.Part))) car_.Move(p, 1);
        Roll(150);
        CarShot("37-doors-front", 3.4f, 1.9f, 4.4f, 0, .4f, 0, 46);
        CarShot("37-doors-back", -3.4f, 1.9f, -4.6f, 0, .4f, -.2f, 46);
        CarShot("37-doors-inside", -2.1f, .95f, -.5f, .1f, .35f, .35f, 52);
        foreach (Car.Part p in Enum.GetValues(typeof(Car.Part))) { Need(car_.Of(p).open > .97f, $"the {p} does not open"); car_.Move(p, 0); }
        Roll(150);
        foreach (Car.Part p in Enum.GetValues(typeof(Car.Part))) Need(car_.Of(p).shut, $"the {p} does not shut");

        // the numbers, on a hard flat strip high above the forest
        Vector3 up = new Vector3(home.x, home.y + 300, home.z);
        var strip = Strip(up, 3000, 400);
        car_.Place(up + Vector3.back * 1300, 0);
        car_.Driven = true; car_.motor.Start(true);
        void Car_(int steps, float go, float steer = 0, bool hand = false, Action<int> each = null)
        {
            for (int i = 0; i < steps; i++) { car_.Drive(go, steer, hand); car_.Tick(Fixed); Physics.Simulate(Fixed); each?.Invoke(i); }
        }
        Car_(120, 0);
        float to100 = 0, to200 = 0, top = 0, nose = 0;
        Car_(60 * 28, 1, 0, false, i => { float k = car_.Speed * 3.6f; if (to100 == 0 && k >= 100) to100 = (i + 1) * Fixed; if (to200 == 0 && k >= 200) to200 = (i + 1) * Fixed; top = Mathf.Max(top, k); nose = Mathf.Max(nose, Mathf.Abs(car_.At.x - up.x)); });
        Debug.Log($"AXE car: 0-100 km/h in {to100:0.0} s, 0-200 in {to200:0.0} s, {top:0} km/h after 28 s, {nose:0.00} m off its line");
        Need(to100 > 3 && to100 < 4.8f, $"0-100 km/h takes {to100:0.0} s; the real one takes 3.9");
        Need(nose < 1.5f, "it does not go straight on");
        car_.Place(up + Vector3.back * 1300, 0); car_.motor.Start(true);
        Car_(120, 0);
        Car_((int)(to100 * 60) + 6, 1);
        Vector3 from = car_.At;
        float v0 = car_.Speed;
        int took = 0;
        while (car_.Speed > .3f && took < 600) { Car_(1, -1); took++; }
        // (from 100 on its clock, in metres of the real size: the world is a third larger)
        float stops = (car_.At - from).magnitude * (27.8f * 27.8f) / Mathf.Max(1, v0 * v0) * Car.Big;
        Debug.Log($"AXE car: brakes from 100 km/h on its clock in {stops:0.0} m, {took * Fixed:0.0} s from {v0 * 3.6f / Car.Big:0}");
        Need(stops > 30 && stops < 38, $"it needs {stops:0} m to stop from 100 km/h; real ones 34-38");
        // full lock at three speeds: it goes round, and it stays on its wheels
        foreach (float want in new[] { 8f, 18f, 32f })
        {
            car_.Place(up, 0); car_.motor.Start(true);
            Car_(120, 0);
            car_.body.linearVelocity = car_.transform.forward * want;
            float y0 = car_.Yaw, tip = 0, slid = 0, all = 0, last = y0;
            Car_(180, .35f, 1, false, i => { tip = Mathf.Max(tip, Vector3.Angle(car_.transform.up, Vector3.up)); Vector3 l = car_.transform.InverseTransformDirection(car_.body.linearVelocity); if (l.magnitude > 2) slid = Mathf.Max(slid, Mathf.Abs(Mathf.Atan2(l.x, Mathf.Abs(l.z))) * Mathf.Rad2Deg); all += Mathf.DeltaAngle(last, car_.Yaw); last = car_.Yaw; });
            Debug.Log($"AXE car: full lock at {want * 3.6f:0} km/h turns {all:0} degrees in 3 s, leans {tip:0.0}, slides {slid:0.0}");
            Need(tip < 12, $"it nearly falls over in a bend at {want * 3.6f:0} km/h");
            Need(all > 30, $"it does not turn at {want * 3.6f:0} km/h");
            Need(slid < 35, $"it spins in a bend at {want * 3.6f:0} km/h");
        }
        // standing with the engine on it stands: level, and on a bank as steep as the forest's
        foreach (float bank in new[] { 0f, 9f })
        {
            strip.transform.rotation = Quaternion.Euler(-bank, 0, bank * .5f);
            Physics.SyncTransforms();
            car_.Place(up + Vector3.up * .6f, 20); car_.motor.Start(true);
            Car_(240, 0);
            Vector3 lo = car_.At, hi = lo, top0 = car_.transform.up;
            float tilt = 0;
            Car_(180, 0, 0, false, i => { lo = Vector3.Min(lo, car_.At); hi = Vector3.Max(hi, car_.At); tilt = Mathf.Max(tilt, Vector3.Angle(car_.transform.up, top0)); });
            Debug.Log($"AXE car: standing on a bank of {bank:0} degrees it shakes by {(hi - lo).magnitude * 1000:0.00} mm and {tilt:0.000} degrees");
            Need((hi - lo).magnitude < .0015f && tilt < .02f, $"on a bank of {bank:0} degrees the standing car shakes by {(hi - lo).magnitude * 1000:0.0} mm, {tilt:0.00} degrees");
        }
        strip.transform.rotation = Quaternion.identity;
        Physics.SyncTransforms();
        // the handbrake brings the tail round
        car_.Place(up, 0); car_.motor.Start(true);
        Car_(120, 0);
        car_.body.linearVelocity = car_.transform.forward * 16;
        float tail = 0;
        Car_(90, 0, 1, true, i => { Vector3 l = car_.transform.InverseTransformDirection(car_.body.linearVelocity); if (l.magnitude > 2) tail = Mathf.Max(tail, Mathf.Abs(Mathf.Atan2(l.x, Mathf.Abs(l.z))) * Mathf.Rad2Deg); });
        Debug.Log($"AXE car: with the handbrake its tail comes round by {tail:0}");
        Need(tail > 18, "the handbrake does nothing");
        UnityEngine.Object.DestroyImmediate(strip);

        // over the road, its kerb and into the forest: across, not along
        car_.Place(home, yaw + 90); car_.motor.Start(true);
        Roll(60);
        float worst = 0, jolt = 0;
        Vector3 before = car_.body.linearVelocity;
        Roll(60 * 9, .7f, 0, false, i =>
        {
            float under = Land.H(car_.At.x, car_.At.z) - car_.At.y;
            worst = Mathf.Max(worst, under);
            jolt = Mathf.Max(jolt, (car_.body.linearVelocity - before).magnitude / Fixed); before = car_.body.linearVelocity;
        });
        Debug.Log($"AXE car: nine seconds through the forest, {(car_.At - home).magnitude:0} m far, {car_.Speed * 3.6f:0} km/h, hardest jolt {jolt / 9.81f:0.0} g, deepest {worst:0.00} m under the ground line");
        Need(worst < .45f, "it sinks into the ground");
        if ((car_.At - home).magnitude < 9)
        {
            string ahead_ = string.Join(", ", Physics.OverlapBox(car_.At + car_.transform.forward * 1.5f + Vector3.up * .5f, new Vector3(1.6f, .8f, 3.2f), car_.transform.rotation, ~0, QueryTriggerInteraction.Ignore).Where(c => c.name != "Ground" && !c.transform.IsChildOf(car_.transform)).Select(c => $"{c.name} {c.bounds.size} at {c.bounds.center}"));
            Need(false, $"it does not get away from where it stands: {ahead_}");
        }
        CarShot("38-forest", 3.4f, 1.6f, 5.2f, 0, .3f, 0, 46);
        car_.motor.Start(false); car_.Driven = false;
        car_.Place(home, yaw);
        Roll(150);
        // he goes far away, and it is still there when he comes back
        Vector3 left = car_.At;
        car_.body.isKinematic = false;
        for (int i = 0; i < 120; i++) { World.Main.Fill(home + new Vector3(400, 0, 0), him.moves); car_.Tick(Fixed); Physics.Simulate(Fixed); }
        Need((car_.At - left).magnitude < .1f, $"left alone it goes {(car_.At - left).magnitude:0.0} m");
        Roll(90);
        Need((car_.At - left).magnitude < .2f && car_.Standing == 4, "it does not stand where it was left");
        Physics.simulationMode = mode;
        Player.Main = null;
    }

    // ---- getting in, sitting, getting out, and whether anything of him goes through anything of it
    static Mesh bared;
    // which bone each point of his skin mostly follows
    static int[] owner;
    static readonly Dictionary<string, int> through = new Dictionary<string, int>();
    class Bits_ { public Vector3[] v; public int[] t; public string name; }
    static List<Bits_> CarBits() => car_.shell.Where(r => r.name.EndsWith("_0") && !r.name.StartsWith("wheel_")).Select(r =>
    {
        var m = r.GetComponent<MeshFilter>().sharedMesh;
        return new Bits_ { v = m.vertices.Select(p => r.transform.TransformPoint(p)).ToArray(), t = m.triangles, name = r.name };
    }).ToList();

    // how many edges of his skin go through a face of the car; his arms and hands take hold of things and are left out
    static int Through(bool[] arms, int[] edges, string when)
    {
        bared ??= new Mesh();
        him.skin.BakeMesh(bared, true);
        var v = bared.vertices.Select(p => him.skin.transform.TransformPoint(p)).ToArray();
        const float Cell = .06f;
        Vector3Int C(Vector3 p) => Vector3Int.FloorToInt(p / Cell);
        var grid = new Dictionary<Vector3Int, List<int>>();
        for (int e = 0; e < edges.Length; e += 2)
        {
            if (arms[edges[e]] || arms[edges[e + 1]]) continue;
            var c = C((v[edges[e]] + v[edges[e + 1]]) / 2);
            if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<int>();
            l.Add(e);
        }
        Bounds all = him.skin.bounds; all.Expand(.1f);
        int n = 0;
        foreach (var b in CarBits())
            for (int i = 0; i < b.t.Length; i += 3)
            {
                Vector3 p = b.v[b.t[i]], q = b.v[b.t[i + 1]], r = b.v[b.t[i + 2]], lo = Vector3.Min(p, Vector3.Min(q, r)), hi = Vector3.Max(p, Vector3.Max(q, r));
                if (hi.x < all.min.x || hi.y < all.min.y || hi.z < all.min.z || lo.x > all.max.x || lo.y > all.max.y || lo.z > all.max.z) continue;
                lo = Vector3.Max(lo, all.min); hi = Vector3.Min(hi, all.max);
                Vector3Int a = C(lo - Vector3.one * .02f), z = C(hi + Vector3.one * .02f);
                for (int x = a.x; x <= z.x; x++) for (int y = a.y; y <= z.y; y++) for (int w = a.z; w <= z.z; w++)
                {
                    if (!grid.TryGetValue(new Vector3Int(x, y, w), out var l)) continue;
                    foreach (int e in l) if (Pierces(v[edges[e]], v[edges[e + 1]], p, q, r)) { n++; string k = when + " " + him.skin.bones[owner[edges[e]]].name + " in " + b.name; through[k] = through.TryGetValue(k, out var m) ? m + 1 : 1; }
                }
            }
        return n;
    }
    static bool Pierces(Vector3 a, Vector3 b, Vector3 p, Vector3 q, Vector3 r)
    {
        Vector3 d = b - a, e1 = q - p, e2 = r - p, h = Vector3.Cross(d, e2);
        float det = Vector3.Dot(e1, h);
        if (Mathf.Abs(det) < 1e-12f) return false;
        Vector3 s = a - p, k = Vector3.Cross(s, e1);
        float u = Vector3.Dot(s, h) / det, w = Vector3.Dot(d, k) / det, t = Vector3.Dot(e2, k) / det;
        return u >= 0 && w >= 0 && u + w <= 1 && t >= 0 && t <= 1;
    }

    static void Sits()
    {
        if (!Ready()) return;
        var mode = Physics.simulationMode;
        Begin();
        Weapon(false);
        Vector3 home = car_.At;
        float yaw = car_.Yaw;
        car_.Place(home, yaw);
        Vector3 p = By(-1.95f, 0, -.5f);
        Stand(p.x, p.z, yaw + 40);
        Roll(90);
        Play(20);
        // his skin's edges, and which points belong to his arms
        var mesh = him.skin.sharedMesh;
        var w = mesh.boneWeights;
        var bones = him.skin.bones;
        owner = w.Select(x => x.boneIndex0).ToArray();
        var arm = bones.Select(b => { for (var t = b; t; t = t.parent) if (t.name.StartsWith("upper_arm") || t.name.StartsWith("shoulder")) return true; return false; }).ToArray();
        var arms = w.Select(x => (arm[x.boneIndex0] ? x.weight0 : 0) + (arm[x.boneIndex1] ? x.weight1 : 0) + (arm[x.boneIndex2] ? x.weight2 : 0) + (arm[x.boneIndex3] ? x.weight3 : 0) > .5f).ToArray();
        var tri = mesh.triangles;
        var set = new HashSet<(int, int)>();
        for (int i = 0; i < tri.Length; i += 3) for (int k = 0; k < 3; k++) { int a = tri[i + k], b = tri[i + (k + 1) % 3]; set.Add((Mathf.Min(a, b), Mathf.Max(a, b))); }
        var edges = set.SelectMany(e => new[] { e.Item1, e.Item2 }).ToArray();
        through.Clear();
        Need(who.CarHint(out _) == "Drive", "no word that he can drive");
        Need(who.GetIn(), "he cannot get into the car");
        int n = 0, bad = 0, seen = 0;
        float grip = 9;
        float jump = 0;
        Vector3 hip = him.Pose_.Hips;
        var last = Player.Trip.None;
        int since = 0;
        for (; n < 60 * 9 && who.trip != Player.Trip.Sits && who.trip != Player.Trip.None; n++)
        {
            if (!who.Aboard)
            {
                World.Main.Fill(him.moves.At, him.moves);
                him.moves.Ask(Vector2.zero, yaw, 0, false, false, false, false, 0);
                who.Board(him.moves, Fixed);
                if (!who.Aboard)
                {
                    Vector3 was = him.moves.At;
                    him.moves.Step(Fixed);
                    who.Keep(him.moves, was);
                    him.flight.Read(him.moves);
                    him.transform.SetPositionAndRotation(him.moves.At, Quaternion.Euler(0, him.moves.Yaw, 0));
                    car_.Tick(Fixed); Physics.Simulate(Fixed); Physics.SyncTransforms(); car_.Show(Fixed);
                    him.Pose(Fixed); alive.Swing(Fixed);
                }
                else Roll(1);
            }
            else Roll(1);
            if (who.trip == Player.Trip.Pulls && him.Pose_.grabs is Vector3) grip = Mathf.Min(grip, him.Pose_.HandOff);
            float by = Vector3.Distance(hip, him.Pose_.Hips); hip = him.Pose_.Hips; jump = Mathf.Max(jump, by);
            if (who.trip != last) { Debug.Log($"AXE car: {who.trip} after {n * Fixed:0.00} s, at {car_.frame.InverseTransformPoint(him.transform.position)}"); last = who.trip; since = n; }
            if (n % 14 == 0) CarShot($"39-in-{n:000}", -3.0f, 1.25f, -1.7f, -.6f, .35f, 0, 46, 640, 480);
            if (n % 14 == 7 && who.Aboard) CarShot($"39-in-front-{n:000}", -1.6f, 1.2f, 2.9f, -.55f, .4f, 0, 42, 640, 480);
            if (who.Aboard && n % 3 == 0) { seen++; bad += Through(arms, edges, $"{who.trip} {n - since}"); }
        }
        Need(who.trip == Player.Trip.Sits, "he never gets into the car: " + who.trip);
        Debug.Log($"AXE car: in after {n * Fixed:0.0} s, his hips never jump further than {jump * 1000:0} mm in one picture; {bad} places through the car in {seen} moments");
        Debug.Log($"AXE car: his hand comes to {grip * 1000:0} mm of the door's handle");
        Need(grip < .03f, $"his hand misses the door's handle by {grip * 1000:0} mm");
        Need(jump < .09f, $"his body jumps {jump * 1000:0} mm in one picture getting in");
        if (who.trip != Player.Trip.Sits) { Physics.simulationMode = mode; Player.Main = null; return; }
        Roll(60);
        CarViews();
        CarShot("40-sits-side", -3.1f, .95f, .1f, -.3f, .4f, 0, 34);
        CarShot("40-sits-front", -.5f, .95f, 3.0f, -.36f, .42f, 0, 30);
        CarShot("40-sits-hands", .25f, .82f, -.15f, -.38f, .42f, .4f, 66);
        CarShot("40-sits-above", .15f, .80f, .35f, -.36f, .40f, .1f, 74);
        CarShot("40-behind", 0, 1.9f, -5.6f, 0, .5f, 0, 50, 1280, 592);
        int sat = 0;
        foreach (float s in new[] { 0f, -.5f, .5f, -1, 1 })
        {
            Roll(30, 0, s);
            sat += Through(arms, edges, "steers " + s);
            Debug.Log($"AXE car: wheel turned {car_.WheelTurn:0}, his palms are {him.Pose_.Short * 1000:0} mm off the rim");
            Need(him.Pose_.Short < .03f, $"his hands are not on the wheel at {car_.WheelTurn:0} degrees");
            if (s != 0) CarShot($"41-steers-{s * 10:0}", .25f, .82f, -.15f, -.38f, .42f, .4f, 66, 800, 600);
        }
        Roll(30);
        Roll(150, 1);
        CarShot("41-drives", -4.2f, 1.5f, 5.0f, 0, .4f, 0, 42);
        Roll(12, 1, .6f); sat += Through(arms, edges, "drives");
        for (int i = 0; i < 480 && Mathf.Abs(car_.Speed) > .3f; i++) Roll(1, car_.Speed > 0 ? -1 : 0, 0, true);
        Roll(40, 0, 0, true);
        Need(who.GetOut(), "he cannot get out");
        int m = 0;
        for (; m < 60 * 8 && who.trip != Player.Trip.None; m++) { Roll(1); if (m % 16 == 0) CarShot($"42-out-{m:000}", -3.0f, 1.25f, -1.7f, -.6f, .35f, 0, 46, 640, 480); if (who.Aboard && m % 4 == 0) bad += Through(arms, edges, "out"); }
        Need(who.trip == Player.Trip.None && !him.car, "he never gets out");
        Roll(100);
        Play(20);
        CarShot("42-stands", -3.6f, 1.3f, 1.2f, -.8f, .4f, 0, 46);
        foreach (var t in through.OrderByDescending(x => x.Value).Take(20)) Debug.Log($"AXE car: {t.Value} through, {t.Key}");
        Need(sat == 0, $"sitting he goes through the car at {sat} places");
        Need(bad == 0, $"getting in and out he goes through the car at {bad} places");
        Need(Physics.OverlapCapsule(him.moves.At + Vector3.up * .5f, him.moves.At + Vector3.up * 1.2f, .2f, 1 << Car.Layer).Length == 0, "he stands in the car after getting out");
        car_.Place(home, yaw);
        Roll(150);
        Physics.simulationMode = mode;
        Player.Main = null;
    }
}
