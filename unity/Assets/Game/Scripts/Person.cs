using System.Collections.Generic;
using UnityEngine;

// Anyone who is not the player: walks with 00's own movement, looks about, waves, carries a box, and is knocked over and gets up
// again as he is. What a person does with it all is told from outside (Staff.cs); everybody met in the streets later is one too.
public partial class Person : MonoBehaviour
{
    public Transform model;
    public SkinnedMeshRenderer skin;
    public Transform[] blobs;
    public Collider[] solid;
    public static readonly List<Person> all = new List<Person>();

    Moves moves;
    Wear wear;
    Feet feet;
    Doll doll;
    DollActs acts;
    Transform hips, spine, chest, neck, head;
    readonly Transform[] arm = new Transform[2], fore = new Transform[2], hand = new Transform[2], knuckle = new Transform[2];
    readonly Quaternion[] flat = new Quaternion[2];
    readonly Vector3[] palm = new Vector3[2];
    readonly Dictionary<Transform, Matrix4x4> rest = new Dictionary<Transform, Matrix4x4>();
    float armLong, trunk;

    public Vector3 At => moves.At;
    public float Yaw => moves.Yaw;
    public bool Down => acts != null;
    public bool Ready => moves != null;
    public float Tall { get; private set; }

    public void Setup(float floor)
    {
        if (Ready) return;
        // the model comes in its T shape
        foreach (var t in model.GetComponentsInChildren<Transform>()) rest[t] = transform.worldToLocalMatrix * t.localToWorldMatrix;
        Matrix4x4 Rest(Transform t) => Matrix4x4.TRS(rest[t].GetColumn(3), rest[t].rotation, Vector3.one);
        Transform B(string n) => Ik.Find(model, n);
        hips = B("hips"); spine = B("spine"); chest = B("chest"); neck = B("neck"); head = B("head");
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? ".L" : ".R";
            arm[i] = B("upper_arm" + s); fore[i] = B("lower_arm" + s); hand[i] = B(i == 0 ? "hand.l" : "hand.R"); knuckle[i] = B("middle_proximal" + s);
            Vector3 fingers = Rest(knuckle[i]).GetColumn(3) - Rest(hand[i]).GetColumn(3);
            // turns a hand whose fingers point along z and whose back is up into this one
            flat[i] = Quaternion.Inverse(Quaternion.LookRotation(fingers, Vector3.up)) * Rest(hand[i]).rotation;
            palm[i] = Vector3.forward * fingers.magnitude + Vector3.down * .02f;
        }
        Vector3 P(Transform t) => Rest(t).GetColumn(3);
        armLong = Vector3.Distance(P(arm[0]), P(fore[0])) + Vector3.Distance(P(fore[0]), P(hand[0]));
        trunk = P(arm[0]).y - P(spine).y;
        Tall = P(head).y;
        feet = new Feet(model, blobs, Rest);
        wear = new Wear(model, Rest);
        doll = new Doll(model, Rest);
        foreach (var q in doll.parts.Values) limbs[q.shape] = this;
        moves = new Moves(wear.lengths);
        Floor(floor);
        moves.Place(transform.position, transform.eulerAngles.y);
        face = homeYaw = transform.eulerAngles.y;
        homeAt = transform.position;
        if (!all.Contains(this)) all.Add(this);
    }
    void OnDestroy()
    {
        all.Remove(this);
        Flesh.Forget(skin);
        if (doll == null) return;
        foreach (var q in doll.parts.Values) limbs.Remove(q.shape);
        doll.End();
    }

    // the floor all round here is level
    void Floor(float y)
    {
        const int N = 81;
        var h = new float[N * N];
        for (int i = 0; i < h.Length; i++) h[i] = y;
        moves.Field(0, false, transform.position.x + 20, transform.position.z - 20, .5f, N, N, h);
    }

    // ---- where to: one place after another, and which way to face at the last
    readonly Queue<Vector3> route = new Queue<Vector3>();
    float face;
    public bool There { get; private set; } = true;
    const float Walk = 1.15f;
    public void Go(float yaw, params Vector3[] by)
    {
        route.Clear();
        foreach (var p in by) route.Enqueue(p);
        face = yaw;
        There = false;
    }
    public void Face(float yaw) { if (route.Count == 0) face = yaw; }

    // one step of time; `wait`: something is in the way
    public void Step(float dt, bool wait)
    {
        if (Down || dt <= 0) return;
        moves.Ask(Vector2.zero, face, 0, false, false, false, false, 0);
        Vector3 to = Vector3.zero;
        while (route.Count > 0)
        {
            to = route.Peek() - moves.At;
            to.y = 0;
            if (to.magnitude > (route.Count > 1 ? .16f : .025f)) break;
            route.Dequeue();
            to = Vector3.zero;
        }
        float far = to.magnitude, yaw = face;
        if (far > .3f || route.Count > 1) yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        // turned well away from where to go: round first
        float off = Mathf.Abs(Mathf.DeltaAngle(moves.Yaw, yaw));
        float speed = wait || far < 1e-3f ? 0 : Mathf.Min(Walk * Mathf.Clamp01(1.3f - off / 100), route.Count > 1 ? 9 : far * 5);
        moves.Tell(far > 1e-3f ? to / far * speed : Vector3.zero, yaw);
        moves.Step(dt);
        There = route.Count == 0 && Mathf.Abs(Mathf.DeltaAngle(moves.Yaw, face)) < 6;
        transform.SetPositionAndRotation(moves.At, Quaternion.Euler(0, moves.Yaw, 0));
    }

    // ---- hands on a box, a wave, a look
    [System.NonSerialized] public Vector3? look;
    // the box, how much the hands are on it, and how much they push it from behind rather than hold its sides
    [System.NonSerialized] public Transform box;
    [System.NonSerialized] public float grip, push;
    float wave, waved, lean, side, up, held;
    public void Wave() { wave = 1.7f; }
    public bool Waving => wave > 0;
    public float Miss { get; private set; }
    public float Lean => lean;

    Vector3 Hold(int i, out Vector3 fingers, out Vector3 back)
    {
        Vector3 ahead = box.forward, out_ = i == 0 ? -box.right : box.right;
        // the box is the same turned a quarter: the way he faces counts
        ahead = Quaternion.AngleAxis(Mathf.Round(Mathf.DeltaAngle(box.eulerAngles.y, moves.Yaw) / 90) * 90, Vector3.up) * ahead;
        out_ = Vector3.Cross(Vector3.up, ahead) * (i == 0 ? -1 : 1);
        const float H = Delivery.Half;
        float p = Ik.Smooth(push);
        fingers = Vector3.Slerp(ahead, (Vector3.up + ahead * .15f).normalized, p);
        back = Vector3.Slerp(out_, -ahead, p);
        return box.position + Vector3.Lerp(out_ * H - ahead * (H * .72f) - Vector3.up * (H * .3f), out_ * (H * .62f) - ahead * H - Vector3.up * (H * .2f), p);
    }

    void Reach(int i, Vector3 at, Vector3 fingers, Vector3 back, float w)
    {
        Quaternion q = Quaternion.LookRotation(fingers, back);
        Vector3 pole = -transform.up + transform.right * (i == 0 ? -.55f : .55f) - transform.forward * .25f;
        Ik.TwoBone(arm[i], fore[i], hand[i], at - q * palm[i], pole, w);
        hand[i].rotation = Quaternion.Slerp(hand[i].rotation, q * flat[i], w);
    }

    public void Pose(float dt)
    {
        if (!Ready) return;
        if (!Down)
        {
            wear.Put(moves);
            // 00's arms hang clear of a wider body than theirs
            for (int i = 0; i < 2; i++) Ik.Turn(arm[i], transform.forward, i == 0 ? 13 : -13);
            Vector3 right = transform.right;
            if (chair) AtDesk(dt);
            else
            {
                feet.Plant(moves, dt);
                feet.Shade();
                // he leans to what his arms do not reach
                float want = 0;
                if (box && grip > 0)
                {
                    // where each wrist must be, from the shoulder it hangs on
                    Vector3 hip = spine.position;
                    for (; want < 46; want += 2)
                    {
                        bool far = false;
                        for (int i = 0; i < 2; i++)
                        {
                            Vector3 at = Hold(i, out var fingers, out var back) - Quaternion.LookRotation(fingers, back) * palm[i];
                            far |= (at - hip - Quaternion.AngleAxis(want, right) * (arm[i].position - hip)).magnitude > armLong * .97f;
                        }
                        if (!far) break;
                    }
                }
                lean = Mathf.Lerp(lean, want * Ik.Smooth(grip), Ik.Ease(.09f, dt));
                if (lean > .1f) Ik.Turn(spine, right, lean);
            }
            sting = Mathf.MoveTowards(sting, 0, dt / .5f);
            if (sting > 0) Ik.Turn(chest, stung, 16 * Ik.Smooth(Mathf.Min(sting * 1.3f, (1 - sting) * 6)));
            Mend(dt);
            Gaze(dt);
            Miss = 0;
            wave = Mathf.Max(0, wave - dt);
            waved = Mathf.MoveTowards(waved, wave > .25f && !(box && grip > 0) ? 1 : 0, dt / .3f);
            if (waved > 0)
            {
                float t = wave * 9;
                Vector3 r = transform.right, f = transform.forward, tip = (Vector3.up + r * (.25f + .35f * Mathf.Sin(t)) + f * .1f).normalized;
                Reach(1, arm[1].position + r * (armLong * .55f) + Vector3.up * (armLong * .62f) + f * .07f + r * (.03f * Mathf.Sin(t)), tip, -f, Ik.Smooth(waved));
            }
            if (box && grip > 0)
                for (int i = 0; i < 2; i++)
                {
                    Vector3 at = Hold(i, out var fingers, out var back);
                    Reach(i, at, fingers, back, Ik.Smooth(grip));
                    if (grip >= 1) Miss = Mathf.Max(Miss, (hand[i].position + hand[i].rotation * Quaternion.Inverse(flat[i]) * palm[i] - at).magnitude);
                }
            blend = Mathf.MoveTowards(blend, 0, dt / .35f);
        }
        else feet.Hide();
        if (blend > 0) doll.Write(Down ? 1 : Ik.Smooth(blend));
    }

    void Gaze(float dt)
    {
        float y = 0, p = 0;
        if (look.HasValue)
        {
            Vector3 d = Quaternion.Inverse(transform.rotation) * (look.Value - (head.position + Vector3.up * .17f));
            y = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            // what is behind him he does not turn his head off for
            y = Mathf.Abs(y) > 120 ? 0 : Mathf.Clamp(y, -62, 62);
            p = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -20, chair ? 4 : 26);
        }
        side = Mathf.Lerp(side, y, Ik.Ease(.16f, dt));
        up = Mathf.Lerp(up, p - lean * .7f, Ik.Ease(.16f, dt));
        Quaternion q = transform.rotation, un = Quaternion.Inverse(q);
        Ik.Turn(neck, q * Quaternion.Euler(up * .35f, side * .35f, 0) * un);
        Ik.Turn(head, q * Quaternion.Euler(up * .65f, side * .65f, 0) * un);
    }

    // ---- knocked over, as the player is (Body.cs), and up again by himself; or shot dead, as 00's and dead's are
    public const float Whole = 100, Lies = 12, Fades = 1.6f, Away = 4;
    float blend, hp = Whole, gone, wasGone;
    int ticks;
    bool pooled;
    Vector3 homeAt;
    float homeYaw;
    public bool Dead { get; private set; }
    public float Dissolved => gone;
    // where the middle of him is, and the speed of his quickest limb while he lies
    public Vector3 Middle => Down ? doll.Pelvis.position : At + Vector3.up * .7f;
    public float Fastest { get { float f = 0; if (Down) foreach (var p in doll.parts.Values) f = Mathf.Max(f, p.body.linearVelocity.magnitude); return f; } }
    static readonly Dictionary<Collider, Person> limbs = new Dictionary<Collider, Person>();

    void Drop(Vector3 speed)
    {
        doll.Start(speed);
        doll.parts["pelvis"].body.constraints = RigidbodyConstraints.FreezeAll;
        acts = new DollActs(doll);
        blend = 1;
        ticks = 0;
        chair = null;
        lean = 0;
        box = null;
        grip = push = wave = waved = sting = 0;
        route.Clear();
        foreach (var c in solid) c.enabled = false;
    }
    public void Fall(Vector3 jolt)
    {
        if (!Ready || Down) return;
        Drop(moves.Across + jolt);
        Vector3 across = new Vector3(jolt.x, 0, jolt.z);
        float hard = across.magnitude;
        if (hard < 1e-3f) return;
        foreach (string n in new[] { "thighL", "thighR", "shinL", "shinR" }) doll.parts[n].body.linearVelocity += across * .6f + Vector3.up * (.25f * hard);
        foreach (string n in new[] { "torso", "head" }) doll.parts[n].body.linearVelocity -= across * (.6f * 17.6f / 30.3f);
    }

    // a round, a blade or a blast in the flesh: it bleeds, the whole body goes limp and is thrown along the shot, the part struck most of all
    const float Throw = 2, Heavy = 45, Topples = 33;
    float shaken, hurt;
    int legs;
    // hit but still on his feet: he bends round where it went in and is turned by it, and comes up again
    float reel;
    Vector3 reelAxis;
    float reelTwist;
    bool reelHead;
    public float Reeling => reel;
    public float Health => hp;
    void Reel(Vector3 at, Vector3 dir, bool skull)
    {
        reel = 1;
        Vector3 way = new Vector3(dir.x, 0, dir.z).normalized;
        reelAxis = Vector3.Cross(Vector3.up, way);
        reelTwist = Mathf.Clamp(Vector3.Dot(Vector3.Cross(at - Middle, way), Vector3.up) * 260, -34, 34);
        reelHead = skull;
        wave = 0;
    }
    void Mend(float dt)
    {
        shaken = Mathf.MoveTowards(shaken, 0, 16 * dt);
        hurt += dt;
        // left alone it heals
        if (hurt > 8 && !Dead) { hp = Mathf.MoveTowards(hp, Whole, 6 * dt); legs = 0; }
        if (reel <= 0) return;
        reel = Mathf.MoveTowards(reel, 0, dt / .75f);
        float k = Ik.Smooth(Mathf.Min(1, (1 - reel) * 9)) * Ik.Smooth(Mathf.Min(1, reel * 1.5f));
        Ik.Turn(spine, reelAxis, (reelHead ? 13 : 24) * k);
        Ik.Turn(chest, reelAxis, (reelHead ? 10 : -10) * k);
        Ik.Turn(chest, Vector3.up, reelTwist * k);
        Ik.Turn(head, reelAxis, (reelHead ? 40 : 22) * k);
        // an arm comes up to it
        for (int i = 0; i < 2; i++) Ik.Turn(arm[i], reelAxis, -30 * k);
    }
    public void Wound(Collider part, Vector3 at, Vector3 dir, float harm, float scale = 1)
    {
        if (!Ready || gone > .3f) return;
        dir.Normalize();
        if (Blood.Main) Blood.Main.Wound(at, dir, scale);
        bool skull = part && (part == solid[1] || part == doll.parts["head"].shape);
        // where it went in: the head is the worst place, an arm or a leg the least
        string limb = "";
        if (part && !skull) foreach (var p in doll.parts.Values) if (p.shape == part) limb = p.name;
        bool leg = limb.StartsWith("thigh") || limb.StartsWith("shin") || limb.StartsWith("foot") || !Down && at.y < At.y + .52f;
        if (harm < Heavy) harm *= skull ? 2.4f : leg || limb.StartsWith("arm") || limb.StartsWith("fore") ? .7f : 1;
        shaken += harm;
        hurt = 0;
        // one round makes him reel; it takes more, or a leg shot away, to bring him down
        if (!Down)
        {
            if (hp - harm > 0 && shaken < Topples && !(leg && ++legs > 1)) { hp -= harm; Reel(at, dir, skull); return; }
            Drop(moves.Across + dir * Throw);
        }
        Doll.Part near = null;
        float least = 99;
        foreach (var p in doll.parts.Values) { float d = p.shape == part ? -1 : (p.body.position - at).sqrMagnitude; if (d < least) { least = d; near = p; } }
        // each round throws the limb it goes into, turns it, and shakes the rest of him
        near.body.linearVelocity += Vector3.ClampMagnitude(dir * (9 / Mathf.Max(near.body.mass, 1.5f)), 4.2f);
        near.body.angularVelocity += Vector3.ClampMagnitude(Vector3.Cross(at - near.body.worldCenterOfMass, dir) * 60, 9);
        doll.parts["torso"].body.linearVelocity += dir * .35f;
        ticks = Mathf.Min(ticks, 60);
        hp -= harm;
        if (hp > 0 || Dead) return;
        Dead = true;
        pooled = false;
        acts.dead = true;
        acts.inHead = skull;
        ticks = 1;
    }

    void FixedUpdate() { Lie(); }
    // sixty times a second while down
    public void Lie()
    {
        if (!Down) { if (gone > 0) Fade(gone - Time.fixedDeltaTime / .8f); return; }
        if (++ticks > 1) doll.parts["pelvis"].body.constraints = RigidbodyConstraints.None;
        bool up = acts.Step(ticks > 150);
        if (Dead)
        {
            float t = ticks / 60f;
            if (!pooled && t > 1.1f) { pooled = true; if (Blood.Main) Blood.Main.Pool(doll.Pelvis.position); }
            Fade((t - Lies) / Fades);
            if (t < Lies + Fades + Away) return;
            // another day, back at his place
            Rise(homeAt, homeYaw);
            Dead = false;
            return;
        }
        if (!up && ticks < 900) return;
        Vector3 f = (doll.parts["footL"].body.position + doll.parts["footR"].body.position) / 2, fwd = doll.Pelvis.forward;
        f.y = homeAt.y;
        Rise(f, Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg);
    }
    void Rise(Vector3 at, float yaw)
    {
        acts = null;
        doll.Stop();
        // knocked down is not healed
        shaken = 0; legs = 0; reel = 0;
        if (Dead) { hp = Whole; blend = 0; Flesh.Wash(skin); }
        moves.Place(at, yaw);
        transform.SetPositionAndRotation(moves.At, Quaternion.Euler(0, moves.Yaw, 0));
        face = moves.Yaw;
        There = true;
        foreach (var c in solid) c.enabled = true;
    }
    MaterialPropertyBlock dots;
    void Fade(float to)
    {
        gone = Mathf.Clamp01(to);
        if (gone == wasGone) return;
        wasGone = gone;
        dots ??= new MaterialPropertyBlock();
        dots.SetFloat("_Gone", gone);
        skin.SetPropertyBlock(dots);
        skin.enabled = gone < 1;
        Flesh.Hide_(skin, gone > .25f);
    }

    // ---- what hits people
    public static Person Of(Collider c) => !c ? null : limbs.TryGetValue(c, out var p) ? p : c.GetComponentInParent<Person>();
    // those who lie about are not solid to anything but the floor: a shot finds them here, before what it would have met
    public static void Ray(Vector3 from, Vector3 way, float far, ref bool lands, ref RaycastHit hit)
    {
        var ray = new Ray(from, way);
        foreach (var p in all)
        {
            if (!p || !p.Down || p.gone > .3f) continue;
            foreach (var q in p.doll.parts.Values) if (q.shape.Raycast(ray, out var h, far)) { hit = h; lands = true; far = h.distance; }
        }
    }
    public static bool Hit(Collider c, Vector3 jolt)
    {
        var p = Of(c);
        if (!p) return false;
        p.Fall(jolt);
        return true;
    }
    // the axe lands on whoever stands before him
    public static void Cut(Vector3 from, Vector3 ahead)
    {
        foreach (var p in all)
        {
            if (!p || !p.Ready || p.Down) continue;
            Vector3 to = p.At - from;
            if (Mathf.Abs(to.y) > .6f) continue;
            to.y = 0;
            if (to.magnitude < 1.15f && Vector3.Angle(to, ahead) < 42) p.Wound(null, p.At + Vector3.up * .72f - to.normalized * .15f, to.normalized + Vector3.up * .1f, 50, 1.3f);
        }
    }
    // a paintball only stings
    public void Flinch(Vector3 way) { sting = 1; stung = Vector3.Cross(Vector3.up, new Vector3(way.x, 0, way.z).normalized); }
    float sting;
    Vector3 stung;
    public static void Blast(Vector3 at, float reach, float speed)
    {
        foreach (var p in all)
        {
            if (!p || !p.Ready) continue;
            Vector3 to = p.Middle - at;
            float far = to.magnitude, close = 1 - far / reach;
            if (close < .1f) continue;
            // 00's rocket: 150 of harm at its middle, less further off, and the whole body flies
            Vector3 way = to / Mathf.Max(far, .1f);
            p.Wound(null, p.Middle - way * .12f, way, 150 * close, 1.5f);
            foreach (var q in p.doll.parts.Values) q.body.linearVelocity += (way + Vector3.up * .5f) * (speed * close);
        }
    }
}
