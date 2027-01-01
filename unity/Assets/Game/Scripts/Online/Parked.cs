using System.Linq;
using UnityEngine;

// The cars and tigers that stand about. Everybody has one of each, and all of them are seen by all: the one that is used is told of twenty times
// a second with its owner (Told.cs), the ones that stand about once a second here. No two stand on one spot: at the start each player's own were
// in the same place on his own phone, so that somebody who drove off seemed to leave his car behind.
// Anybody may take the wheel of a car that stands empty: then the two change cars, his own is now the other one's.
public partial class Online
{
    public const int Parks = 12, Swaps = 13;
    // where it stands while its owner does not tell of it with himself
    public class Stood
    {
        public bool known;
        public Vector3 at;
        public Quaternion turn = Quaternion.identity;
        public int open, lights;
        // just exchanged: until then what its owner says of it may be older than that
        public double until = -99;
        public void Set(Vector3 p, Quaternion q, int doors = 0, int panes = 0) { known = true; at = p; turn = q; open = doors; lights = panes; }
        // is this news of it, or from before it was exchanged
        public bool Old(Vector3 p, double now) { if (now >= until) return false; if ((p - at).sqrMagnitude > 9) return true; until = -99; return false; }
    }
    const float Beside = 4.4f, BesideCat = 2.4f;
    // would it stand in this car (side by side they may)
    static bool Within(Car c, Vector3 at) { Vector3 p = Quaternion.Inverse(c.transform.rotation) * (at - c.At); return Mathf.Abs(p.x) < 2.3f && Mathf.Abs(p.z) < c.sheet.half.y * 2.4f && Mathf.Abs(p.y) < 2.5f; }
    readonly Told still = new Told();
    readonly Wire parks = new Wire(96);
    double parksAt;

    // ---- telling of his own
    void Stand_(double now)
    {
        if (!In || !Company || now < parksAt) return;
        parksAt = now + 1;
        foreach (var c in player.cars.Length > 0 ? player.cars : new[] { player.car }) if (Parks_(parks, c)) Event(parks);
    }
    // (what he drives or rides is told of with himself)
    public bool Parks_(Wire w, Car c)
    {
        // (the tiger with the first of them)
        Tiger t = !c || c.sheet.kind == 0 ? player.tiger : null;
        bool car = c && c.gameObject.activeSelf && !c.Driven && c.Going.sqrMagnitude < 1, cat = t && t.gameObject.activeSelf && !t.Rider && !t.Airborne;
        w.Clear(); w.Byte(2); w.Byte(Parks); w.Byte((car ? 1 : 0) | (cat ? 2 : 0));
        if (car) { c.Tell(still); w.Place(still.on); w.Turn(still.onTurn); w.Byte(still.open); w.Byte(still.lights); }
        if (cat) { w.Place(t.At); w.Turn(Quaternion.Euler(0, t.Yaw, 0)); }
        return car || cat;
    }
    void Parked_(int who, double now)
    {
        int has = wire.Byte();
        Vector3 a = default, b = default; Quaternion p = default, q = default; int open = 0, lights = 0;
        if ((has & 1) != 0) { a = wire.Place(); p = wire.Turn(); open = wire.Byte(); lights = wire.Byte(); }
        if ((has & 2) != 0) { b = wire.Place(); q = wire.Turn(); }
        if (wire.Broken || !others.TryGetValue(who, out var o)) return;
        var at_ = o.spots[lights >> 4 & 15];
        if ((has & 1) != 0 && !at_.Old(a, now)) at_.Set(a, p, open, lights);
        if ((has & 2) != 0) o.lies.Set(b, q);
    }

