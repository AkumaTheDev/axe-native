using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

// Everybody else in the forest. Keeps the line to the server open, brings in who comes and lets go who leaves, and in every picture puts the
// others, their cars and their tigers where their own phones say, before this phone's player is posed.
[DefaultExecutionOrder(-12)]
public partial class Online : MonoBehaviour
{
    public static Online Main;
    public const string Host = "play.schizod.io";
    public Player player;
    public Wardrobe wardrobe;
    // one of each, put away, to be copied (Editor/Crowd.cs)
    public Guest guestLike;
    // (one of each kind of car, in the order of their kinds)
    public Car[] carsLike = new Car[0];
    public Car carLike => carsLike.Length > 0 ? carsLike[0] : null;
    public Tiger tigerLike;

    // what happens once (the second byte of an event)
    public const int Door = 3, Window = 4, Bomb = 5, Slung = 6;

    [Serializable] public class Place { public int on; public string kind; public int place; }
    [Serializable] class One { public int id; public string name, look; public Place sits; }
    [Serializable] class Sitting { public int id, on; public string kind; public int place; }
    [Serializable] class Words { public int you, gone, up; public string name; public One[] here; public One come, look; public Sitting sits; public Place sat, full; }

    public const int Kinds = 16;
    public class Other
    {
        public int id;
        public string name, look;
        // his seat as the server has it, and as this phone shows it: what is shown is a moment old, so he keeps it until he is seen to get up
        public Place sits, seat;
        public Guest g;
        // his cars by their kinds as far as they have been seen, and the one he used last
        public readonly Car[] cars = new Car[Kinds];
        public int kind;
        public Car car { get => cars[kind]; set => cars[kind] = value; }
        public Tiger cat;
        public bool dressed;
        public double heard = -99;
        // his car and his tiger where they stand about (Parked.cs)
        public readonly Stood[] spots = Enumerable.Range(0, Kinds).Select(_ => new Stood()).ToArray();
        public Stood parked => spots[kind];
        // the boxes in each of his (Cargo.cs)
        public readonly int[] cargo = new int[Kinds];
        public readonly Stood lies = new Stood();
        public Told Now => g.now;
        public bool Rides => g && g.Shown && (g.now.has & Told.Has.Rides) != 0;
    }
    public readonly Dictionary<int, Other> others = new Dictionary<int, Other>();
    readonly List<int> gone = new List<int>();
    public int Me { get; private set; }
    public bool In => line != null && line.Now == Line.Is.Open && Me != 0;
    public int Here => others.Count + 1;
    public string Says => In ? Here == 1 ? "Nobody else here" : Here + " online" : tooOld ? "Update to play online" : "Connecting";
    // somebody was heard of a moment ago: he is near enough to be told of everything
    public bool Company { get; private set; }

    Line line;
    double next;
    int tries;
    bool tooOld, away;
    string worn;
    readonly Wire wire = new Wire(1);

    void Awake() { Main = this; }
    void Start() { gameObject.AddComponent<Sender>().online = this; }
    void OnDestroy() { line?.Shut(); if (Main == this) Main = null; }
    void OnApplicationPause(bool paused) { away = paused; if (paused) { line?.Shut(); line = null; Empty(); } else { next = 0; tries = 0; } }

    void Empty() { Me = 0; foreach (var o in others.Values) Clear(o); others.Clear(); Company = false; }
    static void Clear(Other o)
    {
        if (o.g) Destroy(o.g.gameObject);
        foreach (var c in o.cars) if (c) Destroy(c.gameObject);
        if (o.cat) Destroy(o.cat.gameObject);
    }

    void Update()
    {
        double now = Line.Clock;
        if (line != null && line.Now == Line.Is.Shut)
        {
            Debug.Log($"AXE online: the line shut, {line.Why} {line.Trouble}");
            Speed.Note($"online: the line shut, {line.Why} {line.Trouble}");
            tooOld = line.Why == 409;
            line = null;
            Empty();
            // sooner the first times, then less and less often, never all phones at the same moment
            next = now + (tooOld ? 600 : Mathf.Min(30, Mathf.Pow(2, tries++)) * UnityEngine.Random.Range(.6f, 1.2f));
        }
        if (line == null && !away && now > next && player.body.moves != null)
        {
            worn = wardrobe.Says;
            line = new Line(Host, 443, true, $"/in?v=1&name={Uri.EscapeDataString(PlayerPrefs.GetString("online.name", ""))}&look={Uri.EscapeDataString(worn)}");
        }
        if (In && worn != wardrobe.Says) { worn = wardrobe.Says; line.Words("{\"look\":\"" + worn + "\"}"); }
    }

