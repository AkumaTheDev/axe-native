using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The cars and tigers of several players: each is seen by all and nowhere twice, they make room for one another at the start, stay where they
// are left, and an empty one can be taken by anybody.
static partial class Build
{
    static void Garage()
    {
        var on = UnityEngine.Object.FindFirstObjectByType<Online>();
        if (!on.carLike || !who.car) return;
        Online.Main = on; Player.Main = who;
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        bool wasCar = who.car.gameObject.activeSelf, wasCat = who.tiger.gameObject.activeSelf;
        who.car.gameObject.SetActive(true); who.tiger.gameObject.SetActive(true);
        Weapon(false);
        var lane = on.player.body.world.lane;
        Vector3 from = new Vector3(lane.x, 0, lane.y), way = (new Vector3(lane.z, 0, lane.w) - from).normalized, spot = from + way * 3.2f;
        float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        Vector3 catSpot = who.tiger.At; float catYaw = who.tiger.Yaw;
        Stand(spot + Vector3.Cross(Vector3.up, way) * 6, yaw);
        void Home() { who.car.Place(spot, yaw); who.tiger.Place(catSpot, catYaw); Physics.SyncTransforms(); }
        Home();
        // (set down it stands on the ground itself: from there it is measured, and not from where it was before)
        Debug.Log($"AXE garage: set down, his tiger lies {(who.tiger.At - catSpot) * 100} cm from where it was");
        catSpot = who.tiger.At;
        double now = Line.Clock - 5;
        var w = new Wire(400);
        void Say(string s) => on.Hear(new Line.Said { words = true, b = System.Text.Encoding.UTF8.GetBytes(s), at = now });
        // an event as the server passes it on: with who it is from
        void Event_(int id, Wire e) { var b = new byte[e.n + 2]; b[0] = 2; b[1] = (byte)id; b[2] = (byte)(id >> 8); Array.Copy(e.b, 1, b, 3, e.n - 1); on.Hear(new Line.Said { b = b, at = now }); }
        void Stands(int id, Vector3 car, Quaternion turn, Vector3 cat)
        {
            var e = new Wire(96); e.Byte(2); e.Byte(Online.Parks); e.Byte(3); e.Place(car); e.Turn(turn); e.Byte(0); e.Byte(0); e.Place(cat); e.Turn(Quaternion.identity);
            Event_(id, e);
        }
        // what his phone says of himself, for this long
        uint ticks = 1000;
        void Tells(int id, Vector3 at, float seconds, Action<Told> more = null)
        {
            for (float s = 0; s < seconds; s += .05f)
            {
                var t = new Told(); Teller.Take(him, who, t);
                t.has &= ~(Told.Has.Car | Told.Has.Tiger | Told.Has.Rides); t.at = ticks += 50; t.place = at; more?.Invoke(t);
                w.Clear(); t.Write(w); now += .05;
                on.Moment(on.others[id], w.b, 1, w.n - 1, now);
                on.Show(now + .05, .05f);
            }
        }
        int Cars() => UnityEngine.Object.FindObjectsByType<Car>(FindObjectsSortMode.None).Count(c => c.gameObject.activeInHierarchy);
        float Gap() { var l = UnityEngine.Object.FindObjectsByType<Car>(FindObjectsSortMode.None).Where(c => c.gameObject.activeInHierarchy).ToArray(); float d = 999; for (int i = 0; i < l.Length; i++) for (int j = 0; j < i; j++) d = Mathf.Min(d, Vector3.Distance(l[i].At, l[j].At)); return d; }
        Vector3 exact = who.car.At; Quaternion exactTurn = who.car.transform.rotation;
        Vector3 beside = who.transform.position + way * 2;

        // he comes second: his own car makes room, the other one's stands where it was. His tiger stays, and the other one's is not seen
        Say("{\"you\":5,\"here\":[{\"id\":3,\"name\":\"Axe 3\",\"look\":\"\"}]}");
        var o = on.others[3];
        Tells(3, beside, .5f);
        Need(!o.car || !o.car.gameObject.activeSelf, "a car is shown that nobody has told of");
        Stands(3, exact, exactTurn, catSpot);
        Tells(3, beside, .5f);
        float went = Vector3.Distance(who.car.At, exact), catWent = Vector3.Distance(who.tiger.At, catSpot);
        Debug.Log($"AXE garage: coming second his car goes {went:0.0} m aside, his tiger {catWent:0.00} m; {Cars()} cars, {Gap():0.0} m apart");
        Need(went > 5.5f && went < 90 && o.car && o.car.gameObject.activeSelf && Vector3.Distance(o.car.At, exact) < .02f && Cars() == 2 && Gap() > 5, $"two cars are not beside each other: {went:0.0} m, {Cars()} cars, {Gap():0.0} m apart");
        Need(catWent < .01f && !(o.cat && o.cat.gameObject.activeSelf), $"his tiger was moved {catWent:0.0} m, or the other one's stands about");
        Physics.SyncTransforms();
        for (int i = 0; i < 90; i++) { who.car.Tick(Fixed); Physics.Simulate(Fixed); }
        Need(who.car.transform.up.y > .97f && Roads.Edge(who.car.At.x, who.car.At.z) < 0 && Vector3.Distance(who.car.At, exact) > 5, $"his car does not stand on the road: {who.car.At}, upright {who.car.transform.up.y:0.00}");
        Shot("98-garage-two", exact + Quaternion.Euler(0, yaw, 0) * new Vector3(-7, 4, -9), (exact + who.car.At) / 2, 62, 1400, 760);

        // the other one drives off: one car leaves, and none is left where it stood
        Vector3 drives = exact;
        Tells(3, exact, 2, t => { drives += way * .6f; t.has |= Told.Has.Car | Told.Has.Rides; t.on = drives; t.onTurn = exactTurn; t.onSpeed = way * 12; t.revs = 2000; });
        int left = UnityEngine.Object.FindObjectsByType<Car>(FindObjectsSortMode.None).Count(c => c.gameObject.activeInHierarchy && Vector3.Distance(c.At, exact) < 4);
        Debug.Log($"AXE garage: he has driven {Vector3.Distance(o.car.At, exact):0} m off, {left} cars are left there, {Cars()} in all");
        Need(left == 0 && Cars() == 2 && Vector3.Distance(o.car.At, exact) > 15, $"{left} cars are left behind where he drove off");
        // he gets out and on to his tiger: the car stays where he left it, also when he walks out of hearing
        Vector3 parked = drives + way * 1;
        Tells(3, parked, .6f, t => { t.has |= Told.Has.Car; t.on = parked; t.onTurn = exactTurn; });
        Tells(3, beside, .6f, t => { t.has |= Told.Has.Tiger | Told.Has.Rides; t.on = beside; });
        Need(o.car.gameObject.activeSelf && Vector3.Distance(o.car.At, parked) < .05f, "the car he left is gone when he rides his tiger");
        now += 20; on.Show(now, .05f);
        Need(o.car.gameObject.activeSelf && !o.g.Shown, "the car he left is gone when he is out of hearing");
        Need(o.cat && !o.cat.gameObject.activeSelf, "a tiger that was ridden out of hearing stands about, or was never seen");

        // this phone's player takes the wheel of it: the two change cars, and the others are told
        now = Line.Clock - .8;
        Tells(3, parked + Quaternion.Euler(0, yaw, 0) * new Vector3(5, 0, 0), .7f);
        Stands(3, parked, exactTurn, beside + way * 30);
        on.Show(now + .05, .05f);
        Vector3 mine = who.car.At, door = o.car.frame.TransformPoint(new Vector3(-1.9f, 0, -.34f));
        Stand(new Vector3(door.x, H(door.x, door.z), door.z), yaw + 90);
        Physics.SyncTransforms();
        string hint = who.CarHint(out _);
        bool took = who.GetIn();
        Debug.Log($"AXE garage: at the other one's empty car it says {hint}; taken {took}: his own is {Vector3.Distance(who.car.At, parked):0.00} m from there, the other one's {Vector3.Distance(o.car.At, mine):0.00} m from where his stood");
        Need(hint == "Drive" && took && who.trip == Player.Trip.Walks && who.place == 0, $"he cannot take the empty car: {hint}, {who.trip}");
        Need(Vector3.Distance(who.car.At, parked) < .05f && Vector3.Distance(o.car.At, mine) < .05f && Cars() == 2, "the two cars are not exchanged");
        // what the other one said a moment before does not bring it back
        Stands(3, parked, exactTurn, beside + way * 30);
        on.Show(Line.Clock, .05f);
        Need(Vector3.Distance(o.car.At, mine) < .05f, "an old word puts the other one's car into this one");
        Shot("98-garage-taken", parked + Quaternion.Euler(0, yaw, 0) * new Vector3(-7, 4, -9), parked, 62, 1400, 760);

        // and the other way round: somebody takes his, which stands empty; while he sits in it nobody can
        void Takes(Vector3 his, Vector3 that)
        {
            var e = new Wire(96); e.Byte(2); e.Byte(Online.Swaps); e.Short(5); e.Place(his); e.Turn(exactTurn); e.Place(that); e.Turn(exactTurn); e.Byte(0);
            Event_(3, e);
        }
        Vector3 before = who.car.At, his = o.car.At;
        who.car.Driven = true; Takes(his, before);
        Need(Vector3.Distance(who.car.At, before) < .01f, "his car is taken from under him");
        who.car.Driven = false; o.parked.until = -99;
        Need(who.trip == Player.Trip.Walks, "the test is not where it should be");
        Takes(his, before);
        Need(Vector3.Distance(who.car.At, before) < .01f, "his car is taken while he is getting in");
        who.Next_();
        Takes(his, before);
        Need(Vector3.Distance(who.car.At, his) < .05f && Vector3.Distance(o.parked.at, before) < .05f, "nobody can take his empty car");

        foreach (var x in on.others.Values.ToArray()) { if (x.g) UnityEngine.Object.DestroyImmediate(x.g.gameObject); if (x.car) UnityEngine.Object.DestroyImmediate(x.car.gameObject); if (x.cat) UnityEngine.Object.DestroyImmediate(x.cat.gameObject); }
        on.others.Clear();
        Home();
        who.car.gameObject.SetActive(wasCar); who.tiger.gameObject.SetActive(wasCat);
        Physics.simulationMode = mode;
        Stand(0, 0, 0);
    }
}
