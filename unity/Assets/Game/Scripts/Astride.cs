using System.Collections.Generic;
using UnityEngine;

// How he sits on the tiger: every part of him is worked out from the hide as it is in this very frame, so nothing slides and nothing goes
// into it. The seat was searched for over all the gaits until no part of him was in the fur (source/tiger/fit2.py).
public partial class Wear
{
    // the joints of his thighs over the back; his ankles off the flanks; his palms off the neck
    const float Over = .087f, Off = .052f, Palm = .080f;
    // how far he leans forward, and how much more with each metre a second; the hips are rolled under him a little
    const float Lean = 20, Faster = 1.1f, Tuck = 25, MostLean = 58;
    float steady, nod, gaze;
    bool sat;
    // for the checks: how far his hands are from where they should be (m), and how far he leans
    public float Short { get; private set; }
    public float Leans { get; private set; }

    Transform[] posed;
    Quaternion[] stood;
    Transform[] Posed => posed ??= new List<Transform> { hips, spine, chest, upper, neck, head, thigh[0], thigh[1], shin[0], shin[1], foot[0], foot[1], toe[0], toe[1], arm[0], arm[1], fore[0], fore[1], hand[0], hand[1] }.ToArray();

    // on: 0 he stands beside it as 00 left him, 1 he sits; side: which side he gets on or off by (-1 left, 1 right)
    // front: the one he sits behind and holds on to, if any
    public void Astride(Tiger t, Hands hands, Vector3 look, float on, int side, float dt, Guest front = null)
    {
        before = front;
        if (on >= 1) { Sit(t, hands, look, dt); return; }
        stood ??= new Quaternion[Posed.Length];
        for (int i = 0; i < posed.Length; i++) stood[i] = posed[i].rotation;
        Vector3 from = hips.position;
        Sit(t, hands, look, dt);
        // up first, then over: the leg that has to cross goes out high, over the back
        Vector3 to = hips.position, across = to - from;
        float rise = to.y - from.y, up = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(on / .92f) * Mathf.PI)), .7f) * .40f, over = Ik.Smooth((on - .22f) / .78f);
        float turn = Ik.Smooth((on - .1f) / .7f);
        for (int i = 0; i < posed.Length; i++) posed[i].rotation = Quaternion.Slerp(stood[i], posed[i].rotation, turn);
        hips.position = new Vector3(from.x + across.x * over, from.y + rise * Ik.Smooth(on * 1.5f) + up, from.z + across.z * over);
        int far = side < 0 ? 1 : 0;
        // it stays out until he is over the middle, or its foot comes in through the far flank
        float high = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01((on - .06f) / .88f) * Mathf.PI)), .6f);
        Vector3 ahead = t.frame.forward;
        Quaternion swing = Quaternion.AngleAxis((far == 1 ? 1 : -1) * 54 * high, ahead);
        Ik.Turn(thigh[far], swing);
        // the other one is drawn up, so that it does not drag along the flank
        Ik.Turn(thigh[1 - far], Quaternion.AngleAxis((far == 1 ? -1 : 1) * 16 * high, ahead));
    }

    Guest before;
    static readonly string[] First = { "seat", "ahead", "behind", "footL", "footR" }, Second = { "seat2", "ahead2", "behind2", "footL2", "footR2" };
    // half as wide as the front one's waist with a palm on it, how far up his trunk the hands lie, and how far round to his front
    const float Waist = .15f, Girdle = .35f, Round = -.06f;
    readonly Vector3[] wrists = new Vector3[2];
    readonly Quaternion[] turns = new Quaternion[2];
    void Sit(Tiger t, Hands hands, Vector3 look, float dt)
    {
        foreach (var s in still) s.Key.localRotation = s.Value;
        Quaternion cat = t.frame.rotation;
        var spot = before ? Second : First;
        Vector3 seat = t.Touch(spot[0], out _), line = (t.Touch(spot[1], out _) - t.Touch(spot[2], out _)).normalized;
        Quaternion back = Quaternion.LookRotation(line, Vector3.Cross(line, Vector3.ProjectOnPlane(cat * Vector3.right, line)));
        // his hips go with the back; his trunk only follows slowly, so that he does not nod with every bound
        float pitch = Mathf.DeltaAngle(0, (Quaternion.Inverse(cat) * back).eulerAngles.x) * .75f;
        if (!sat) { steady = pitch; nod = gaze = 0; sat = true; }
        steady += (pitch - steady) * Ik.Ease(.28f, dt);
        // (behind, over the haunches, the back rocks far more than he does)
        Quaternion pelvis = Quaternion.Slerp(cat, back, before ? .35f : .75f) * Quaternion.AngleAxis(Tuck, Vector3.right);
        hips.rotation = pelvis * straight[hips];
        hips.position = seat + back * Vector3.up * Over + pelvis * overThighs;
        float ease = (steady - pitch) * .6f;

        // the hands lie on the neck; he leans on until both of them reach
        var wrist = wrists; var turn = turns;
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1;
            if (before)
            {
                // on both sides of the front one's waist, the fingers round to his belly
                Vector3 low = before.Bone(0).position, trunk = (before.Bone(2).position - low), across = cat * Vector3.right, ahead = Vector3.Cross(across, trunk.normalized);
                wrist[i] = low + trunk * Girdle + across * (s * Waist) + ahead * (Round - .06f);
                turn[i] = hands.Turned(i, (ahead - across * (s * .35f)).normalized, trunk.normalized);
                continue;
            }
            Vector3 g = t.Touch(i == 0 ? "handL" : "handR", out var face);
            wrist[i] = g + face * Palm + cat * new Vector3(0, .012f, -.05f);
            turn[i] = hands.Turned(i, g + face * (Palm * .835f) + cat * new Vector3(-s * .01f, 0, .03f) - wrist[i], cat * Vector3.left * s);
        }
        // uphill he leans into it, downhill he sits back
        float hill = Mathf.DeltaAngle(0, t.frame.localEulerAngles.x), lean = Mathf.Clamp(Lean + t.Speed * Faster - hill * .35f, 14, 46);
        for (int n = 0; ; n++)
        {
            Trunk(pelvis, lean + ease);
            float far = 0;
            for (int i = 0; i < 2; i++) far = Mathf.Max(far, Vector3.Distance(arm[i].position, wrist[i]) - hands.ArmLength(i) * .985f);
            Short = far;
            if (far <= .0005f || n == 7 || lean >= MostLean) break;
            lean = Mathf.Min(MostLean, lean + far / .22f * Mathf.Rad2Deg);
        }
        Leans = lean;
        // where the front one is thrown too far ahead for a moment, the hands give way along his sides instead of letting go in the air
        if (before && Short > 0)
            for (int i = 0; i < 2; i++) { Vector3 to_ = wrist[i] - arm[i].position; float over_ = to_.magnitude - hands.ArmLength(i) * .985f; if (over_ > 0) wrist[i] -= to_.normalized * over_; }

        // he looks where the camera does, as far as a neck turns
        Vector3 flat = Quaternion.Inverse(Quaternion.Euler(0, t.Yaw, 0)) * look;
        float to = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, tip = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(flat.y, -1, 1)) * Mathf.Rad2Deg * .5f, -14, 8);
        // (behind somebody he looks past his head, a little up, or the peak of his cap is in the other's hair)
        if (before) tip = Mathf.Min(tip, 0) - 10;
        // behind him: straight ahead rather than from one shoulder to the other
        to = Mathf.Abs(to) > 130 ? 0 : Mathf.Clamp(to, -48, 48);
        gaze += (to - gaze) * Ik.Ease(.16f, dt); nod += (tip - nod) * Ik.Ease(.16f, dt);
        Quaternion level = Quaternion.Slerp(Quaternion.Euler(0, t.Yaw, 0), cat, .35f), seen = level * Quaternion.Euler(nod, gaze, 0);
        neck.rotation = Quaternion.Slerp(pelvis * Quaternion.AngleAxis(lean * .75f, Vector3.right), seen, .5f) * straight[neck];
        head.rotation = seen * straight[head];

        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1;
            Vector3 flank = t.Touch(spot[3 + i], out var face), ankle = flank + face * Off;
            Leg(i, pelvis, ankle, cat * new Vector3(s * .226f, .519f, .14f));
            // the shoe hangs level along the flank, its toes a little out
            Quaternion shoe = Quaternion.LookRotation(cat * new Vector3(s * .2f, -.06f, 1), cat * Vector3.up);
            foot[i].rotation = shoe * straight[foot[i]];
            toe[i].rotation = shoe * straight[toe[i]];
            hand[i].rotation = fore[i].rotation = arm[i].rotation = Quaternion.identity;
            arm[i].rotation = upper.rotation * Quaternion.Inverse(straight[upper]) * straight[arm[i]];
            fore[i].rotation = upper.rotation * Quaternion.Inverse(straight[upper]) * straight[fore[i]];
            hand[i].rotation = upper.rotation * Quaternion.Inverse(straight[upper]) * straight[hand[i]];
            hands.Reach(i, wrist[i], turn[i], cat * new Vector3(s * .9f, -.25f, -.35f), 1);
            // flat on the fur: fingers that hang loose would be in it
            hands.Flat(i);
        }
    }

    // the bend of his back is shared out over its joints
    void Trunk(Quaternion pelvis, float lean)
    {
        spine.rotation = pelvis * Quaternion.AngleAxis(lean * .4f, Vector3.right) * straight[spine];
        chest.rotation = pelvis * Quaternion.AngleAxis(lean * .75f, Vector3.right) * straight[chest];
        upper.rotation = pelvis * Quaternion.AngleAxis(lean, Vector3.right) * straight[upper];
    }

    // thigh and shin to the ankle, the knee's own hinge across the bend, so that the skin of the knee does not wring
    void Leg(int i, Quaternion pelvis, Vector3 ankle, Vector3 pole)
    {
        thigh[i].rotation = pelvis * straight[thigh[i]];
        shin[i].rotation = pelvis * straight[shin[i]];
        Ik.TwoBone(thigh[i], shin[i], foot[i], ankle, pole);
        Vector3 a = (shin[i].position - thigh[i].position).normalized, b = (foot[i].position - shin[i].position).normalized;
        Vector3 front = -Vector3.ProjectOnPlane(b, a), low = Vector3.ProjectOnPlane(a, b);
        if (front.sqrMagnitude < .01f || low.sqrMagnitude < .01f) return;
        thigh[i].rotation = Quaternion.LookRotation(front, -a) * straight[thigh[i]];
        shin[i].rotation = Quaternion.LookRotation(low, -b) * straight[shin[i]];
    }

    public void Off_() { sat = false; Short = 0; }
}
