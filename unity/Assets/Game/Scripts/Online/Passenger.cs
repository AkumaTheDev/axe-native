using UnityEngine;

// Riding along in somebody else's car. The server gives out the seat (two who reach for the same door never both get it), then he walks to that
// door and gets in as the driver does at his. The doors are the owner's: his phone is told when one is pulled.
public partial class Player
{
    int hostId;
    // the seat he has asked for and not been given yet
    Online.Other wantsOf;
    int wantsPlace;
    bool wantsCat;
    float wantsSince;
    const float Doorway = 2.3f;

    bool Free_ => trip == Trip.None && seat == Seat.None && !Laden && !body.Down && !body.moves.Holds && !body.flight.Airborne && body.moves.ThrowStage == 0;

    // the passenger door nearest to him of any car that somebody else has here, with nobody on that seat yet
    Online.Other DoorNear(out int at)
    {
        at = 0;
        if (!Online.Main || !Free_) return null;
        Online.Other best = null;
        float near = Doorway;
        foreach (var o in Online.Main.others.Values)
        {
            if (!o.car || !o.car.gameObject.activeSelf || o.seat != null || Mathf.Abs(o.car.Speed) > .6f || o.car.transform.up.y < .75f) continue;
            for (int i = 1; i < 4; i++)
            {
                Vector3 p = o.car.frame.TransformPoint(Turned_(i, i < 2 ? PullsAt_ : PullsBack));
                float far = Vector3.Distance(new Vector3(p.x, body.moves.At.y, p.z), body.moves.At);
                if (far > near || Mathf.Abs(p.y - .5f - body.moves.At.y) > 1.2f || Online.Main.Taken(o.id, "car", i)) continue;
                near = far; best = o; at = i;
            }
        }
        return best;
    }

    bool GetInWith()
    {
        var o = DoorNear(out int at);
        if (o == null || Drivable && Vector3.Distance(body.moves.At, Beside_(PullsAt)) < Vector3.Distance(body.moves.At, o.car.frame.TransformPoint(Turned_(at, at < 2 ? PullsAt_ : PullsBack)))) return false;
        if (wantsOf != null && Time.time - wantsSince < 1.5f) return true;
        wantsOf = o; wantsPlace = at; wantsCat = false; wantsSince = Time.time;
        Online.Main.Ask($"{{\"sit\":{{\"on\":{o.id},\"kind\":\"car\",\"place\":{at}}}}}");
        return true;
    }

    // what carries him is somebody else's and has just been moved (Online.cs): he goes with it in this same picture, not in the next one
    public void Goes_Along()
    {
        if (place > 0 && rides && Aboard) Inside();
        else if (behind && Held_ && Rides) Upon();
    }

    // the server's answer
    public void Given(Online.Place s, bool yes)
    {
        var o = wantsOf;
        wantsOf = null;
        if (!yes) return;
        bool cat_ = s.kind == "tiger";
        if (o == null || s.on != o.id || s.place != wantsPlace || cat_ != wantsCat || (cat_ ? !o.cat : !o.car) || !Free_) { Online.Main.Ask("{\"up\":1}"); return; }
        if (cat_) Climb(o.id, o.cat, o.g); else Sit(o.id, o.car, s.place);
    }
    public void Sit(int owner, Car c, int at)
    {
        hostId = owner; rides = c; place = at;
        Next(Trip.Walks);
    }

    // he has no seat any more
    void Off_()
    {
        if (place == 0) return;
        place = 0; rides = null;
        if (Online.Main) Online.Main.Ask("{\"up\":1}");
    }

    // his hand on the door of a car: on his own phone at once, and the owner's is told
    readonly Wire door = new Wire(8);
    void Pull_(float at) { ride.Hold(DoorIs, at); ride.mine[(int)DoorIs] = Time.time; }
    void Swing_(float to)
    {
        ride.Move(DoorIs, to);
        if (place == 0) return;
        ride.mine[(int)DoorIs] = Time.time;
        door.Clear(); door.Byte(2); door.Byte(Online.Door); door.Short(hostId); door.Byte((int)DoorIs); door.Byte(to > .5f ? 1 : 0);
        Online.Main.Event(door);
    }

    void Passenger(float dt)
    {
        // the one whose car it is has gone
        if (!rides || !rides.gameObject.activeSelf) { Spill(); return; }
        Wheel(0, 0, false, dt);
        AtWindow(dt);
        if (trip == Trip.Sits && hud.Pressed("triangle")) GetOut();
    }

    string WithHint(out Vector3 at)
    {
        at = Vector3.zero;
        var o = DoorNear(out int i);
        if (o == null) return null;
        var l = o.car.Of(DoorOf(i));
        at = l.t.TransformPoint(l.outer) + Vector3.up * .25f;
        return "Get in with " + o.name;
    }
}