    // ---- showing the others'
    // tells: he tells of it with himself at this moment
    void Cars_(Other o, bool tells, bool rides, float dt, double now, ref int made)
    {
        for (int k = 0; k < carsLike.Length; k++) Car_(o, k, tells && k == o.kind, rides, dt, now, ref made);
    }
    void Car_(Other o, int kind, bool tells, bool rides, float dt, double now, ref int made)
    {
        var s = o.spots[kind];
        var car = o.cars[kind];
        var mine = player.cars.Length > kind ? player.cars[kind] : kind == 0 ? player.car : null;
        if (tells && s.Old(o.Now.on, now)) tells = false;
        if (tells) { s.Set(o.Now.on, o.Now.onTurn, o.Now.open, o.Now.lights); s.known = !rides && o.Now.onSpeed.sqrMagnitude < 1; }
        bool on = tells || s.known;
        // never into this phone's own: whoever came later moves his away, and so does he whose own is not used while the other one's is
        if (on && mine && mine.gameObject.activeSelf && Within(mine, s.at) && !mine.Driven && !(car && car.gameObject.activeSelf))
            on = (Me > o.id || tells) && Aside(mine);
        if (on && !car) { if (made++ > 0) on = false; else { car = o.cars[kind] = Instantiate(carsLike[kind]); car.name = "Car of " + o.id; car.gameObject.SetActive(true); car.Ghost(); } }
        if (!car) return;
        if (car.gameObject.activeSelf != on) car.gameObject.SetActive(on);
        if (!on) return;
        if (Delivery.Hauls(car) && car.stowed.Count != o.cargo[kind]) player.boxes.Stow(car, o.cargo[kind]);
        if (!tells) { Still(s); still.open = s.open; still.lights = s.lights; if (car.At == s.at && (s.at - player.transform.position).sqrMagnitude > 3600) return; }
        car.Follow(tells ? o.Now : still, tells && rides, dt);
    }
    void Cat_(Other o, bool tells, bool rides, float dt, ref int made)
    {
        var s = o.lies;
        if (tells) { s.Set(o.Now.on, Quaternion.Euler(0, o.Now.onTurn.eulerAngles.y, 0)); s.known = !rides && o.Now.onSpeed.sqrMagnitude < 1 && o.Now.act < 8; }
        bool on = tells || s.known;
        if (on && player.tiger && player.tiger.gameObject.activeSelf && (s.at - player.tiger.At).sqrMagnitude < BesideCat * BesideCat && !player.tiger.Rider && !(o.cat && o.cat.gameObject.activeSelf))
            on = (Me > o.id || tells) && Aside(player.tiger);
        if (on && !o.cat && tigerLike) { if (made++ > 0) on = false; else { o.cat = Instantiate(tigerLike); o.cat.name = "Tiger of " + o.id; o.cat.gameObject.SetActive(true); o.cat.Ghost(); } }
        if (!o.cat) return;
        if (o.cat.gameObject.activeSelf != on) o.cat.gameObject.SetActive(on);
        if (!on) return;
        if (!tells) { Still(s); still.idle = Mathf.Repeat(Time.time / 4, 1); }
        o.cat.Follow(tells ? o.Now : still, tells && rides, dt);
    }
    void Still(Stood s)
    {
        still.on = s.at; still.onTurn = s.turn; still.onSpeed = Vector3.zero;
        still.steer = still.revs = still.gas = still.brake = still.phase = still.bend = still.actAt = 0; still.act = 0;
    }

