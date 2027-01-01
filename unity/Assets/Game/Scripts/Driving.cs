using UnityEngine;

// Going up to the car, opening its door, getting in, driving, and getting out again.
public partial class Player
{
    // those that are his, if the game was built with them: one of each kind, in the order of their kinds
    public Car[] cars = new Car[0];
    // the one he has to do with: the nearest of them, until he is in it
    public Car car;
    // the one he drove last: that is what the others are told of with him
    Car used_;
    public Car used { get => used_ ? used_ : cars.Length > 0 && cars[0] ? cars[0] : car; set => used_ = value; }
    public void Choose()
    {
        if (cars.Length < 2 || trip != Trip.None || body.car || rides) return;
        Car best = null;
        float near = 1e9f;
        foreach (var c in cars)
        {
            if (!c || !c.gameObject.activeSelf) continue;
            Vector3 p = c.frame.InverseTransformPoint(transform.position);
            float far = new Vector2(Mathf.Max(0, Mathf.Abs(p.x) - c.sheet.half.x), Mathf.Max(0, Mathf.Abs(p.z) - c.sheet.half.y)).magnitude + (c == car ? 0 : .25f);
            if (far < near) { near = far; best = c; }
        }
        if (best) car = best;
    }
    // the one he gets into or sits in, and where: 0 at the wheel, 1 beside it, 2 behind it, 3 behind the one beside it (Passenger.cs)
    Car rides;
    Car ride => rides ? rides : car;
    public int place { get; private set; }
    // he walks to the door, pulls it open, steps beside the seat, gets in, shuts it; sits; opens it, gets out, shuts it
    public enum Trip { None, Lifts, Walks, Pulls, Steps, In, Shuts, Sits, Opens, Out }
    public Trip trip { get; private set; }
    public bool Aboard => trip is Trip.In or Trip.Shuts or Trip.Sits or Trip.Opens or Trip.Out;
    public const float InTime = 1.75f, OutTime = 1.55f, Reach_ = 2.6f;
    float tripAt, on;
    Car.Leaf Door_ => ride.Of(DoorIs);

    // places beside it, in the car's own metres: where he pulls the handle, clear of the door as it swings, and where he starts getting in
    static readonly Vector3 PullsAt_ = new Vector3(-1.19f, 0, -.34f), Clear_ = new Vector3(-1.34f, 0, -.66f), StepsAt_ = new Vector3(-1.32f, 0, -.06f);
    static readonly Vector3 PullsBack = new Vector3(-1.19f, 0, -1.245f), ClearBack = new Vector3(-1.34f, 0, -1.57f), StepsBack = new Vector3(-1.32f, 0, -1.14f);
    static Vector3 Turned_(int place, Vector3 p) => place % 2 == 1 ? new Vector3(-p.x, p.y, p.z) : p;
    Vector3 PullsAt => Pulls(ride, place);
    static Vector3 Pulls(Car c, int place) => Turned_(place, (place < 2 ? PullsAt_ : PullsBack) + c.sheet.handle);
    Vector3 Clear => Turned_(place, (place < 2 ? Clear_ : ClearBack) + ride.sheet.handle);
    Vector3 StepsAt => Turned_(place, (place < 2 ? StepsAt_ : StepsBack) + new Vector3(ride.sheet.steps.x, 0, ride.sheet.steps.z));
    // where the hint stands over the driver's door
    static Vector3 Over(Car c) => c.frame.TransformPoint(new Vector3(-.95f, .62f, -.1f) + c.sheet.handle);
    // the right side is the left one in a mirror
    float Facing => place % 2 == 1 ? -62 : 62;
    Car.Part DoorIs => DoorOf(place);
    public static Car.Part DoorOf(int place) => place == 1 ? Car.Part.FrontRight : place == 2 ? Car.Part.BackLeft : place == 3 ? Car.Part.BackRight : Car.Part.DriverDoor;
    Vector3 Beside_(Vector3 p) { Vector3 w = ride.frame.TransformPoint(p); return OnGround(w, out var h) ? h : w; }
    static bool OnGround(Vector3 at, out Vector3 h)
    {
        bool hit = Physics.Raycast(at + Vector3.up * 1.4f, Vector3.down, out var r, 3.4f, Car.Road, QueryTriggerInteraction.Ignore);
        h = r.point;
        return hit;
    }

    public bool Drivable => ride && (ride == used || !Online.Main || !Online.Main.Shared) && trip == Trip.None && seat == Seat.None && !Laden && !body.Down && !body.moves.Holds && !body.flight.Airborne && body.moves.ThrowStage == 0
        && Mathf.Abs(ride.Speed) < .6f && ride.transform.up.y > .75f && Vector3.Distance(body.moves.At, Beside_(PullsAt)) < Reach_ && Free(Beside_(StepsAt), body.moves.At.y, out _);

