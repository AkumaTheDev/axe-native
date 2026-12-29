using System.Linq;
using UnityEngine;

// He walks, falls, flies and throws bombs in what grows, and it gives way, swings back and rises again.
public static partial class Build
{
    static void Brushed()
    {
        Weapon(false);
        var net = World.Main.stir;
        var g = World.Main.greens;
        Vector3 Place(string what, Vector3 by, int kind, int many)
        {
            Stand(by.x, by.z, 0);
            Need(World.Main.Nearest(him.moves.At, kind, many, out var p), "no " + what + " to walk through");
            return p;
        }
        void Wait(float s) { for (int i = 0; i < s * 60; i++) net.Tick(him.transform, Tick); }

        // through the grass, straight ahead: it parts to both sides of him, and only near him
        Vector3 at = Place("grass", new Vector3(-7, 0, 3), g.grass, 3);
        Stand(at.x, at.z - 2.2f, 0);
        Wait(60);
        Need(net.Restless < .01f, $"the grass does not come to rest: {net.Restless:0.000}");
        Shot("33-grass-a-before", 1.6f, .9f, .2f, .2f, 50, 1280, 592);
        Play(75, .56f);
        Vector3 here = him.moves.At, right = him.transform.right, on = him.transform.forward;
        float Side(float x) { Vector2 l = net.Lean(here + right * x - on * .05f); return l.x * right.x + l.y * right.z; }
        Debug.Log($"AXE grass beside him: left {Side(-.3f):0.00}, right {Side(.3f):0.00}; a metre off {net.Lean(here + right).magnitude:0.000}, ahead {net.Lean(here + on * 1.3f).magnitude:0.000}");
        Need(Side(-.3f) < -.1f && Side(.3f) > .1f, "the grass does not part before him");
        Need(net.Lean(here + right * 1.1f).magnitude < .02f && net.Lean(here + on * 1.3f).magnitude < .02f, "grass far from him moves");
        Shot("33-grass-b-through", 1.6f, .9f, .2f, .2f, 50, 1280, 592);
        Shot("33-grass-c-low", .9f, .35f, 1.5f, .25f, 50, 1280, 592);

        // what he has passed swings through its rest a few times, and his trail rises slowly
        Vector3 mark = here + right * .22f;
        Play(30, .56f);
        int turns = 0;
        float last = 0, trail = 0;
        for (int i = 0; i < 180; i++)
        {
            Play(1, i < 40 ? .56f : 0);
            float s = Vector2.Dot(net.Lean(mark) - net.Pressed(mark), new Vector2(right.x, right.z));
            if (s * last < 0) turns++;
            if (Mathf.Abs(s) > .002f) last = s;
        }
        for (float u = 0; u < 1; u += .1f) trail = Mathf.Max(trail, net.Pressed(here + on * u).magnitude);
        Shot("33-grass-d-trail", 1.2f, 1.5f, .6f, 0, 60, 1280, 592);
        Debug.Log($"AXE grass swung through {turns} times, his trail leans {trail:0.00} after three seconds");
        Need(turns >= 2, "the grass does not swing back");
        Need(trail > .15f, "he leaves no trail");
        Wait(60);
        Need(net.Restless < .01f, $"his trail never rises: {net.Restless:0.000}");

        // a fern and a young fir, before and while he stands in them
        at = Place("fern", new Vector3(5, 0, 9), g.fern, 4);
        Stand(at.x - .3f, at.z - 1.6f, 0);
        Wait(2);
        Shot("33-fern-a", at + new Vector3(1.9f, 1, -.6f), at + Vector3.up * .3f, 45, 1280, 592);
        Play(64, .56f);
        Shot("33-fern-b", at + new Vector3(1.9f, 1, -.6f), at + Vector3.up * .3f, 45, 1280, 592);
        at = Place("young fir", new Vector3(-12, 0, -8), g.fir, 2);
        Stand(at.x - .55f, at.z - 1.8f, 0);
        Wait(2);
        Shot("33-fir-a", at + new Vector3(2.6f, 1.3f, -1.4f), at + Vector3.up * .9f, 50, 1280, 592);
        float most = 0;
        Play(60, .56f, each: _ => most = Mathf.Max(most, net.Off(him.moves.At + him.transform.right * .3f).magnitude));
        Shot("33-fir-b", at + new Vector3(2.6f, 1.3f, -1.4f), at + Vector3.up * .9f, 50, 1280, 592);
        Need(most > .08f, $"the boughs do not give way: {most:0.00} m");
        at = Place("weed", new Vector3(-5, 0, 7), g.weed, 3);
        Stand(at.x - .25f, at.z - 1.5f, 0);
        Wait(2);
        Shot("33-weed-a", at + new Vector3(2.1f, 1, -.8f), at + Vector3.up * .5f, 45, 1280, 592);
        Play(56, .56f);
        Shot("33-weed-b", at + new Vector3(2.1f, 1, -.8f), at + Vector3.up * .5f, 45, 1280, 592);

        // a burst throws it outwards and leaves a ring; far away there is nothing of it, nor after a long way
        at = Place("grass", new Vector3(-7, 0, 3), g.grass, 3);
        Stand(at.x, at.z - 3, 0);
        Wait(60);
        net.Blast(new Vector3(at.x, H(at.x, at.z) + .1f, at.z), 3);
        Wait(.1f);
        Vector2 out_ = net.Lean(at + Vector3.right);
        Shot("33-blast-a", at + new Vector3(0, 2.4f, -3.6f), at, 55, 1280, 592);
        Need(out_.x > .4f && Mathf.Abs(out_.y) < .3f, $"a burst does not blow the grass away: {out_}");
        Wait(2);
        Shot("33-blast-b", at + new Vector3(0, 2.4f, -3.6f), at, 55, 1280, 592);
        Stand(at.x + 40, at.z, 0);
        net.Tick(him.transform, Tick);
        Need(net.Lean(new Vector3(at.x + 41, 0, at.z)).magnitude < .01f && net.Pressed(new Vector3(at.x + 41, 0, at.z)).magnitude < .01f, "bent grass came along with him");

        // the wind of the jet
        Stand(at.x, at.z - 1, 0);
        Wait(1);
        him.flight.thrust = true;
        for (int i = 0; i < 40; i++) net.Tick(him.transform, Tick);
        him.flight.thrust = false;
        float blown = Enumerable.Range(0, 8).Max(k => net.Lean(him.moves.At + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * 1.1f).magnitude);
        Shot("33-jet", 2.2f, 1.6f, 1.6f, .1f, 55, 1280, 592);
        Need(blown > .08f, $"the jet does not move the grass: {blown:0.00}");
        var c = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 200; i++) net.Tick(him.transform, Tick);
        Debug.Log($"AXE grass: jet {blown:0.00}, burst {out_}, one step takes {c.Elapsed.TotalMilliseconds / 200:0.00} ms");
    }
}