    public void State(Wire w) => line?.State(w.b, w.n);
    public void Event(Wire w) { if (In) line.Bytes(w.b, w.n); }
    public void Ask(string words) { if (In) line.Words(words); }

    void LateUpdate()
    {
        if (line != null) while (line.came.TryDequeue(out var s)) Hear(s);
        Stand_(Line.Clock);
        Loads_(Line.Clock);
        Show(Line.Clock, Time.deltaTime);
    }

    public void Hear(Line.Said s)
    {
        if (s.words)
        {
            Words w;
            try { w = JsonUtility.FromJson<Words>(Encoding.UTF8.GetString(s.b)); } catch (Exception) { return; }
            if (w.you != 0) { Empty(); Me = w.you; tries = 0; Speed.Note($"online: in as number {Me}, {w.here?.Length ?? 0} others here"); if (w.here != null) foreach (var o in w.here) Join(o.id, o.name, o.look).sits = o.sits != null && o.sits.on != 0 ? o.sits : null; Debug.Log($"AXE online: in as {w.name}, number {Me}, {others.Count} others"); }
            if (w.come != null && w.come.id != 0) Join(w.come.id, w.come.name, w.come.look);
            if (w.look != null && w.look.id != 0 && others.TryGetValue(w.look.id, out var l)) { l.look = w.look.look; l.dressed = false; }
            if (w.sits != null && w.sits.id != 0 && others.TryGetValue(w.sits.id, out var q)) q.sits = new Place { on = w.sits.on, kind = w.sits.kind, place = w.sits.place };
            if (w.sat != null && w.sat.on != 0) player.Given(w.sat, true);
            if (w.full != null && w.full.on != 0) player.Given(w.full, false);
            if (w.up != 0 && others.TryGetValue(w.up, out var u)) u.sits = null;
            if (w.gone != 0 && others.TryGetValue(w.gone, out var g)) { Clear(g); others.Remove(w.gone); }
            return;
        }
        if (s.b.Length > 4 && s.b[0] == 2) { Once(s.b); return; }
        if (s.b.Length < 2 || s.b[0] != 1) return;
        wire.Read(s.b, 2, s.b.Length - 2);
        for (int i = 0; i < s.b[1]; i++)
        {
            int id = wire.UShort(), n = wire.UShort(), at = wire.n;
            if (wire.Broken || at + n > s.b.Length) return;
            if (others.TryGetValue(id, out var o)) Moment(o, s.b, at, n, s.at);
            wire.Read(s.b, at + n, s.b.Length - at - n);
        }
    }
    // is somebody on this seat already
    public bool Taken(int on, string kind, int place)
    {
        foreach (var o in others.Values) if (o.sits != null && o.sits.on == on && o.sits.kind == kind && o.sits.place == place) return true;
        return false;
    }
    // [2][who u16][kind][...]
    void Once(byte[] b)
    {
        wire.Read(b, 1, b.Length - 1);
        int who = wire.UShort(), kind = wire.Byte();
        if (kind == Parks) { Parked_(who, Line.Clock); return; }
        if (kind == Swaps) { Changed(who, Line.Clock); return; }
        if (kind is Cargo or Keeps) { Loaded(who, kind, Line.Clock); return; }
        if (kind is Shoots or Hurts or Falls or Pushes) { Fought(who, kind); return; }
        if (kind == Bomb)
        {
            Vector3 at = wire.Place(), vel = new Vector3(wire.Part(120), wire.Part(120), wire.Part(120));
            if (!wire.Broken && others.ContainsKey(who) && (at - player.transform.position).magnitude < 200) player.bombs.Comes(at, vel, who);
        }
        if (kind == Slung)
        {
            int of = wire.UShort();
            Vector3 at = wire.Near(), vel = new Vector3(wire.Part(120), wire.Part(120), wire.Part(120));
            Car from = of == Me ? player.used : others.TryGetValue(of, out var h) ? h.car : null;
            if (!wire.Broken && others.ContainsKey(who) && from && from.gameObject.activeSelf) player.bombs.Comes(from.frame.TransformPoint(at), from.frame.rotation * vel + from.Going, who, true);
        }
        if (kind is Door or Window)
        {
            int of = wire.UShort(), part = wire.Byte(), open = wire.Byte();
            if (wire.Broken || part < 1 || part > 3) return;
            // only who sits by it may open it, and the owner's own car alone is moved: everybody else sees that on his
            if (of == Me && player.used && others.TryGetValue(who, out var o) && o.sits != null && o.sits.on == Me && o.sits.kind == "car" && (int)Player.DoorOf(o.sits.place) == part) 
            {
                if (kind == Door) player.used.Move((Car.Part)part, open); else player.used.Window(part, open);
            }
        }
    }
    readonly Wire one = new Wire(1);
    public void Moment(Other o, byte[] b, int at, int n, double when)
    {
        if (!o.g) { o.g = Instantiate(guestLike); o.g.name = "Guest " + o.id; o.g.id = o.id; o.g.who = o.name; o.g.Setup(player.body); }
        one.Read(b, at, n);
        if (!o.g.play.Next().Read(one)) return;
        o.g.play.Took(when);
        o.heard = when;
    }
    public Other Join(int id, string name, string look)
    {
        if (!others.TryGetValue(id, out var o)) others[id] = o = new Other { id = id };
        o.name = name; o.look = look; o.dressed = false;
        return o;
    }

