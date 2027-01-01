using UnityEngine;

// Reads how the player on this phone stands, after everything has moved him, for the others (Told.cs).
public static class Teller
{
    static Transform[] bones;
    static Body of;

    public static void Take(Body b, Player p, Told t)
    {
        if (of != b) { of = b; bones = System.Array.ConvertAll(Told.Bones, n => Ik.Find(b.model, n)); }
        Transform root = b.transform;
        t.place = root.position; t.yaw = root.eulerAngles.y;
        var c = b.Carrier;
        t.speed = b.Down ? b.doll.parts["pelvis"].body.linearVelocity : c ? b.CarryGoing : b.flight.across + Vector3.up * b.flight.up;
        t.has = (c ? Told.Has.Rides : 0) | (b.Down ? Told.Has.Down : 0) | (!b.Down && b.flight.thrust ? Told.Has.Jet : 0);
        // (behind somebody: from the hide under him)
        Vector3 from = c ? b.mount && b.front ? b.mount.Touch("seat2", out _) : c.transform.position : t.place;
        Quaternion turn = c ? c.transform.rotation : Quaternion.Euler(0, t.yaw, 0), un = Quaternion.Inverse(turn);
        t.hips = un * (bones[0].position - from);
        t.turn[0] = un * bones[0].rotation;
        for (int i = 1; i < bones.Length; i++) t.turn[i] = bones[i].localRotation;
        for (int s = 0; s < 2; s++) b.arms.Hands.Closed(s, b.arms.Fisted(s), t.fingers, s * Told.Parts);

        Transform held = null;
        t.item = 0;
        if (b.car) { }
        else if (b.armed) { t.item = 2 + b.which; held = b.gun; }
        else if (b.spark) { if (!b.boom.Away) { t.item = 5; held = b.boom.held; } }
        else if (!b.bare && p.axe.enabled) { t.item = 1; held = b.axe; }
        if (held)
        {
            Transform hand = bones[bones.Length - 1];
            Quaternion q = Quaternion.Inverse(hand.rotation);
            t.heldAt = q * (held.position - hand.position); t.held = q * held.rotation;
        }
    }
}
