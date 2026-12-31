using System.Collections.Generic;
using UnityEngine;

// Where the camera may be: never in anybody's body, in the car, in a wall or under the ground. Pressed in from behind it rises over him and
// what he rides and looks down; where there is no room at all, whoever it is too close to is not drawn rather than seen from the inside.
public partial class FollowCam
{
    // from the lens to the corners of what it cuts off in front, and a little more
    const float Room = .13f, Touches = .105f, Ball = .14f;
    const float Highest = 84, Rise = 4;
    readonly List<Shell.Cube> cubes = new List<Shell.Cube>();
    readonly List<Shell> mine = new List<Shell>(), others = new List<Shell>(), hidden = new List<Shell>();
    float lift;
    // for the checks: how far it had to rise, and who is not drawn
    public float Lift => lift;
    public int Hides => hidden.Count;
    Player player;

    // his own body and what carries him are always near it; everybody else is like a wall
    void Bodies(Vector3 pivot)
    {
        if (!player) player = body.GetComponent<Player>();
        mine.Clear(); others.Clear(); cubes.Clear();
        mine.Add(Shell.Of(body, body.model, body.axe));
        if (body.mount) mine.Add(Shell.Of(body.mount, body.mount.transform));
        if (body.car) mine.Add(Shell.Of(body.car, body.car.frame));
        var t = player.tiger;
        if (t && t != body.mount && t.isActiveAndEnabled && (t.At - pivot).sqrMagnitude < 100) others.Add(Shell.Of(t, t.transform));
        var c = player.car;
        if (c && c != body.car && c.isActiveAndEnabled && (c.At - pivot).sqrMagnitude < 144) others.Add(Shell.Of(c, c.frame));
        foreach (var p in Person.all) if (p && p.Ready && p.isActiveAndEnabled && p.skin.enabled && (p.Middle - pivot).sqrMagnitude < 36) others.Add(Shell.Of(p, p.model));
        foreach (var s in mine) s.Add(cubes, Room);
        foreach (var s in others) s.Add(cubes, Room);
    }

    // how far it is free that way: the ground, buildings, trunks, and small things that lie about
    float Free(Vector3 from, Vector3 way, float far)
    {
        int solid = body.car ? Solid : Feet.World;
        float d = far;
        if (Physics.SphereCast(from, Ball, way, out var h, far, solid, QueryTriggerInteraction.Ignore)) d = h.distance;
        // the ball does not see what it already touches at the start
        if (Physics.Raycast(from, way, out h, far + Ball, solid, QueryTriggerInteraction.Ignore)) d = Mathf.Min(d, h.distance - Ball);
        if (Physics.SphereCast(from, .1f, way, out h, d, Loose.Mask, QueryTriggerInteraction.Ignore) && h.rigidbody && h.rigidbody.isKinematic) d = h.distance;
        return Mathf.Max(0, d);
    }

    // where on this line it can be, at most `far` away; false when it would be too near or in somebody
    bool Fits(Vector3 pivot, Vector3 way, float far, float least, out float at, out float from)
    {
        float free = Free(pivot, way, far);
        from = least;
        // out of himself and what he sits on
        for (bool more = true; more;)
        {
            more = false;
            foreach (var c in cubes)
                if (mine.Contains(c.of) && Shell.Cut(c, pivot, way, out float a, out float b) && a < from - 1e-4f && b > from + 1e-4f) { from = b; more = true; }
        }
        // somebody else stands in between
        foreach (var c in cubes) if (c.thick && others.Contains(c.of) && Shell.Cut(c, pivot, way, out float a, out _)) free = Mathf.Min(free, Mathf.Max(0, a));
        at = free;
        return free >= from && Out(pivot, way, from, free, ref at);
    }
    // not in a tail or a hand that is just there either: before it, or else behind it
    bool Out(Vector3 pivot, Vector3 way, float from, float to, ref float at)
    {
        for (int n = 0; n < 6; n++)
        {
            bool good = true;
            foreach (var c in cubes)
            {
                if (!Shell.Cut(c, pivot, way, out float a, out float b) || a >= at - 1e-4f || b <= at + 1e-4f) continue;
                good = false;
                if (a >= from) at = a; else if (b <= to) at = b; else return false;
            }
            if (good) return true;
        }
        return false;
    }

    Vector3 Way(float up) => -(Quaternion.Euler(Pitch + up, Yaw, 0) * Vector3.forward);

    void Settle(Vector3 pivot, float far, float dt, bool now)
    {
        Bodies(pivot);
        bool aims = side > .5f;
        float least = aims ? .3f : Mathf.Lerp(.8f, Mathf.Lerp(1.5f, 2.4f, drives), ride), at = 0, from = 0;
        float want = 0;
        bool good = Fits(pivot, Way(0), far, least, out at, out from);
        if (!good && !aims)
            for (float up = Rise; Pitch + up <= Highest && !good; up += Rise)
            {
                if (!Fits(pivot, Way(up), far, least, out at, out from)) continue;
                good = true;
                // just as high as it has to be, so that it glides up rather than climbs in steps
                float low = up - Rise, high = up;
                for (int i = 0; i < 4; i++) { float mid = (low + high) / 2; if (Fits(pivot, Way(mid), far, least, out _, out _)) high = mid; else low = mid; }
                want = high;
            }
        // it goes there softly, but only as long as there is room on the way
        float soft = now ? want : Mathf.Lerp(lift, want, Ik.Ease(want > lift ? .05f : .28f, dt));
        if (good && soft != want && Pitch + soft <= Highest && Fits(pivot, Way(soft), far, least, out at, out from)) lift = soft;
        else { lift = want; Fits(pivot, Way(want), far, least, out at, out from); }
        Vector3 way = Way(lift);
        if (good)
        {
            near = now || at < near ? at : Mathf.Lerp(near, at, Ik.Ease(.2f, dt));
            near = Mathf.Max(near, from);
            float d = near;
            if (Out(pivot, way, from, at, ref d)) near = d; else near = at;
        }
        else near = Mathf.Max(.02f, Free(pivot, way, far));
        shake = Mathf.MoveTowards(shake, 0, dt * .25f);
        transform.position = pivot + way * near + Random.insideUnitSphere * Mathf.Min(shake, near * .1f);
        transform.rotation = Quaternion.LookRotation(-way);
        Unseen(good);
    }

    // too close to somebody after all: he is not drawn
    readonly List<Shell> close = new List<Shell>();
    void Unseen(bool good)
    {
        close.Clear();
        if (!good)
            foreach (var c in cubes)
            {
                if (close.Contains(c.of)) continue;
                // (the boxes have more room round them than the lens needs)
                Vector3 p = c.to.MultiplyPoint3x4(transform.position);
                Vector3 metre = new Vector3(((Vector3)c.to.GetRow(0)).magnitude, ((Vector3)c.to.GetRow(1)).magnitude, ((Vector3)c.to.GetRow(2)).magnitude) * (Room - Touches);
                if (Mathf.Abs(p.x) < c.half.x - metre.x && Mathf.Abs(p.y) < c.half.y - metre.y && Mathf.Abs(p.z) < c.half.z - metre.z) close.Add(c.of);
            }
        // whoever carries him and he himself go together
        bool own = false;
        foreach (var s in mine) own |= close.Contains(s);
        if (own) foreach (var s in mine) if (!close.Contains(s)) close.Add(s);
        for (int i = hidden.Count - 1; i >= 0; i--) if (!close.Contains(hidden[i])) { hidden[i].Hide(false); hidden.RemoveAt(i); }
        foreach (var s in close) if (!hidden.Contains(s)) { s.Hide(true); hidden.Add(s); }
    }
}