    // ---- his own to a free place by the same road: only when nobody has to do with it just now
    bool Aside(Car c)
    {
        if (!player.Spares(c) || c == player.used && Shared) return false;
        Vector3 from = c.At;
        for (int k = 1; k <= 24; k++)
        {
            float z = from.z + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 7.6f, s = Roads.Slope(false, 0, z), n = 1 / Mathf.Sqrt(1 + s * s);
            Vector3 way = new Vector3(s * n, 0, n), at = new Vector3(Roads.X(0, z), 0, z) + new Vector3(-way.z, 0, way.x) * 1.75f;
            if (Mathf.Abs(z - Roads.Crossing) < 8 || Roads.Round(at.x, at.z, out _) < Roads.Ring + 14) continue;
            at.y = Land.H(at.x, at.z);
            var turn = Quaternion.LookRotation(way);
            if (!Alone(at, Beside + 1) || !Physics.Raycast(at + Vector3.up * 2, Vector3.down, 3, Car.Road) || Physics.CheckBox(at + Vector3.up * 1.3f, new Vector3(1.35f, .8f, 3.2f), turn, Feet.World, QueryTriggerInteraction.Ignore)) continue;
            c.Place(at, turn.eulerAngles.y);
            Speed.Note($"online: his car goes to a free place, {(at - from).magnitude:0} m off");
            return true;
        }
        return false;
    }
    bool Aside(Tiger t)
    {
        if (!player.Spares(t) || Ridden(Me, "tiger")) return false;
        Vector3 from = t.At;
        for (int k = 0; k < 40; k++)
        {
            float far = 3.2f + k / 8 * 2.6f;
            Vector3 at = from + Quaternion.Euler(0, k * 45 + k / 8 * 22, 0) * Vector3.forward * far;
            at.y = Land.H(at.x, at.z);
            if (Mathf.Abs(at.y - from.y) > far * .5f || Roads.Off(at.x, at.z) < 1.5f || !Alone(at, BesideCat + .6f) || !Physics.Raycast(at + Vector3.up * 2, Vector3.down, 3, Feet.World)
                || Physics.CheckSphere(at + Vector3.up * 1.7f, 1.3f, Feet.World, QueryTriggerInteraction.Ignore)) continue;
            t.Place(at, t.Yaw);
            return true;
        }
        return false;
    }
    bool Ridden(int id, string kind) { foreach (var o in others.Values) if (o.sits != null && o.sits.on == id && o.sits.kind == kind) return true; return false; }
    // no car or tiger that this phone knows of stands nearer than that, neither does he himself
    bool Alone(Vector3 at, float far)
    {
        bool Near_(Vector3 p) => (p - at).sqrMagnitude < far * far;
        if (Near_(player.transform.position)) return false;
        foreach (var o in others.Values) if (o.spots.Any(s => s.known && Near_(s.at)) || o.lies.known && Near_(o.lies.at) || o.cars.Any(c => c && c.gameObject.activeSelf && Near_(c.At)) || o.cat && o.cat.gameObject.activeSelf && Near_(o.cat.At)) return false;
        return !player.cars.Any(c => c && c.gameObject.activeSelf && Near_(c.At)) && !(player.tiger && player.tiger.gameObject.activeSelf && Near_(player.tiger.At));
    }

    // ---- taking the wheel of somebody else's empty car
    public bool Empty_(Other o, Car c) => c && c.gameObject.activeSelf && !c.Driven && Mathf.Abs(c.Speed) < .6f && c.transform.up.y > .75f && !(c == o.car && Ridden(o.id, "car")) && Line.Clock - o.heard < 3 && Line.Clock > o.parked.until;
    // somebody sits in the one he used last
    public bool Shared => Ridden(Me, "car");
    // his own of that kind for the other one's
    public bool Change(Other o, Car his)
    {
        int kind = his.sheet.kind;
        Car c = player.cars.Length > kind ? player.cars[kind] : player.car;
        if (!c || !Empty_(o, his) || Shared) return false;
        Vector3 at = his.At, was = c.At; Quaternion turn = his.transform.rotation, turned = c.transform.rotation;
        parks.Clear(); parks.Byte(2); parks.Byte(Swaps); parks.Short(o.id); parks.Place(was); parks.Turn(turned); parks.Place(at); parks.Turn(turn); parks.Byte(kind);
        bool van = Delivery.Hauls(c);
        int had = van ? player.boxes.Load(c) : 0;
        parks.Byte(had);
        Event(parks);
        c.Trade(his);
        player.car = c;
        o.spots[kind].Set(was, turned); o.spots[kind].until = Line.Clock + 1.5;
        if (van) Took(o, c, had);
        Physics.SyncTransforms();
        return true;
    }
    void Changed(int who, double now)
    {
        int of = wire.UShort();
        Vector3 to = wire.Place(); Quaternion toTurn = wire.Turn(); Vector3 at = wire.Place(); Quaternion turn = wire.Turn(); int kind = wire.Byte() & 15;
        if (wire.Broken || !others.TryGetValue(who, out var o)) return;
        // (a game from before the van run does not say what was in it)
        int boxes = wire.n < wire.end ? wire.Byte() : 0;
        if (of == Me)
        {
            // (he is in it himself, or about to: then it stays his, and the other one is told so by what comes next)
            var c = player.cars.Length > kind ? player.cars[kind] : player.car;
            if (!c || !player.Spares(c) || c == player.used && Shared || (c.At - at).sqrMagnitude > 9) { if (Delivery.Hauls(c)) Keep(who, kind); return; }
            c.Settle(to, toTurn);
            if (Delivery.Hauls(c)) Lost(o, c, boxes);
            parksAt = 0;
        }
        else if (others.TryGetValue(of, out var h)) { h.spots[kind].Set(to, toTurn); h.spots[kind].until = now + 1.5; o.cargo[kind] = h.cargo[kind]; h.cargo[kind] = Mathf.Min(boxes, MostBoxes); }
        o.spots[kind].Set(at, turn); o.spots[kind].until = now + 1.5;
        Physics.SyncTransforms();
    }
}

