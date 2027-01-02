using System;
using System.Linq;
using UnityEngine;

// The van run: where it goes, that it pays, and that whoever takes the van has what is in it (Haul.cs, Online/Cargo.cs).
static partial class Build
{
    static void Hauled()
    {
        if (who.cars.Length < 2) return;
        var on = UnityEngine.Object.FindFirstObjectByType<Online>();
        Online.Main = on; Player.Main = who;
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        var d = who.boxes; var van = who.cars[1]; var first = who.car;
        van.gameObject.SetActive(true);
        Weapon(false);
        Vector3 home = van.At; float yaw = van.Yaw;
        void Rest(int n) { for (int i = 0; i < n; i++) { if (van.Driven) van.Drive(0, 0, true); van.Tick(Fixed); Physics.Simulate(Fixed); van.Show(Fixed); } Physics.SyncTransforms(); }

        // ---- where it is brought: in the lane before the second shop, off the crossing
        Vector3 bay = Delivery.Bay;
        float off = Roads.Edge(bay.x, bay.z), round = Roads.Round(bay.x, bay.z, out _), shop = Land.Out(Land.Two, bay.x, bay.z), way = Mathf.Sqrt((bay - home).sqrMagnitude);
        Debug.Log($"AXE haul: the van is unloaded at {bay}, {off:0.0} m to the road's edge, {round - Roads.Ring:0.0} m from the crossing, {shop:0.0} m from the shop's plot, {way:0} m from the warehouse");
        Need(off < -.8f && round > Roads.Ring + 4 && shop > 0 && shop < 16, $"the van's place at the second shop is not in the road before it: {off:0.0}, {round:0.0}, {shop:0.0}");

        // ---- by hand: a box from the warehouse goes in
        Stand(new Vector3(home.x, H(home.x, home.z - 8), home.z - 8), 0);
        d.Tick(Fixed);
        who.car = van; van.Driven = false;
        d.Fill(van, 4);
        Need(d.Load(van) == 4, $"there are {d.Load(van)} boxes of 4 in the van");
        float worst = 0;
        foreach (var c in d.all.Where(c => c.home == van)) worst = Mathf.Max(worst, (van.frame.InverseTransformPoint(c.t.position) - van.sheet.berths[c.berth] - Vector3.up * (Delivery.Half / Car.Big + .004f)).magnitude);
        Need(worst < .01f, $"the boxes lie {worst:0.000} beside their places in the van");
        van.Of(Car.Part.Boot).want = van.Of(Car.Part.BackLeft).want = 1;
        Rest(90);
        Vector3 V(float x, float y, float z) => van.frame.TransformPoint(new Vector3(x, y, z));
        Shot("99-haul-loaded", V(.35f, 1.55f, -5.1f), V(0, .5f, -1), 62, 1400, 760);

        // ---- on the way: the corner and the mark say where, and nothing is paid before
        int cash = d.Cash;
        van.ShutAll(); van.Driven = true; van.motor.Start(true);
        Need(d.Hauling(out string title, out string number, out string under, out var to) && Vector3.Distance(to, bay) < 2, "nobody tells him where the van goes");
        Debug.Log($"AXE haul: it says {title}, {number}, {under}");
        Need(title == "Van run, 4 boxes" && under == "$ 460", "the load is not worth what it should be: " + under);
        for (int i = 0; i < 90; i++) d.Tick(Fixed);
        Need(d.Cash == cash && d.Load(van) == 4, "he is paid without going anywhere");
        // stopped short of it, then in it
        float turn = Mathf.Atan2(1, Roads.Slope(true, 2, Land.TwoAt.x + 6)) * Mathf.Rad2Deg;
        Stand(bay + new Vector3(0, .2f, 7), 0);
        Vector3 along = Quaternion.Euler(0, turn, 0) * Vector3.forward;
        World.Main.Fill(bay, him.moves);
        van.Place(bay + along * 16 + Vector3.up * .3f, turn); van.Driven = true;
        Rest(90);
        for (int i = 0; i < 90; i++) d.Tick(Fixed);
        Need(d.Cash == cash, "he is paid short of the place");
        van.Place(bay + Vector3.up * .3f, turn); van.Driven = true;
        Rest(120);
        Debug.Log($"AXE haul: at the shop the van stands {Vector3.Distance(van.At, bay):0.0} m from its place, upright {van.transform.up.y:0.00}, {van.Speed:0.00} m/s");
        Need(van.transform.up.y > .97f && Mathf.Abs(van.Speed) < .5f, "the van does not stand at its place");
        d.Tick(Fixed);
        Shot("99-haul-bay", V(-6, 4.5f, -13), V(0, 1.2f, 2), 60, 1400, 760);
        Screen("99-haul-screen", new string[0], null, Vector2.zero);
        int ticks = 0;
        for (; ticks < 60 * 6 && d.Load(van) > 0; ticks++) d.Tick(Fixed);
        Debug.Log($"AXE haul: unloaded in {ticks * Fixed:0.0} s, ${d.Cash - cash} for it, the corner says ${d.Paid}");
        Need(d.Load(van) == 0 && d.Cash - cash == Delivery.Worth(4) && d.Paid == Delivery.Worth(4), $"four boxes bring ${d.Cash - cash}");
        for (int i = 0; i < 120; i++) d.Tick(Fixed);
        Need(d.Cash - cash == Delivery.Worth(4), "an empty van is paid for");
        Need(!d.Hauling(out title, out _, out _, out to) || Vector3.Distance(to, Delivery.Dock) < 2, "the empty van is not sent back to the warehouse");

        // ---- robbed: another one's van with six boxes stands empty. They are seen in it, and who takes its wheel has them
        van.Driven = false;
        World.Main.Fill(home, him.moves);
        van.Place(home, yaw); Rest(60);
        Stand(new Vector3(home.x + 5, H(home.x + 5, home.z), home.z), 0);
        var w = new Wire(400); uint at = 1000;
        void Event_(int id, Wire e) { var b = new byte[e.n + 2]; b[0] = 2; b[1] = (byte)id; b[2] = (byte)(id >> 8); Array.Copy(e.b, 1, b, 3, e.n - 1); on.Hear(new Line.Said { b = b, at = Line.Clock }); }
        on.Hear(new Line.Said { words = true, b = System.Text.Encoding.UTF8.GetBytes("{\"you\":5,\"here\":[{\"id\":3,\"name\":\"Axe 3\",\"look\":\"\"}]}"), at = Line.Clock });
        var o = on.others[3];
        Vector3 his = home + new Vector3(-7, 0, 4); his.y = van.At.y; Quaternion hisTurn = Quaternion.Euler(0, 20, 0);
        void Stands()
        {
            var e = new Wire(96); e.Byte(2); e.Byte(Online.Parks); e.Byte(1); e.Place(his); e.Turn(hisTurn); e.Byte(1 << (int)Car.Part.Boot | 1 << (int)Car.Part.BackLeft); e.Byte(1 << 4); Event_(3, e);
            e = new Wire(96); e.Byte(2); e.Byte(Online.Cargo); e.Byte(1); e.Byte(6); Event_(3, e);
            var t = new Told(); Teller.Take(him, who, t);
            t.has &= ~(Told.Has.Car | Told.Has.Tiger | Told.Has.Rides); t.at = at += 50; t.place = his + Vector3.right * 20;
            w.Clear(); t.Write(w); on.Moment(o, w.b, 1, w.n - 1, Line.Clock);
            on.Show(Line.Clock + .05, .05f);
        }
        for (int i = 0; i < 4; i++) Stands();
        var ghost = o.cars[1];
        Need(ghost && ghost.gameObject.activeSelf && o.cargo[1] == 6 && ghost.stowed.Count == 6, $"his load is not seen in his van: {o.cargo[1]}, {(ghost ? ghost.stowed.Count : -1)}");
        Need(on.Prey(out _, out int worth) && worth == Delivery.Worth(6), "nobody is told what his van is worth");
        if (!ghost) { Physics.simulationMode = mode; return; }
        for (int i = 0; i < 120; i++) ghost.Show(Fixed);
        Shot("99-haul-prey", ghost.At + hisTurn * new Vector3(.6f, 1.5f, -8.2f), ghost.At + Vector3.up * .4f, 55, 1400, 760);
        d.Fill(van, 2);
        Vector3 was = ghost.At;
        bool took = on.Change(o, ghost);
        on.Show(Line.Clock + .05, .05f);
        Debug.Log($"AXE haul: taken {took}: {d.Load(van)} boxes in his van now, {o.cargo[1]} in the other one's; \"{on.News}\"");
        Need(took && d.Load(van) == 6 && o.cargo[1] == 2 && ghost.stowed.Count == 2 && Vector3.Distance(van.At, was) < .05f, $"who takes the van has not what is in it: {took}, {d.Load(van)}, {o.cargo[1]}");
        Need(on.News == "You took Axe 3's van with 6 boxes", "nobody is told of it: " + on.News);
        // what the other one's phone said a moment before changes nothing
        var old = new Wire(96); old.Byte(2); old.Byte(Online.Cargo); old.Byte(1); old.Byte(6); Event_(3, old);
        Need(o.cargo[1] == 2, "an old word puts the boxes back into the other one's van");

        // ---- and the other way round: while he drives it nobody can, when it stands empty it is gone with all that is in it
        void Takes(Vector3 mine, Vector3 that)
        {
            var e = new Wire(96); e.Byte(2); e.Byte(Online.Swaps); e.Short(5); e.Place(mine); e.Turn(hisTurn); e.Place(that); e.Turn(hisTurn); e.Byte(1); e.Byte(1); Event_(3, e);
        }
        who.Next_();
        van.Driven = true; Takes(home, van.At);
        Need(d.Load(van) == 6, "the boxes are taken from under him");
        van.Driven = false; Takes(home, van.At);
        Debug.Log($"AXE haul: robbed: {d.Load(van)} box in his van, {o.cargo[1]} in the other one's; \"{on.News}\"");
        Need(d.Load(van) == 1 && o.cargo[1] == 6 && on.News == "Axe 3 took your van with 6 boxes", $"the robber has not got the boxes: {d.Load(van)}, {o.cargo[1]}, {on.News}");

        foreach (var g in on.others.Values.ToArray()) { if (g.g) UnityEngine.Object.DestroyImmediate(g.g.gameObject); foreach (var c in g.cars) if (c) UnityEngine.Object.DestroyImmediate(c.gameObject); if (g.cat) UnityEngine.Object.DestroyImmediate(g.cat.gameObject); }
        on.others.Clear();
        d.Fill(van, 0);
        Need(d.Load(van) == 0 && d.all.All(c => c.t), "a box is left behind");
        van.Place(home, yaw); van.motor.Start(false); van.ShutAll();
        who.car = first;
        Physics.simulationMode = mode;
        Stand(0, 0, 0);
    }
}
