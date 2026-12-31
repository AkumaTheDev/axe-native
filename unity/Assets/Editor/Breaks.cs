using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Glass that is shot, struck and blown out, and trees that are cut, fall and take along what stands in their way.
public static partial class Build
{
    // some 60ths of a second of everything that has weight; nobody moves by himself
    static void Weigh(int steps, Action<int> each = null)
    {
        for (int i = 0; i < steps; i++)
        {
            foreach (var t in ChopTree.All.ToArray()) if (t && !t.Stands) t.Tick(Tick);
            foreach (var p in Person.all) if (p) p.Lie();
            Physics.Simulate(Tick);
            Loose(1, Vector3.zero);
            each?.Invoke(i);
        }
    }
    // the trees that stand or lie about now
    static ChopTree[] Trees()
    {
        var all = UnityEngine.Object.FindObjectsByType<ChopTree>(FindObjectsSortMode.None);
        foreach (var t in all) t.Join();
        return all;
    }
    static void Begin()
    {
        Player.Main = who;
        who.GetComponent<Glass>().Ready();
        who.GetComponent<Litter>().Ready();
        Paint.Main = who.GetComponent<Paint>();
        Physics.simulationMode = SimulationMode.Script;
        Trees();
        foreach (var g in UnityEngine.Object.FindObjectsByType<Glazing>(FindObjectsSortMode.None)) g.Read();
        Physics.SyncTransforms();
    }

