using UnityEngine;

// What a passenger does on his seat: the window by him goes down and up (circle), and a grenade goes out through it (the bomb button or the
// square). If the window is still up it goes down first. The hand goes out through the opening, and the grenade starts outside the car with its speed.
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
        Vector3 mid = ride.Opening(i), side = Vector3.right * (place % 2 == 1 ? 1 : -1);
        body.wear_.Flings(flung, mid - side * .2f + Vector3.up * .06f, mid + side * .1f + Vector3.up * .06f);
    }
    void Lose(int i)
    {
        Vector3 side = ride.frame.right * (place % 2 == 1 ? 1 : -1), mid = ride.Opening(i);
        mid.x = place % 2 == 1 ? 1.12f : -1.12f;
        Vector3 at = ride.frame.TransformPoint(mid), way = ((aimAt is Vector3 told ? told : cam.Pivot + cam.Look * Bombs.Far) - at).normalized;
        // never back through the car
        float off = Vector3.Dot(way, side);
        if (off < .15f) way = (way + side * (.15f - off)).normalized;
        bombs.Sling(at, way, ride.Going);
    }
}
