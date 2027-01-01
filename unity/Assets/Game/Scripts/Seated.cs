using System.Collections.Generic;
using UnityEngine;

// How he gets into the car and sits in it. The way in was searched for on the car's and his own real shapes until nothing of him went through
// anything of it at any moment (source/car/enter.py); here it is played, his hands reach for what is there, and the wheel turns under them.
public partial class Wear
{
    // the seat goes this much lower for him, in the car's own metres (x right, y up, z ahead)
    readonly Dictionary<Transform, Quaternion> bind = new Dictionary<Transform, Quaternion>();
    void Binds(System.Func<Transform, Matrix4x4> rest) { foreach (var t in new[] { thigh[0], thigh[1], shin[0], shin[1], foot[0], foot[1], toe[0], toe[1] }) bind[t] = rest(t).rotation; }

    static float[] key;
    // the pose at a moment of the way in, 0 beside the car .. 1 seated
    // place: 0 at the wheel, 1 beside it, 2 and 3 on the back seat; the right ones are the left ones in a mirror
    static float[] Key(float on, int place = 0)
    {
        key ??= new float[Seated.Wide];
        var p = place < 2 ? Seated.Path : Seated.Back;
        int n = p.Length / Seated.Wide;
        float t = Mathf.Clamp01(on) * (n - 1);
        int i = Mathf.Min((int)t, n - 2);
        float u = t - i;
        for (int k = 0; k < Seated.Wide; k++)
        {
            float P(int j) => p[Mathf.Clamp(j, 0, n - 1) * Seated.Wide + k];
            float a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2);
            key[k] = b + .5f * u * (c - a + u * (2 * a - 5 * b + 4 * c - d + u * (3 * (b - c) + d - a)));
        }
        if (place % 2 == 1)
        {
            key[0] = -key[0]; key[3] = -key[3]; key[5] = -key[5]; key[7] = -key[7];
            for (int k = 8; k < 11; k++) (key[k], key[k + 3]) = (key[k + 3], key[k]);
        }
        return key;
    }
    static Quaternion Ahead(float d) => Quaternion.AngleAxis(-d, Vector3.right);
    static Quaternion Round_(float d) => Quaternion.AngleAxis(-d, Vector3.up);
    static Quaternion Tip(float d) => Quaternion.AngleAxis(-d, Vector3.forward);
    public static Vector3 SeatAt(float on, int place = 0) { var q = Key(on, place); return new Vector3(q[0], q[2], q[1]); }
    public static Vector3 SeatAt(Sheet s, float on, int place = 0) => SeatAt(on, place) + Shift(s, on, place);
    // the way in was found in the Audi: another one's seat lies elsewhere, and he climbs up to it before he slides across
    static Vector3 Shift(Sheet s, float on, int place)
    {
        float u = Ik.Smooth(Mathf.Clamp01(on * 1.7f));
        Vector3 v = new Vector3(Mathf.Lerp(s.steps.x, s.sits.x, on), Mathf.Lerp(s.steps.y, s.sits.y, u), Mathf.Lerp(s.steps.z, s.sits.z, u));
        return place % 2 == 1 ? new Vector3(-v.x, v.y, v.z) : v;
    }

    float gazeIn, driveLean;
    readonly float[] held = new float[2];
    // on: how far in he is; first: how much of his standing pose is still in it (1 at the very start); look: where the camera looks
    public void InCar(Car car, int place, Hands hands, float on, float first, Vector3 look, float grip, float dt)
    {
        if (first > 0) { stood ??= new Quaternion[Posed.Length]; for (int i = 0; i < posed.Length; i++) stood[i] = posed[i].rotation; }
        Vector3 from = hips.position;
        foreach (var s in still) s.Key.localRotation = s.Value;
        var q = Key(on, place);
        sitsAt = place;
        Quaternion c = car.frame.rotation;
        // driving, his body gives way to the bends, and his eyes go into them
        float sits = Mathf.Clamp01((on - .97f) / .03f);
        Vector3 pull = car.Pull;
        driveLean += (Mathf.Clamp(pull.x * .45f, -3.5f, 3.5f) * sits - driveLean) * Ik.Ease(.18f, dt);
        float to = 0;
        if (sits > 0)
        {
            Vector3 flat = Quaternion.Inverse(c) * look;
            to = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            to = Mathf.Abs(to) > 120 ? 0 : Mathf.Clamp(to * .35f + (place == 0 ? car.Steer * .35f : 0), -Seated.Turns, Seated.Turns);
        }
        gazeIn += (to * sits - gazeIn) * Ik.Ease(.2f, dt);

        Quaternion hip = c * Round_(q[3]) * Tip(q[5]) * Ahead(-q[4]);
        hips.rotation = hip * straight[hips];
        hips.position = car.frame.TransformPoint(new Vector3(q[0], q[2], q[1]) + Shift(car.sheet, on, place));
        Quaternion trunk = hip * Quaternion.AngleAxis(-driveLean, Vector3.forward);
        spine.rotation = trunk * straight[spine]; chest.rotation = trunk * straight[chest]; upper.rotation = trunk * straight[upper];
        Quaternion nape = trunk * Quaternion.AngleAxis(driveLean * .5f, Vector3.forward) * Ahead(-q[6] * .4f) * Tip(q[7] * .4f);
        neck.rotation = nape * straight[neck];
        head.rotation = nape * Ahead(-q[6] * .6f) * Tip(q[7] * .6f) * Quaternion.AngleAxis(gazeIn, Vector3.up) * straight[head];
        for (int i = 0; i < 2; i++)
        {
            int o = i == 0 ? 8 : 11, s = i == 0 ? -1 : 1;
            Quaternion t = hip * Round_(-s * q[o + 1]) * Ahead(q[o]), l = t * Ahead(-q[o + 2]), f = l * Ahead(Mathf.Clamp(q[o + 2] - q[o], -25, 20));
            thigh[i].rotation = t * bind[thigh[i]];
            shin[i].rotation = l * bind[shin[i]];
            foot[i].rotation = f * bind[foot[i]];
            toe[i].rotation = f * bind[toe[i]];
        }
        if (first > 0)
        {
            hips.position = Vector3.Lerp(hips.position, from, first);
            for (int i = 0; i < posed.Length; i++) posed[i].rotation = Quaternion.Slerp(posed[i].rotation, stood[i], first);
        }
        Short = 0;
        for (int i = 0; i < 2; i++) Arm(car, hands, i, trunk, c, on, grip, first, dt);
    }

    // standing by the car: his left hand goes to what it takes hold of, and comes back down
    float reaches;
    // which seat he is on; on the right side his right hand is the one by the door
    int sitsAt;
    int Near_ => sitsAt % 2;
    public void Doorside(int place) => sitsAt = place;
    // his hand by the window throwing out of it: how long already (under 0: not), and the middle of the opening (the car's own metres)
    float flung = -1;
    Vector3 flingTo;
    public void Flings(float at, Vector3 opening) { flung = at; flingTo = opening; }
    Vector3 reachAt;
    public void Reaches(Hands hands, float dt)
    {
        if (grabs is Vector3 g) reachAt = reaches <= 0 ? g : Vector3.Lerp(reachAt, g, Ik.Ease(.03f, dt));
        reaches = Mathf.MoveTowards(reaches, grabs is Vector3 ? 1 : 0, dt / .24f);
        if (reaches <= 0) return;
        int i = Near_;
        Vector3 d = reachAt - arm[i].position;
        float far = d.magnitude;
        d /= Mathf.Max(far, .01f);
        float w = Ik.Smooth(reaches) * Mathf.Clamp01((hands.ArmLength(i) * 1.3f - far) / .1f);
        if (w <= 0) return;
        hands.Reach(i, reachAt - d * .07f, hands.Turned(i, d, Vector3.up), Vector3.down * .9f + hips.right * (i == 0 ? -.4f : .4f), w);
        HandOff = Mathf.Max(0, Vector3.Distance(hand[i].position, reachAt) - .07f);
    }
    // how far his hand is from what it reaches for, for checks
    public float HandOff { get; private set; }

    // where a hand goes: the door's handle and its edge, the steering wheel, or beside him
    public Vector3? grabs;
    void Arm(Car car, Hands hands, int i, Quaternion trunk, Quaternion c, float on, float grip, float first, float dt)
    {
        int s = i == 0 ? -1 : 1;
        // hanging, a little bent, near his body
        Quaternion hang = trunk * Quaternion.AngleAxis(s * 12, Vector3.forward) * Quaternion.AngleAxis(-28, Vector3.right);
        if (first < 1)
        {
            float w = 1 - first;
            arm[i].rotation = Quaternion.Slerp(arm[i].rotation, hang * straight[arm[i]], w);
            fore[i].rotation = Quaternion.Slerp(fore[i].rotation, hang * Quaternion.AngleAxis(-50, Vector3.right) * straight[fore[i]], w);
            hand[i].rotation = Quaternion.Slerp(hand[i].rotation, hang * Quaternion.AngleAxis(-55, Vector3.right) * straight[hand[i]], w);
        }
        bool other = i == Near_ && grabs is Vector3;
        float want = other ? 0 : sitsAt > 0 ? Mathf.Clamp01((on - .8f) / .2f) : i == 0 ? grip : Mathf.Clamp01((on - .55f) / .25f);
        held[i] = dt <= 0 ? want : Mathf.MoveTowards(held[i], want, dt / .22f);
        float k = Ik.Smooth(held[i]);
        if (other)
        {
            Vector3 g = grabs.Value, d = (g - arm[i].position).normalized;
            hands.Reach(i, g - d * .06f, hands.Turned(i, d, c * Vector3.up), c * new Vector3(s * .5f, -.8f, -.2f), Mathf.Clamp01((hands.ArmLength(i) * 1.35f - Vector3.Distance(g, arm[i].position)) / .12f));
            return;
        }
        if (k <= 0) return;
        if (sitsAt > 0)
        {
            // riding along his hands lie on his thighs
            Vector3 leg_ = shin[i].position - thigh[i].position, up = Vector3.ProjectOnPlane(c * Vector3.up, leg_).normalized;
            Vector3 lap = thigh[i].position + leg_ * .62f + up * (.085f * Car.Big);
            Vector3 wrist = lap - leg_.normalized * .05f, elbow = c * new Vector3(s * .8f, -.5f, -.4f);
            Quaternion lies = hands.Turned(i, (leg_.normalized - up * .12f).normalized, c * Vector3.right * -s);
            if (i == Near_ && flung >= 0)
            {
                // drawn back beside his head, then straight at the open window as far as his arm goes, and down again
                float lift = Ik.Smooth(Mathf.Clamp01(flung / .24f)) * (1 - Ik.Smooth(Mathf.Clamp01((flung - .6f) / .3f)));
                float goes = Ik.Smooth(Mathf.Clamp01((flung - .24f) / .18f)) * (1 - Ik.Smooth(Mathf.Clamp01((flung - .46f) / .18f)));
                float long_ = hands.ArmLength(i);
                Vector3 back = c * new Vector3(s * .62f, .66f, -.42f).normalized * (long_ * .8f), ahead = (car.frame.TransformPoint(flingTo + Vector3.up * .26f) - arm[i].position).normalized * (long_ * .97f);
                Vector3 to = arm[i].position + Vector3.Slerp(back, ahead, goes);
                wrist = Vector3.Lerp(wrist, to, lift);
                Vector3 points = c * Vector3.Lerp(new Vector3(s * .25f, 1, -.2f), new Vector3(s, .25f, .1f), goes).normalized;
                lies = Quaternion.Slerp(lies, hands.Turned(i, points, c * new Vector3(0, .2f, 1)), lift);
                elbow = Vector3.Lerp(elbow, c * new Vector3(s * .2f, -.35f, -1), lift);
            }
            hands.Reach(i, wrist, lies, elbow, k);
            return;
        }
        // twenty to four, as low as his arms like it; past a twelfth of a turn the wheel slips through the hands
        float turn = Mathf.Clamp(car.WheelTurn, -Seated.Most, Seated.Most), a = (s < 0 ? 180 : 0) + s * Seated.High - turn;
        Vector3 r = car.wheel.parent.rotation * car.Rim * new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0), n = car.wheel.parent.rotation * car.Rim * Vector3.forward;
        Vector3 mid = car.wheel.position + r * (car.sheet.rim * Car.Big), along = Vector3.Cross(n, r) * s;
        hands.Rim(i, mid, r, n, along, k, out float off);
        Short = Mathf.Max(Short, off);
    }
}

public static partial class Seated
{
    public static readonly Vector3 Slide = new Vector3(0, -.055f, 0);
    // x, ahead, up, turned, leaning, tipped, nod, head tipped; the left thigh up, out, its knee; the right one's
    public const int Wide = 14;
    // how far his eyes turn his head in the car, how far the wheel takes his hands along, how high on it they lie, and the wheel itself
    public const float Turns = 14, Most = 22, High = -20;
}
