using UnityEngine;

// Somebody else in the forest: his body, his clothes and what he holds, standing exactly as his own phone says. It decides nothing and is told
// everything; only his blinking, the swing of his hair and the fire of his jetpack are made here.
public class Guest : MonoBehaviour
{
    public Transform model;
    // the axe in his fist, the marker, the rifle and the bazooka, the particle axe
    public Transform axe, spark;
    public Transform[] guns, blobs;
    public Jet jet;
    public Wardrobe clothes;
    public Alive alive;
    public SkinnedMeshRenderer skin;
    // where he can be hit (Shots.cs asks); nothing walks into it, so nobody can be pushed about by a phone that lags
    public CapsuleCollider hull;

    [System.NonSerialized] public int id;
    [System.NonSerialized] public string who;
    // for his name over his head: whether anything stands between
    [System.NonSerialized] public bool clear;
    [System.NonSerialized] public float asked;
    public Vector3 Head => bones[5].position;
    public Transform Bone(int i) => bones[i];
    public readonly Playback play = new Playback();
    public readonly Told now = new Told();
    public bool Shown { get; private set; }
    Transform[] bones;
    readonly Transform[] fingers = new Transform[30];
    readonly Quaternion[] straight = new Quaternion[30], fist = new Quaternion[30];
    Transform hand;
    Renderer[] all;
    bool[] was;

    // like: the player on this phone; both have the same skeleton
    public void Setup(Body like)
    {
        if (bones != null) return;
        bones = System.Array.ConvertAll(Told.Bones, n => Ik.Find(model, n));
        hand = bones[Told.Bones.Length - 1];
        for (int s = 0; s < 2; s++)
            for (int k = 0; k < 15; k++)
            {
                fingers[s * 15 + k] = Ik.Find(model, like.arms.Hands.Finger(s, k).name);
                straight[s * 15 + k] = like.arms.Hands.Straight(s, k);
                fist[s * 15 + k] = like.arms.Fisted(s).fingers[k];
            }
        jet.Wear(transform, skin);
        spark.GetComponent<MeshFilter>().sharedMesh = Boomerang.Points();
    }

    // hit by the player here: he reels at once, and by the time this is over his own phone has said how he takes it
    Reeling reeling;
    float pool = -1;
    public void Jolt(Vector3 at, Vector3 way, int limb, float harm)
    {
        if ((now.has & Told.Has.Down) != 0) return;
        reeling ??= new Reeling(model);
        if (reeling.Left <= 0) reeling.Hit(bones[0].position, at, way, limb, harm < 8 ? .25f : .7f, .32f);
    }
    public void Dies() { pool = 1.3f; }

    // carrier: the car or tiger that he rides on, as it is drawn here in this picture
    // on: the place on it that his hips are told from, when that is not its own middle
    public void Stand(float dt, Transform carrier, Vector3? on_ = null)
    {
        Told t = now;
        Quaternion turn = Quaternion.Euler(0, t.yaw, 0);
        Quaternion stands = turn;
        bool rides = (t.has & Told.Has.Rides) != 0 && carrier;
        Vector3 from = rides ? on_ ?? carrier.position : t.place;
        if (rides) turn = carrier.rotation;
        Vector3 mid = from + turn * t.hips;
        // (before the bones: they hang on it)
        transform.SetPositionAndRotation(rides ? mid - Vector3.up * .6f : t.place, stands);
        bones[0].SetPositionAndRotation(mid, turn * t.turn[0]);
        for (int i = 1; i < bones.Length; i++) bones[i].localRotation = t.turn[i];
        for (int k = 0; k < 30; k++) fingers[k].localRotation = Quaternion.Slerp(straight[k], fist[k], t.fingers[k / 15 * Told.Parts + Hands.PartOf(k % 15)]);

        bool down = (t.has & Told.Has.Down) != 0;
        if (reeling != null && down) reeling.Stop();
        reeling?.Put(dt, rides || (t.has & Told.Has.Car) != 0, t.item < 2 || t.item > 4);
        if (pool > 0 && (pool -= dt) <= 0 && down && Blood.Main) Blood.Main.Pool(bones[0].position);

        bool on = axe.gameObject.activeSelf;
        if (on != (t.item == 1)) axe.gameObject.SetActive(!on);
        for (int i = 0; i < guns.Length; i++)
        {
            if (guns[i].gameObject.activeSelf != (t.item == i + 2)) guns[i].gameObject.SetActive(t.item == i + 2);
            if (t.item == i + 2) Lay(guns[i]);
        }
        if (spark.gameObject.activeSelf != (t.item == 5)) spark.gameObject.SetActive(t.item == 5);
        if (t.item == 1) Lay(axe); else if (t.item == 5) Lay(spark);

        bool car = (t.has & Told.Has.Car) != 0 || rides && carrier.TryGetComponent(out Car _);
        if (jet.gameObject.activeSelf == car) jet.gameObject.SetActive(!car);
        if (!car) { jet.Ride(); jet.Burn((t.has & Told.Has.Jet) != 0, t.speed, dt); }
        Vector3 hips = bones[0].position;
        hull.transform.position = new Vector3(hips.x, 0, hips.z) + Vector3.up * (rides ? hips.y + .25f : (hips.y + bones[5].position.y) / 2);
        for (int i = 0; i < 2; i++) Shade(blobs[i], bones[i == 0 ? 8 : 12], bones[i == 0 ? 9 : 13], rides || (t.has & Told.Has.Down) != 0);
        Shown = true;
    }
    void Lay(Transform g) => g.SetPositionAndRotation(hand.position + hand.rotation * now.heldAt, hand.rotation * now.held);

    MaterialPropertyBlock tint;
    void Shade(Transform b, Transform foot, Transform toes, bool none)
    {
        var r = b.GetComponent<Renderer>();
        Vector3 mid = (foot.position + toes.position) / 2;
        // the forest's own ground and what stands on it, only close by: farther off nobody sees it
        r.enabled = !none && FollowCamNear(mid) && Physics.Raycast(mid + Vector3.up * .25f, Vector3.down, out var h, .55f, Feet.World, QueryTriggerInteraction.Ignore) && Lie(b, h, toes.position - foot.position);
    }
    bool Lie(Transform b, RaycastHit h, Vector3 along)
    {
        along = Vector3.ProjectOnPlane(along, h.normal);
        if (along.sqrMagnitude < 1e-6f) along = Vector3.forward;
        b.SetPositionAndRotation(h.point + h.normal * .007f, Quaternion.LookRotation(-h.normal, along));
        tint ??= new MaterialPropertyBlock();
        tint.SetFloat("_Dark", .62f * Mathf.Clamp01(1 - (h.distance - .3f) / .16f));
        b.GetComponent<Renderer>().SetPropertyBlock(tint);
        return true;
    }
    static bool FollowCamNear(Vector3 p) { var c = Camera.main; return c && (c.transform.position - p).sqrMagnitude < 22 * 22; }

    public void Hide() { if (!Shown) return; Shown = false; gameObject.SetActive(false); }
}
