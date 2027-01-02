using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Checks of what stands on the shop's tables: shot off, struck off with the axe, blown off, and lying still if only its tray was woken.
public static partial class Build
{
    static void Knocks(Vector3 door)
    {
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        var loose = World.Main.Shop.GetComponentInChildren<global::Loose>();
        Physics.SyncTransforms();
        Need(loose && loose.all.Length > 150, "there is nothing on the shop's tables");
        var paint = him.GetComponent<Paint>();
        void Run(int steps, System.Action<int> each = null) { for (int i = 0; i < steps; i++) { Physics.Simulate(Tick); each?.Invoke(i); } loose.Show(); }
        Vector3 At(global::Loose.Piece p) => p.thing.transform.position;
        int now = loose.all.Select(p => p.tray).Distinct().Count();

        // a tray whose place lets him stand before it, facing it; false when there is none left
        var used = new HashSet<int>();
        global::Loose.Piece[] Pick(bool stand, float far)
        {
            foreach (var g in loose.all.GroupBy(p => p.tray).Where(g => !used.Contains(g.Key) && g.All(p => p.thing.body.isKinematic)))
            {
                var tray = g.First(p => p.under == 0);
                for (int k = 0; k < 16 && stand; k++)
                {
                    Vector3 way = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.back, at = At(tray) + way * far;
                    if (!Physics.Raycast(at + Vector3.up * .6f, Vector3.down, out var f, 3, Feet.World) || f.point.y > At(tray).y - .5f) continue;
                    at.y = f.point.y;
                    if (Physics.CheckCapsule(at + Vector3.up * .4f, at + Vector3.up * 1.1f, .26f, Feet.World) || Physics.Linecast(at + Vector3.up * 1.1f, At(tray) + Vector3.up * .12f, Feet.World)) continue;
                    used.Add(g.Key);
                    Stand(at + Vector3.up * .02f, Quaternion.LookRotation(-way).eulerAngles.y);
                    Play(20);
                    return g.ToArray();
                }
                if (!stand) { used.Add(g.Key); return g.ToArray(); }
            }
            return null;
        }
        void Look_(string name, Vector3 at, float side = 1) => Shot(name, him.transform.position + him.transform.rotation * new Vector3(1.0f * side, 1.62f, .1f), at, 50, 1280, 592);

        // only woken, nothing may jump, tip or sink
        var still = Pick(false, 0);
        var was = still.Select(At).ToArray();
        loose.Wake(still[0].tray);
        Run(150);
        float shift = still.Select((p, i) => Vector3.Distance(At(p), was[i])).Max();
        float tip = still.Max(p => Vector3.Angle(p.thing.transform.up, Vector3.up));
        Debug.Log($"AXE woken things moved {shift * 1000:0.0} mm, tipped {tip:0.0} degrees, speed {still.Max(p => p.thing.body.linearVelocity.magnitude):0.000}");
        Need(shift < .012f, "things on a table move when nothing hits them");

        // shot off: one ball after another at the smaller things
        var a = Pick(true, 1.5f);
        Need(a != null, "he cannot stand before a table");
        if (a != null)
        {
            Vector3 mid = At(a[0]);
            Look_("60-table", mid);
            var start = a.ToDictionary(p => p, At);
            int hits = 0;
            Vector3 eye = him.transform.position + Vector3.up * 1.1f;
            for (int n = 0; n < 14; n++)
            {
                var p = a.Where(x => x.under > 0).OrderBy(x => Vector3.Distance(At(x), start[x])).First();
                Vector3 to = p.thing.GetComponent<Renderer>().bounds.center;
                if (Physics.Raycast(eye, to - eye, out var h, 9, ~(1 << 2), QueryTriggerInteraction.Ignore) && global::Loose.Shot(h.collider, h.point, (to - eye).normalized)) { hits++; paint.Hit(h, (to - eye).normalized); }
                Run(9);
                if (n == 1) Look_("61-shot", mid);
            }
            Run(120);
            Look_("62-shot-after", mid);
            int gone = a.Count(p => p.under > 0 && At(p).y < start[p].y - .3f), moved = a.Count(p => p.under > 0 && Vector3.Distance(At(p), start[p]) > .08f);
            Debug.Log($"AXE shot at a tray: {hits} of 14 balls hit things, {moved} of {a.Length - 1} moved, {gone} fell off the table, furthest {a.Max(p => Vector3.Distance(At(p), start[p])):0.00} m");
            // (when all of them are off it, there is nothing left there for the last balls)
            Need((hits > 10 || gone == a.Length - 1) && moved > 3 && gone > 1, "things on a table cannot be shot off");
        }

        // struck off: both cuts of the axe
        for (int cut = 0; cut < 2; cut++)
        {
            var b = Pick(true, .92f);
            Need(b != null, "he cannot reach a table with the axe");
            if (b == null) break;
            Vector3 mid = At(b[0]);
            var start = b.ToDictionary(p => p, At);
            Weapon(false);
            // the second time the button is held until the cut from the side has come too
            bool sweep = false;
            int shots = 0;
            var last = Swing.Stage.Rest;
            for (int i = 0; i < 190; i++)
            {
                Play(1, 0, false, false, (cut == 0 ? i < 6 : i % 14 < 6) && !sweep);
                var s = him.swing;
                if (s.stage == Swing.Stage.Wind && last != Swing.Stage.Wind) { sweep |= !s.chop; shots = 0; him.down = global::Loose.Aim(him.transform.position, him.transform.forward, s.chop ? .80f : .72f, out float d) ? d : 0; Debug.Log($"AXE cut tipped {him.down:0.0}, chop {s.chop}"); }
                last = s.stage;
                global::Loose.Cut(s, him.arms.AxeHead, him.transform.forward, beat);
                Physics.Simulate(beat);
                loose.Show();
                if (s.stage == Swing.Stage.Follow && shots++ == 1) Look_($"63-axe-{cut}", mid);
            }
            him.down = 0;
            Run(90);
            Look_($"64-axe-after-{cut}", mid);
            int moved = b.Count(p => Vector3.Distance(At(p), start[p]) > .08f), gone = b.Count(p => At(p).y < start[p].y - .3f);
            Debug.Log($"AXE axe ({(sweep ? "chop and sweep" : "chop")}) at a tray: {moved} of {b.Length} moved, {gone} fell off the table, furthest {b.Max(p => Vector3.Distance(At(p), start[p])):0.00} m");
            Need(sweep == (cut == 1), "the axe does not cut both ways");
            Need(moved > 1, "the axe does not strike things off a table");
        }

        // blown up
        var c = Pick(true, 1.6f);
        if (c != null)
        {
            Vector3 mid = At(c[0]);
            global::Loose.Blast(mid + Vector3.up * .1f + him.transform.forward * .1f, 3.4f);
            Run(12);
            Look_("65-bomb", mid);
            Run(200);
            Look_("66-bomb-after", mid);
        }

        // where it all ended: on a floor or a table, in the shop, and slept in
        var up = loose.all.Where(p => !p.thing.body.isKinematic).ToArray();
        float floor = door.y;
        int under = up.Count(p => At(p).y < floor - .05f), busy = up.Count(p => p.thing.body.linearVelocity.magnitude > .15f), out_ = 0;
        float deep = 0;
        foreach (var p in up)
            foreach (var mine in p.thing.GetComponents<Collider>())
                foreach (var o in Physics.OverlapBox(mine.bounds.center, mine.bounds.extents, Quaternion.identity, Feet.World, QueryTriggerInteraction.Ignore))
                    if (o is not MeshCollider { convex: false } && Physics.ComputePenetration(mine, p.thing.transform.position, p.thing.transform.rotation, o, o.transform.position, o.transform.rotation, out _, out float d)) deep = Mathf.Max(deep, d);
        foreach (var p in up) if (!Physics.Raycast(At(p) + Vector3.up * .02f, Vector3.down, 1.2f, Feet.World)) out_++;
        Debug.Log($"AXE of {loose.all.Length} things {up.Length} were moved: {under} under the floor, {out_} over nothing, {busy} still moving, {deep * 1000:0.0} mm into something");
        Need(under == 0 && out_ == 0, "things fall through the shop's floor");
        Need(busy <= up.Length / 20, "things do not come to rest");

        Physics.simulationMode = mode;
        Stand(door + new Vector3(.2f, 0, -4), 0);
        Play(20);
    }
}
