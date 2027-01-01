using UnityEngine;

// What a passenger does on his seat: the window by him goes down and up (circle), and a grenade goes out through it (the bomb button or the
// square). If the window is still up it goes down first. It leaves his hand, goes through the opening, and has the car's speed besides its own.
public partial class Player
{
    float flung = -1;
    bool slings;
    public const float Lets = .42f;
    const float Flung = .9f;
    public bool Flings => flung >= 0 && flung < Lets && trip == Trip.Sits;

    public void Pane(float to)
    {
        int i = (int)DoorIs;
        if (place == 0 || trip != Trip.Sits || flung >= 0) return;
        ride.Window(i, to);
        ride.mineDown[i] = Time.time;
        door.Clear(); door.Byte(2); door.Byte(Online.Window); door.Short(hostId); door.Byte(i); door.Byte(to > .5f ? 1 : 0);
        Online.Main.Event(door);
    }
    public void Sling() { if (trip == Trip.Sits && place > 0 && flung < 0 && bombs.Ready) slings = true; }

    void AtWindow(float dt)
    {
        if (place == 0) return;
        if (trip == Trip.Sits)
        {
            if (hud.Pressed("circle")) { slings = false; Pane(ride.Lowered((int)DoorIs) ? 0 : 1); }
            if (hud.Pressed("bomb") || hud.Pressed("square")) Sling();
        }
        Fling(dt);
    }
    public void Fling(float dt)
    {
        int i = (int)DoorIs;
        if (trip != Trip.Sits) { flung = -1; slings = false; }
        if (slings && flung < 0)
        {
            if (!ride.Lowered(i)) Pane(1);
            if (ride.Down_(i) > .95f) { flung = 0; slings = false; }
        }
        else if (flung >= 0)
        {
            float was = flung;
            flung += dt;
            if (was < Lets && flung >= Lets) Lose(i);
            if (flung > Flung) flung = -1;
        }
        body.wear_.Flings(flung, ride.Opening(i));
    }
    void Lose(int i)
    {
        float s = place % 2 == 1 ? 1 : -1;
        Vector3 at = body.arms.Hands.Palm(place % 2), to = (aimAt is Vector3 told ? told : cam.Pivot + cam.Look * Bombs.Far) - at;
        // in the car's own directions: so far to the side and so little down that it goes through the opening and not through the door
        Vector3 way = (Quaternion.Inverse(ride.frame.rotation) * to).normalized;
        way.y = Mathf.Max(way.y, -.12f);
        Vector3 hand = ride.frame.InverseTransformPoint(at);
        const float Least = .55f;
        float off = way.x * s;
        if (off < Least) { Vector3 rest = new Vector3(0, way.y, way.z); way = new Vector3(s * Least, 0, 0) + rest.normalized * Mathf.Min(rest.magnitude, Mathf.Sqrt(1 - Least * Least)); }
        way = way.normalized;
        // where it passes the side of the car it is over the sill
        way.y = Mathf.Max(way.y, (.66f - hand.y) / Mathf.Max(.05f, .8f - Mathf.Abs(hand.x)) * Mathf.Abs(way.x) - .12f);
        bombs.Sling(at, way.normalized, ride, hostId);
    }
}
