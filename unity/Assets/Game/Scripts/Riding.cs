using UnityEngine;

// Getting on the tiger, going about on it, and getting off again.
public partial class Player
{
    // the one there is in this world
    public Tiger tiger;
    // he walks to its side, hops up, sits, hops down
    public enum Seat { None, Goes, Up, Sits, Off }
    public Seat seat { get; private set; }
    public bool Rides => seat is Seat.Up or Seat.Sits or Seat.Off || Aboard;
    const float HopUp = .72f, HopOff = .6f, Beside = .92f;
    float hop, went;
    int side = -1;
    Vector3 ground;
    float turned;

    public bool Mountable => tiger && seat == Seat.None && trip == Trip.None && !Laden && !body.Down && !body.moves.Holds && !body.flight.Airborne && body.moves.ThrowStage == 0 && tiger.Near(body.moves.At) && !tiger.Airborne;

    public bool GetOn()
    {
        if (GetOnWith()) return true;
        if (!Mountable) return false;
        side = Vector3.Dot(body.moves.At - tiger.At, tiger.transform.right) < 0 ? -1 : 1;
        // no room on that side: the other one
        if (!Free(side)) side = -side;
        if (!Free(side)) return false;
        seat = Seat.Goes;
        went = 0;
        tiger.Wait(true);
        return true;
    }

    Vector3 Side(int s) => cat.At + Quaternion.Euler(0, cat.Yaw, 0) * new Vector3(s * Beside, 0, behind ? .12f - Tiger.Second : .12f);
    static readonly Collider[] full = new Collider[8];
    // room for him to stand there, on ground about as high as the tiger's
    bool Free(int s) => Free(Side(s), out _);
    bool Free(Vector3 at, out Vector3 floor) => Free(at, cat.At.y, out floor);
    // level: how high what he gets on or off stands
    bool Free(Vector3 at, float level, out Vector3 floor)
    {
        floor = at;
        if (!Tiger.Ground(at, .9f, out var h) || Mathf.Abs(h.point.y - level) > .8f) return false;
        floor = h.point;
        int n = Physics.OverlapCapsuleNonAlloc(floor + Vector3.up * .6f, floor + Vector3.up * 1.2f, .22f, full, Feet.World, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (!Named.Ground(full[i])) return false;
        return true;
    }

    // on foot, on his way to its side; 00 walks him there
    public void Approach(Moves m, float dt)
    {
        Vector3 to = Side(side) - m.At;
        to.y = 0;
        went += dt;
        m.Tell(Vector3.ClampMagnitude(to * 7, 2.9f), cat.Yaw);
        if (to.magnitude < .1f && Mathf.Abs(Mathf.DeltaAngle(m.Yaw, cat.Yaw)) < 25 || went > 1.3f) Leap();
    }

    void Leap()
    {
        seat = Seat.Up;
        hop = 0;
        ground = body.moves.At;
        turned = body.moves.Yaw;
        bombs.Drop();
        // both hands are for the tiger: what he held is put away until he is off
        axe.enabled = false;
        body.bare = false;
        body.Take(-1);
        body.Mount(cat, side, before);
        if (!behind) tiger.Mount(this);
    }

    public bool GetOff()
    {
        if (seat != Seat.Sits || cat.Airborne || cat.Speed > Tiger.Trot + .3f) return false;
        Vector3 back = Quaternion.Euler(0, cat.Yaw, 0) * Vector3.back;
        if (Free(Side(-1), out ground)) side = -1;
        else if (Free(Side(1), out ground)) side = 1;
        else if (Free(cat.At + back * 2.3f, out ground)) side = -1;
        else return false;
        seat = Seat.Off;
        turned = cat.Yaw;
        // 00 stands there already; the picture of him follows
        body.moves.Place(ground, turned);
        body.flight.Read(body.moves);
        return true;
    }

    // thrown off, by a bomb or a tree
    void Unseat()
    {
        Spill();
        if (seat == Seat.None) return;
        bool on = Rides;
        seat = Seat.None;
        if (!behind) tiger.Leave();
        body.Mount(null, side);
        OffBehind();
        if (on) Hold(holds);
    }

    void Riding(float dt)
    {
        if (behind) { RidingBehind(dt); return; }
        bool sits = seat == Seat.Sits;
        Steer(sits ? hud.Stick : Vector2.zero, cam.Yaw, sits && hud.Held("cross"), dt);
        if (!sits || seat != Seat.Sits) return;
        if (hud.Pressed("square")) tiger.Strike();
        if (hud.Pressed("circle")) tiger.Roar();
        if (hud.Pressed("triangle")) GetOff();
    }

    // the stick a little: it walks; further: it trots; right to the rim: it gallops
    public static float Pace(float push) => push < .12f ? 0 : push > Rim ? Tiger.Gallop : push > .6f ? Tiger.Trot : Tiger.Walk;

    public void Steer(Vector2 stick, float yaw, bool jump, float dt)
    {
        if (!behind) tiger.Go(Quaternion.Euler(0, yaw, 0) * new Vector3(stick.x, 0, stick.y), Pace(stick.magnitude), jump, dt);
        if (seat == Seat.Up && (hop += dt / HopUp) >= 1) { hop = 1; seat = Seat.Sits; }
        if (seat == Seat.Off && (hop -= dt / HopOff) <= 0) { Land_(); return; }
        body.hop = hop;
        Upon();
        var f = body.flight;
        Vector3 v = cat.Going;
        f.across = new Vector3(v.x, 0, v.z); f.up = v.y; f.thrust = false; f.Airborne = false; f.fell = 0;
    }

    void Upon()
    {
        float on = Ik.Smooth(hop);
        Vector3 at = behind ? cat.At - Quaternion.Euler(0, cat.Yaw, 0) * Vector3.forward * Tiger.Second : cat.At;
        transform.SetPositionAndRotation(Vector3.Lerp(ground, at, on), Quaternion.Euler(0, Mathf.LerpAngle(turned, cat.Yaw, on), 0));
    }

    void Land_()
    {
        seat = Seat.None;
        hop = 0;
        if (!behind) tiger.Leave();
        body.Mount(null, side);
        OffBehind();
        body.flight.Read(body.moves);
        transform.SetPositionAndRotation(body.moves.At, Quaternion.Euler(0, body.moves.Yaw, 0));
        Hold(holds);
    }

    // what Y does with the tiger, for the hint over it
    public string TigerHint(out Vector3 at)
    {
        at = Vector3.zero;
        if (behind) { at = cat ? cat.Over + Vector3.up * .95f : at; return cat && seat == Seat.Sits && cat.Speed < .1f ? "Get off" : null; }
        if (BehindHint(out at) is string with) return with;
        if (!tiger || trip != Trip.None) return null;
        at = tiger.Over;
        if (seat == Seat.Sits && tiger.Speed == 0 && tiger.Doing == null) { at += Vector3.up * .95f; return "Get off"; }
        return Mountable ? "Ride" : null;
    }
}