public partial class Player
{
    // nobody has to do with his own car or tiger just now
    public bool Spares(Car c) => !c.Driven && !(body.car == c) && (trip == Trip.None || rides || c != car) && !Laden;
    public bool Spares(Tiger t) => !t.Rider && (seat == Seat.None || behind);

    // the empty car of somebody else whose wheel is nearer than any other door, his own car's too
    Car taken;
    Online.Other WheelNear()
    {
        taken = null;
        if (!Online.Main || !car || !Free_) return null;
        Online.Other best = null;
        float near = Doorway;
        foreach (var o in Online.Main.others.Values)
        {
            foreach (var c in o.cars)
            {
                if (!c || !Online.Main.Empty_(o, c)) continue;
                float far = ToDoor(c, 0);
                if (far < near) { near = far; best = o; taken = c; }
            }
        }
        if (best == null || Drivable && ToDoor(car, 0) < near) return null;
        var with = DoorNear(out int at);
        return with != null && ToDoor(with.car, at) < near ? null : best;
    }
    float ToDoor(Car c, int at)
    {
        Vector3 p = c.frame.TransformPoint(Pulls(c, at));
        return Mathf.Abs(p.y - .5f - body.moves.At.y) > 1.2f ? 99 : Vector3.Distance(new Vector3(p.x, body.moves.At.y, p.z), body.moves.At);
    }
    // (for the checks: he lets go of whatever he was about to get into)
    public void Next_() { body.wear_.grabs = null; Next(Trip.None); }
    bool TakeWheel()
    {
        var o = WheelNear();
        if (o == null || !Online.Main.Change(o, taken)) return false;
        Next(Trip.Walks);
        return true;
    }
}

public partial class Car
{
    // exactly so, at rest
    public void Settle(Vector3 at, Quaternion turn)
    {
        Setup();
        transform.SetPositionAndRotation(at, turn);
        body.isKinematic = waits = false;
        body.position = at; body.rotation = turn;
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        foreach (var t in tyres) t.Rest();
    }
    // the two change places, with their doors and windows as they stand
    public void Trade(Car o)
    {
        Vector3 at = o.At; Quaternion turn = o.transform.rotation;
        o.transform.SetPositionAndRotation(At, transform.rotation);
        Settle(at, turn);
        for (int i = 0; i < leaves.Length; i++) { var (a, b) = (leaves[i], o.leaves[i]); (a.open, b.open) = (b.open, a.open); (a.want, b.want) = (b.want, a.want); (a.shut, b.shut) = (b.shut, a.shut); }
        for (int i = 0; i < 4; i++) { (down[i], o.down[i]) = (o.down[i], down[i]); (toDown[i], o.toDown[i]) = (o.toDown[i], toDown[i]); }
    }
}
