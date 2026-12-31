using UnityEngine;

// Going up to the car, opening its door, getting in, driving, and getting out again.
public partial class Player
{
    // the one there is in this world, if the game was built with it
    public Car car;
    // he walks to the door, pulls it open, steps beside the seat, gets in, shuts it; sits; opens it, gets out, shuts it
    public enum Trip { None, Lifts, Walks, Pulls, Steps, In, Shuts, Sits, Opens, Out }
    public Trip trip { get; private set; }
    public bool Aboard => trip is Trip.In or Trip.Shuts or Trip.Sits or Trip.Opens or Trip.Out;
    public const float InTime = 1.75f, OutTime = 1.55f, Reach_ = 2.6f;
    float tripAt, on;
    Car.Leaf Door_ => car.Of(Car.Part.DriverDoor);

    // places beside it, in the car's own metres: where he pulls the handle, clear of the door as it swings, and where he starts getting in
    static readonly Vector3 PullsAt = new Vector3(-1.19f, 0, -.34f), Clear = new Vector3(-1.34f, 0, -.66f), StepsAt = new Vector3(-1.32f, 0, -.06f);
    Vector3 Beside_(Vector3 p) { Vector3 w = car.frame.TransformPoint(p); return OnGround(w, out var h) ? h : w; }
    static bool OnGround(Vector3 at, out Vector3 h)
    {
        bool hit = Physics.Raycast(at + Vector3.up * 1.4f, Vector3.down, out var r, 3.4f, Car.Road, QueryTriggerInteraction.Ignore);
        h = r.point;
        return hit;
    }

    public bool Drivable => car && trip == Trip.None && seat == Seat.None && !Laden && !body.Down && !body.moves.Holds && !body.flight.Airborne && body.moves.ThrowStage == 0
        && Mathf.Abs(car.Speed) < .6f && car.transform.up.y > .75f && Vector3.Distance(body.moves.At, Beside_(PullsAt)) < Reach_ && Free(Beside_(StepsAt), body.moves.At.y, out _);

