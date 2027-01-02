using System;
using System.Linq;
using UnityEngine;

// Paint on people and on the tiger, and the particle axe that comes back.
public static partial class Build
{
    static void Splats()
    {
        Weapon(true);
        var shop = Find(Land.Place.Shop, Vector2.zero);
        Stand(new Vector3(Land.Door.x + .2f, shop.height + .1f, Land.Door.y - 4), 0);
        Play(30);
        Attend(60);
        var mode = Physics.simulationMode;
        Begin();
        UnityEngine.Random.InitState(9);
        var staff = World.Main.Shop.GetComponent<Staff>();
        var p = staff.people[1];
        Vector3 ahead = staff.desk.rotation * -Vector3.forward, side = Vector3.Cross(Vector3.up, ahead);
        int landed = 0, shots_ = 0;
        void Ball(Vector3 from, Vector3 to)
        {
            who.marker.Clear();
            who.marker.Test(from, (to - from).normalized, 20);
            for (int i = 0; i < 40; i++) who.marker.Fly(Tick);
            shots_++;
            if (who.marker.Landed) landed++;
        }
        for (int i = 0; i < 9; i++) Ball(p.At + ahead * 2.4f + Vector3.up * 1.2f + side * UnityEngine.Random.Range(-1f, 1), p.At + Vector3.up * UnityEngine.Random.Range(.75f, 1.3f) + side * UnityEngine.Random.Range(-.1f, .1f));
        int on = Flesh.Blots(p.skin);
        float off = Flesh.Loose(p.skin);
        Shot("22-paint-person", p.At + ahead * 1.5f + Vector3.up * 1.25f + side * .4f, p.At + Vector3.up * .95f, 44, 1000, 740);
        // moved on, it stays on him
        Attend(90);
        float later = Flesh.Loose(p.skin);
        Shot("22-paint-person-later", p.At + ahead * 1.3f + Vector3.up * 1.2f - side * .7f, p.At + Vector3.up * .95f, 44, 1000, 740);
        Debug.Log($"AXE paint on {p.name}: {on} blots of {shots_} balls, {off:0.0} mm off the skin, later {later:0.0}");
        Need(on >= 7, "paintballs do not stay on people");
        Need(off < 12 && later < 12, $"the paint hangs in the air beside him ({off:0} and {later:0} mm)");
        // the tiger, from both sides
        cat = who.tiger;
        cat.Setup();
        var (lane, yaw) = Lane(12, 1.6f);
        Set(lane, yaw, new Vector3(-2.5f, 0, .3f), 60);
        Physics.SyncTransforms();
        Quaternion q = Quaternion.Euler(0, cat.Yaw, 0);
        for (int i = 0; i < 14; i++) { float s = i % 3 == 0 ? 1 : -1; Ball(cat.At + q * new Vector3(s * 3, 1.3f, UnityEngine.Random.Range(-.6f, 1.2f)), cat.At + q * new Vector3(0, UnityEngine.Random.Range(.8f, 1.25f), UnityEngine.Random.Range(-.6f, 1.1f))); }
        on = Flesh.Blots(cat.skin);
        off = Flesh.Loose(cat.skin);
        Shot("22-paint-tiger", cat.At + q * new Vector3(-3.0f, 1.4f, 1.6f), cat.At + Vector3.up * .95f, 46, 1100, 740);
        Shot("22-paint-tiger-side", cat.At + q * new Vector3(-1.6f, 1.35f, .3f), cat.At + Vector3.up * 1.0f, 46, 1100, 740);
        Debug.Log($"AXE paint on the tiger: {on} blots of 14 balls, {off:0.0} mm off its hide");
        Need(on >= 11 && off < 15, "paintballs do not stay on the tiger");
        Weapon(false);
        Physics.simulationMode = mode;
        Player.Main = null;
    }

