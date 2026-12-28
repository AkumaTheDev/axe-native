using UnityEngine;

// The soft contact shadow under each shoe, and how far a sole is from the ground (00's movement places the feet).
public class Feet
{
    readonly Transform[] foot = new Transform[2], toe = new Transform[2], blob;
    readonly Renderer[] shade = new Renderer[2];
    readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
    public const float Sole = .053f;
    public const int World = ~(1 << 2);

    public Feet(Transform model, Transform[] blobs)
    {
        blob = blobs;
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? ".L" : ".R";
            foot[i] = Ik.Find(model, "foot" + s); toe[i] = Ik.Find(model, "toes" + s);
            shade[i] = blobs[i].GetComponent<Renderer>();
        }
    }

    static bool Ground(Vector3 at, out RaycastHit hit) => Physics.Raycast(at + Vector3.up * .4f, Vector3.down, out hit, 1.2f, World, QueryTriggerInteraction.Ignore);

    public void Shade()
    {
        for (int i = 0; i < 2; i++)
        {
            bool hit = Ground(foot[i].position, out var at);
            float s = hit ? Mathf.Clamp01(1 - (foot[i].position.y - Sole - at.point.y) / .16f) : 0;
            shade[i].enabled = s > .02f;
            if (!shade[i].enabled) continue;
            Vector3 along = Vector3.ProjectOnPlane(toe[i].position - foot[i].position, at.normal);
            if (along.sqrMagnitude < 1e-8f) along = Vector3.forward;
            blob[i].SetPositionAndRotation(at.point + at.normal * .007f + along.normalized * .035f, Quaternion.LookRotation(-at.normal, along));
            tint.SetFloat("_Dark", .62f * s);
            shade[i].SetPropertyBlock(tint);
        }
    }

    public void Hide() { foreach (var r in shade) r.enabled = false; }
    // the lowest of heel and toe over the ground beneath it
    public float SoleGap(int i)
    {
        float Gap(Vector3 p, float low) => Ground(p, out var h) ? p.y - low - h.point.y : 9;
        return Mathf.Min(Gap(foot[i].position, Sole), Gap(toe[i].position, .005f));
    }
}
