using UnityEngine;
using static DollClips;

// What the ragdoll does with itself, from the dead repo (packages/body/src/behaviors.ts and getup.ts): loose in the air, bracing before it
// lands, curling up while it tumbles, lying still a moment, then pushing itself back up the way it landed.
public class DollActs
{
    public enum Phase { Air, Tumble, Settled, Entry, Rise }
    const float Dt = 1f / 60, BraceAhead = 3, BraceSpeed = 4, SettleSpeed = 1.1f, WritheAmp = .14f, WritheRate = .11f, StandDone = .82f, GetupGain = 3, Interrupt = 3.2f, ShoveFloor = .55f;
    const float PinK = 90, PinC = 14, PinCap = 55, RootK = 42, RootC = 11, RootCap = 34, RootShare = .62f, Room = .9f, WallPad = .12f;
    readonly Doll d;
    readonly float len, settleBeat, rate, writhe;
    public Phase phase = Phase.Air;
    public bool Resting { get; private set; }
    // shot dead: the muscles let go over a second but never quite all the way, or the limbs whip about (dead's behaviors.ts); a shot in the head: at once
    public bool dead, inHead;
    int slack;
    int ticks, still;
    float gp, clearF = 99, clearB = 99;
    bool mirror, hot;
    Clip clip, exit;
    Doll.Pose from;
    Vector3? anchor, target, before;

    static readonly Doll.Pose Sprawl = Shape(Doll.Swing(.55f, -1.15f), Doll.Swing(.3f, .5f), .35f, .9f, .2f, .45f, Doll.Spine(.06f, .16f), Doll.Spine(.04f, .5f), -.25f, -1.05f, -.35f, -.2f);
    static readonly Doll.Pose Spread = Shape(Doll.Swing(.85f, -.75f), Doll.Swing(.85f, .75f), .45f, .45f, .5f, .5f, Doll.Spine(.15f), Doll.Spine(-.15f), -.7f, -.7f, -.35f, -.35f);
    static readonly Doll.Pose Brace = Shape(Doll.Swing(1.15f, -.35f), Doll.Swing(1.15f, .35f), .55f, .55f, .85f, .85f, Doll.Spine(.35f), Doll.Spine(-.55f), -1.1f, -1.1f, -.4f, -.4f);
    static readonly Doll.Pose Protect = Shape(Doll.Swing(1.3f, -.45f), Doll.Swing(1.3f, .45f), 2.3f, 2.3f, 1.2f, 1.2f, Doll.Spine(.5f, .18f), Doll.Spine(-.6f, -.15f), -1.7f, -1.7f, -.5f, -.5f);
    static Doll.Pose Shape(Quaternion sl, Quaternion sr, float el, float er, float hl, float hr, Quaternion spine, Quaternion neck, float kl, float kr, float al, float ar) =>
        new Doll.Pose { shoulder = new[] { sl, sr }, elbow = new[] { el, er }, hip = new[] { Doll.Swing(hl, 0), Doll.Swing(hr, 0) }, spine = spine, neck = neck, knee = new[] { kl, kr }, ankle = new[] { al, ar } };

    public DollActs(Doll doll)
    {
        d = doll;
        len = d.len;
        writhe = Random.value * 6.283f;
        settleBeat = 34 + Random.Range(0, 30);
        rate = 1 + (Random.value - .5f) * .3f;
        mirror = Random.value < .5f;
    }

    Rigidbody B(string n) => d.parts[n].body;
    static bool Ray(Vector3 at, Vector3 dir, float range, out RaycastHit h) => Physics.Raycast(at, dir, out h, range, Feet.World, QueryTriggerInteraction.Ignore);
    void Enter(Phase p) { if (phase == p) return; phase = p; ticks = 0; hot = false; }

    // one 60th of a second; true when he is standing again. wantUp: the player is asking to rise
    public bool Step(bool wantUp)
    {
        ticks++;
        Resting = false;
        d.Leash();
        if (dead)
        {
            float ramp = Mathf.Clamp01(1 - slack++ / 55f) * (inHead ? .5f : 1), core = Mathf.Max(ramp, .3f), arms = Mathf.Max(ramp, .1f);
            d.Apply(mirror ? Sprawl.Mirror() : Sprawl, core * .4f, arms * .35f, core * .3f);
            Resting = true;
            return false;
        }
        var pelvis = B("pelvis");
        Vector3 v = pelvis.linearVelocity, pos = pelvis.position;
        float speed = v.magnitude;
        bool air = !Ray(pos, Vector3.down, .55f * len, out _);
        switch (phase)
        {
            case Phase.Air:
                if (speed > BraceSpeed && Ray(pos, v.normalized, BraceAhead, out _)) d.Apply(Brace, .75f, .9f, .6f);
                else
                {
                    float w = Mathf.Clamp01((ticks - 22) / 20f);
                    d.Apply(Spread, .15f + .03f * w, .05f + .17f * w, .05f + .07f * w);
                }
                if (!air) Enter(speed > SettleSpeed ? Phase.Tumble : Phase.Settled);
                else if (speed < SettleSpeed) { if (++still > 25) Enter(Phase.Settled); }
                else still = 0;
                break;
            case Phase.Tumble:
                d.Apply(Protect, .45f, .55f, .35f);
                if (air) Enter(Phase.Air);
                else if (speed < SettleSpeed) Enter(Phase.Settled);
                break;
            case Phase.Settled: Lie(wantUp, speed); break;
            default: return GetUp();
        }
        return false;
    }

