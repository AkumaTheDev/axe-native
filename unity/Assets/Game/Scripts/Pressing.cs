using UnityEngine;

// He pushes the button of the traffic lights: steps up to the box, puts a finger on it, and takes his hand away again.
public partial class Player
{
    Tarmac.Button goes;
    float goesFor, pushes;
    // where he stands for it: the button is a quarter of a metre over his shoulder and his arm is 42 cm long, so close to it, and a little to
    // its right, so that his cap is not in the box
    const float Off_Box = .26f, Beside_Box = .22f;
    public bool Pushing => goes != null;

    Tarmac.Button Pushable()
    {
        if (goes != null || !Tarmac.Main || Rides || trip != Trip.None || seat != Seat.None || Laden || body.Down || body.moves.Holds || body.flight.Airborne || hud && hud.Menu) return null;
        var b = Tarmac.Main.Before_(body.moves.At, 1.5f);
        return b != null && b.of.Takes(Tarmac.Clock) ? b : null;
    }
    public bool PushButton()
    {
        goes = Pushable();
        goesFor = pushes = 0;
        return goes != null;
    }
    public string PushHint(out Vector3 at)
    {
        at = Vector3.zero;
        var b = Pushable();
        if (b == null) return null;
        at = b.at + Vector3.up * .3f;
        return "Push the button";
    }

    // on his way to it and with his finger on it; the stick calls him off
    public void Pushes(Moves m, Vector2 stick, float dt)
    {
        if (goes == null) return;
        if (!goes.post || body.Down || m.Holds || body.flight.Airborne || stick.magnitude > .35f && pushes < .3f) { Leaves(); return; }
        Vector3 ahead = -goes.looks, right = Vector3.Cross(Vector3.up, ahead), to = goes.at + goes.looks * Off_Box + right * Beside_Box - m.At;
        to.y = 0;
        float yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
        m.Tell(Vector3.ClampMagnitude(to * 6, 2.4f), yaw);
        goesFor += dt;
        if (pushes <= 0)
        {
            if (goesFor > 2.2f && to.magnitude > .3f) { Leaves(); return; }
            if ((to.magnitude > .06f || Mathf.Abs(Mathf.DeltaAngle(m.Yaw, yaw)) > 14) && goesFor < 2.2f) return;
        }
        float was = pushes;
        pushes += dt;
        // his finger goes up to it, in by a few millimetres, and back
        body.finger = pushes < .62f ? goes.at + goes.looks * (pushes > .34f && pushes < .5f ? -.002f : .012f) : (Vector3?)null;
        if (was < .36f && pushes >= .36f) { Sfx.Click(goes.at); Tarmac.Main.Push(goes.of, Tarmac.Clock); }
        if (pushes > .85f) Leaves();
    }
    void Leaves() { goes = null; body.finger = null; }
}
