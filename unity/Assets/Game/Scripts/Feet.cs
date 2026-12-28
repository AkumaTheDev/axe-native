using UnityEngine;

// Foot and knee IK from the web Axe in its three passes: the hips sink so both feet can reach, each leg bends so its sole meets
// the real ground under it, then the foot tilts to match the slope, root or rock it stands on.
public class Feet
{
    class Leg { public Transform up, low, foot, toe, blob; public float sole, delta, lift; public Vector3 normal = Vector3.up, spot; public Renderer shade; }
    readonly Leg[] legs = new Leg[2];
    readonly Transform root, hips;
    readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
    float hip, blend, sink;
    // how far the hips give over a landing or before a jump
    public float Dip;
    const float MaxTilt = 38, Reach = .5f;
    public const int World = ~(1 << 2);

    public Feet(Transform root, Transform model, Transform[] blobs)
    {
        this.root = root;
        hips = Ik.Find(model, "hips");
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? ".L" : ".R";
            legs[i] = new Leg { up = Ik.Find(model, "upper_leg" + s), low = Ik.Find(model, "lower_leg" + s), foot = Ik.Find(model, "foot" + s), toe = Ik.Find(model, "toes" + s), sole = .053f, blob = blobs[i], shade = blobs[i].GetComponent<Renderer>() };
        }
    }

    bool Ground(Vector3 at, out RaycastHit hit)
    {
        at.y = root.position.y + Reach;
        return Physics.Raycast(at, Vector3.down, out hit, Reach * 2, World, QueryTriggerInteraction.Ignore);
    }

    public void Run(float dt, bool grounded)
    {
        blend += ((grounded ? 1 : 0) - blend) * Ik.Ease(grounded ? .05f : .08f, dt);
        float floor = root.position.y, want = 0;
        Vector3 fwd = root.forward;
        foreach (var g in legs)
        {
            g.spot = g.foot.position;
            g.lift = Mathf.Max(0, g.spot.y - floor - g.sole);
            float to = 0;
            Vector3 n = Vector3.up;
            if (Ground(g.spot, out var heel))
            {
                to = heel.point.y - floor;
                n = heel.normal;
                Vector3 toe = g.toe.position + (g.toe.position - g.spot).normalized * .03f;
                if (Ground(toe, out var tip))
                {
                    // the foot lies along the line from heel to toe, unless that is a step it cannot bridge
                    Vector3 line = tip.point - heel.point;
                    n = (n + tip.normal).normalized;
                    if (Mathf.Abs(line.y) < .10f) n = (n - Vector3.Project(n, line)).normalized;
                    else if (line.y > 0) to = tip.point.y - floor;
                    if (n.y < 0) n = -n;
                }
            }
            g.delta += (to - g.delta) * Ik.Ease(.028f, dt);
            g.normal = Vector3.Slerp(g.normal, Vector3.RotateTowards(Vector3.up, n, MaxTilt * Mathf.Deg2Rad, 0), Ik.Ease(.045f, dt));
            want = Mathf.Min(want, g.delta * (1 - Ik.Smooth((g.lift - .03f) / .12f)));
        }
        // the clips hold even the standing foot a little off the floor: everything comes down by that much
        float loose = Mathf.Min(legs[0].lift, legs[1].lift);
        sink += (Mathf.Min(loose, .03f) - sink) * Ik.Ease(.03f, dt);
        // both feet on something higher than the body: the whole body rises
        float both = Mathf.Min(legs[0].delta, legs[1].delta);
        if (both > 0) want = both;
        hip += (Mathf.Clamp(want, -.26f, .2f) - hip) * Ik.Ease(.05f, dt);
        hips.position += Vector3.up * ((hip - sink) * blend + Dip);
        foreach (var g in legs)
        {
            Quaternion rot = g.foot.rotation;
            Vector3 knee = g.low.position, line = g.foot.position - g.up.position;
            Vector3 bend = knee - g.up.position - Vector3.Project(knee - g.up.position, line) + fwd * .03f;
            Vector3 aim = g.spot + Vector3.up * ((g.delta - Mathf.Min(sink, g.lift)) * blend + (1 - blend) * hip);
            Ik.TwoBone(g.up, g.low, g.foot, aim, bend);
            float flat = blend * (1 - Ik.Smooth(g.lift / .18f) * .8f);
            g.foot.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, g.normal), flat) * rot;
            // soft contact shadow under each shoe
            bool hit = Ground(g.foot.position, out var at);
            float s = hit ? Mathf.Clamp01(1 - (g.foot.position.y - g.sole - at.point.y) / .16f) : 0;
            g.shade.enabled = s > .02f;
            if (!hit) continue;
            Vector3 along = Vector3.ProjectOnPlane(g.toe.position - g.foot.position, at.normal);
            if (along.sqrMagnitude < 1e-8f) along = fwd;
            g.blob.SetPositionAndRotation(at.point + at.normal * .007f + along.normalized * .035f, Quaternion.LookRotation(-at.normal, along));
            tint.SetFloat("_Dark", .62f * s);
            g.shade.SetPropertyBlock(tint);
        }
    }

    public void Hide() { foreach (var g in legs) g.shade.enabled = false; }
    public float SoleGap(int i) { var g = legs[i]; return Ground(g.foot.position, out var h) ? g.foot.position.y - g.sole - h.point.y : 9; }
}
