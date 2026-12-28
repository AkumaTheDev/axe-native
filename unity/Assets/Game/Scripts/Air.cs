using UnityEngine;

// The body in the air and over a landing (00's jump_pose and its shapes, things/biped/anim/air.rs): stretched as he leaves
// the ground, tucked at the top, reaching for it coming down; standing jumps lift both knees, running ones are a leap.
public class Air
{
    // each at leaving, the top, and coming down; standing and leaping, or standing, leading and trailing side
    static readonly float[][] Lean = { new[] { .15f, .05f, 0 }, new[] { .3f, .15f, -.05f } }, Curl = { new[] { -.1f, .15f, .05f }, new[] { -.05f, .1f, 0 } }, Nod = { new[] { -.3f, -.05f, .25f }, new[] { -.2f, 0, .2f } };
    static readonly float[][] ArmPitch = { new[] { -2.4f, -1.1f, -.8f }, new[] { -1.5f, -1.3f, -1 }, new[] { .7f, .4f, 0 } }, ArmOut = { new[] { .25f, .6f, .7f }, new[] { .2f, .35f, .5f }, new[] { .2f, .35f, .5f } }, Elbow = { new[] { .3f, .9f, .6f }, new[] { .4f, .5f, .5f }, new[] { .8f, .9f, .6f } };
    static readonly float[][] LegOut = { new[] { .95f, .55f, .93f }, new[] { .72f, .62f, .95f }, new[] { .97f, .8f, .72f } }, Ahead = { new[] { -.08f, .06f, .1f }, new[] { .3f, .35f, .28f }, new[] { -.45f, -.3f, -.12f } }, Tilt = { new[] { .6f, .2f, .3f }, new[] { .1f, .15f, -.2f }, new[] { .7f, .5f, .4f } };
    class Leg { public Transform up, low, foot; public float lead; }
    class Arm { public Transform up, low, hand; }
    readonly Leg[] legs = new Leg[2];
    readonly Arm[] arms = new Arm[2];
    readonly Transform[] spine = new Transform[3];
    readonly Transform neck, hips;
    float fly;

