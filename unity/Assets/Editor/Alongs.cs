using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Riding along: he walks to each passenger door of somebody else's car, gets in, sits while it drives off, and gets out again.
static partial class Build
{
    static void Along()
    {
        var on = UnityEngine.Object.FindFirstObjectByType<Online>();
        if (!on.carLike) return;
        Online.Main = on; Player.Main = who;
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        if (who.car) who.car.gameObject.SetActive(false);
        bool cat_ = who.tiger.gameObject.activeSelf; who.tiger.gameObject.SetActive(false);
        Weapon(false);
        var him_bombs = who.bombs;
        var lane = on.player.body.world.lane;
        Vector3 from = new Vector3(lane.x, 0, lane.y), way = (new Vector3(lane.z, 0, lane.w) - from).normalized, at = from + way * 3.2f;
        World.Main.Fill(at, him.moves);
        var o = on.Join(9, "Axe 9", "");
        o.car = UnityEngine.Object.Instantiate(on.carLike); o.car.gameObject.SetActive(true); o.car.Ghost();
        // it stands on the road as a real one would
        Physics.SyncTransforms();
        o.car.Place(at, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); o.car.body.isKinematic = true;
        var t = new Told { on = o.car.transform.position, onTurn = o.car.transform.rotation, has = Told.Has.Car, revs = 800 };
        void Step()
        {
            t.on += t.onSpeed * Fixed;
            o.car.Follow(t, true, Fixed);
            if (who.Aboard) { who.Wheel(0, 0, false, Fixed); him.look = o.car.transform.forward; }
            else
            {
                World.Main.Fill(him.moves.At, him.moves);
                him.moves.Ask(Vector2.zero, o.car.Yaw, 0, false, false, false, false, 0);
                who.Board(him.moves, Fixed);
                if (!who.Aboard)
                {
                    Vector3 was = him.moves.At;
                    him.moves.Step(Fixed); who.Keep(him.moves, was); him.flight.Read(him.moves);
                    him.transform.SetPositionAndRotation(him.moves.At, Quaternion.Euler(0, him.moves.Yaw, 0));
                }
            }
            Physics.Simulate(Fixed); Physics.SyncTransforms();
            o.car.Show(Fixed); him.Pose(Fixed); alive.Swing(Fixed);
        }
        void See(string name, float x, float y, float z, float ax, float ay, float az, float fov, int w = 800, int h = 600) =>
            Shot(name, o.car.transform.TransformPoint(new Vector3(x, y, z) * Car.Big), o.car.transform.TransformPoint(new Vector3(ax, ay, az) * Car.Big), fov, w, h);
        for (int place = 1; place < 4; place++)
        {
            float side = place % 2 == 1 ? 1 : -1, z = place < 2 ? 0 : -1;
            var part = Player.DoorOf(place);
            Vector3 stand = o.car.frame.TransformPoint(new Vector3(side * 2.3f, 0, z - .4f));
            Stand(new Vector3(stand.x, H(stand.x, stand.z), stand.z), o.car.Yaw - side * 90);
            Physics.SyncTransforms();
            Need(who.CarHint(out _) == "Get in with Axe 9", $"no word of seat {place}: {who.CarHint(out _)}");
            who.Sit(9, o.car, place);
            int n = 0; float jump = 0, grip = 9; var last = Player.Trip.None; Vector3 hip = him.Pose_.Hips;
            for (; n < 60 * 9 && who.trip != Player.Trip.Sits && who.trip != Player.Trip.None; n++)
            {
                Step();
                jump = Mathf.Max(jump, Vector3.Distance(hip, him.Pose_.Hips)); hip = him.Pose_.Hips;
                if (who.trip == Player.Trip.Pulls && him.Pose_.grabs is Vector3) grip = Mathf.Min(grip, him.Pose_.HandOff);
                if (who.trip != last) { last = who.trip; Debug.Log($"AXE along: seat {place}, {last} after {n * Fixed:0.00} s"); }
                if (who.trip is Player.Trip.In && n % 20 == 0) See($"96-seat{place}-in-{n:000}", side * 3, 1.25f, z - 1.6f, side * .6f, .35f, z, 46, 640, 480);
            }
            Need(who.trip == Player.Trip.Sits && him.car == o.car && him.place == place, $"he never gets on to seat {place}: {who.trip}");
            Need(jump < .09f && grip < .05f, $"to seat {place} he jumps {jump * 1000:0} mm in a picture, his hand is {grip * 1000:0} mm off the handle");
            if (who.trip != Player.Trip.Sits) { him.Board(null); continue; }
            for (int i = 0; i < 40; i++) Step();
            Need(!o.car.Open(part), $"the door of seat {place} stays open");
            See($"96-seat{place}-side", side * 3.1f, .95f, z + .1f, side * .3f, .4f, z, 34);
            See($"96-seat{place}-front", side * .5f, .9f, 3, side * .36f, .42f, z, 26);
            See($"96-seat{place}-inside", -side * .30f, .66f, z + .42f, side * .36f, .30f, z + .1f, 80);
            // it drives off with him: he stays on his seat to the millimetre
            Vector3 sits = o.car.transform.InverseTransformPoint(him.Pose_.Hips); float off = 0;
            t.onSpeed = o.car.transform.forward * 20;
            for (int i = 0; i < 30; i++) { Step(); off = Mathf.Max(off, Vector3.Distance(sits, o.car.transform.InverseTransformPoint(him.Pose_.Hips))); }
            t.on -= t.onSpeed * .5f; t.onSpeed = Vector3.zero; Step();
            Need(off < .01f && Vector3.Distance(him.CarryGoing, Vector3.zero) < .01f, $"driving, seat {place} slides {off * 1000:0} mm under him");
            // and the others see him on that seat
            var told = new Told(); Teller.Take(him, who, told);
            var seen = UnityEngine.Object.Instantiate(on.guestLike); seen.gameObject.SetActive(true); seen.Setup(him); seen.now.Between(told, told, 0, 1);
            seen.Stand(Fixed, o.car.transform);
            float aside = Vector3.Distance(seen.Bone(0).position, him.Pose_.Hips) + Vector3.Distance(seen.Head, Ik.Find(him.model, "head").position);
            Need(aside < .02f, $"others see him {aside * 1000:0} mm off seat {place}");
            UnityEngine.Object.DestroyImmediate(seen.gameObject);
            // the window goes down, and a grenade goes out through it while the car drives
            int win = (int)part;
            who.Pane(1);
            for (int i = 0; i < 70; i++) { Step(); who.Fling(Fixed); }
            Need(o.car.Down_(win) > .99f && o.car.Lowered(win), $"window {win} does not go down: {o.car.Down_(win):0.00}");
            See($"97-window{place}-down", side * 3.1f, .95f, z + .1f, side * .3f, .4f, z, 34);
            int before = him_bombs.Flying;
            Vector3 stood_ = t.on, passes = Vector3.zero, was_ = Vector3.zero;
            t.onSpeed = o.car.transform.forward * 15;
            who.aimAt = o.car.transform.TransformPoint(new Vector3(side * 14, .3f, 8));
            who.Sling();
            float reach = 9; int let = -1;
            for (int i = 0; i < 60; i++)
            {
                Step(); who.Fling(Fixed);
                if (who.Flings) reach = Mathf.Min(reach, Vector3.Distance(him.arms.Hands.Palm(place % 2), o.car.frame.TransformPoint(o.car.Opening(win))));
                if (i == 14) See($"97-window{place}-winds", side * 2.0f, 1.0f, z + .9f, side * .5f, .62f, z, 34);
                if (him_bombs.Flying > before && let < 0)
                {
                    let = i;
                    See($"97-window{place}-throws", side * 2.0f, 1.0f, z + .9f, side * .5f, .62f, z, 34);
                    Vector3 local = o.car.frame.InverseTransformPoint(him_bombs.Last);
                    was_ = local;
                    Need(Vector3.Distance(him_bombs.Last, him.arms.Hands.Palm(place % 2)) < .12f, $"the grenade of seat {place} does not leave his hand but {local}");
                }
                if (let >= 0 && i < let + 20)
                {
                    // finely, to see where it goes through the side of the car
                    for (int q = 0; q < 8; q++)
                    {
                        him_bombs.Tick(Fixed / 8);
                        Vector3 l = o.car.frame.InverseTransformPoint(him_bombs.Last) + Quaternion.Inverse(o.car.frame.rotation) * t.onSpeed * (Fixed * (1 - (q + 1) / 8f) / Car.Big);
                        if (Mathf.Abs(was_.x) < .78f && Mathf.Abs(l.x) >= .78f) passes = l;
                        was_ = l;
                    }
                }
            }
            Need(let >= 0, "no grenade leaves seat " + place);
            if (let >= 0)
            {
                Vector3 local = o.car.frame.InverseTransformPoint(him_bombs.Last);
                Need(local.x * side > 2.5f, $"the grenade of seat {place} does not get away from the car: {local}");
            }
            Vector3 open_ = o.car.Opening(win);
            Need(passes != Vector3.zero && passes.y > .57f && passes.y < .95f && Mathf.Abs(passes.z - open_.z) < .44f, $"the grenade of seat {place} does not go through the open window ({open_}) but at {passes}");
            Need(reach < .5f, $"his hand comes no nearer than {reach * 1000:0} mm to the open window at seat {place}");
            Debug.Log($"AXE along: seat {place}, window {win} down, grenade after {let * Fixed:0.00} s, hand {reach * 1000:0} mm from the opening, through it at {passes - open_}");
            who.aimAt = null;
            for (int i = 0; i < 400 && him_bombs.Flying > before; i++) him_bombs.Tick(Fixed);
            t.onSpeed = Vector3.zero;
            t.on = stood_;
            who.Pane(0);
            for (int i = 0; i < 70; i++) { Step(); who.Fling(Fixed); }
            Need(o.car.Down_(win) < .01f, $"window {win} does not come up again");
            Need(who.GetOut(), "he cannot get out of seat " + place);
            for (n = 0; n < 60 * 8 && who.trip != Player.Trip.None; n++) Step();
            Need(who.trip == Player.Trip.None && !him.car && who.place == 0, $"he never gets out of seat {place}");
            Need(Physics.OverlapCapsule(him.moves.At + Vector3.up * .5f, him.moves.At + Vector3.up * 1.2f, .2f, 1 << Car.Layer).Length == 0, $"out of seat {place} he stands in the car");
            for (int i = 0; i < 60; i++) Step();
        }
        UnityEngine.Object.DestroyImmediate(o.car.gameObject);
        on.others.Clear(); Online.Main = null; Player.Main = null;
        who.tiger.gameObject.SetActive(cat_);
        Physics.simulationMode = mode;
        Stand(0, 0, 0);
    }
}