    // another door, the bonnet or the boot, when he stands nearer to that than to the driver's door
    int lid = -1;
    int Lid()
    {
        if (!ride || ride.Driven || trip != Trip.None || seat != Seat.None || Laden || body.Down || body.moves.Holds || body.flight.Airborne || Mathf.Abs(ride.Speed) > .3f) return -1;
        return ride.Near(body.moves.At + Vector3.up * .7f, 1.15f);
    }
    public bool GetIn()
    {
        if (TakeWheel() || GetInWith()) return true;
        int at = Lid();
        if (at > 0) { lid = at; Next(Trip.Lifts); return true; }
        if (!Drivable) return false;
        Next(Trip.Walks);
        return true;
    }
    void Next(Trip t) { trip = t; tripAt = 0; }

    // on foot, on his way to the wheel; 00 walks him
    public void Board(Moves m, float dt)
    {
        tripAt += dt;
        body.wear_.Doorside(place);
        float yaw = ride.Yaw;
        if (place == 0 && ride.Driven || Mathf.Abs(ride.Speed) > 1.5f) { Off_(); Next(Trip.None); return; }
        switch (trip)
        {
            case Trip.Lifts:
            {
                var l = ride.leaves[lid];
                Vector3 grip = l.t.TransformPoint(l.outer), from = m.At - l.t.position, away = m.At - ride.At;
                from.y = away.y = 0;
                // out of the way of what comes round, his hand on it at first
                bool near = from.magnitude < l.sweep + .34f;
                Vector3 back = Vector3.Dot(away, ride.transform.right) * ride.transform.right;
                if (lid >= 4 || l.rear) back = Vector3.Dot(away, ride.transform.forward) * ride.transform.forward;
                back.y = 0;
                Vector3 look = grip - m.At;
                m.Tell(tripAt > .26f && near ? (back.normalized + from.normalized * .7f).normalized * 1.9f : Vector3.zero, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg + 14);
                body.wear_.grabs = tripAt < .62f ? grip : (Vector3?)null;
                if (tripAt > .28f && tripAt - dt <= .28f) { if (l.rear) ride.Back(l.want > .5f ? 0 : 1); else ride.Move((Car.Part)lid, l.want > .5f ? 0 : 1); }
                if (tripAt > .85f) { body.wear_.grabs = null; Next(Trip.None); }
                break;
            }
            case Trip.Walks:
            {
                Vector3 to = Beside_(PullsAt) - m.At;
                to.y = 0;
                // round the open door or the car's tail, not through it
                m.Tell(Vector3.ClampMagnitude(to * 6, 2.6f), yaw + Facing);
                if (to.magnitude < .10f && Mathf.Abs(Mathf.DeltaAngle(m.Yaw, yaw + Facing)) < 25 || tripAt > 2.2f) { if (to.magnitude > .5f) { Off_(); Next(Trip.None); return; } Next(Trip.Pulls); Empty(); }
                break;
            }
            case Trip.Pulls:
            {
                // the door comes towards him: he gives way to it backwards
                Vector3 off = Beside_(tripAt < .36f ? PullsAt : Clear) - m.At;
                off.y = 0;
                m.Tell(Vector3.ClampMagnitude(off * 7, 1.9f), yaw + Facing);
                // his hand is on the handle; then the door comes with it as far as his arm goes, and swings on by itself
                float k = Mathf.Clamp01((tripAt - .28f) / .5f);
                Vector3 grip = Door_.t.TransformPoint(Door_.outer);
                body.wear_.grabs = tripAt < .75f ? grip : (Vector3?)null;
                if (k > 0 && k < 1) Pull_(Ik.Smooth(k) * .42f); else if (k >= 1) Swing_(1);
                if (tripAt > 1.0f) { body.wear_.grabs = null; Next(Trip.Steps); }
                break;
            }
            case Trip.Steps:
            {
                Vector3 to = Beside_(StepsAt) - m.At;
                to.y = 0;
                m.Tell(Vector3.ClampMagnitude(to * 7, 2.2f), yaw);
                if (to.magnitude < .07f && Mathf.Abs(Mathf.DeltaAngle(m.Yaw, yaw)) < 12 && Door_.open > .995f || tripAt > 1.6f) Enter();
                break;
            }
        }
    }
    void Empty()
    {
        bombs.Drop();
        axe.enabled = false;
        body.bare = false;
        body.Take(-1);
        boom.Hold(false);
    }
    void Enter()
    {
        on = 0;
        ground = body.moves.At;
        turned = body.moves.Yaw;
        if (place == 0) used = ride;
        body.Board(ride, place);
        Next(Trip.In);
    }

    public bool GetOut()
    {
        if (trip != Trip.Sits || Mathf.Abs(ride.Speed) > 2.2f || place == 0 && ride.Standing < 2) return false;
        if (place == 0) { ride.Driven = false; ride.motor.Start(false); }
        Next(Trip.Opens);
        return true;
    }

