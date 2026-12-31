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

    // the hand laid flat: every finger straight on
    public void Flat(int side) { for (int k = 0; k < 15; k++) sides[side].fingers[k].localRotation = sides[side].straight[k]; }

    // how far each of the four parts of a hand is closed (0 straight, 1 a fist): first, middle, the two small ones, the thumb
    public static int PartOf(int finger) => finger < 3 ? 0 : finger < 6 ? 1 : finger < 12 ? 2 : 3;
    public Transform Finger(int side, int k) => sides[side].fingers[k];
    public Quaternion Straight(int side, int k) => sides[side].straight[k];
    public void Closed(int side, Hold fist, float[] into, int from)
    {
        for (int p = 0; p < 4; p++) into[from + p] = 0;
        for (int k = 0; k < 15; k++)
        {
            Quaternion s = sides[side].straight[k];
            into[from + PartOf(k)] += Mathf.Clamp01(Quaternion.Angle(s, sides[side].fingers[k].localRotation) / Mathf.Max(1, Quaternion.Angle(s, fist.fingers[k]))) / (PartOf(k) == 2 ? 6 : 3);
        }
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

    // a steering wheel's rim: at 'mid', out from its middle, 'ahead' through it, 'along' it upwards. off: how far the palm is from it
    readonly Hold[] onRim = new Hold[2];
    public void Rim(int side, Vector3 mid, Vector3 out_, Vector3 ahead, Vector3 along, float w, out float off)
    {
        const float Thick = .017f;
        var h = onRim[side] ??= Take(side, new[] { HandMap.Bar.Of(sides[side].map.Seat(Thick), Vector3.up, Vector3.right, Thick, Thick, Thick, .2f, .2f) });
        // the palm lies on it from outside and a little from his side of it
        Grab(side, mid, (ahead * .8f - out_ * .45f).normalized, along, h, (out_ * .55f + Vector3.down * .8f - ahead * .1f).normalized, w);
        // where the wrist would not bend far enough the palm has come off it: the arm brings it back
        for (int i = 0; i < 4 && w > .99f; i++)
        {
            Vector3 left = mid - Point(side, h.seat);
            if (left.sqrMagnitude < 4e-6f) break;
            Nudge(side, left);
        }
        Close(side, h, w);
        off = Vector3.Distance(Point(side, h.seat), mid);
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
    // the four fingers rolled right in and the thumb laid over them (00's look/hand.rs "fist")
    public Hold Fist(int side)
    {
        var d = sides[side];
        var o = Take(side, new[] { HandMap.Bar.Of(d.map.Seat(.017f), Vector3.up, Vector3.right, .017f, .017f, .017f, .2f, .2f) });
        float[] curl = { 84, 96, 62 };
        var keep = new Quaternion[15];
        for (int k = 12; k < 15; k++) { keep[k] = d.fingers[k].localRotation; d.fingers[k].localRotation = d.straight[k]; }
        for (int k = 0; k < 12; k++) { keep[k] = d.fingers[k].localRotation; d.fingers[k].localRotation = d.straight[k]; }
        for (int k = 0; k < 12; k++) Ik.Turn(d.fingers[k], d.hand.rotation * d.t, -curl[k % 3] * d.turn);
        // the thumb's end comes to lie on the middle finger, outside the rolled fingers; each of its joints bends as far as one can
        Transform[] b = d.fingers;
        Vector3 off = (b[1].position - b[0].position).normalized, to = (b[4].position + b[5].position) / 2 + off * .022f;
        float[] most = { 55, 60, 75 };
        Vector3 tip = Quaternion.Inverse(b[14].rotation) * (b[14].position - b[13].position) * .8f;
        for (int n = 0; n < 24; n++)
            for (int k = 14; k > 11; k--)
            {
                Vector3 end = b[14].position + b[14].rotation * tip;
                b[k].rotation = Quaternion.FromToRotation(end - b[k].position, to - b[k].position) * b[k].rotation;
                b[k].localRotation = Quaternion.RotateTowards(d.straight[k], b[k].localRotation, most[k - 12]);
            }
        Debug.Log($"AXE fist {side}: the thumb's last joint is {Vector3.Distance(b[14].position, to) * 1000:0} mm from the finger it lies on");
        for (int k = 0; k < 15; k++) { o.fingers[k] = b[k].localRotation; b[k].localRotation = keep[k]; }
        return o;
    }
    // how far the arm is stretched, 1: straight
    public float Stretch(int side) => Vector3.Distance(sides[side].up.position, sides[side].hand.position) / ArmLength(side);
    // the wrist locked in line with the forearm
    public void Lock(int side, float w)
    {
        var d = sides[side];
        Quaternion by = Quaternion.FromToRotation(d.hand.rotation * d.f, d.hand.position - d.low.position);
        d.hand.rotation = Quaternion.Slerp(Quaternion.identity, by, w) * d.hand.rotation;
    }
    // for checks: how far the finger tips are from the palm's own plane, along the fingers' way (a fist: none stands out)
    public float Open(int side)
    {
        var d = sides[side];
        float worst = 0;
        for (int k = 2; k < 12; k += 3) worst = Mathf.Max(worst, In(side, d.fingers[k].position).x - In(side, d.fingers[k - 2].position).x);
        return worst;
    }
    public Vector3 Elbow(int side) => sides[side].low.position;
    public Transform Shoulder(int side) => sides[side].up;
}