    public void Show(double now, float dt)
    {
        Company = false;
        int made = 0;
        foreach (var o in others.Values)
        {
            if (!o.g) continue;
            bool here = now - o.heard < 6 && o.g.play.Show(now, dt, o.g.play.Gap, o.g.now);
            if (now - o.heard < 2) Company = true;
            // (he is too far off to be heard of: what he left here still stands here)
            if ((o.Now.has & Told.Has.Car) != 0) o.kind = o.Now.lights >> 4 & 15;
            if (!here) { o.g.Hide(); Cars_(o, false, false, dt, now, ref made); Cat_(o, false, false, dt, ref made); continue; }
            // what he drives or has left standing; only one new thing in a picture, so that nobody's coming is felt
            if (o.sits != null) o.seat = o.sits; else if ((o.Now.has & Told.Has.Rides) == 0) o.seat = null;
            bool rides = (o.Now.has & Told.Has.Rides) != 0 && o.seat == null, car = (o.Now.has & Told.Has.Car) != 0, cat = (o.Now.has & Told.Has.Tiger) != 0;
            Cars_(o, car, rides, dt, now, ref made);
            Cat_(o, cat, rides, dt, ref made);
        }
        foreach (var o in others.Values)
        {
            if (!o.g || now - o.heard >= 6 || o.g.play.Count == 0) continue;
            if (!o.g.gameObject.activeSelf) o.g.gameObject.SetActive(true);
            if (!o.dressed) { o.dressed = true; o.g.clothes.Wear(o.look); }
            var on = Carrier(o);
            o.g.Stand(dt, on, on && o.seat != null && o.seat.kind == "tiger" ? on.GetComponent<Tiger>().Touch("seat2", out _) : (Vector3?)null);
        }
        player.Goes_Along();
    }

    // the car or tiger he sits on: his own, somebody else's, or the one of the player on this phone
    public Transform Carrier(Other o)
    {
        if ((o.Now.has & Told.Has.Rides) == 0) return null;
        if (o.seat == null) return (o.Now.has & Told.Has.Car) != 0 ? o.car ? o.car.transform : null : o.cat ? o.cat.transform : null;
        bool inCar = o.seat.kind == "car";
        if (o.seat.on == Me) return inCar ? player.used.transform : player.tiger.transform;
        if (!others.TryGetValue(o.seat.on, out var h)) return null;
        return inCar ? h.car ? h.car.transform : null : h.cat ? h.cat.transform : null;
    }
}
