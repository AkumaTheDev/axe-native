using System;
using UnityEngine;

// One moment of a player as his own phone saw it: where he is, how every part of him stands, what he holds, and the car or tiger he steers.
// The others draw exactly this and work nothing out again, so what they see is what he sees.
public class Told
{
    // the bones that make his pose, the hips first (hero's own names); the fingers go as how far each of the four parts of a hand is closed
    public static readonly string[] Bones = { "hips", "spine", "chest", "upper_chest", "neck", "head", "upper_leg.L", "lower_leg.L", "foot.L", "toes.L", "upper_leg.R", "lower_leg.R", "foot.R", "toes.R",
        "upper_arm.L", "lower_arm.L", "hand.l", "upper_arm.R", "lower_arm.R", "hand.R" };
    public const int Parts = 4;
    [Flags] public enum Has { Car = 1, Tiger = 2, Jet = 4, Down = 8, Rides = 16, Fires = 32, Reload = 64 }

    public uint at;                 // his own clock, ms
    public Vector3 place, speed;    // his feet, and how fast he goes
    public float yaw;
    public Has has;
    public int item, health;
    public Vector3 hips;            // from his feet; from what carries him when he rides with somebody
    public readonly Quaternion[] turn = new Quaternion[20];
    public readonly float[] fingers = new float[2 * Parts];
    public Quaternion held = Quaternion.identity;   // the gun or axe in his right hand, and where it lies there
    public Vector3 heldAt;
    // the car or tiger that is his: only its owner says where it is
    public Vector3 on, onSpeed;
    public Quaternion onTurn = Quaternion.identity;
    public float steer, revs, gas, brake, wheels;   // the car
    public int open, lights;                        // doors that stand open, windows that are down
    public float phase, bend, idle, actAt;          // the tiger
    public int act;

    public void Write(Wire w)
    {
        w.Byte(1); w.Int((int)at); w.Place(place);
        w.Short((int)has); w.Byte(item); w.Byte(Mathf.Clamp(health, 0, 100));
        w.Part(Mathf.DeltaAngle(0, yaw), 180);
        for (int i = 0; i < 3; i++) w.Part(speed[i], 120);
        w.Near(hips);
        foreach (var q in turn) w.Turn(q);
        foreach (var f in fingers) w.Share(f);
        if (item != 0) { w.Near(heldAt); w.Turn(held); }
        if ((has & (Has.Car | Has.Tiger)) == 0) return;
        w.Place(on); w.Turn(onTurn);
        for (int i = 0; i < 3; i++) w.Part(onSpeed[i], 120);
        if ((has & Has.Car) != 0) { w.Part(steer, 1); w.Short((int)Mathf.Clamp(revs, 0, 32000)); w.Share(gas); w.Share(brake); w.Part(Mathf.Repeat(wheels, 360) - 180, 180); w.Byte(open); w.Byte(lights); }
        else { w.Share(Mathf.Repeat(phase, 1)); w.Part(bend, 4); w.Share(idle); w.Byte(act); w.Part(actAt, 20); }
    }

    // from: what the server passes on, without the first byte. False when it is not whole: then nothing of it is used
    public bool Read(Wire w)
    {
        at = (uint)w.Int(); place = w.Place();
        has = (Has)w.UShort(); item = w.Byte(); health = w.Byte();
        yaw = w.Part(180);
        for (int i = 0; i < 3; i++) speed[i] = w.Part(120);
        hips = w.Near();
        for (int i = 0; i < turn.Length; i++) turn[i] = w.Turn();
        for (int i = 0; i < fingers.Length; i++) fingers[i] = w.Share();
        if (item != 0) { heldAt = w.Near(); held = w.Turn(); }
        if ((has & (Has.Car | Has.Tiger)) == 0) return !w.Broken;
        on = w.Place(); onTurn = w.Turn();
        for (int i = 0; i < 3; i++) onSpeed[i] = w.Part(120);
        if ((has & Has.Car) != 0) { steer = w.Part(1); revs = w.UShort(); gas = w.Share(); brake = w.Share(); wheels = w.Part(180) + 180; open = w.Byte(); lights = w.Byte(); }
        else { phase = w.Share(); bend = w.Part(4); idle = w.Share(); act = w.Byte(); actAt = w.Part(20); }
        return !w.Broken;
    }

    // the moment a share t of the way from a to b, over the seconds between them: places along a curve that keeps their speeds
    public void Between(Told a, Told b, float t, float over)
    {
        at = b.at; has = t < .5f ? a.has : b.has; item = t < .5f ? a.item : b.item; health = b.health;
        place = Curve(a.place, a.speed, b.place, b.speed, t, over);
        speed = Vector3.Lerp(a.speed, b.speed, t);
        yaw = Mathf.LerpAngle(a.yaw, b.yaw, t);
        // what the hips are measured from changes when he gets on or off: no blending across that
        hips = ((a.has ^ b.has) & Has.Rides) != 0 ? (t < .5f ? a.hips : b.hips) : Vector3.Lerp(a.hips, b.hips, t);
        for (int i = 0; i < turn.Length; i++) turn[i] = Quaternion.Slerp(a.turn[i], b.turn[i], t);
        for (int i = 0; i < fingers.Length; i++) fingers[i] = Mathf.Lerp(a.fingers[i], b.fingers[i], t);
        bool same = a.item == b.item;
        var h = t < .5f ? a : b;
        heldAt = same ? Vector3.Lerp(a.heldAt, b.heldAt, t) : h.heldAt; held = same ? Quaternion.Slerp(a.held, b.held, t) : h.held;
        const Has his = Has.Car | Has.Tiger;
        bool both = (a.has & his) == (b.has & his) && (a.on - b.on).sqrMagnitude < Playback.Jump * Playback.Jump;
        on = both ? Curve(a.on, a.onSpeed, b.on, b.onSpeed, t, over) : h.on;
        onTurn = both ? Quaternion.Slerp(a.onTurn, b.onTurn, t) : h.onTurn;
        onSpeed = both ? Vector3.Lerp(a.onSpeed, b.onSpeed, t) : h.onSpeed;
        steer = Mathf.Lerp(a.steer, b.steer, t); revs = Mathf.Lerp(a.revs, b.revs, t); gas = Mathf.Lerp(a.gas, b.gas, t); brake = Mathf.Lerp(a.brake, b.brake, t);
        // wheels go round many times between two moments: their own speed turns them (Guest), this only says how they stood
        wheels = h.wheels; open = h.open; lights = h.lights;
        phase = Mathf.Repeat(a.phase + Mathf.DeltaAngle(a.phase * 360, b.phase * 360) / 360 * t, 1);
        bend = Mathf.Lerp(a.bend, b.bend, t); idle = Mathf.Lerp(a.idle, b.idle, t);
        act = h.act; actAt = a.act == b.act && b.actAt >= a.actAt ? Mathf.Lerp(a.actAt, b.actAt, t) : h.actAt;
    }

    // nothing newer has come: a little further the way he was going
    public void Onward(Told a, float seconds)
    {
        Between(a, a, 0, 1);
        place += a.speed * seconds; on += a.onSpeed * seconds;
    }

    static Vector3 Curve(Vector3 p, Vector3 v, Vector3 q, Vector3 u, float t, float over)
    {
        float s = t * t, c = s * t;
        return p * (2 * c - 3 * s + 1) + v * ((c - 2 * s + t) * over) + q * (3 * s - 2 * c) + u * ((c - s) * over);
    }
}