    static void Thrown()
    {
        var mode = Physics.simulationMode;
        Weapon(false);
        Stand(0, 0, 0);
        // (the tiger was last put six metres before this place, and he threw at that)
        if (who.tiger) { Debug.Log($"AXE thrown: the tiger stood at {who.tiger.At}"); who.tiger.Place(new Vector3(-3, H(-3, -6), -6), 0); }
        Begin();
        var b = who.boom;
        void Dots(bool on) { him.bare = false; him.Take(-1); him.axe.GetComponent<Renderer>().enabled = !on; b.Hold(on); }
        Dots(true);
        him.look = Vector3.forward;
        Play(30);
        Need(who.Weapon == 6, "the button does not show the particle axe");
        Shot("28-spark-stands", .9f, 1.1f, 1.9f, .8f, 40, 1000, 740);
        Close("28-spark-hand", him.arms.RightHand.position, .55f, .12f, .4f);
        Shot("28-spark-play", 0, 1.6f, -3.4f, 1.05f, 52, 1280, 592);
        Vector3 aim = him.transform.position + him.transform.forward * 30 + Vector3.up * 1.4f;
        who.aimAt = aim;
        // held for one and a half seconds, then let go
        int n = 0;
        Play(90, each: i => b.Tick(true, true, Tick));
        Need(b.phase == Boomerang.Phase.Draws && Mathf.Abs(b.Charged - .74f) < .03f, $"it charges wrongly ({b.Charged:0.00})");
        Need(InHead() < .02f, "the drawn axe goes into his head");
        Shot("28-throw-draws", 1.4f, 1.1f, 1.7f, .85f, 42, 1000, 740);
        Shot("28-throw-draws-side", 2.3f, 1.0f, -.2f, .85f, 42, 1000, 740);
        Screen("28-throw-screen", new[] { "square" }, null, Vector2.zero);
        Play(200, each: i => { if (b.phase == Boomerang.Phase.Draws || b.phase == Boomerang.Phase.Throws) { b.Tick(false, true, Tick); n++; } });
        Need(Mathf.Abs(n - 19) < 3, $"it leaves his hand after {n} steps, not Axe's 18");
        Need(b.Away, "it does not fly");
        Shot("28-throw-leaves", 1.9f, 1.1f, 1.2f, .85f, 50, 1000, 740);
        int air = 0;
        bool shown = false;
        while (b.Away && air++ < 900)
        {
            Play(1, each: i => b.Tick(false, true, Tick));
            Loose(1, Vector3.zero);
            if (air == 7) Shot("28-throw-flies", b.flying.position + him.transform.rotation * new Vector3(-1.5f, .3f, -.9f), b.flying.position, 40, 1000, 740);
            if (!shown && b.phase == Boomerang.Phase.Home && b.Reaches > .7f) { shown = true; Shot("28-throw-catch", 1.7f, 1.2f, 1.7f, .85f, 46, 1000, 740); }
        }
        Debug.Log($"AXE thrown: {b.Farthest:0.0} m far, {b.Bounces} skips, {b.Hits} hits ({(b.struck.Count > 0 ? string.Join(", ", b.struck) : "nothing")}), back after {air / 60f:0.0} s");
        Need(!b.Busy && b.held.gameObject.activeSelf && !b.flying.gameObject.activeSelf, "it does not come back into his hand");
        Need(b.Farthest > 6, "it does not fly far");
        // at a tree: one blow of the axe, and back
        var tree = Trees().Where(x => x.Stands).OrderBy(x => Mathf.Abs((x.transform.position - him.transform.position).magnitude - 6)).First();
        Vector3 off = Vector3.ProjectOnPlane(him.transform.position - tree.transform.position, Vector3.up).normalized, at = tree.transform.position + off * 4;
        Stand(at.x, at.z, Quaternion.LookRotation(-off).eulerAngles.y);
        Fling(tree.transform.position + Vector3.up * .8f);
        Debug.Log($"AXE thrown at a tree: cut {tree.Through * 100:0} % through, {b.Hits} hits in all");
        Need(tree.Through > .05f, "thrown at a tree it does not cut");
        Shot("28-throw-tree", tree.transform.position + off * 1.4f + Vector3.up * 1.1f, tree.transform.position + Vector3.up * .6f, 46, 1000, 740);
        Need(!b.Busy, "it does not come back from a tree");
        // through a glass and at somebody
        var shop = Find(Land.Place.Shop, Vector2.zero);
        Stand(new Vector3(Land.Door.x + .2f, shop.height + .1f, Land.Door.y - 4), 0);
        Play(20); Attend(30);
        var staff = World.Main.Shop.GetComponent<Staff>();
        var p = staff.people[2];
        Vector3 front = p.At - staff.desk.forward * 3.2f;
        Stand(front, staff.desk.eulerAngles.y);
        Physics.SyncTransforms();
        float hp = p.Health;
        Fling(p.At + Vector3.up * .8f);
        Debug.Log($"AXE thrown at {p.name}: {hp:0} to {p.Health:0}, down {p.Down}");
        Need(p.Health < hp - 30, "thrown at somebody it does not hurt");
        for (int i = 0; i < 900 && p.Down; i++) { p.Lie(); Physics.Simulate(Tick); staff.Tick(Tick); staff.Show(Tick); }
        Dots(false);
        who.aimAt = null;
        Play(5);
        Physics.simulationMode = mode;
        Player.Main = null;

        void Fling(Vector3 to)
        {
            who.aimAt = to;
            Play(20, each: i => b.Tick(true, true, Tick));
            int m = 0;
            do { Play(1, each: i => b.Tick(false, true, Tick)); Loose(1, Vector3.zero); } while (b.Busy && m++ < 900);
            Play(30);
        }
        // how deep (m) any part of it is in his head
        float InHead()
        {
            float deep = 0;
            var v = Boomerang.Points().vertices;
            for (int i = 0; i < v.Length; i += 40) deep = Mathf.Max(deep, him.arms.InHead(b.held.TransformPoint(v[i]), 0, out _));
            Debug.Log($"AXE drawn, {deep * 1000:0} mm of it in his head");
            return deep;
        }
    }
}
