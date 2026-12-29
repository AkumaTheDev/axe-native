using System.Linq;
using UnityEngine;

// Checks and pictures of the rifle and the bazooka: how he holds and reloads them, and what they do.
public static partial class Build
{
    // the sounds: none silent, broken or cut off with a click, and how loud each is
    static void Sounds()
    {
        Need(UnityEngine.Object.FindAnyObjectByType<AudioListener>(), "nothing listens");
        string all = "";
        foreach (var c in Sfx.Every())
        {
            var d = new float[c.samples];
            c.GetData(d, 0);
            float peak = d.Max(x => Mathf.Abs(x)), power = Mathf.Sqrt(d.Sum(x => x * x) / d.Length), end = d.Skip(d.Length - 100).Max(x => Mathf.Abs(x));
            all += $" {c.name} {c.length:0.00} s peak {peak:0.00} power {power:0.000} end {end:0.000};";
            Need(peak > .02f && !float.IsNaN(power), "the sound " + c.name + " is silent");
            Need(end < .02f, "the sound " + c.name + " is cut off");
        }
        Debug.Log("AXE sounds:" + all);
    }

    static void Guns()
    {
        Sounds();
        Transform t = him.transform;
        // the numbers: ten rounds a second from a magazine of thirty; one rocket a press
        for (int k = 1; k < 3; k++)
        {
            var g = new GunSim(GunSpec.All[k]);
            int shots = 0, dry = 0;
            for (int i = 0; i < 600; i++) { if (g.Tick(true, false, false, 0, out _)) shots++; if (g.reload > 0) dry++; }
            Debug.Log($"AXE {g.spec.model}: {shots} shots in ten seconds with the trigger held, {dry / 60f:0.0} s of it reloading");
            Need(k == 1 ? shots > 60 && shots <= 90 : shots == 1, g.spec.model + " does not fire as it should");
        }
        // his own two hands on it, and its place past his head
        for (int k = 1; k < 3; k++)
        {
            string n = GunSpec.All[k].model;
            Weapon(true);
            him.Take(k);
            Stand(0, 0, 0);
            him.look = Vector3.forward;
            var arms = him.arms;
            void Held(string how)
            {
                Debug.Log($"AXE {n} {how}: hands off by {arms.Miss[0] * 1000:0} and {arms.Miss[1] * 1000:0} mm, {arms.Deep * 1000:0} mm in his head, wrists bent {arms.Hands.Bend(0):0} {arms.Hands.Bend(1):0}");
                Need(arms.Miss[0] < .035f && arms.Miss[1] < .02f, $"his hands are not on the {n} ({how})");
                Need(arms.Deep < .006f, $"the {n} goes into his head ({how})");
            }
            Play(90, each: i => him.sim.Tick(false, false, false, 0, out _));
            Held("low");
            Shot($"80-{n}-low", 1.1f, 1.1f, 2.2f, .75f, 40, 740, 592);
            Shot($"80-{n}-low-side", 2.3f, .9f, .1f, .75f, 40, 740, 592);
            Play(50, each: i => him.sim.Tick(false, false, false, 0, out _), stick: 1);
            Shot($"80-{n}-run", 1.6f, 1, 1.7f, .75f, 42, 740, 592);
            Stand(0, 0, 0);
            Play(80, each: i => him.sim.Tick(false, true, false, 0, out _));
            Held("aimed");
            Shot($"81-{n}-aim", 1.0f, 1.0f, 2.0f, .8f, 40, 740, 592);
            Shot($"81-{n}-aim-side", 2.2f, .9f, .2f, .8f, 40, 740, 592);
            Shot($"81-{n}-aim-left", -1.9f, 1.0f, .9f, .8f, 40, 740, 592);
            Close($"82-{n}-grip", arms.RightHand.position, .6f, .1f, .35f);
            Close($"82-{n}-fore", arms.Hands.Hand(0).position, -.6f, .05f, .5f);
            Shot($"83-{n}-camera", t.position + new Vector3(.42f, 1.15f, -1.75f), t.position + new Vector3(.42f, 1.15f, 10), 39, 1280, 592);
            foreach (float up in new[] { -.6f, .6f })
            {
                him.look = new Vector3(0, up, 1).normalized;
                Play(40, each: i => him.sim.Tick(false, true, false, 0, out _));
                Held(up > 0 ? "aimed up" : "aimed down");
            }
            Shot($"81-{n}-aim-up", 2.2f, .9f, .4f, .85f, 42, 740, 592);
            him.look = Vector3.forward;
            // firing: the flash and the round's line, or the rocket on its way
            Play(40, each: i => him.sim.Tick(false, true, false, 0, out _));
            him.sim.Tick(true, true, false, 0, out _);
            Play(1);
            var tree = UnityEngine.Object.FindObjectsByType<ChopTree>(FindObjectsSortMode.None).OrderBy(x => (x.transform.position - t.position).sqrMagnitude).First(x => (x.transform.position - t.position).magnitude > 4);
            Vector3 to = tree.transform.position + Vector3.up * 1.2f, way = (to - arms.Muzzle).normalized;
            Need(Physics.Raycast(arms.Muzzle, way, out var hit, 60, ~(1 << 2), QueryTriggerInteraction.Ignore), "a shot meets nothing");
            if (k == 1)
            {
                who.shots.Round(arms.Muzzle, hit.point, true, hit);
                who.shots.Shell(arms.Port, arms.Side, arms.Ahead, Vector3.zero);
                Shot("84-rifle-shot", 1.6f, 1.1f, 1.2f, .85f, 45, 960, 592);
                Loose(6, Vector3.zero);
                for (int i = 0; i < 6; i++) who.shots.Tick(beat);
                Shot("84-rifle-shell", t.position + t.rotation * new Vector3(1.4f, 1, .9f), arms.Port + arms.Side * .2f, 34, 960, 592);
                Shot("85-rifle-hit", hit.point + hit.normal * 1.1f + Vector3.up * .1f + Vector3.Cross(hit.normal, Vector3.up) * .5f, hit.point, 45, 960, 592);
                UnityEngine.Random.InitState(3);
                for (int i = 0; i < 12; i++)
                {
                    Vector3 spray = GunSim.InCone(way, .035f);
                    if (Physics.Raycast(arms.Muzzle, spray, out var h, 60, ~(1 << 2), QueryTriggerInteraction.Ignore)) who.shots.Round(arms.Muzzle, h.point, true, h);
                }
                Loose(30, Vector3.zero);
                for (int i = 0; i < 90; i++) who.shots.Tick(beat);
                Shot("85-rifle-holes", hit.point + hit.normal * .9f + Vector3.up * .1f, hit.point, 45, 960, 592);
                Need(who.shots.Marks > 6, "the rifle leaves no holes");
            }
            else
            {
                Vector3 ground = t.position + t.rotation * new Vector3(1.2f, 0, 11);
                Need(Physics.Raycast(ground + Vector3.up * 5, Vector3.down, out hit, 20, Feet.World), "no ground before him");
                who.shots.Launch(arms.Muzzle, hit.point, true, hit, arms.Tail);
                for (int i = 0; i < 6; i++) { who.shots.Tick(beat); Loose(1, Vector3.zero); }
                Shot("86-rocket-go", t.position + t.rotation * new Vector3(5.2f, 1.6f, 3.4f), t.position + t.rotation * new Vector3(.3f, .9f, 3.4f), 60, 1280, 592);
                int n2 = 0;
                while (who.shots.Flying > 0 && n2++ < 200) { who.shots.Tick(beat); Loose(1, Vector3.zero); }
                Need(who.shots.Flying == 0 && n2 > 2, "the rocket does not arrive");
                for (int s = 0; s < 4; s++)
                {
                    int more = new[] { 3, 8, 20, 60 }[s];
                    for (int i = 0; i < more; i++) { who.shots.Tick(beat); Loose(1, Vector3.zero); }
                    Shot($"87-burst-{s}", t.position + t.rotation * new Vector3(1.4f, 1.6f, -3), hit.point + Vector3.up, 55, 1280, 592);
                }
                for (int i = 0; i < 240; i++) { who.shots.Tick(beat); Loose(1, Vector3.zero); }
                Shot("88-scorch", hit.point + new Vector3(1.5f, 2.2f, -3), hit.point, 50, 960, 592);
            }
            // the reload, all the way
            him.sim.mag = 0;
            him.sim.Draw();
            for (int i = 0; i < 40; i++) him.sim.Tick(false, false, false, 0, out _);
            float worst = 0;
            int len = GunSpec.All[k].empty;
            for (int i = 0; i < len + 20; i++)
            {
                Play(1, each: j => him.sim.Tick(false, false, i == 0, 0, out _));
                worst = Mathf.Max(worst, arms.Miss[0]);
                float s = i / (float)len;
                foreach (float at in new[] { .1f, .3f, .5f, .68f, .9f }) if (i == (int)(at * len)) Shot($"89-{n}-reload-{at * 100:00}", -1.0f, 1.1f, 1.9f, .75f, 40, 740, 592);
            }
            Debug.Log($"AXE {n} reload: the left hand is {worst * 1000:0} mm off at worst, {him.sim.mag} in the magazine after");
            Need(him.sim.mag == GunSpec.All[k].mag, $"the {n} is not loaded again");
            Need(arms.Miss[0] < .035f, $"his hand does not come back to the {n}");
        }
        Weapon(false);
        Stand(0, 0, 0);
        Play(30);
    }
}