    static void Panes()
    {
        Weapon(false);
        var mode = Physics.simulationMode;
        var shop = Find(Land.Place.Shop, Vector2.zero);
        Vector3 door = new Vector3(Land.Door.x, shop.height + .1f, Land.Door.y);
        Stand(door + new Vector3(.2f, 0, -6), 0);
        Play(30);
        Attend(10);
        Begin();
        UnityEngine.Random.InitState(8);
        var all = Glass.all.Where(g => g && g.transform.IsChildOf(World.Main.Shop.transform)).ToArray();
        var win = all.First(g => !g.hard && g.Count > 10);
        // large ones in the front, with the open before them
        Vector3 Out(int i) { Vector3 n = win.Normal(i); return Vector3.Dot(n, win.Middle(i) - shop_()) > 0 ? n : -n; }
        Vector3 shop_() => World.Main.Shop.GetComponent<Staff>().desk.position;
        string Stops(int i) { Vector3 m = win.Middle(i); return Physics.Linecast(m + Out(i) * .1f, m + Out(i) * 2.6f, out var h, Glass.Seen) ? h.collider.name + $" after {h.distance:0.0}" : null; }
        for (int i = 0; i < win.Count; i += 4) Debug.Log($"AXE glass window {i}: {win.Size(i)} at {win.Middle(i) - door}, out {Out(i)}, before it {Stops(i) ?? "nothing"}");
        var big = Enumerable.Range(0, win.Count).Where(i => { var s = win.Size(i); return s.x > .5f && s.y > .7f && Mathf.Abs(Out(i).y) < .3f && Stops(i) == null; }).OrderByDescending(i => win.Size(i).x * win.Size(i).y).ToArray();
        Need(big.Length >= 3, "no windows to shoot at");
        if (big.Length < 3) { Physics.simulationMode = mode; Player.Main = null; return; }
        Debug.Log($"AXE glass: {big.Length} open windows, the largest {win.Size(big[0])}");
        int k = big[0];
        Vector3 mid = win.Middle(k), out_ = Out(k), side = Vector3.Cross(Vector3.up, out_);
        Vector2 size = win.Size(k);
        void See(string name, int p, float far = 1.7f) { Vector3 o = Out(p); Shot(name, win.Middle(p) + o * far + Vector3.Cross(Vector3.up, o) * .55f + Vector3.up * .15f, win.Middle(p), 48, 1280, 740); }
        void Fire(int p, Vector2 at)
        {
            Vector3 o = Out(p), s = Vector3.Cross(Vector3.up, o), to = win.Middle(p) + s * at.x * win.Size(p).x + Vector3.up * at.y * win.Size(p).y, from = to + o * 4 - Vector3.up * .3f + s * .8f, way = (to - from).normalized;
            bool lands = Glass.Ray(from, way, 40, out var h);
            var panes = Glass.Panes(from, way, lands ? h.distance : 40);
            Need(panes.Count > 0 && panes[0].of == win && panes[0].pane == p || win.Of(p) != null, "a shot at a window meets no glass");
            Glass.Round(from, way, lands ? h.distance : 40);
            who.shots.Round(from, lands ? h.point : from + way * 40, lands, h);
        }
        Fire(k, new Vector2(-.12f, .1f));
        Weigh(3); See("18-glass-1", k);
        Need(win.Of(k) != null && win.Of(k).hits.Count == 1 && !win.Gone(k), "one round takes the whole window, or leaves no mark");
        Weigh(40); See("18-glass-1-later", k);
        Shot("18-glass-1-close", mid + out_ * .55f - side * .12f * size.x + Vector3.up * .1f * size.y, mid - side * .12f * size.x + Vector3.up * .1f * size.y, 50, 1000, 740);
        Fire(k, new Vector2(.2f, -.2f)); Weigh(5);
        Fire(k, new Vector2(.05f, .3f)); Weigh(12); See("18-glass-3", k);
        for (int i = 0; i < 7; i++) { Fire(k, new Vector2(UnityEngine.Random.Range(-.4f, .4f), UnityEngine.Random.Range(-.4f, .4f))); Weigh(6); if (i == 3) See("18-glass-7", k); }
        See("18-glass-10", k);
        Weigh(20); See("18-glass-falls", k, 2.6f);
        Weigh(240); See("18-glass-rests", k, 2.6f);
        var g = who.GetComponent<Glass>();
        Debug.Log($"AXE glass after ten rounds: {g.Lying} pieces lie about, {g.Broken} burst on the ground, {win.Of(k).cells.Count} left in the frame, slivers {who.GetComponent<Litter>().Count(Litter.Kind.Sliver).all + who.GetComponent<Litter>().Count(Litter.Kind.Flake).all}");
        Need(g.Lying > 0 || g.Broken > 0, "nothing falls out of a window shot ten times");
        Need(win.Of(k).Open is > .02f and < .6f, $"ten rounds open {win.Of(k).Open * 100:0} % of a window");
        // the axe
        int a = big[1];
        for (int i = 0; i < 2; i++) { Vector3 m = win.Middle(a) + Vector3.up * .1f; Glass.Strike(m + Out(a) * .3f, m - Out(a) * .1f, 1, -Out(a) * 6, .16f); Weigh(i == 0 ? 6 : 30); See("18-glass-axe-" + i, a, 2.2f); }
        Debug.Log($"AXE glass: two blows of the axe open {win.Of(a).Open * 100:0} % of a window");
        Need(win.Of(a).Open > .1f, "the axe does not break a hole");
        // paint goes with the glass it is on
        int q = big[2];
        Vector3 pm = win.Middle(q), po = Out(q);
        for (int i = 0; i < 5; i++) { Vector3 to = pm + new Vector3(UnityEngine.Random.Range(-.2f, .2f), UnityEngine.Random.Range(-.25f, .25f), 0), f = to + po * 3; who.marker.Test(f, (to - f).normalized, 12); for (int j = 0; j < 30; j++) who.marker.Fly(Tick); }
        Need(who.marker.Landed, "a paintball flies through a window");
        See("18-glass-paint", q);
        Debug.Log($"AXE glass: {Paint.Main.Blots(win.Own(q))} blots on a pane");
        Need(Paint.Main.Blots(win.Own(q)) >= 4, "paint does not stay on glass");
        // a door of toughened glass
        var leaf = all.First(x => x.hard && x.Count == 2);
        Vector3 dm = leaf.Middle(0), dn = leaf.Normal(0); if (Vector3.Dot(dn, dm - shop_()) < 0) dn = -dn;
        Glass.Round(dm + dn * 3, -dn, 3.5f);
        void Door_(string name) => Shot(name, dm + dn * 2.6f + Vector3.up * .3f + Vector3.Cross(Vector3.up, dn) * .7f, dm, 50, 1280, 740);
        Weigh(4); Door_("18-door-white"); Weigh(14); Door_("18-door-falls"); Weigh(110); Door_("18-door-dice");
        Need(leaf.Gone(0), "a shot door does not fall to pieces");
        // a rocket at the front
        int before = Enumerable.Range(0, win.Count).Count(i => win.Of(i) != null);
        var c = win.Middle(big[^1]);
        who.shots.Burst(c + Out(big[^1]) * .5f, Out(big[^1]), null);
        Weigh(8); Shot("18-glass-burst", c + Out(big[^1]) * 5 + Vector3.up * .6f, c, 60, 1280, 740);
        Weigh(200); Shot("18-glass-burst-after", c + Out(big[^1]) * 5 + Vector3.up * .6f, c, 60, 1280, 740);
        int after = Enumerable.Range(0, win.Count).Count(i => win.Of(i) != null);
        Debug.Log($"AXE glass: a rocket broke {after - before} more windows");
        Need(after > before, "a rocket leaves the windows whole");
        Physics.simulationMode = mode;
        Player.Main = null;
    }

