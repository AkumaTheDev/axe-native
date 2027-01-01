using UnityEngine;

// Somebody else's car and tiger. They are not worked out here: they stand and roll where his phone says, and only what follows from that
// (turning wheels, doors, lamps, sound, paws on the ground) is made on this one.
public partial class Car
{
    // belongs to somebody else: no Tick, never Car.Main
    [System.NonSerialized] public bool ghost;
    Vector3 going;
    // when a passenger on this phone last had his hand on a door: for a moment the owner's word about it is old
    public readonly float[] mine = new float[6];
    public void Ghost()
    {
        ghost = true;
        for (int i = 0; i < mine.Length; i++) mine[i] = -9;
        Setup();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.None;
        waits = false;
    }

    public void Tell(Told t)
    {
        t.on = transform.position; t.onTurn = transform.rotation; t.onSpeed = Going;
        t.steer = Steer / 40; t.revs = motor.Revs; t.gas = Gas; t.brake = Brake; t.wheels = 0; t.lights = sheet.kind << 4;
        for (int i = 0; i < 4; i++) if (Lowered(i)) t.lights |= 1 << i;
        t.open = 0;
        for (int i = 0; i < leaves.Length; i++) if (leaves[i].want > .5f) t.open |= 1 << i;
    }

    public void Follow(Told t, bool driven, float dt)
    {
        // as a moving solid thing: who stands before it is pushed, and bullets and bombs find it
        transform.SetPositionAndRotation(t.on, t.onTurn);
        Driven = driven;
        going = t.onSpeed;
        Vector3 own = Quaternion.Inverse(t.onTurn) * t.onSpeed;
        Speed = own.z;
        Steer = t.steer * 40; Gas = t.gas; Brake = t.brake;
        motor.Shown(driven, t.revs, own.z < -.3f);
        foreach (var w in tyres)
        {
            w.turn = w.steers ? Turned(Steer, w.left) : 0;
            w.angle = Mathf.Repeat(w.angle + own.z / Round * dt, 2 * Mathf.PI);
            // the wheel comes to where the road is, as far as its spring lets it
            Vector3 top = transform.TransformPoint(w.at) + transform.up * Up;
            float to = Physics.Raycast(top, -transform.up, out var h, Up + Down + Round, Road, QueryTriggerInteraction.Ignore) ? Up + Round - h.distance : -Down;
            w.squat += (Mathf.Clamp(to, -Down, Up) - w.squat) * Ik.Ease(.04f, dt);
        }
        for (int i = 0; i < leaves.Length; i++) { if (Time.time - mine[i] < .9f) continue; bool open = (t.open >> i & 1) != 0; if (open != leaves[i].want > .5f) Move((Part)i, open ? 1 : 0); }
        for (int i = 0; i < 4; i++) if (Time.time - mineDown[i] > .9f) Window(i, t.lights >> i & 1);
    }
}

public partial class Tiger
{
    [System.NonSerialized] public bool ghost, ridden;
    public void Ghost() { ghost = true; Setup(); }

    static readonly string[] acts = { null, "strike", "roar" };
    public int Act => act == null ? 0 : System.Array.IndexOf(acts, act.name);
    public void Tell(Told t)
    {
        t.on = At; t.onTurn = Quaternion.Euler(pitch, Yaw, roll); t.onSpeed = Going;
        t.phase = phase; t.idle = idleAt; t.bend = turning / 60; t.act = Act + (Airborne ? 8 : 0); t.actAt = act != null ? actAt : 0;
    }

    public void Follow(Told t, bool rider, float dt)
    {
        ridden = rider;
        Vector3 e = t.onTurn.eulerAngles;
        At = t.on; Yaw = e.y; pitch = Mathf.DeltaAngle(0, e.x); roll = Mathf.DeltaAngle(0, e.z);
        Airborne = t.act >= 8;
        Vector3 flat = new Vector3(t.onSpeed.x, 0, t.onSpeed.z);
        Speed = flat.magnitude < .05f ? 0 : flat.magnitude; Up = t.onSpeed.y;
        turning = t.bend * 60;
        string does = acts[Mathf.Clamp(t.act & 7, 0, 2)];
        if (does == null) { if (act != null && actAt > .8f) act = null; }
        else if (act == null || act.name != does) { act = moves.clips[does]; actAt = t.actAt; struck = true; }
        // his own count of steps; ours only carries it on between two messages
        phase = t.phase; idleAt = t.idle;
        transform.SetPositionAndRotation(At, Quaternion.Euler(0, Yaw, 0));
        frame.localRotation = Quaternion.Euler(pitch, 0, roll);
        frame.localPosition = Vector3.up * (squash - drop);
        Pose(dt);
    }
}
