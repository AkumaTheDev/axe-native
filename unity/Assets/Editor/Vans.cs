using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The Zabubus van (blender/van.py, van_game.py, van_pack.py): what makes it a van and not the Audi. Its file is locked up like the car's.
public static partial class Build
{
    [Serializable] class VanTop { public float[] flat; public float back; public float[] outs; }
    static bool VanHere => File.Exists(CarAt + "van.bytes");

    static Sheet VanSheet()
    {
        // how high its top is, measured on the model: blender/van_pack.py
        var top = JsonUtility.FromJson<VanTop>(File.ReadAllText(CarAt + "van_top.json"));
        var s = new Sheet
        {
            name = "van", kind = 1, seats = 2,
            // by its own handling file: 2500 kg, five gears, 158 km/h, three tenths of a g a pedal, its weight a hand under its middle, 33 degrees of lock; the engine is a Sprinter's diesel
            mass = 2500, bulk = new Vector3(6.4f, 2, 2.2f), balance = new Vector3(0, -.10f, .10f), axles = 4.39f, track = 1.72f, drag = .68f, presses = .2f,
            round = .40f, up = .08f, down = .10f, nods = 1.55f, damp = .32f, rebound = .5f, roll = 16000, turns = 33, ahead = .30f,
            brakes = 17500, hand = 5600, grip = .86f,
            idle = 760, red = 4600, launch = 1900, newton = 440, weight = .24f,
            pulls = new AnimationCurve(new Keyframe(0, .62f), new Keyframe(.18f, 1), new Keyframe(.55f, 1), new Keyframe(.82f, .80f), new Keyframe(1, .55f)),
            gears = new[] { -3.2f, 3.6f, 2.19f, 1.41f, 1, .83f }, final = 3.9f, change = .24f, upAt = 1750, downAt = 1050, kickAt = 2300, bangs = false,
            handle = new Vector3(-.06f, .26f, 1.42f), steps = new Vector3(-.09f, 0, 1.526f), sits = new Vector3(-.119f, .58f, 1.526f), rim = .19f, pane = new Vector2(.066f, .75f), oneLamp = true,
            half = new Vector2(1.02f, 3.56f), top = top.flat, topOut = top.outs, topBack = top.back,
            floor = .07f, lip = -3.46f, roof = 2.10f, side = .88f, twin = true, walkIn = true,
        };
        // its load: five rows of three, two high, from the front; between the wheel arches they stand closer
        var l = new List<Vector3>();
        for (int high = 0; high < 2; high++)
            for (int row = 0; row < 5; row++)
                foreach (float x in new[] { 0, -.30f, .30f }) l.Add(new Vector3(x, s.floor + high * (Delivery.Edge / Car.Big + .004f), .55f - row * .32f));
        s.berths = l.ToArray();
        return s;
    }