    void Lie(bool wantUp, float speed)
    {
        float w = ticks * WritheRate + writhe;
        var p = Doll.Pose.Lerp(Mathf.Sin(writhe) < 0 ? Sprawl.Mirror() : Sprawl, Sprawl, 0);
        p.spine = Doll.Spine(WritheAmp * Mathf.Sin(w), .7f * WritheAmp * Mathf.Sin(w * .6f + .4f));
        p.neck = Doll.Spine(.6f * WritheAmp * Mathf.Sin(w * 1.7f + 1.1f), WritheAmp * Mathf.Sin(w * .9f + 2.2f));
        p.elbow[0] = .35f + .2f * Mathf.Sin(w * 1.3f);
        p.elbow[1] = .3f + .2f * Mathf.Sin(w * 1.1f + 1.7f);
        p.knee[0] = -.5f + .3f * Mathf.Sin(w * .8f);
        p.knee[1] = -.4f + .3f * Mathf.Sin(w * .8f + 2.4f);
        p.ankle[0] = -.25f + .15f * Mathf.Sin(w * 1.2f);
        p.ankle[1] = -.2f + .15f * Mathf.Sin(w * 1.2f + 1.9f);
        d.Apply(p, .22f, ticks < 16 ? .5f : .08f, .14f);
        if (speed > 2 * SettleSpeed) { Enter(Phase.Tumble); return; }
        // like dead's players, he lies there until you ask him to get up
        Resting = ticks > settleBeat && !wantUp;
        if (ticks <= settleBeat || !wantUp) return;
        // how he landed decides how he gets up
        Transform t = B("pelvis").transform;
        float head = t.up.y, chest = t.forward.y, right = t.right.y;
        bool flip = Mathf.Sin(writhe) < 0;
        exit = SeatedToStand;
        if (head > .55f && chest >= -.25f && chest <= .55f) { clip = exit; mirror = flip; Begin(Phase.Rise); return; }
        float prone = -.5f, supine = head > .55f ? .55f : .5f;
        if (chest < prone) { clip = ProneToKnees; exit = KneesToStand; mirror = flip; }
        else if (chest > supine) { clip = SupineToSeated; mirror = flip; }
        else { clip = SideToSeated; mirror = right < 0; }
        Begin(Phase.Entry);
    }

    void Begin(Phase p) { from = null; anchor = null; target = before = null; gp = 0; Enter(p); }

    bool GetUp()
    {
        // hit again half way up: back down
        Vector3 drive = target.HasValue && before.HasValue ? (target.Value - before.Value) / Dt : Vector3.zero;
        Vector3 pv = B("pelvis").linearVelocity, tv = B("torso").linearVelocity;
        float bar = Interrupt * len, floorBar = bar * ShoveFloor;
        if ((pv - drive).magnitude > bar && pv.magnitude > floorBar || (tv - drive).magnitude > bar && tv.magnitude > floorBar)
        {
            if (hot) { from = null; anchor = null; gp = 0; Enter(Phase.Tumble); return false; }
            hot = true;
        }
        else hot = false;
        float floor = Play();
        if (gp < 1) return false;
        if (phase == Phase.Entry) { clip = exit; Begin(Phase.Rise); return false; }
        var pelvis = B("pelvis");
        bool up = pelvis.position.y - floor > StandDone * len;
        return pelvis.transform.up.y > .9f && up && pelvis.angularVelocity.magnitude < 2.2f || ticks > clip.ticks + 60;
    }