    public Air(Transform m)
    {
        hips = Ik.Find(m, "hips"); neck = Ik.Find(m, "neck");
        spine[0] = Ik.Find(m, "spine"); spine[1] = Ik.Find(m, "chest"); spine[2] = Ik.Find(m, "upper_chest");
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? ".L" : ".R";
            legs[i] = new Leg { up = Ik.Find(m, "upper_leg" + s), low = Ik.Find(m, "lower_leg" + s), foot = Ik.Find(m, "foot" + s), lead = .5f };
            arms[i] = new Arm { up = Ik.Find(m, "upper_arm" + s), low = Ik.Find(m, "lower_arm" + s), hand = Ik.Find(m, i == 0 ? "hand.l" : "hand.R") };
        }
    }

    static float At(float[] a, float s) => s < .5f ? Mathf.Lerp(a[0], a[1], Ik.Smooth(2 * s)) : Mathf.Lerp(a[1], a[2], Ik.Smooth(2 * s - 1));

    // gun: both arms belong to the marker
    public void Run(float dt, Flight f, Transform root, bool gun)
    {
        float w = f.Show, s = f.shape, leap = f.Leap, wind = f.WindUp, crouch = f.Crouch * (1 - w);
        Vector3 right = root.right, fwd = root.forward;
        fly += ((f.thrust ? 1 : 0) - fly) * Ik.Ease(.12f, dt);
        // which leg was ahead as he left the ground leads
        if (f.stage != Flight.Stage.Air || f.t < .03f)
        {
            float gap = Mathf.Clamp(Vector3.Dot(legs[0].foot.position - legs[1].foot.position, fwd) / .055f, -1, 1);
            legs[0].lead = .5f + .5f * gap; legs[1].lead = .5f - .5f * gap;
        }
        if (w <= 0 && wind <= 0 && crouch <= .001f) return;
        // flying, he leans into the way he is pushed
        float into = Mathf.Clamp(Vector3.Dot(f.across, fwd) / 9, -.5f, 1) * .42f * fly * (f.Airborne ? 1 : 0);
        float lean = Mathf.Lerp(At(Lean[0], s), At(Lean[1], s), leap) * w + .2f * crouch + .2f * wind, curl = Mathf.Lerp(At(Curl[0], s), At(Curl[1], s), leap) * w, nod = Mathf.Lerp(At(Nod[0], s), At(Nod[1], s), leap) * w;
        Vector3[] foot = { legs[0].foot.position, legs[1].foot.position };
        Quaternion[] sole = { legs[0].foot.rotation, legs[1].foot.rotation };
        if (into != 0) Ik.Turn(hips, right, into * w * Mathf.Rad2Deg);
        foreach (var b in spine) Ik.Turn(b, right, (lean + curl) / 3 * Mathf.Rad2Deg);
        Ik.Turn(neck, right, (nod - into * .7f * w) * Mathf.Rad2Deg);
        for (int i = 0; i < 2; i++)
        {
            var a = arms[i];
            if (gun) break;
            // the arm opposite the leading leg reaches forward
            float fore = 1 - legs[i].lead, side = i == 0 ? -1 : 1;
            float P(float[][] x) => Mathf.Lerp(At(x[0], s), Mathf.Lerp(At(x[2], s), At(x[1], s), fore), leap);
            float show = w * (i == 1 ? .75f : 1), pitch = Mathf.Lerp(P(ArmPitch), .25f, fly), out_ = Mathf.Lerp(P(ArmOut), .55f, fly), bend = Mathf.Lerp(P(Elbow), .5f, fly);
            // the big head keeps raised arms lower than 00's
            pitch = Mathf.Max(pitch, -1.75f);
            Vector3 Dir(float q, float o) => (Quaternion.AngleAxis(q * Mathf.Rad2Deg, right) * (Quaternion.AngleAxis(o * side * Mathf.Rad2Deg, fwd) * Vector3.down)).normalized;
            Vector3 u = Dir(pitch, out_), l = Dir(pitch - bend, out_ * .8f);
            if (show > 0)
            {
                a.up.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(a.low.position - a.up.position, u), show) * a.up.rotation;
                a.low.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(a.hand.position - a.low.position, l), show) * a.low.rotation;
            }
            Ik.Turn(a.up, right, (.7f * wind - .25f * crouch * (1 - wind)) * Mathf.Rad2Deg);
            Ik.Turn(a.low, right, -(.3f * crouch + .3f * wind) * Mathf.Rad2Deg);
        }
        if (w <= 0) return;
        for (int i = 0; i < 2; i++)
        {
            var g = legs[i];
            float P(float[][] x) => Mathf.Lerp(At(x[0], s), Mathf.Lerp(At(x[2], s), At(x[1], s), g.lead), leap);
            if (f.stage == Flight.Stage.Air)
            {
                float leg = Vector3.Distance(g.up.position, g.low.position) + Vector3.Distance(g.low.position, g.foot.position);
                // hovering, the legs hang a little bent
                float len = Mathf.Lerp(P(LegOut), .86f + .05f * i, fly), dx = Mathf.Lerp(P(Ahead), .05f - .16f * i, fly);
                dx = Mathf.Clamp(dx, -.8f * len, .8f * len);
                Quaternion body = Quaternion.AngleAxis(into * Mathf.Rad2Deg, right);
                Vector3 to = g.up.position + body * (fwd * dx - Vector3.up * Mathf.Sqrt(len * len - dx * dx)) * leg + right * ((i == 0 ? -1 : 1) * .015f);
                Ik.TwoBone(g.up, g.low, g.foot, Vector3.Lerp(foot[i], to, w), fwd);
                float tilt = Mathf.Lerp(P(Tilt), .55f, fly);
                g.foot.rotation = Quaternion.AngleAxis(tilt * w * Mathf.Rad2Deg, right) * sole[i];
            }
        }
    }
}
