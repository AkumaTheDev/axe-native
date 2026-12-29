using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Checks of his bare fists (00's five punches, his guard, what they meet) and of which landings he keeps his feet in.
public static partial class Build
{
    static void Bare(bool on)
    {
        Weapon(false);
        him.bare = on;
        him.axe.GetComponent<Renderer>().enabled = !on;
    }

    // one 60th of a second with the button down or not
    static void Box(bool press, float stick = 0)
    {
        him.moves.Ask(new Vector2(0, stick), face, 0, false, true, false, false, 0);
        him.moves.Fists(press);
        World.Main.Fill(him.moves.At, him.moves);
        Vector3 was = him.moves.At;
        him.moves.Step(beat);
        who.Keep(him.moves, was);
        him.flight.Read(him.moves);
        him.transform.SetPositionAndRotation(him.moves.At, Quaternion.Euler(0, him.moves.Yaw, 0));
        Physics.SyncTransforms();
        him.Pose(beat);
        alive.Swing(beat);
    }

    static void Fights(Vector3 door)
    {
        // jumps and hops with the jetpack, by how hard he comes down
        float Drop(int burn, float stick)
        {
            Stand(0, 0, 0);
            Play(20);
            Play(4, stick, false, true);
            Play(3, stick);
            if (burn > 0) Play(burn, stick, false, true);
            float last = 0, top = 0, from = him.moves.At.y;
            for (int i = 0; i < 400 && him.flight.Airborne; i++) { last = him.flight.up; top = Mathf.Max(top, him.moves.At.y - from); Play(1, stick); }
            Need(!him.flight.Airborne, "he never comes down");
            Debug.Log($"AXE came down at {-last:0.0} m/s from {top:0.0} m up after {burn} steps of thrust");
            return -last;
        }
        foreach (int burn in new[] { 0, 30, 60, 90 }) foreach (float stick in new[] { 0f, 1f }) Need(Drop(burn, stick) < Player.HardLanding, "he falls over landing from a jump or a hop with the jetpack");
        Need(Mathf.Sqrt(2 * 9.81f * 14) > Player.HardLanding, "a fall from high up does not hurt him");

        // the five punches of the chain, one tap each
        Bare(true);
        Stand(0, 0, 0);
        for (int i = 0; i < 40; i++) Box(false);
        Shot("70-bare", 1.5f, .9f, 1.7f, .75f, 38, 640, 592);
        string sides = "", names = "";
        float inHead = 0, reach = 0;
        int first = him.moves.Punches;
        string[] name = { "jab", "cross", "hook-left", "hook-right", "uppercut" };
        for (int n = 0; n < 5; n++)
        {
            int count = him.moves.Punches;
            float far = 0;
            bool shot = false;
            for (int i = 0; i < 60; i++)
            {
                Box(i < 4);
                for (int s = 0; s < 2; s++)
                {
                    inHead = Mathf.Max(inHead, him.arms.InHead(him.arms.Hands.Palm(s), .02f, out _));
                    if (him.moves.FistLive && s == him.moves.PunchSide) far = Mathf.Max(far, Vector3.Dot(him.arms.Hands.Palm(s) - him.transform.position, him.transform.forward));
                }
                if (!shot && him.moves.PunchStage == 3) { shot = true; sides += him.moves.PunchSide == 0 ? "L" : "R"; Shot($"71-{n}-{name[n]}", 1.5f, .9f, 1.5f, .8f, 38, 640, 592); Shot($"71-{n}-{name[n]}-side", 2.2f, .8f, .3f, .8f, 38, 640, 592); }
                if (shot && him.moves.PunchStage == 0) break;
            }
            if (him.moves.Punches != count) names += name[n][0];
            reach = Mathf.Max(reach, far);
            Need(far > .28f, $"the {name[n]} does not reach out ({far:0.00} m)");
        }
        for (int i = 0; i < 12; i++) Box(false);
        Shot("72-guard", .9f, 1, 1.9f, .85f, 34, 640, 592);
        Shot("72-guard-side", 2.1f, .8f, .1f, .8f, 34, 640, 592);
        int thrown = him.moves.Punches - first;
        Debug.Log($"AXE punches {thrown} ({names}), hands {sides}, furthest {reach:0.00} m, a hand {inHead * 1000:0.0} mm in his head, guard {him.moves.Guard:0.0}");
        Need(thrown == 5 && sides == "LRLRR", "five taps are not 00's five punches");
        Need(inHead < .012f, "his fists go into his face");
        Need(him.moves.Guard > .9f, "his guard is not up after a punch");
        for (int i = 0; i < 240; i++) Box(false);
        Need(him.moves.Guard < .05f, "his guard never comes down");
        // running with nothing in his hands
        for (int i = 0; i < 40; i++) Box(false, 1);
        Shot("73-run-bare", 1.7f, .8f, 1.2f, .7f, 40, 640, 592);

        // at a table: a punch knocks things off
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        Stand(door + new Vector3(.2f, 0, 4), 0);
        Physics.SyncTransforms();
        var loose = World.Main.Shop.GetComponentInChildren<global::Loose>();
        int moved = 0, landed = 0;
        foreach (var g in loose.all.GroupBy(p => p.tray).Where(g => g.All(p => p.thing.body.isKinematic)))
        {
            var tray = g.First(p => p.under == 0).thing.transform;
            bool stood = false;
            for (int k = 0; k < 16 && !stood; k++)
            {
                Vector3 way = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.back, at = tray.position + way * .55f;
                if (!Physics.Raycast(at + Vector3.up * .6f, Vector3.down, out var f, 3, Feet.World) || f.point.y > tray.position.y - .5f) continue;
                at.y = f.point.y;
                if (Physics.CheckCapsule(at + Vector3.up * .4f, at + Vector3.up * 1.1f, .24f, Feet.World)) continue;
                Stand(at + Vector3.up * .02f, Quaternion.LookRotation(-way).eulerAngles.y);
                for (int i = 0; i < 20; i++) Box(false);
                stood = true;
            }
            if (!stood) continue;
            var start = g.ToDictionary(p => p, p => p.thing.transform.position);
            for (int i = 0; i < 100; i++)
            {
                Box(i % 20 < 4);
                if (Fists.Land(him, null, beat)) { landed++; if (landed == 1) Shot("74-punch", him.transform.position + him.transform.rotation * new Vector3(1.1f, 1.5f, .1f), tray.position, 50, 960, 592); }
                Physics.Simulate(beat);
                loose.Show();
            }
            moved = g.Count(p => Vector3.Distance(p.thing.transform.position, start[p]) > .05f);
            Shot("75-punched", him.transform.position + him.transform.rotation * new Vector3(1.1f, 1.5f, .1f), tray.position, 50, 960, 592);
            Debug.Log($"AXE punched at a tray: {landed} of 5 landed, {moved} of {start.Count} moved, furthest {g.Max(p => Vector3.Distance(p.thing.transform.position, start[p])):0.00} m");
            break;
        }
        Need(landed > 1 && moved > 1, "his punches do not land on what stands on a table");
        Physics.simulationMode = mode;

        // and the axe again: the guard comes down
        for (int i = 0; i < 4; i++) Box(true);
        for (int i = 0; i < 10; i++) Box(false);
        Bare(false);
        Play(20);
        Need(him.moves.Guard < .05f, "his guard stays up with the axe in his hand");
        Stand(door + new Vector3(.2f, 0, -4), 0);
        Play(20);
    }
}