    // another door, the bonnet or the boot, when he stands nearer to that than to the driver's door
    int lid = -1;
    int Lid()
    {
        if (!car || car.Driven || trip != Trip.None || seat != Seat.None || Laden || body.Down || body.moves.Holds || body.flight.Airborne || Mathf.Abs(car.Speed) > .3f) return -1;
        return car.Near(body.moves.At + Vector3.up * .7f, 1.15f);
    }
    public bool GetIn()
    {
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
        float yaw = car.Yaw;
        if (car.Driven || Mathf.Abs(car.Speed) > 1.5f) { Next(Trip.None); return; }
        switch (trip)
        {
            case Trip.Lifts:
            {
                var l = car.leaves[lid];
                Vector3 grip = l.t.TransformPoint(l.outer), from = m.At - l.t.position, away = m.At - car.At;
                from.y = away.y = 0;
                // out of the way of what comes round, his hand on it at first
                bool near = from.magnitude < l.sweep + .34f;
                Vector3 back = Vector3.Dot(away, car.transform.right) * car.transform.right;
                if (lid >= 4) back = Vector3.Dot(away, car.transform.forward) * car.transform.forward;
                back.y = 0;
                Vector3 look = grip - m.At;
                m.Tell(tripAt > .26f && near ? (back.normalized + from.normalized * .7f).normalized * 1.9f : Vector3.zero, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg + 14);
                body.wear_.grabs = tripAt < .62f ? grip : (Vector3?)null;
                if (tripAt > .28f && tripAt - dt <= .28f) car.Move((Car.Part)lid, l.want > .5f ? 0 : 1);
                if (tripAt > .85f) { body.wear_.grabs = null; Next(Trip.None); }
                break;
            }
            case Trip.Walks:
            {
                Vector3 to = Beside_(PullsAt) - m.At;
                to.y = 0;
                // round the open door or the car's tail, not through it
                m.Tell(Vector3.ClampMagnitude(to * 6, 2.6f), yaw + 62);
                if (to.magnitude < .10f && Mathf.Abs(Mathf.DeltaAngle(m.Yaw, yaw + 62)) < 25 || tripAt > 2.2f) { if (to.magnitude > .5f) { Next(Trip.None); return; } Next(Trip.Pulls); Empty(); }
                break;
            }
            case Trip.Pulls:
            {
                // the door comes towards him: he gives way to it backwards
                Vector3 off = Beside_(tripAt < .36f ? PullsAt : Clear) - m.At;
                off.y = 0;
                m.Tell(Vector3.ClampMagnitude(off * 7, 1.9f), yaw + 62);
                // his hand is on the handle; then the door comes with it as far as his arm goes, and swings on by itself
                float k = Mathf.Clamp01((tripAt - .28f) / .5f);
                Vector3 grip = Door_.t.TransformPoint(Door_.outer);
                body.wear_.grabs = tripAt < .75f ? grip : (Vector3?)null;
                if (k > 0 && k < 1) car.Hold(Car.Part.DriverDoor, Ik.Smooth(k) * .42f); else if (k >= 1) car.Move(Car.Part.DriverDoor, 1);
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
        body.Board(car);
        Next(Trip.In);
    }

    public bool GetOut()
    {
        if (trip != Trip.Sits || Mathf.Abs(car.Speed) > 2.2f || car.Standing < 2) return false;
        car.Driven = false;
        car.motor.Start(false);
        Next(Trip.Opens);
        return true;
    }

    // thrown out of it, or it is gone
    void Spill()
    {
        if (trip == Trip.None) return;
        bool was = Aboard;
        if (car) { car.Driven = false; car.Column = car.ToHim = 0; car.motor.Start(false); car.Move(Car.Part.DriverDoor, 0); }
        body.wear_.grabs = null;
        body.Board(null);
        Next(Trip.None);
        if (was) { Vector3 p = Beside_(StepsAt); body.moves.Place(p, car.Yaw); body.flight.Read(body.moves); Hold(holds); }
    }

    void Driving(float dt)
    {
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
                if (on >= 1) { Next(Trip.Shuts); car.Move(Car.Part.DriverDoor, 0); }
                break;
            case Trip.Shuts:
                if (Door_.shut || tripAt > 1.6f) { Next(Trip.Sits); car.ShutAll(); car.Driven = true; car.motor.Start(true); Sfx.Car(2, car.At, .5f); }
                break;
            case Trip.Sits:
                car.Driven = true;
                car.Drive(go, Mathf.Sign(steer) * Mathf.Pow(Mathf.Abs(steer), 1.35f), hand);
                break;
            case Trip.Opens:
                car.Move(Car.Part.DriverDoor, 1);
                if (Door_.open > .97f || tripAt > 1.6f) 
                {
                    // the car may stand elsewhere now: that is where he will be on his feet
                    Next(Trip.Out);
                    body.moves.Place(Beside_(StepsAt), car.Yaw);
                    ground = body.moves.At; turned = car.Yaw;
                }
                break;
            case Trip.Out:
                on = Mathf.Clamp01(on - dt / OutTime);
                if (on <= 0) { Stands(); return; }
                break;
        }
        body.on = on;
        car.ToHim = Mathf.MoveTowards(car.ToHim, trip is Trip.Shuts or Trip.Sits ? 1 : 0, dt / .45f);
        car.Column = Ik.Smooth(Mathf.Clamp01((-.36f - Wear.SeatAt(on).x) / .2f));
        // the palm meets the door on its way in and pulls it to
        var pull = Door_.t.TransformPoint(Door_.inner);
        body.wear_.grabs = trip is Trip.Shuts or Trip.Opens && Door_.open < .42f ? pull : (Vector3?)null;
        body.grip = trip == Trip.Sits && tripAt > .15f ? 1 : 0;
        Vector3 at = car.frame.TransformPoint(Wear.SeatAt(on));
        float k = Ik.Smooth(on * 4);
        transform.SetPositionAndRotation(Vector3.Lerp(ground, at - Vector3.up * .5f, k), Quaternion.Euler(0, Mathf.LerpAngle(turned, car.Yaw, k), 0));
        var f = body.flight;
        Vector3 v = car.Going;
        f.across = new Vector3(v.x, 0, v.z); f.up = v.y; f.thrust = false; f.Airborne = false; f.fell = 0;
    }

    void Stands()
    {
        Vector3 at = Beside_(StepsAt);
        body.wear_.grabs = null;
        body.Board(null);
        car.Column = car.ToHim = 0;
        body.moves.Place(at, car.Yaw);
        body.flight.Read(body.moves);
        transform.SetPositionAndRotation(body.moves.At, Quaternion.Euler(0, car.Yaw, 0));
        car.Move(Car.Part.DriverDoor, 0);
        Next(Trip.None);
        Hold(holds);
    }

    // what the triangle does with the car, for the hint over it
    public string CarHint(out Vector3 at)
    {
        at = Vector3.zero;
        if (!car) return null;
        if (trip == Trip.Sits && Mathf.Abs(car.Speed) < .5f && !hud.Held("cross")) { at = car.At + Vector3.up * 1.75f; return "Get out"; }
        at = car.frame.TransformPoint(new Vector3(-.95f, .62f, -.1f));
        int near = Lid();
        if (near > 0) { var l = car.leaves[near]; at = l.t.TransformPoint(l.outer) + Vector3.up * .12f; return l.want > .5f ? "Shut" : "Open"; }
        return Drivable ? "Drive" : null;
    }
}