    static void Chopped()
    {
        Weapon(false);
        var mode = Physics.simulationMode;
        // the shop is put up again, with all its windows in it
        var old = World.Main.Shop;
        Stand(2000, 2000, 0);
        Play(4);
        Need(!old, "the shop is still there from 2 km away");
        Stand(0, 0, 0);
        Play(20);
        Begin();
        UnityEngine.Random.InitState(4);
        ChopTree Pick(Func<ChopTree, bool> ok) => Trees().Where(x => x.Stands && ok(x)).OrderBy(x => (x.transform.position - him.transform.position).sqrMagnitude).FirstOrDefault();
        // a thick one, cut from the lightest side
        var t = Pick(x => x.thick > .24f && (x.transform.position - him.transform.position).magnitude > 3);
        Vector3 root = t.transform.position, sun = Vector3.ProjectOnPlane(-RenderSettings.sun.transform.forward, Vector3.up).normalized, from = root + Quaternion.Euler(0, 24, 0) * sun * 1.15f;
        void Near(string name, float far = 1.35f) => Shot(name, root + Vector3.up * (t.cut + .42f) + sun * far + Vector3.Cross(Vector3.up, sun) * .35f, root + Vector3.up * t.cut, 46, 1100, 740);
        int blows = 0;
        bool down = false;
        float most = 0;
        while (!down && blows < 14)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            down = t.Hit(from);
            most = Mathf.Max(most, (float)w.Elapsed.TotalMilliseconds);
            blows++;
            if (blows == 1) { Weigh(4); Near("19-chop-1-flies"); }
            Weigh(30);
            if (!down && (blows < 3 || blows % 2 == 0)) Near($"19-chop-{blows}");
        }
        Debug.Log($"AXE chop: a trunk {t.thick * 200:0} cm thick came down after {blows} blows (meant: {t.Blows}), a blow takes {most:0.0} ms");
        Need(down && blows == t.Blows, $"a trunk needs {blows} blows, not {t.Blows}");
        Need(!t.Stands && World.Main, "it does not fall");
        Vector3 way = t.Fall;
        Need(Vector3.Dot(way, (from - root).normalized) > .5f, "it does not fall to the side it was cut from");
        var road = "";
        float hits = 0;
        Vector3 off = Vector3.Cross(Vector3.up, way);
        for (int i = 0; i < 900 && !(t.Landed && i > hits + 200); i++)
        {
            Weigh(1);
            if (i % 30 == 0) road += $" {t.Lean:0}";
            if (t.Landed && hits == 0) { hits = i; Shot("19-fall-lands", root + off * 11 + Vector3.up * 2.4f + way * 4, root + way * 5 + Vector3.up, 62, 1280, 592); }
            if (!t.Landed && (i == 70 || i == 120 || i == 150 || i == 170)) Shot($"19-fall-{i}", root + off * 12 + Vector3.up * 2.4f + way * 3, root + Vector3.up * 4.5f + way * 2, 66, 1280, 592);
        }
        Debug.Log($"AXE fall: down after {hits / 60:0.0} s, leaning every half second{road}, torn {t.Torn}, top at {t.top.position}");
        Need(hits > 60 && hits < 600, "it falls too fast, or not at all");
        Need(t.Lean > 60 && t.Lean < 125, $"it lies at {t.Lean:0} degrees");
        Need(t.Torn, "its last wood does not tear");
        Shot("19-lies", root + off * 9 + Vector3.up * 3 + way * 2, root + way * 5, 64, 1280, 592);
        Shot("19-stump", root + way * .9f + off * .9f + Vector3.up * 1.15f, root + Vector3.up * t.cut * .8f, 50, 1100, 740);
        Vector3 butt = t.top.TransformPoint(Vector3.up * t.Low);
        Shot("19-butt", butt - way * 1.2f + off * .9f + Vector3.up * .7f, butt, 50, 1100, 740);
        // one into another: a strong one holds it or a thin one goes down with it
        var pair = Trees().Where(x => x.Stands).SelectMany(x => Trees().Where(y => y.Stands && y != x && (y.transform.position - x.transform.position).magnitude is > 2.5f and < 7).Select(y => (x, y)))
            .OrderByDescending(p => p.x.thick / p.y.thick).First();
        Vector3 to = Vector3.ProjectOnPlane(pair.y.transform.position - pair.x.transform.position, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, to), base_ = pair.x.transform.position;
        // the other one is half cut through already
        while (pair.y.Through < .45f) pair.y.Hit(pair.y.transform.position + to * 1.1f);
        for (int i = 0; i < 12 && pair.x.Stands; i++) pair.x.Hit(base_ + to * 1.1f);
        float worst = 0;
        Weigh(420, i =>
        {
            if (i == 150 || i == 210 || i == 280) Shot($"19-two-{i}", base_ + right * 13 + Vector3.up * 3, base_ + to * 4 + Vector3.up * 3.5f, 66, 1280, 592);
            worst = Mathf.Max(worst, Fast(pair.x), Fast(pair.y));
        });
        float Fast(ChopTree x) { var b = x.top.GetComponent<Rigidbody>(); return b && !b.isKinematic ? b.angularVelocity.magnitude : 0; }
        Shot("19-two-after", base_ + right * 13 + Vector3.up * 3, base_ + to * 4 + Vector3.up * 2, 66, 1280, 592);
        Debug.Log($"AXE two trees: {pair.x.thick * 200:0} cm onto {pair.y.thick * 200:0} cm, leaning {pair.x.Lean:0} and {pair.y.Lean:0}, the second {(pair.y.Stands ? "stands" : "fell")}, fastest {worst:0.0} rad/s; it met{pair.x.Met}");
        Need(!pair.y.Stands, "a tree half cut through holds one that falls on it");
        Need(worst < 5, "a tree is thrown about");
        // into the shop's windows
        var shop = World.Main.Shop;
        if (!shop) { Find(Land.Place.Shop, Vector2.zero); Stand(new Vector3(Land.Door.x + .2f, Land.H(Land.Door.x, Land.Door.y) + .1f, Land.Door.y - 6), 0); Play(10); shop = World.Main.Shop; Begin(); }
        var win = Glass.all.First(g => g && !g.hard && g.transform.IsChildOf(shop.transform) && g.Count > 10);
        var near = Trees().Where(x => x.Stands).Select(x => (x, i: Enumerable.Range(0, win.Count).OrderBy(i => (win.Middle(i) - x.transform.position).sqrMagnitude).First())).OrderBy(p => (win.Middle(p.i) - p.x.transform.position).sqrMagnitude).First();
        Vector3 aim = Vector3.ProjectOnPlane(win.Middle(near.i) - near.x.transform.position, Vector3.up);
        int whole = Enumerable.Range(0, win.Count).Count(i => win.Of(i) == null);
        Need(whole == win.Count, $"{win.Count - whole} windows of a new shop are broken");
        for (int i = 0; i < 12 && near.x.Stands; i++) near.x.Hit(near.x.transform.position + aim.normalized * 1.1f);
        Weigh(420);
        int left = Enumerable.Range(0, win.Count).Count(i => win.Of(i) == null);
        Debug.Log($"AXE a tree {aim.magnitude:0.0} m from the shop, {near.x.Long:0.0} m long, falls on it: {whole - left} windows broken, it leans {near.x.Lean:0}, met{near.x.Met}, its boughs reach {near.x.Crown:0.0} m, the window is at {win.Middle(near.i)}, the root at {near.x.transform.position}, it falls to {near.x.Fall} and should to {aim.normalized}");
        Shot("19-shop", near.x.transform.position - aim.normalized * 4 + Vector3.Cross(Vector3.up, aim.normalized) * 7 + Vector3.up * 3, near.x.transform.position + aim * .8f + Vector3.up * 1.5f, 62, 1280, 592);
        if (aim.magnitude < near.x.Long * .75f) Need(whole > left, "a tree falls on the windows and breaks none");
        Physics.simulationMode = mode;
        Player.Main = null;
    }
}