    // what swings on it: two front doors, one that slides, two behind, and the bonnet
    static Car.Leaf[] VanLeaves(Dictionary<string, Transform> at, Func<string, Vector3> bone, Func<Transform, Vector3, Vector3, BoxCollider> box)
    {
        Car.Leaf Door(string n, float most, Vector3 outer, Vector3 inner, float sweep, Vector3 lo, Vector3 hi, bool solid = false)
        {
            var l = new Car.Leaf { t = at[n], axis = Vector3.up, most = most, outer = outer, inner = inner, sweep = sweep * Car.Big, box = box(at[n], lo, hi) };
            l.box.enabled = solid;
            return l;
        }
        Vector3 lh = bone("handle_dside_f") - bone("door_dside_f"), rh = bone("handle_pside_f") - bone("door_pside_f");
        var all = new Car.Leaf[6];
        all[0] = Door("door_dside_f", 66, lh, new Vector3(.14f, .10f, -.62f), 1.12f, new Vector3(-.07f, -.6f, -1.08f), new Vector3(.07f, 1.0f, -.05f));
        all[2] = Door("door_pside_f", -66, rh, new Vector3(-.14f, .10f, -.62f), 1.12f, new Vector3(-.07f, -.6f, -1.08f), new Vector3(.07f, 1.0f, -.05f));
        all[1] = Door("door_dside_r", 100, new Vector3(.80f, -.48f, -.10f), new Vector3(.80f, -.48f, .05f), .92f, new Vector3(.02f, -1.0f, -.10f), new Vector3(.88f, .98f, 0));
        all[5] = Door("boot", -100, new Vector3(-.62f, -.48f, -.10f), new Vector3(-.80f, -.48f, .05f), .92f, new Vector3(-.88f, -1.0f, -.10f), new Vector3(-.02f, .98f, 0));
        all[1].rear = all[5].rear = true;
        // it is solid wherever it has been slid to
        all[3] = Door("door_pside_r", 0, new Vector3(.25f, -.10f, .22f), new Vector3(.1f, -.10f, .2f), .2f, new Vector3(.09f, -.9f, -1.15f), new Vector3(.20f, 1.0f, .34f), true);
        all[3].slides = new Vector3(.10f, 0, -1.28f);
        all[4] = new Car.Leaf { t = at["bonnet"], axis = Vector3.right, most = -50, outer = new Vector3(0, -.20f, .96f), inner = new Vector3(0, -.20f, .96f), sweep = 1.0f * Car.Big };
        return all;
    }
    // solid: hollow behind, so that one can stand in it
    static BoxCollider[] VanHull(Transform frame, Func<Transform, Vector3, Vector3, BoxCollider> box, out BoxCollider[] lids)
    {
        BoxCollider B(float x0, float y0, float z0, float x1, float y1, float z1) => box(frame, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
        var floor = B(-.98f, -.12f, -3.50f, .98f, .06f, 1.05f);
        floor.name = "Floor";
        lids = new[] { B(-.95f, .06f, -3.54f, .95f, 2.06f, -3.42f) };
        return new[]
        {
            floor, B(-1.0f, .06f, -3.44f, -.90f, 1.45f, 1.05f), B(-.98f, 1.45f, -3.44f, -.84f, 2.10f, 1.05f), B(.90f, .06f, -3.44f, 1.0f, 1.45f, -.46f), B(.84f, 1.45f, -3.44f, .98f, 2.10f, -.46f),
            B(-.84f, 2.10f, -3.44f, .84f, 2.18f, 1.30f), B(-.90f, .06f, -2.12f, -.46f, .42f, -1.30f), B(.46f, .06f, -2.12f, .90f, .42f, -1.30f),
            B(-.99f, -.14f, 1.05f, .99f, .92f, 3.10f), B(-.84f, -.14f, 3.10f, .84f, .74f, 3.52f), B(-.88f, .92f, 1.05f, .88f, 2.10f, 1.45f), B(-.84f, .92f, 1.45f, .84f, 1.62f, 1.95f), B(-.82f, .92f, 1.95f, .82f, 1.20f, 2.35f),
        };
    }

    // ---- looked at from all sides with everything open, loaded, got into and driven
    static void Vanned()
    {
        Need(!VanHere || who.cars.Length > 1, "the van's file is here and there is no van");
        if (who.cars.Length < 2) return;
        var first = who.car;
        var van = car_ = who.car = who.cars[1];
        first.gameObject.SetActive(false);
        van.gameObject.SetActive(true);
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        // (looked at in the open yard: where it stands by itself its back is to the warehouse's door)
        Vector3 parked = van.At; float turned_ = van.Yaw, floor = Land.Grounds.height + Land.Slab;
        Vector3 home = new Vector3(Land.Grounds.at.x - 5, parked.y, Land.Grounds.at.y + 4); float yaw = 0;
        World.Main.Fill(home, him.moves);
        Weapon(false);
        van.Place(home, yaw);
        Vector3 W(float x, float y, float z) => van.frame.TransformPoint(new Vector3(x, y, z));
        void Ticks(int n) { for (int i = 0; i < n; i++) { van.Tick(Fixed); Physics.Simulate(Fixed); van.Show(Fixed); } Physics.SyncTransforms(); }
        van.GetComponent<Plate>().Say("SK76 ZBU");
        Ticks(120);
        Vector3 rest = van.At;
        Ticks(60);
        float low = float.MaxValue;
        foreach (var w in van.wheels) low = Mathf.Min(low, w.position.y - van.Round - floor);
        Debug.Log($"AXE van: at rest on {van.Standing} wheels, moves {(van.At - rest).magnitude * 1000:0.0} mm in a second, {low * 1000:0} mm over the ground, upright {van.transform.up.y:0.000}");
        Need((van.At - rest).magnitude < .003f && Mathf.Abs(low) < .06f && van.transform.up.y > .98f, "the van does not stand as it should");
        Stand(W(-4, 0, 6), yaw + 200);
        Shot("97-van-front", W(-3.6f, 1.3f, 7.2f), W(0, .7f, 1.2f), 50, 1400, 760);
        Shot("97-van-side", W(-7.4f, 1.1f, .2f), W(0, .7f, 0), 50, 1400, 760);
        Shot("97-van-back", W(2.8f, 1.5f, -7.6f), W(0, .7f, -1.5f), 50, 1400, 760);
        // close by its wheels, as one stands beside it: here its paint had teeth and the shadows steps
        foreach (int k in new[] { -1, 1 })
        {
            string at = k < 0 ? "left" : "right";
            Shot("97-van-near-front-" + at, W(k * 2.9f, .75f, 1.9f), W(k * .9f, .55f, 2.1f), 55, 1400, 760);
            Shot("97-van-near-door-" + at, W(k * 2.9f, .7f, .7f), W(k * .9f, .95f, 1.7f), 55, 1400, 760);
            Shot("97-van-near-rear-" + at, W(k * 2.9f, .8f, -1.6f), W(k * .9f, .55f, -1.6f), 55, 1400, 760);
        }
        Shot("97-van-plate-front", W(.5f, .25f, 5.0f), W(0, .05f, 3.4f), 32, 1000, 600);
        Shot("97-van-plate-back", W(-.9f, .55f, -4.9f), W(-.43f, .25f, -3.4f), 32, 1000, 600);

        // all of it opens and shuts
        for (int i = 0; i < 6; i++) van.Move((Car.Part)i, 1);
        Ticks(150);
        Need(van.leaves.All(l => l.open > .99f), "a door of the van does not open: " + string.Join(" ", van.leaves.Select(l => l.open.ToString("0.00"))));
        Shot("97-van-open-back", W(1.9f, 1.5f, -7.2f), W(0, .8f, -1.5f), 52, 1400, 760);
        Shot("97-van-open-right", W(6.2f, 1.6f, 3.6f), W(0, .7f, .2f), 52, 1400, 760);
        Shot("97-van-open-left", W(-5.6f, 1.6f, 5.2f), W(0, .7f, .8f), 52, 1400, 760);
        Shot("97-van-inside", W(.2f, 1.3f, -3.2f), W(0, .8f, .5f), 75, 1400, 760);

        // he stands in it, on its floor, and its walls hold him
        van.Move(Car.Part.Bonnet, 0); Ticks(120);
        Stand(W(0, .2f, -2.6f), yaw); van.Feel(him.moves);
        float inY = float.NaN, wide = 0;
        for (int k = 0; k < 3; k++)
        {
            him.moves.Place(W(0, sheetFloor(van), -1.0f), yaw + (k == 0 ? 90 : k == 1 ? -90 : 0));
            Play(1); van.Feel(him.moves);
            him.moves.Place(W(0, sheetFloor(van), -1.0f), yaw + (k == 0 ? 90 : k == 1 ? -90 : 0));
            Atop(70, 1, true);
            Vector3 p = van.frame.InverseTransformPoint(him.moves.At);
            inY = p.y; wide = Mathf.Max(wide, Mathf.Abs(p.x));
            Debug.Log($"AXE van: running in the back of it he comes to {p.x:0.00}, {p.y:0.00}, {p.z:0.00}");
            Need(k == 0 || Mathf.Abs(p.x) < .95f && Mathf.Abs(p.y - van.sheet.floor) < .12f && p.z < 1.3f, $"the back of the van does not hold him: {p}");
        }
        Shot("97-van-he-inside", W(.6f, 1.4f, -5.6f), W(0, .9f, -1), 52, 1400, 760);

        // in, and off: how it pulls, turns and stops; and out again
        van.ShutAll(); Ticks(150);
        Need(van.leaves.All(l => l.shut), "a door of the van does not shut");
        who.Next_();
        Vector3 by = W(-1.9f, 0, 1.1f);
        Stand(new Vector3(by.x, floor + .02f, by.z), yaw + 60);
        Physics.SyncTransforms();
        string hint = who.CarHint(out _);
        bool gets = who.GetIn();
        Need(hint == "Drive" && gets, $"he cannot get into the van: {hint}");
        float leap = 0, grip = 9; Vector3 hips = him.Pose_.Hips; var last = Player.Trip.None; int n = 0;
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
                    him.moves.Step(Fixed); who.Keep(him.moves, was); him.flight.Read(him.moves);
                    him.transform.SetPositionAndRotation(him.moves.At, Quaternion.Euler(0, him.moves.Yaw, 0));
                    van.Tick(Fixed); Physics.Simulate(Fixed); Physics.SyncTransforms(); van.Show(Fixed);
                    him.Pose(Fixed); alive.Swing(Fixed);
                }
                else Roll(1);
            }
            else Roll(1);
            if (who.trip == Player.Trip.Pulls && him.Pose_.grabs is Vector3) grip = Mathf.Min(grip, him.Pose_.HandOff);
            leap = Mathf.Max(leap, (him.Pose_.Hips - hips).magnitude); hips = him.Pose_.Hips;
            if (who.trip != last) { Debug.Log($"AXE van: {who.trip} after {n * Fixed:0.00} s, at {van.frame.InverseTransformPoint(him.transform.position)}"); last = who.trip; }
            if (n % 24 == 0) Shot($"97-van-gets-in-{n:000}", W(-4.2f, 1.5f, 3.6f), W(-.6f, .7f, 1.4f), 42, 900, 620);
        }
        Vector3 seat = van.frame.InverseTransformPoint(him.Pose_.Hips);
        Debug.Log($"AXE van: in after {n * Fixed:0.0} s, his hips leap {leap * 1000:0} mm at most, his hand comes to {grip * 1000:0} mm of the handle, he sits at {seat}");
        Need(who.trip == Player.Trip.Sits, $"he does not get into the van: {who.trip}");
        Need(grip < .05f && leap < .11f, "he does not get into the van as he should");
        if (who.trip == Player.Trip.Sits)
        {
            Roll(60);
            Shot("97-van-sits", W(-2.6f, 1.15f, 2.9f), W(-.45f, .95f, 1.5f), 40, 1200, 760);
            Shot("97-van-sits-side", W(-3.2f, 1.1f, 1.5f), W(-.45f, .95f, 1.5f), 40, 1200, 760);
            Shot("97-van-sits-within", W(.55f, 1.25f, 1.35f), W(-.5f, .9f, 1.75f), 75, 1200, 760);
            Shot("97-van-driver", W(.1f, 1.45f, .55f), W(-.45f, .95f, 2.3f), 75, 1200, 760);
            foreach (float s in new[] { 0f, 1f, -1f })
            {
                Roll(40, 0, s);
                Debug.Log($"AXE van: wheel turned {van.WheelTurn:0}, his palms are {him.Pose_.Short * 1000:0} mm off the rim");
                Need(him.Pose_.Short < .03f, $"his hands are not on the van's wheel at {van.WheelTurn:0} degrees");
                Shot($"97-van-turns-{s}", W(.55f, 1.25f, 1.35f), W(-.5f, .9f, 1.75f), 75, 900, 620);
            }
            Roll(60);
            Need(who.GetOut(), "he cannot get out of the van");
            for (n = 0; n < 60 * 8 && who.trip != Player.Trip.None; n++) { Roll(1); if (n % 40 == 20) Shot($"97-van-gets-out-{n:000}", W(-4.2f, 1.5f, 3.6f), W(-.6f, .7f, 1.4f), 42, 900, 620); }
            Need(who.trip == Player.Trip.None && !him.car, "he never gets out of the van");
            Play(30);
            Vector3 stands = him.moves.At;
            Debug.Log($"AXE van: out again he stands at {van.frame.InverseTransformPoint(stands)}, {stands.y - floor:0.00} over the ground");
            Need(Mathf.Abs(stands.y - floor) < .08f && Physics.OverlapCapsule(stands + Vector3.up * .5f, stands + Vector3.up * 1.2f, .2f, 1 << Car.Layer).Length == 0, "he does not stand beside the van after getting out");
        }
        who.Next_(); him.Board(null);
        van.Driven = false;

        // on a long flat strip of tarmac, by its own handling file
        var strip = Strip(new Vector3(home.x, home.y + 60, home.z + 2000), 4200, 400);
        van.Place(new Vector3(home.x, home.y + 60.6f, home.z), 0);
        van.Driven = true; van.motor.Start(true);
        void Goes(int n, float go, float steer = 0, Action<int> each = null) { for (int i = 0; i < n; i++) { van.Drive(go, steer, false); van.Tick(Fixed); Physics.Simulate(Fixed); van.Show(Fixed); each?.Invoke(i); } }
        float Kmh() => van.Speed * 3.6f / Car.Big;
        Goes(100, 0);
        float fifty = 0, hundred = 0;
        Goes(60 * 55, 1, 0, i => { if (fifty == 0 && Kmh() > 50) fifty = i * Fixed; if (hundred == 0 && Kmh() > 100) hundred = i * Fixed; });
        float fast = Kmh(), off = Mathf.Abs(van.At.x - home.x);
        Debug.Log($"AXE van: 0-50 km/h on its clock in {fifty:0.0} s, 0-100 in {hundred:0.0} s, {fast:0} km/h after 55 s, gear {van.motor.gear}, {off:0.00} m off its line");
        Need(fifty > 2 && fifty < 9 && hundred > 7 && hundred < 32 && fast > 115 && fast < 170 && off < 1.5f, "the van does not drive as a van does");
        van.Place(new Vector3(home.x, home.y + 60.6f, home.z), 0); van.motor.Start(true);
        Goes(100, 0);
        for (int i = 0; i < 2400 && Kmh() < 100; i++) Goes(1, 1);
        Vector3 from = van.At; float took = 0;
        for (; took < 15 && van.Speed > .4f; took += Fixed) Goes(1, -1);
        Debug.Log($"AXE van: brakes from 100 km/h on its clock in {(van.At - from).magnitude / Car.Big:0.0} of its metres, {took:0.0} s");
        Need((van.At - from).magnitude / Car.Big < 75, "the van does not stop");
        van.Place(new Vector3(home.x, home.y + 60.6f, home.z), 0);
        Goes(420, .7f);
        float lean = 1, turned = van.Yaw;
        var leans = new List<string>();
        Goes(240, .3f, 1, i => { lean = Mathf.Min(lean, van.transform.up.y); if (i % 20 == 19) leans.Add($"{Mathf.Acos(Mathf.Min(1, van.transform.up.y)) * Mathf.Rad2Deg:0.0} at {Kmh():0} on {van.Standing}"); });
        Debug.Log("AXE van: leans in the bend " + string.Join(", ", leans));
        Debug.Log($"AXE van: full lock at speed turns it {Mathf.Abs(Mathf.DeltaAngle(turned, van.Yaw)):0} degrees in 4 s, it leans {Mathf.Acos(lean) * Mathf.Rad2Deg:0.0} at most");
        Need(lean > .9f, "the van falls over in a bend");
        UnityEngine.Object.DestroyImmediate(strip);

        van.Driven = false; van.motor.Start(false);
        van.Place(parked, turned_); van.ShutAll();
        who.car = first;
        Physics.simulationMode = mode;
        Stand(0, 0, 0);
    }
    static float sheetFloor(Car c) => c.sheet.floor + .02f;
}
