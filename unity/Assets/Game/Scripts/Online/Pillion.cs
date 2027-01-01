using UnityEngine;

// The second seat on a tiger: behind somebody who sits on his, holding on to him. Everything of getting on and off is Riding.cs; the tiger itself is
// only steered by the one whose it is. When he gets off, so does the one behind.
public partial class Player
{
    bool behind;
    Tiger rear;
    Guest before;
    Tiger cat => behind ? rear : tiger;
    bool Held_ => rear && rear.gameObject.activeSelf && before && before.Shown;
    public bool Behind => behind;

    Online.Other CatNear()
    {
        if (!Online.Main || !Free_) return null;
        Online.Other best = null;
        float near = 2.1f;
        foreach (var o in Online.Main.others.Values)
        {
            if (!o.cat || !o.cat.gameObject.activeSelf || o.seat != null || !o.Rides || (o.Now.has & Told.Has.Tiger) == 0 || o.cat.Speed > .6f || o.cat.Airborne) continue;
            Vector3 to = o.cat.At - Quaternion.Euler(0, o.cat.Yaw, 0) * Vector3.forward * (Tiger.Second - .12f) - body.moves.At;
            if (Mathf.Abs(to.y) > 1.2f) continue;
            to.y = 0;
            if (to.magnitude > near || Online.Main.Taken(o.id, "tiger", 1)) continue;
            near = to.magnitude; best = o;
        }
        return best;
    }

    bool GetOnWith()
    {
        var o = CatNear();
        if (o == null) return false;
        if (wantsOf != null && Time.time - wantsSince < 1.5f) return true;
        wantsOf = o; wantsPlace = 1; wantsCat = true; wantsSince = Time.time;
        Online.Main.Ask($"{{\"sit\":{{\"on\":{o.id},\"kind\":\"tiger\",\"place\":1}}}}");
        return true;
    }

    public void Climb(int owner, Tiger t, Guest front)
    {
        hostId = owner; rear = t; before = front; behind = true;
        side = Vector3.Dot(body.moves.At - t.At, t.transform.right) < 0 ? -1 : 1;
        if (!Free(side)) side = -side;
        if (!Free(side)) { OffBehind(); return; }
        seat = Seat.Goes;
        went = 0;
    }

    void OffBehind()
    {
        if (!behind) return;
        behind = false; rear = null; before = null;
        if (Online.Main) Online.Main.Ask("{\"up\":1}");
    }

    // the tiger has gone with the one whose it was: he stands where he sat
    void Lost()
    {
        if (Rides) { body.moves.Place(transform.position + Vector3.up * .2f, transform.eulerAngles.y); body.flight.Read(body.moves); }
        Unseat();
    }

    void RidingBehind(float dt)
    {
        Steer(Vector2.zero, 0, false, dt);
        if (seat == Seat.Sits && (hud.Pressed("triangle") || (before.now.has & Told.Has.Rides) == 0)) GetOff();
    }

    string BehindHint(out Vector3 at)
    {
        at = Vector3.zero;
        var o = CatNear();
        if (o == null) return null;
        at = o.cat.Over + Vector3.up * .5f;
        return "Ride with " + o.name;
    }
}
