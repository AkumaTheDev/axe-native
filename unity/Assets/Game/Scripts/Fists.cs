using UnityEngine;

// What his bare fists meet, by 00's rule (games/sandbox/room/fists.rs): the striking fist is followed from the elbow to the knuckles
// and on from where they were, and a punch lands once.
public static class Fists
{
    // the knuckles stand this far past the middle of the hand
    const float Reach = .07f;
    const int World = Feet.World | Loose.Mask;
    static int landed = -1, following = -1;
    static Vector3 was;

    // true when this punch lands now
    public static bool Land(Body body, Player player, float dt)
    {
        var m = body.moves;
        if (!m.FistLive || dt <= 0) { following = -1; return false; }
        int side = m.PunchSide;
        Vector3 at = body.arms.Hands.Palm(side), elbow = body.arms.Elbow(side), out_ = (at - elbow).normalized;
        bool on = following == m.Punches;
        Vector3 speed = on ? (at - was) / dt : out_ * 3;
        Vector3 from = on ? was : at;
        was = at;
        following = m.Punches;
        if (landed == m.Punches) return false;
        speed = Vector3.ClampMagnitude(speed, 4);
        if (speed.magnitude < 2) speed = out_ * 2;
        Vector3 tip = at + out_ * Reach;
        bool hit = Loose.Punch(elbow, tip, speed) | Glass.Strike(elbow, tip, .45f, speed);
        if (!hit && player && player.Cuts(elbow, (tip - elbow).normalized, Vector3.Distance(elbow, tip), .05f, 15, false)) hit = true;
        if (!hit && (Physics.Linecast(elbow, tip, out var h, World, QueryTriggerInteraction.Ignore) || Physics.Linecast(from, tip, out h, World, QueryTriggerInteraction.Ignore)))
        {
            hit = true;
            Person.Hit(h.collider, speed * .7f + Vector3.up * .5f);
            var b = h.rigidbody;
            if (b && !b.isKinematic) b.AddForceAtPosition(speed * Mathf.Min(b.mass, 2), h.point, ForceMode.Impulse);
            var tree = h.collider.GetComponentInParent<ChopTree>();
            if (tree) tree.Shiver(body.transform.position);
        }
        if (!hit) return false;
        landed = m.Punches;
        Sfx.Smack();
        if (player) player.cam.Shake(.012f);
        return true;
    }
}
