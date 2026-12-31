using UnityEngine;

// His feet on the ground as it really is. 00 poses the legs as if every slope were level, so his stride is the same up a hill, down a
// hill and over a rock. Here each foot is moved onto the slope and laid flat on it, the hips come down as far as the lower leg needs,
// and the knees follow. source/plant.py tried this out on slopes of up to 40 degrees: a standing shoe is on the ground to the millimetre.
// Also the soft contact shadow under each shoe.
public class Feet
{
    readonly Transform hips;
    readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2], toe = new Transform[2], blob;
    // under the heel (seen by the foot), under the ball and the tip (seen by the toes)
    readonly Vector3[] heel = new Vector3[2], ball = new Vector3[2], tip = new Vector3[2];
    readonly Vector3[] normal = { Vector3.up, Vector3.up }, goal = new Vector3[2];
    readonly Quaternion[] turned = new Quaternion[2];
    readonly float[] stands = new float[2], rise = new float[2];
    readonly Renderer[] shade = new Renderer[2];
    readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
    float drop, ahead, onGround, last;
    Vector3 was;
    // how far his hips have come down for the slope (m)
    public float Drop => drop;
    const float Back = .05f, Length = .13f, Wide = .03f, Steepest = 52;
    // a shoe this near the ground (m) begins to turn to it; a leg stretches this much; the hips come down no further than this, and for
    // each unit of slope by this much beforehand, so that they do not bob with every step
    const float Near = .2f, Reach = .985f, Most = .24f, Before = .25f, Brisk = 2.2f;
    // what he stands on and runs into; the things on the shop's tables give way instead (Loose.cs)
    public const int World = ~(1 << 2 | Loose.Mask | 1 << Glass.Shards);

    public Feet(Transform model, Transform[] blobs, System.Func<Transform, Matrix4x4> rest)
    {
        blob = blobs;
        hips = Ik.Find(model, "hips");
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? ".L" : ".R";
            thigh[i] = Ik.Find(model, "upper_leg" + s); shin[i] = Ik.Find(model, "lower_leg" + s);
            foot[i] = Ik.Find(model, "foot" + s); toe[i] = Ik.Find(model, "toes" + s);
            Vector3 f = rest(foot[i]).GetColumn(3), b = rest(toe[i]).GetColumn(3);
            Vector3 In(Transform t, float x, float z) => t.InverseTransformVector(t.rotation * (Quaternion.Inverse(rest(t).rotation) * (new Vector3(x, 0, z) - (Vector3)rest(t).GetColumn(3))));
            heel[i] = In(foot[i], f.x, f.z - Back);
            ball[i] = In(toe[i], b.x, b.z);
            tip[i] = In(toe[i], b.x, f.z + Length);
            shade[i] = blobs[i].GetComponent<Renderer>();
        }
    }

    static bool Ground(Vector3 at, out RaycastHit hit) => Physics.Raycast(at + Vector3.up * .4f, Vector3.down, out hit, 1.2f, World, QueryTriggerInteraction.Ignore);
    static float Gap(Vector3 p) => Ground(p, out var h) ? p.y - h.point.y : 9;

    public void Plant(Moves m, float dt)
    {
        bool air = m.Airborne;
        // from the air to the ground and back the feet go over in a moment, not at once
        onGround = Mathf.MoveTowards(onGround, air ? 0 : 1, dt / .1f);
        float low = 0;
        for (int i = 0; i < 2; i++)
        {
            stands[i] = Mathf.MoveTowards(stands[i], !air && m.Planted(i) ? 1 : 0, dt / .05f);
            Vector3 a = foot[i].position, h = foot[i].TransformPoint(heel[i]), b = toe[i].TransformPoint(ball[i]), t = toe[i].TransformPoint(tip[i]);
            // how high the shoe is over the level ground it is posed on, and how much it is the ground's
            float level = m.Level(i), over = Mathf.Max(0, Mathf.Min(h.y, Mathf.Min(b.y, t.y)) - level), near = air ? 0 : 1 - Ik.Smooth(over / Near);
            float lie = m.Lie(i), top = level + lie;
            // the ground as it is drawn, felt from just over the place 00 knows of: a table over it is not meant
            bool Under(Vector3 p, out RaycastHit hit) => Physics.Raycast(new Vector3(p.x, Mathf.Max(top, p.y - over) + .35f, p.z), Vector3.down, out hit, 1.1f, World, QueryTriggerInteraction.Ignore);
            Vector3 along = Vector3.ProjectOnPlane(t - h, Vector3.up).normalized, side = Vector3.Cross(Vector3.up, along) * Wide, n = Vector3.up;
            bool gb = Under(b, out var mid);
            if (!air && Under(h, out var gh) && Under(b + side, out var gr) && Under(b - side, out var gl))
            {
                Vector3 c = Vector3.Cross((gr.point + gl.point) / 2 - gh.point, gr.point - gl.point);
                if (c.y < 0) c = -c;
                // steeper than this it is an edge he stands over, not a slope
                if (Vector3.Angle(c, Vector3.up) < Steepest) n = c.normalized;
            }
            normal[i] = Vector3.Slerp(normal[i], n, Ik.Ease(Mathf.Lerp(.06f, .02f, near), dt)).normalized;
            // high in its swing a foot goes along the slope 00 told; near the ground it is this very ground it comes down on
            float ground = gb && Mathf.Abs(mid.point.y - top) < .25f ? mid.point.y - level : lie;
            float to = air ? 0 : Mathf.Lerp(lie * .6f, ground, near);
            rise[i] = onGround >= 1 ? to : rise[i] + (to - rise[i]) * Ik.Ease(.03f, dt);
            Quaternion tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal[i]), near * onGround);
            Vector3 P(Vector3 p) => b + tilt * (p - b) + Vector3.up * rise[i];
            float shift = 0;
            {
                float gap = 9;
                Vector3 ph = P(h), pb = P(b), pt = P(t);
                if (Under(ph, out var g)) gap = Mathf.Min(gap, ph.y - g.point.y);
                if (Under(pb, out g)) gap = Mathf.Min(gap, pb.y - g.point.y);
                if (Under(pt, out g)) gap = Mathf.Min(gap, pt.y - g.point.y);
                // no shoe goes into the ground, not in a jump up a bank either, and one that stands lies on it
                if (gap < 0) shift = Mathf.Min(-gap, .3f);
                else if (!air && gap < 1) shift = -Mathf.Clamp(gap - over, 0, .15f) * near;
            }
            // (out of the ground at once, also in the moment after a jump; down on to it gently)
            goal[i] = P(a) + Vector3.up * (shift > 0 ? shift : shift * onGround);
            turned[i] = tilt * foot[i].rotation;
            float leg = (Vector3.Distance(thigh[i].position, shin[i].position) + Vector3.Distance(shin[i].position, a)) * Reach;
            Vector3 d = goal[i] - thigh[i].position;
            // how far the hips have to come down for this leg to reach
            float need = -d.y - Mathf.Sqrt(Mathf.Max(leg * leg - d.x * d.x - d.z * d.z, .0025f));
            low = Mathf.Max(low, need * Ik.Smooth(stands[i]));
        }
        Vector3 at = m.At, went = at - was;
        was = at;
        went.y = 0;
        float speed = dt > 1e-5f && went.magnitude < 1 ? went.magnitude / dt : 0;
        last += (speed - last) * Ik.Ease(.1f, dt);
        ahead += ((air ? 0 : Mathf.Abs(m.Grade) * Before * Mathf.Clamp01(last / Brisk)) - ahead) * Ik.Ease(.06f, dt);
        low = Mathf.Min(Mathf.Max(low, ahead), Most);
        drop += (low - drop) * Ik.Ease(low > drop ? .06f : air ? .1f : .4f, dt);
        hips.position -= Vector3.up * drop;
        for (int i = 0; i < 2; i++)
        {
            Vector3 toes = Vector3.ProjectOnPlane(turned[i] * Quaternion.Inverse(foot[i].rotation) * (toe[i].position - foot[i].position), Vector3.up).normalized;
            Vector3 knee = shin[i].position - (thigh[i].position + foot[i].position) / 2 + toes * .01f;
            Ik.TwoBone(thigh[i], shin[i], foot[i], goal[i], knee);
            foot[i].rotation = turned[i];
        }
    }

    public void Shade()
    {
        for (int i = 0; i < 2; i++)
        {
            Vector3 h = foot[i].TransformPoint(heel[i]), t = toe[i].TransformPoint(tip[i]), mid = (h + t) / 2;
            bool hit = Ground(mid, out var at);
            float s = hit ? Mathf.Clamp01(1 - (Mathf.Min(h.y, t.y) - at.point.y) / .16f) : 0;
            shade[i].enabled = s > .02f;
            if (!shade[i].enabled) continue;
            Vector3 along = Vector3.ProjectOnPlane(t - h, at.normal);
            if (along.sqrMagnitude < 1e-8f) along = Vector3.forward;
            blob[i].SetPositionAndRotation(at.point + at.normal * .007f, Quaternion.LookRotation(-at.normal, along));
            tint.SetFloat("_Dark", .62f * s);
            shade[i].SetPropertyBlock(tint);
        }
    }

    public void Hide() { foreach (var r in shade) r.enabled = false; }
    // the lowest of heel, ball and tip over the ground beneath it
    public float SoleGap(int i) => Mathf.Min(Gap(foot[i].TransformPoint(heel[i])), Mathf.Min(Gap(toe[i].TransformPoint(ball[i])), Gap(toe[i].TransformPoint(tip[i]))));
    // how far the highest of heel and ball is off it, for a shoe that lies flat
    public float SoleLift(int i) => Mathf.Max(Gap(foot[i].TransformPoint(heel[i])), Gap(toe[i].TransformPoint(ball[i])));
}