    float Play()
    {
        from ??= d.Read();
        bool entry = phase == Phase.Entry;
        if (ticks > (entry ? 22 : 0)) gp = Mathf.Min(1, gp + rate * (entry ? 1 + .15f / len : 1) / (clip.ticks * Mathf.Sqrt(len)));
        Key[] k = clip.keys;
        int i = 0;
        while (i < k.Length - 2 && k[i + 1].p < gp) i++;
        Key a = k[i], b = k[i + 1];
        float t = Ik.Smooth((gp - a.p) / (b.p - a.p)), blend = Mathf.Min(1, gp / .12f);
        float N(float x, float y) => Mathf.Lerp(x, y, t);
        var pose = Doll.Pose.Lerp(a.pose, b.pose, t);
        if (mirror) pose = pose.Mirror();
        if (blend < 1) pose = Doll.Pose.Lerp(from, pose, Ik.Smooth(blend));
        d.Apply(pose, N(a.core, b.core), N(a.arms, b.arms), N(a.legs, b.legs), GetupGain);
        int grip = t < .5f ? a.grip : b.grip;
        float handL = N(a.handL, b.handL), handR = N(a.handR, b.handR);
        if (mirror) { (handL, handR) = (handR, handL); grip = (grip & 1) << 1 | (grip & 2) >> 1; }

        Vector3 at = clip.feet ? (B("footL").position + B("footR").position) / 2 : B("pelvis").position;
        float floor = Ray(at + Vector3.up * .3f, Vector3.down, 1.7f, out var h) ? h.point.y : at.y - .05f;
        Vector3 fwd = B("pelvis").transform.up;
        fwd.y = 0;
        if (fwd.magnitude < 1e-3f) { fwd = B("pelvis").transform.forward; fwd.y = 0; }
        fwd = fwd.sqrMagnitude < 1e-6f ? Vector3.forward : fwd.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        if (!anchor.HasValue)
        {
            anchor = new Vector3(at.x, floor, at.z);
            Vector3 probe = new Vector3(at.x, floor + .45f * len, at.z);
            float Clear(Vector3 way) => Ray(probe, way, Room * len, out var w) && Mathf.Abs(w.normal.y) < .5f ? Mathf.Max(0, w.distance - WallPad * len) : 99;
            clearF = Clear(fwd);
            clearB = Clear(-fwd);
        }
        Vector3 an = anchor.Value;
        float Fit(float x) => Mathf.Min(clearF, Mathf.Max(-clearB, x));
        float handY = floor + .06f * len, hf = Fit(N(a.handFwd, b.handFwd) * len), wide = N(a.handWide, b.handWide) * len;
        void Reach(string part, float side, float w, bool planted)
        {
            Vector3 p = planted ? B(part).position : an + fwd * hf + right * (side * wide);
            p.y = handY;
            Pin(part, p, w);
        }
        Reach("foreArmL", -1, handL, (grip & 1) != 0);
        Reach("foreArmR", 1, handR, (grip & 2) != 0);
        Foot("footL", mirror ? clip.trail : clip.lead, -.11f * len, an, fwd, right, floor);
        Foot("footR", mirror ? clip.lead : clip.trail, .11f * len, an, fwd, right, floor);
        before = target;
        float root = N(a.root, b.root), rootUp = N(a.rootUp, b.rootUp) * len, rootFwd = N(a.rootFwd, b.rootFwd) * len;
        if (root > 0)
        {
            var pel = B("pelvis");
            Vector3 to = an + fwd * Fit(rootFwd);
            to.y = floor + rootUp;
            target = to;
            float hold = d.mass * 9.81f * root, m = pel.mass;
            Vector3 acc = Vector3.ClampMagnitude((to - pel.position) * (RootK / len) - pel.linearVelocity * (RootC / len), RootCap);
            pel.AddForce(acc * (m * root * Dt) + Vector3.up * (hold * RootShare * Dt), ForceMode.Impulse);
            var tor = B("torso");
            Vector3 chest = an + fwd * Fit(rootFwd + N(a.chestFwd, b.chestFwd) * len);
            chest.y = floor + rootUp + N(a.chestUp, b.chestUp) * len;
            tor.AddForce(((chest - tor.position) * RootK - tor.linearVelocity * RootC) * (tor.mass * root * Dt) + Vector3.up * (hold * (1 - RootShare) * Dt), ForceMode.Impulse);
        }
        else target = null;
        Balance(N(a.upright, b.upright));
        return floor;
    }

    void Pin(string part, Vector3 to, float w)
    {
        if (w <= 0) return;
        var b = B(part);
        Vector3 acc = Vector3.ClampMagnitude((to - b.position) * (PinK / len) - b.linearVelocity * (PinC / len), PinCap);
        b.AddForce(acc * (b.mass * w * Dt), ForceMode.Impulse);
    }

    void Foot(string part, Step s, float side, Vector3 an, Vector3 fwd, Vector3 right, float floor)
    {
        var grip = d.parts[part].shape.sharedMaterial;
        bool moving = s != null && gp >= s.from && gp <= s.to;
        grip.dynamicFriction = grip.staticFriction = moving ? .15f : 1.1f;
        if (!moving) return;
        float u = (gp - s.from) / (s.to - s.from);
        Vector3 to = an + fwd * (Mathf.Lerp(s.atFrom, s.atTo, Ik.Smooth(u)) * len) + right * side;
        to.y = floor + .035f * len + 4 * u * (1 - u) * .13f * len;
        Pin(part, to, Mathf.Min(1, u < .15f ? u / .15f : u > .85f ? (1 - u) / .15f + .35f : 1));
    }

    // a bounded nudge towards upright, never enough to lift him on its own
    void Balance(float gain)
    {
        Vector3 up = B("pelvis").transform.up;
        if (gain <= 0 || up.y < 0) return;
        float moment = d.mass / 80 * len * len, g = 26 * gain * .9f * moment * Dt, c = 5.5f * .9f * moment * Dt;
        foreach (string n in new[] { "pelvis", "torso" })
        {
            Vector3 w = B(n).angularVelocity;
            B(n).AddTorque(new Vector3(-up.z * g - w.x * c, -w.y * c * .3f, up.x * g - w.z * c), ForceMode.Impulse);
        }
    }
}