    // thrown out of it, or it is gone
    void Spill()
    {
        if (trip == Trip.None) return;
        bool was = Aboard;
        if (ride && place == 0) { ride.Driven = false; ride.Column = ride.ToHim = 0; ride.motor.Start(false); ride.Move(DoorIs, 0); }
        body.wear_.grabs = null;
        body.Board(null);
        Next(Trip.None);
        if (was)
        {
            // (the car he rode in may be gone with the one whose it was: then he stands where he sat)
            bool gone = place > 0 && !rides;
            Vector3 p = gone ? transform.position + Vector3.up * .3f : Beside_(StepsAt);
            body.moves.Place(p, gone ? transform.eulerAngles.y : ride.Yaw); body.flight.Read(body.moves); Hold(holds);
        }
        Off_();
    }

    void Driving(float dt)
    {
        if (place > 0) { Passenger(dt); return; }
        Vector2 stick = trip == Trip.Sits ? hud.Stick : Vector2.zero;
        // the cross is the gas, the square the brake and backwards, the circle the handbrake
        float go = trip != Trip.Sits ? 0 : hud.Held("cross") ? 1 : hud.Held("square") ? -1 : 0;
        Wheel(stick.x, go, trip == Trip.Sits && hud.Held("circle"), dt);
        if (trip == Trip.Sits && hud.Pressed("triangle")) GetOut();
    }

    // one step of being in it; a check drives with this too
    public void Wheel(float steer, float go, bool hand, float dt)
    {
        tripAt += dt;
        switch (trip)
        {
            case Trip.In:
                on = Mathf.Clamp01(on + dt / InTime);
                if (on >= 1) { Next(Trip.Shuts); Swing_(0); }
                break;
            case Trip.Shuts:
                if (Door_.shut || tripAt > 1.6f) { Next(Trip.Sits); if (place == 0) { ride.ShutAll(); ride.Driven = true; ride.motor.Start(true); Sfx.Car(2, ride.At, .5f); } }
                break;
            case Trip.Sits:
                if (place > 0) break;
                ride.Driven = true;
                ride.Drive(go, Mathf.Sign(steer) * Mathf.Pow(Mathf.Abs(steer), 1.35f), hand);
                break;
            case Trip.Opens:
                if (tripAt - dt <= 0) Swing_(1);
                if (Door_.open > .97f || tripAt > 1.6f) 
                {
                    // the car may stand elsewhere now: that is where he will be on his feet
                    Next(Trip.Out);
                    body.moves.Place(Beside_(StepsAt), ride.Yaw);
                    ground = body.moves.At; turned = ride.Yaw;
                }
                break;
            case Trip.Out:
                on = Mathf.Clamp01(on - dt / OutTime);
                if (on <= 0) { Stands(); return; }
                break;
        }
        body.on = on;
        if (place == 0)
        {
            ride.ToHim = Mathf.MoveTowards(ride.ToHim, trip is Trip.Shuts or Trip.Sits ? 1 : 0, dt / .45f);
            ride.Column = Ik.Smooth(Mathf.Clamp01((-.36f - Wear.SeatAt(on).x) / .2f));
        }
        // the palm meets the door on its way in and pulls it to
        var pull = Door_.t.TransformPoint(Door_.inner);
        body.wear_.grabs = trip is Trip.Shuts or Trip.Opens && Door_.open < .42f ? pull : (Vector3?)null;
        body.grip = place == 0 && trip == Trip.Sits && tripAt > .15f ? 1 : 0;
        Inside();
        var f = body.flight;
        Vector3 v = ride.Going;
        f.across = new Vector3(v.x, 0, v.z); f.up = v.y; f.thrust = false; f.Airborne = false; f.fell = 0;
    }

    void Inside()
    {
        Vector3 at = ride.frame.TransformPoint(Wear.SeatAt(ride.sheet, on, place));
        float k = Ik.Smooth(on * 4);
        transform.SetPositionAndRotation(Vector3.Lerp(ground, at - Vector3.up * .5f, k), Quaternion.Euler(0, Mathf.LerpAngle(turned, ride.Yaw, k), 0));
    }

    void Stands()
    {
        Vector3 at = Beside_(StepsAt);
        body.wear_.grabs = null;
        body.Board(null);
        if (place == 0) ride.Column = ride.ToHim = 0;
        body.moves.Place(at, ride.Yaw);
        body.flight.Read(body.moves);
        transform.SetPositionAndRotation(body.moves.At, Quaternion.Euler(0, ride.Yaw, 0));
        Swing_(0);
        Off_();
        Next(Trip.None);
        Hold(holds);
    }

    // what the triangle does with the car, for the hint over it
    public string CarHint(out Vector3 at)
    {
        at = Vector3.zero;
        if (!ride) return null;
        if (WheelNear() is Online.Other own) { at = Over(taken); return "Drive"; }
        if (WithHint(out at) is string with) return with;
        if (trip == Trip.Sits && Mathf.Abs(ride.Speed) < .5f && !hud.Held("cross")) { at = ride.At + Vector3.up * (ride.sheet.half.y > 3 ? 2.9f : 1.75f); return "Get out"; }
        at = Over(ride);
        int near = Lid();
        if (near > 0) { var l = ride.leaves[near]; at = l.t.TransformPoint(l.outer) + Vector3.up * .12f; return l.want > .5f ? "Shut" : "Open"; }
        return Drivable ? "Drive" : null;
    }
}
