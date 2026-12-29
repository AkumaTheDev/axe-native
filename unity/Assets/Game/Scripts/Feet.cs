using UnityEngine;

// The last touch on 00's feet. 00 sets a foot down level, its lowest corner on the ground: right on floors and stairs, but on
// a slope the rest of the shoe hangs in the air. Here a standing shoe lies on the slope, and the knee follows.
// Also the soft contact shadow under each shoe.
public class Feet
{
    readonly Transform hips;
    readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2], toe = new Transform[2], blob;
    // under the heel (seen by the foot), under the ball and the tip (seen by the toes)
    readonly Vector3[] heel = new Vector3[2], ball = new Vector3[2], tip = new Vector3[2];
    readonly Vector3[] normal = { Vector3.up, Vector3.up }, goal = new Vector3[2];
    readonly Quaternion[] turned = new Quaternion[2];
    readonly float[] stands = new float[2];
    readonly Renderer[] shade = new Renderer[2];
    readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
    float drop;
    const float Back = .05f, Length = .13f, Wide = .03f, Most = .035f, Steepest = 25, Hill = 52;
    // what he stands on and runs into; the things on the shop's tables give way instead (Loose.cs)
    public const int World = ~(1 << 2 | Loose.Mask);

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
        float low = 0;
        for (int i = 0; i < 2; i++)
        {
            stands[i] = Mathf.MoveTowards(stands[i], !m.Airborne && m.Planted(i) ? 1 : 0, dt / .07f);
            Vector3 a = foot[i].position, h = foot[i].TransformPoint(heel[i]), b = toe[i].TransformPoint(ball[i]), t = toe[i].TransformPoint(tip[i]);
            goal[i] = a; turned[i] = foot[i].rotation;
            float w = Ik.Smooth(stands[i]);
            // how the ground lies under the shoe; an edge of a rock is no slope
            Vector3 along = Vector3.ProjectOnPlane(b - h, Vector3.up).normalized, side = Vector3.Cross(Vector3.up, along) * Wide, n = Vector3.up;
            bool hill = false;
            if (Ground(h, out var gh) && Ground(b + side, out var gr) && Ground(b - side, out var gl))
            {
                Vector3 c = Vector3.Cross((gr.point + gl.point) / 2 - gh.point, gr.point - gl.point);
                if (c.y < 0) c = -c;
                // the open ground may be steep: the shoe lies on all of it
                hill = gh.collider.name == "Ground" && gr.collider.name == "Ground" && gl.collider.name == "Ground";
                if (Vector3.Angle(c, Vector3.up) < (hill ? Hill : Steepest)) n = c.normalized;
            }
            normal[i] = Vector3.Slerp(normal[i], n, Ik.Ease(.04f, dt)).normalized;
            if (!m.Airborne)
            {
                Quaternion tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal[i]), w);
                Vector3 P(Vector3 p) => b + tilt * (p - b);
                float gap = Mathf.Min(Gap(P(h)), Mathf.Min(Gap(b), Gap(P(t))));
                // down only as far as it stands; up always, no shoe goes into the ground
                float most = hill ? Most * 3 : Most, shift = gap > 1 ? 0 : gap > 0 ? -Mathf.Min(gap, most) * w : Mathf.Min(-gap, hill ? .35f : Most);
                goal[i] = P(a) + Vector3.up * shift;
                turned[i] = tilt * foot[i].rotation;
            }
            float leg = Vector3.Distance(thigh[i].position, shin[i].position) + Vector3.Distance(shin[i].position, a);
            low = Mathf.Max(low, Vector3.Distance(thigh[i].position, goal[i]) - Mathf.Max(leg * .996f, Vector3.Distance(thigh[i].position, a)));
        }
        // a leg that is too short for its slope takes the hips down a little
        drop += (Mathf.Clamp(low, 0, Most * 2) - drop) * Ik.Ease(.05f, dt);
        hips.position -= Vector3.up * drop;
        for (int i = 0; i < 2; i++)
        {
            Vector3 ahead = Vector3.ProjectOnPlane(turned[i] * Quaternion.Inverse(foot[i].rotation) * (toe[i].position - foot[i].position), Vector3.up).normalized;
            Vector3 knee = shin[i].position - (thigh[i].position + foot[i].position) / 2 + ahead * .01f;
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
