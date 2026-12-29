using System.Collections.Generic;
using UnityEngine;

// Both hands with their maps (Grip.cs): closes the fingers round a thing, and puts the wrist, elbow and forearm where the
// hand has to be.
public class Hands
{
    public class Hold { public Quaternion[] fingers = new Quaternion[15]; public Vector3 seat; public float[] gaps; }
    class Side
    {
        public Transform up, low, hand;
        public Transform[] fingers = new Transform[15];
        public Quaternion[] straight = new Quaternion[15];
        public Vector3 f, t, n;         // the hand's own directions, in its bone's space
        public float turn;              // which way round those directions go
        public Quaternion wrist;        // the hand as it sits on a straight forearm
        public HandMap map;
    }
    readonly Side[] sides = new Side[2];

    // rest: where a bone is in the T shape; skin: every skin point there, with the bone that moves it most
    public Hands(Transform model, System.Func<Transform, Matrix4x4> rest, List<KeyValuePair<Transform, Vector3>> skin)
    {
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? "L" : "R", l = s.ToLower();
            var d = sides[i] = new Side { up = Ik.Find(model, "upper_arm." + s), low = Ik.Find(model, "lower_arm." + s), hand = Ik.Find(model, i == 0 ? "hand.l" : "hand.R") };
            string[] parts = { "proximal", "intermediate", "distal" };
            var at = new Vector3[5][];
            Matrix4x4 h = rest(d.hand);
            Vector3 Pos(string b) => rest(Ik.Find(model, b)).GetColumn(3);
            Vector3 wrist = h.GetColumn(3);
            Vector3 f = (Pos("middle_proximal." + s) - wrist).normalized, t = Pos("index1_base." + l) - Pos("pinky1_base." + l);
            t = (t - f * Vector3.Dot(t, f)).normalized;
            Vector3 n = Vector3.Cross(f, t);
            // in the T shape the palms look down
            if (n.y > 0) n = -n;
            d.turn = Vector3.Dot(Vector3.Cross(f, t), n) > 0 ? 1 : -1;
            Vector3 In(Vector3 p) { p -= wrist; return new Vector3(Vector3.Dot(p, f), Vector3.Dot(p, t), Vector3.Dot(p, n)); }
            for (int k = 0; k < 15; k++)
            {
                var b = d.fingers[k] = Ik.Find(model, HandMap.Names[k / 3] + "_" + parts[k % 3] + "." + s);
                d.straight[k] = Quaternion.Inverse(rest(b.parent).rotation) * rest(b).rotation;
                if (k % 3 == 0) at[k / 3] = new Vector3[3];
                at[k / 3][k % 3] = In(rest(b).GetColumn(3));
            }
            var flesh = new List<KeyValuePair<int, Vector3>>();
            foreach (var p in skin)
            {
                if (p.Key != d.hand && !p.Key.IsChildOf(d.hand)) continue;
                int k = System.Array.IndexOf(d.fingers, p.Key);
                flesh.Add(new KeyValuePair<int, Vector3>(k < 0 ? 5 : k / 3, In(p.Value)));
            }
            d.map = new HandMap(at, flesh);
            Quaternion inv = Quaternion.Inverse(h.rotation);
            d.f = inv * f; d.t = inv * t; d.n = inv * n;
            d.wrist = Quaternion.Inverse(rest(d.low).rotation) * h.rotation;
        }
    }

    public HandMap Map(int side) => sides[side].map;
    public Transform Hand(int side) => sides[side].hand;
    // a place given in the hand's own directions, and back
    public Vector3 Point(int side, Vector3 p) { var d = sides[side]; return d.hand.position + d.hand.rotation * (d.f * p.x + d.t * p.y + d.n * p.z); }
    public Vector3 In(int side, Vector3 world)
    {
        var d = sides[side];
        Vector3 v = Quaternion.Inverse(d.hand.rotation) * (world - d.hand.position);
        return new Vector3(Vector3.Dot(v, d.f), Vector3.Dot(v, d.t), Vector3.Dot(v, d.n));
    }
    public Quaternion Turned(int side, Vector3 fingers, Vector3 thumb) => Quaternion.LookRotation(fingers, thumb) * Quaternion.Inverse(Quaternion.LookRotation(sides[side].f, sides[side].t));

    // works out once how this hand holds these bars
    public Hold Take(int side, HandMap.Bar[] bars, HandMap.Bar[] trigger = null)
    {
        var d = sides[side];
        var o = new Hold { seat = bars[0].mid };
        var turns = d.map.Hold(bars, trigger, out o.gaps);
        var keep = new Quaternion[15];
        for (int k = 0; k < 15; k++) { keep[k] = d.fingers[k].localRotation; d.fingers[k].localRotation = d.straight[k]; }
        for (int k = 0; k < 15; k++)
        {
            Vector3 a = turns[k].axis;
            Ik.Turn(d.fingers[k], d.hand.rotation * (d.f * a.x + d.t * a.y + d.n * a.z), turns[k].degrees * d.turn);
        }
        for (int k = 0; k < 15; k++) { o.fingers[k] = d.fingers[k].localRotation; d.fingers[k].localRotation = keep[k]; }
        return o;
    }

    public void Close(int side, Hold h, float w)
    {
        if (w <= 0) return;
        for (int k = 0; k < 15; k++) { var b = sides[side].fingers[k]; b.localRotation = w >= 1 ? h.fingers[k] : Quaternion.Slerp(b.localRotation, h.fingers[k], w); }
    }
    public static Hold Mix(Hold a, Hold b, float k)
    {
        if (k <= 0) return a;
        var o = new Hold { seat = Vector3.Lerp(a.seat, b.seat, k) };
        for (int i = 0; i < 15; i++) o.fingers[i] = Quaternion.Slerp(a.fingers[i], b.fingers[i], k);
        return o;
    }

    // the thing's middle at 'mid': the hand comes to where its palm takes it
    public void Grab(int side, Vector3 mid, Vector3 fingers, Vector3 thumb, Hold h, Vector3 elbow, float w)
    {
        var d = sides[side];
        Quaternion rot = Turned(side, fingers, thumb);
        Reach(side, mid - rot * (d.f * h.seat.x + d.t * h.seat.y + d.n * h.seat.z), rot, elbow, w);
    }

    // wrist to a place and a turn; the forearm takes over half of the twist, as the two bones in a real one do
    public void Reach(int side, Vector3 wrist, Quaternion rot, Vector3 elbow, float w)
    {
        var d = sides[side];
        Quaternion was = d.hand.rotation;
        Ik.TwoBone(d.up, d.low, d.hand, wrist, elbow, w);
        rot = Quaternion.Slerp(was, rot, w);
        Vector3 along = (d.hand.position - d.low.position).normalized;
        // a wrist bends no further than this; past it the thing it holds gives a little
        Vector3 points = rot * d.f;
        float bent = Vector3.Angle(along, points);
        if (bent > 58) rot = Quaternion.AngleAxis(bent - 58, Vector3.Cross(points, along)) * rot;
        Quaternion off = rot * Quaternion.Inverse(d.low.rotation * d.wrist);
        float twist = 2 * Mathf.Atan2(off.x * along.x + off.y * along.y + off.z * along.z, off.w) * Mathf.Rad2Deg;
        twist = Mathf.Clamp(Mathf.DeltaAngle(0, twist), -150, 150);
        Ik.Turn(d.low, along, twist * .55f * w);
        d.hand.rotation = rot;
    }

    // the skin of his palm, just behind the knuckles
    public Vector3 Palm(int side) => Point(side, sides[side].map.Seat(0));
    // the hand moved straight on by this much, turned as it is, the elbow out where it was
    public void Nudge(int side, Vector3 by)
    {
        var d = sides[side];
        Reach(side, d.hand.position + by, d.hand.rotation, (d.low.position - (d.up.position + d.hand.position) / 2).normalized, 1);
    }

    // how far the wrist is bent off the forearm's line, for checks
    public float Bend(int side) { var d = sides[side]; return Vector3.Angle(d.hand.position - d.low.position, d.hand.rotation * d.f); }
    public float ArmLength(int side) { var d = sides[side]; return Vector3.Distance(d.up.position, d.low.position) + Vector3.Distance(d.low.position, d.hand.position); }
    public Vector3 Elbow(int side) => sides[side].low.position;
    public Transform Shoulder(int side) => sides[side].up;
}
