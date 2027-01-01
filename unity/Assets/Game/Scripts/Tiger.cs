using UnityEngine;

// The white tiger: stands about until somebody gets on, then goes where the stick says. Walks, trots, gallops and leaps (blender/tiger.py);
// a paw that carries weight stays where it came down, on whatever ground is there.
public partial class Tiger : MonoBehaviour
{
    public static Tiger Main;
    public Transform[] bones;
    public Transform frame;
    public SkinnedMeshRenderer skin;
    public Transform shade;
    public TextAsset file;
    // where a second rider touches it (Editor/Pillions.cs); the first one's places are in the file
    public string[] moreNames;
    public CatMoves.Spot[] more;
    public CapsuleCollider trunk, sitter;

    // as large as Axe's (blender/tiger.py makes it so); what is measured on its body goes by this
    public const float Big = 1.5f;
    public const float Walk = 1.95f, Trot = 4, Gallop = 11.6f, Reach = 2.4f;
    const float Leap = 5.9f, Gravity = 13, Crouch = .12f, StepUp = .65f;
    static readonly string[] order = { "idle", "prowl", "walk", "trot", "run" };
    static readonly string[] legs = { "l_{0}", "r_{0}", "l_{0}Front", "r_{0}Front" };

    public CatMoves moves { get; private set; }
    public Player Rider { get; private set; }
    public Vector3 At { get; private set; }
    public float Yaw { get; private set; }
    public float Speed { get; private set; }
    public float Up { get; private set; }
    public bool Airborne { get; private set; }
    public float Bend { get; private set; }
    public string Doing => act != null ? act.name : null;
    public Vector3 Going => Quaternion.Euler(0, Yaw, 0) * Vector3.forward * Speed + Vector3.up * (Airborne ? Up : 0);

    CatMoves.Clip act;
    float actAt, actW, phase, air, still, ready, since, pitch, roll, height, squash, squashing, turning, glance, drop, landed, idleAt, coyote, first;
    bool struck, settled;
    Matrix4x4[] binds;
    Transform jaw, head;
    Transform[] spine, neck;

    class Leg
    {
        public Transform hip, knee, ankle, toe;
        // the toe's height over flat ground when it stands
        public float rest;
        public bool held;
        public Vector3 at, off, from;
        public float step = 1;
        // for the checks: how far it moved while it stood, and how far over or under the ground it is
        public float slid, gap;
    }
    readonly Leg[] leg = new Leg[4];

    Transform B(string n) { foreach (var b in bones) if (b.name == n) return b; throw new System.Exception("the tiger has no " + n); }

    public void Setup()
    {
        if (moves != null) return;
        if (!ghost) Main = this;
        moves = new CatMoves(file.bytes, bones.Length);
        for (int i = 0; more != null && i < more.Length; i++) moves.spots[moreNames[i]] = more[i];
        binds = skin.sharedMesh.bindposes;
        jaw = B("c_jaw_00"); head = B("c_head_00");
        spine = new[] { B("c_spine_00"), B("c_spine_01"), B("c_spine_02"), B("c_spine_03") };
        neck = new[] { B("c_neck_00"), B("c_neck_01"), B("c_neck_02"), head };
        for (int i = 0; i < 4; i++)
        {
            Transform L(string part) => B(string.Format(legs[i], part) + "_00");
            leg[i] = new Leg { hip = L("femurRibbon"), knee = L("tibiaRibbon"), ankle = L("foot"), toe = L("toes") };
            leg[i].rest = (i < 2 ? .0536f : .0395f) * Big;
        }
        Place(transform.position, transform.eulerAngles.y);
    }

    void Start() { Setup(); }

    public void Place(Vector3 at, float yaw)
    {
        At = at; Yaw = yaw; Speed = Up = 0; Airborne = false; act = null; actW = air = 0;
        if (Ground(at, 1.2f, out var h)) At = h.point;
        height = At.y;
        settled = false;
        foreach (var l in leg) if (l != null) l.held = false;
        Lie(0, true);
    }

    static readonly RaycastHit[] rays = new RaycastHit[1];
    public static bool Ground(Vector3 at, float over, out RaycastHit h)
    {
        bool hit = Physics.Raycast(at + Vector3.up * over, Vector3.down, out h, over + 1.6f, Feet.World, QueryTriggerInteraction.Ignore) && h.normal.y > .3f;
        // the open ground is never missed
        float low = Land.H(at.x, at.z);
        if (hit && h.point.y >= low - .02f) return true;
        if (at.y + over < low - 1 || at.y - low > 1.6f) return hit;
        h.point = new Vector3(at.x, low, at.z);
        const float e = .3f;
        h.normal = new Vector3(Land.H(at.x - e, at.z) - Land.H(at.x + e, at.z), 2 * e, Land.H(at.x, at.z - e) - Land.H(at.x, at.z + e)).normalized;
        return true;
    }

    // ---- getting on and off
    public bool Near(Vector3 p) { Vector3 d = p - At; float up = Mathf.Abs(d.y); d.y = 0; return !Rider && up < 1.2f && d.magnitude < Reach; }
    // how far behind the first rider the second one sits (m)
    public const float Second = .53f;
    public Vector3 Over => At + Vector3.up * 2.05f;
    public void Mount(Player p) { Rider = p; since = 0; waits = false; }
    public void Leave() { Rider = null; waits = false; }
    // somebody is on his way to its side
    bool waits, jumped;
    public void Wait(bool on) => waits = on;

    // somebody on foot does not walk through it
    public bool Aside(CapsuleCollider who, Vector3 at, out Vector3 push)
    {
        push = Vector3.zero;
        if (Rider || (at - At).sqrMagnitude > 16) return false;
        Vector3 way = Vector3.zero;
        float deep = 0;
        if (Mathf.Abs(at.y - At.y) < 1.1f)
        {
            // seen from above: its trunk, and its neck and head wherever it looks; his head is wider than what else he is measured by
            float wide = who.radius + .18f, half = trunk.height / 2 - trunk.radius;
            Vector3 ahead = Quaternion.Euler(0, Yaw, 0) * Vector3.forward, mid = At + ahead * trunk.center.z;
            void Meets(Vector3 a, Vector3 b, float thick)
            {
                Vector3 p = at;
                a.y = b.y = p.y = 0;
                Vector3 l = b - a, off = p - (a + l * Mathf.Clamp01(Vector3.Dot(p - a, l) / Mathf.Max(l.sqrMagnitude, 1e-4f)));
                float d = wide + thick - off.magnitude;
                if (d > deep) { deep = d; way = off; }
            }
            Meets(mid - ahead * half, mid + ahead * half, trunk.radius);
            Meets(neck[0].position, head.position + Quaternion.Euler(0, Yaw + glance, 0) * Vector3.forward * (.17f * Big), .16f * Big);
            if (deep <= 0) return false;
        }
        else if (!Physics.ComputePenetration(who, at, Quaternion.identity, trunk, transform.position, transform.rotation, out way, out deep)) return false;
        way.y = 0;
        if (way.sqrMagnitude < .04f) way = (at - At) * .1f + transform.right * .01f;
        push = way.normalized * deep;
        push.y = 0;
        return true;
    }

    void Update()
    {
        if (Rider || ghost) return;
        Go(Vector3.zero, 0, false, Time.deltaTime);
        if ((look -= Time.deltaTime) > 0 || waits || !Player.Main) return;
        look = 1;
        Vector3 him = Player.Main.transform.position;
        if ((him - At).sqrMagnitude > Lost * Lost) Turn_up(him, Player.Main.cam.Yaw);
    }

    // left far behind it finds him again: it stands on open ground a little way behind his back
    const float Lost = 55;
    float look;
    static readonly System.Collections.Generic.List<Land.Spot> plots = new System.Collections.Generic.List<Land.Spot>();
    public bool Turn_up(Vector3 him, float away)
    {
        // (it is large: in thick forest there is not much room for it)
        for (int i = 0; i < 48; i++)
        {
            float a = (away + 180 + Random.Range(-60f, 60f)) * Mathf.Deg2Rad, d = Random.Range(9f, 14f);
            Vector3 p = new Vector3(him.x + Mathf.Sin(a) * d, 0, him.z + Mathf.Cos(a) * d);
            if (!Open(p)) continue;
            Place(new Vector3(p.x, Land.H(p.x, p.z), p.z), Quaternion.LookRotation(new Vector3(him.x - p.x, 0, him.z - p.z)).eulerAngles.y);
            return true;
        }
        return false;
    }
    // no building, no trunk, nothing solid and no steep bank there
    public static bool Open(Vector3 p)
    {
        Land.Near(p.x, p.z, 2.5f, plots);
        if (plots.Count > 0) return false;
        int i = Mathf.FloorToInt(p.x / Land.TreeCell), j = Mathf.FloorToInt(p.z / Land.TreeCell);
        for (int q = 0; q < 9; q++) { var t = Land.TreeAt(i + q % 3 - 1, j + q / 3 - 1); if (t.here && (t.at - new Vector2(p.x, p.z)).magnitude < 2.3f) return false; }
        float h = Land.H(p.x, p.z);
        for (int k = 0; k < 4; k++) if (Mathf.Abs(Land.H(p.x + (k < 2 ? k * 2 - 1 : 0), p.z + (k > 1 ? k * 2 - 5 : 0)) - h) > .3f) return false;
        foreach (var c in Physics.OverlapCapsule(new Vector3(p.x, h + 1.15f, p.z - 1), new Vector3(p.x, h + 1.15f, p.z + 1), .65f, Feet.World, QueryTriggerInteraction.Ignore)) if (!Named.Ground(c)) return false;
        return true;
    }

    public bool Strike() { if (act != null || Airborne) return false; act = moves.clips["strike"]; actAt = 0; struck = false; return true; }
    public bool Roar() { if (act != null || Airborne || Speed > .5f) return false; act = moves.clips["roar"]; actAt = 0; struck = true; return true; }

    // want: the way in the world to go; pace: how fast (m/s)
    public void Go(Vector3 want, float pace, bool jump, float dt)
    {
        Setup();
        if (dt <= 0) return;
        since += dt; landed += dt;
        // the pounce and the roar are done standing
        if (act != null) { pace = act.name == "strike" ? Mathf.Min(pace, Walk) : 0; if (act.name == "strike" && actAt < .51f) { pace = 5; want = Quaternion.Euler(0, Yaw, 0) * Vector3.forward; } }
        want.y = 0;
        bool goes = pace > .05f && want.sqrMagnitude > 1e-4f;
        float off = goes ? Mathf.DeltaAngle(Yaw, Quaternion.LookRotation(want).eulerAngles.y) : 0;
        // what stands right before it takes from its pace all that would go into it: it comes to rest there, or goes along it, and does not run
        // up against it anew in every picture
        float free = 1;
        if (goes && !Airborne)
        {
            Vector3 nose = Quaternion.Euler(0, Yaw, 0) * Vector3.forward, back = Walls(At + nose * .05f);
            float into = back.sqrMagnitude > 1e-8f ? Mathf.Max(0, -Vector3.Dot(back.normalized, nose)) : 0;
            if (into > .15f) free = into > .95f ? 0 : 1 - into * into;
        }
        // it does not spin on the spot: it walks round, and the faster it goes the wider
        float most = Mathf.Lerp(120, 85, Speed / Gallop) * (Airborne ? .35f : 1) * Mathf.Clamp01(Mathf.Max(.25f + Speed / Walk * .75f, free < 1 ? .6f : 0));
        float rate = Mathf.Clamp(off * 4, -most, most);
        turning += (rate - turning) * Ik.Ease(.11f, dt);
        if (!goes && Mathf.Abs(turning) < 1) turning = 0;
        // (held up by something it still turns away from it)
        Yaw += turning * Mathf.Clamp01(Speed / .5f + (Airborne || free < 1 ? 1 : 0)) * dt;
        float sharp = Mathf.Clamp01((Mathf.Abs(off) - 50) / 90);
        float aim = goes ? Mathf.Lerp(pace, Mathf.Min(pace, Trot * .7f), sharp) * free : 0;
        if (!Airborne) Speed = Mathf.MoveTowards(Speed, aim, (aim > Speed ? Mathf.Lerp(6.5f, 11, Speed / Trot) : Mathf.Lerp(6, 14, Speed / Gallop)) * dt);
        if (Speed < .02f && !goes) Speed = 0;

        // the leap: down into the legs first, then off
        bool now = jump && !jumped;
        jumped = jump;
        if (now && !Airborne && ready <= 0 && act == null && landed > .12f) ready = Crouch;
        if (ready > 0 && (ready -= dt) <= 0)
        {
            Airborne = true; Up = Leap; first = Leap; ready = 0;
            if (goes) Speed = Mathf.Max(Speed, 3.2f);
            foreach (var l in leg) l.held = false;
        }
        Vector3 way = Quaternion.Euler(0, Yaw, 0) * Vector3.forward, at = At;
        // short steps, so that it runs through nothing however slow the frame is
        float far = Speed * dt;
        int n = Mathf.Max(1, Mathf.CeilToInt(far / .12f));
        for (int i = 0; i < n; i++)
        {
            Vector3 was = at;
            at += way * (far / n);
            Vector3 aside = Walls(at);
            at += aside;
            if (aside != Vector3.zero) { float lost = Vector3.Dot(aside, way); if (lost < 0 && Speed > aim) Speed = Mathf.Max(aim, Speed + lost / dt * .5f); }
            // a bank or a step too high for it is a wall
            if (!Airborne && Ground(at + way * (.55f * Big), 2, out var front) && front.point.y > height + StepUp + .25f && front.normal.y < .75f) { at = was; Speed = 0; break; }
        }
        Fall(ref at, jump, dt);
        At = at;
        Lie(dt, false);
        Pose(dt);
    }

    void Fall(ref Vector3 at, bool jump, float dt)
    {
        Vector3 way = Quaternion.Euler(0, Yaw, 0) * Vector3.forward;
        at.y = Airborne ? at.y : height;
        bool f = Ground(at + way * (.5f * Big), 1, out var a), b = Ground(at - way * (.42f * Big), 1, out var c), m = Ground(at, 1, out var o);
        float floor = f && b ? (a.point.y + c.point.y) / 2 : m ? o.point.y : f ? a.point.y : b ? c.point.y : float.NegativeInfinity;
        if (m) floor = Mathf.Max(floor, o.point.y - .12f);
        if (!Airborne)
        {
            if (floor < height - .75f || float.IsNegativeInfinity(floor)) { Airborne = true; Up = 0; first = Leap; foreach (var l in leg) l.held = false; }
            else { height += (floor - height) * Ik.Ease(.045f, dt); at.y = height; return; }
        }
        Up -= Gravity * (jump && Up > 0 ? .78f : 1) * dt;
        at.y += Up * dt;
        if (Up <= 0 && at.y <= floor)
        {
            Airborne = false;
            squashing = Mathf.Max(-3, Up * .36f);
            landed = 0;
            at.y = height = floor;
            Up = 0;
            // the front paws come down first: the round goes on from there
            phase = .55f;
        }
        else height = at.y;
    }

    // how it lies over the ground
    void Lie(float dt, bool now)
    {
        Vector3 way = Quaternion.Euler(0, Yaw, 0) * Vector3.forward, side = Quaternion.Euler(0, Yaw, 0) * Vector3.right;
        float p = 0, r = 0;
        if (Airborne) p = -Mathf.Clamp(Up * 3.4f, -24, 17);
        else
        {
            if (Ground(At + way * (.5f * Big), 1.1f, out var a) && Ground(At - way * (.42f * Big), 1.1f, out var b)) p = -Mathf.Atan2(a.point.y - b.point.y, .92f * Big) * Mathf.Rad2Deg * .92f;
            if (Ground(At + side * (.2f * Big), 1.1f, out var c) && Ground(At - side * (.2f * Big), 1.1f, out var d)) r = Mathf.Atan2(c.point.y - d.point.y, .4f * Big) * Mathf.Rad2Deg * .45f;
            // it leans into its turns
            r -= Mathf.Clamp(turning * Speed * .0105f, -11, 11);
        }
        float k = now ? 1 : Ik.Ease(Airborne ? .12f : .07f, dt);
        pitch += (Mathf.Clamp(p, -42, 42) - pitch) * k;
        roll += (Mathf.Clamp(r, -20, 20) - roll) * k;
        squashing += ((ready > 0 ? -.13f * Big : 0) - squash) * 260 * dt - squashing * Mathf.Min(1, 21 * dt);
        squash = Mathf.Clamp(squash + squashing * dt, -.16f * Big, .05f * Big);
        transform.SetPositionAndRotation(At, Quaternion.Euler(0, Yaw, 0));
        frame.localRotation = Quaternion.Euler(pitch, 0, roll);
        frame.localPosition = Vector3.up * (squash - drop);
        if (shade)
        {
            shade.gameObject.SetActive(!Airborne);
            if (Ground(At, .8f, out var g)) shade.SetPositionAndRotation(g.point + g.normal * .012f, Quaternion.LookRotation(-g.normal, way));
        }
    }

    // trunks, walls and people's height under a lintel
    readonly Collider[] near = new Collider[16];
    Vector3 Walls(Vector3 at)
    {
        Quaternion q = Quaternion.Euler(0, Yaw, 0);
        Vector3 all = Vector3.zero;
        float lift = Airborne ? 0 : height - at.y;
        for (int turn = 0; turn < 2; turn++)
        {
            Vector3 push = Vector3.zero;
            for (int which = 0; which < (Rider ? 2 : 1); which++)
            {
                var c = which == 0 ? trunk : sitter;
                Vector3 p = at + all + Vector3.up * lift, axis = c.direction == 2 ? q * Vector3.forward : Vector3.up, mid = p + q * c.center;
                float half = c.height / 2 - c.radius;
                int n = Physics.OverlapCapsuleNonAlloc(mid - axis * half, mid + axis * half, c.radius, near, Feet.World, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    if (Named.Ground(near[i])) continue;
                    if (!Physics.ComputePenetration(c, p, q, near[i], near[i].transform.position, near[i].transform.rotation, out var way, out float deep)) continue;
                    // what it can step on lies under it, not in its way
                    if (way.y > .72f) continue;
                    way.y = 0;
                    // (only as far as nothing else has pushed it that way already)
                    if (way.sqrMagnitude > .04f) { way.Normalize(); push += way * Mathf.Max(0, deep - Vector3.Dot(push, way)); }
                }
            }
            if (push.sqrMagnitude < 1e-8f) break;
            all += Vector3.ClampMagnitude(push, .25f);
        }
        return all;
    }

    // ---- the pose
    void Pose(float dt)
    {
        var c = moves.clips;
        // between which two of its gaits it goes; the change is quick, for half a trot and half a gallop is neither
        int g = 0;
        while (g < order.Length - 2 && Speed > c[order[g + 1]].speed) g++;
        CatMoves.Clip a = c[order[g]], b = c[order[g + 1]];
        float w = Mathf.Clamp01((Speed - a.speed) / (b.speed - a.speed));
        w = g == 0 ? Ik.Smooth(w * 1.6f) : Ik.Smooth((w - .3f) / .4f);
        float ground = Mathf.Lerp(a.speed, b.speed, w), length = g == 0 ? b.length : Mathf.Lerp(a.length, b.length, w);
        if (g == 0) ground = b.speed;
        if (Speed > 0) phase = Mathf.Repeat(phase + dt * Mathf.Clamp(Speed / Mathf.Max(ground, .05f), .25f, 2.2f) / length, 1);
        idleAt = Mathf.Repeat(idleAt + dt / c["idle"].length, 1);
        air = Mathf.MoveTowards(air, Airborne ? 1 : 0, dt / (Airborne ? .09f : Speed > 2 ? .07f : .16f));
        if (act != null)
        {
            actAt += dt / act.length;
            if (act.name == "strike" && !struck && actAt > .44f) { struck = true; Bite(); }
            if (actAt >= 1) { act = null; }
            else last = act;
        }
        actW = Mathf.MoveTowards(actW, act != null && actAt < .84f ? 1 : 0, dt / (act != null && actAt < .5f ? .13f : .26f));
        moves.Clear();
        float round = (1 - Ik.Smooth(actW)) * (1 - Ik.Smooth(air));
        // the face breathes and blinks always; Add leaves the bones no other move has to the idle alone
        moves.Add(c["idle"], idleAt, Mathf.Max(g == 0 ? (1 - w) * round : 0, 1e-4f), true);
        if (g > 0) moves.Add(a, phase, (1 - w) * round, true);
        moves.Add(b, phase, w * round, true);
        if (air > 0)
        {
            // in the leap the gallop's own flight, as far through as the flight is
            float t = Mathf.Clamp01(.5f * (1 - Up / first));
            moves.Add(c["run"], Mathf.Lerp(.27f, .53f, Airborne ? t : 1), Ik.Smooth(air) * (1 - Ik.Smooth(actW)), true);
        }
        if (actW > 0 && last != null) moves.Add(last, act != null ? actAt : 1, Ik.Smooth(actW), false);
        moves.Write(bones);
        Turned(dt);
        Paws(dt);
    }
    CatMoves.Clip last;

    // the back bends the way it turns, the head goes first; standing about it looks at who comes near
    void Turned(float dt)
    {
        Vector3 up = frame.up;
        float to = Mathf.Clamp(turning * .24f, -26, 26);
        Bend += (to - Bend) * Ik.Ease(.1f, dt);
        float look = Mathf.Clamp(turning * .2f, -22, 22);
        if (!Rider && !ridden && Player.Main && act == null)
        {
            Vector3 d = Player.Main.transform.position - At;
            float round = Mathf.DeltaAngle(Yaw, Quaternion.LookRotation(new Vector3(d.x, 0, d.z) + Vector3.forward * 1e-4f).eulerAngles.y);
            if (d.magnitude < 7 && Mathf.Abs(round) < 125) look = Mathf.Clamp(round, -58, 58);
        }
        glance += (look - glance) * Ik.Ease(Rider ? .12f : .5f, dt);
        foreach (var s in spine) Ik.Turn(s, up, Bend / 4);
        foreach (var n in neck) Ik.Turn(n, up, glance / 4);
        // its mouth: a little open when it runs, wide in a roar
        float open = Mathf.Clamp01((Speed - 4) / 4) * 5;
        if (last != null && actW > 0) open = Mathf.Lerp(open, last.name == "roar" ? 26 * Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((actAt - .28f) / .6f) * Mathf.PI) * 2.2f) : 20 * Mathf.Clamp01(1 - Mathf.Abs(actAt - .3f) * 4), actW);
        if (open > 0) Ik.Turn(jaw, head.parent ? frame.right : Vector3.right, open);
    }

    // each paw on the ground that is really there
    void Paws(float dt)
    {
        // how much lower the hips must come for the leg that needs it most; below nothing: how much higher they could go
        float need = -9, on = 1 - Ik.Smooth(air);
        bool one = false;
        foreach (var l in leg) one |= l.step < 1;
        for (int i = 0; i < 4; i++)
        {
            var l = leg[i];
            Vector3 toe = l.toe.position;
            l.slid = 0;
            if (on <= 0) { l.held = false; l.off = Vector3.zero; l.step = 1; l.gap = 0; continue; }
            float lift = Mathf.Max(0, frame.InverseTransformPoint(toe).y - l.rest);
            bool down = moves.Down[i] > .5f && !Airborne;
            Vector3 flat = new Vector3(toe.x, 0, toe.z);
            if (down && !l.held) { l.held = true; l.at = flat + l.off; l.step = 1; }
            Vector3 stray = l.at - flat;
            if (l.held && (!down || stray.magnitude > (Speed > 4 ? .45f : .34f) * Big)) { l.held = false; l.off = stray; }
            // standing, a paw left behind steps up, one after the other
            if (l.held && Speed == 0 && actW <= 0 && l.step >= 1 && !one && stray.magnitude > .05f * Big) { l.from = l.at; l.step = 0; one = true; }
            Vector3 spot;
            if (l.step < 1)
            {
                l.step = Mathf.Min(1, l.step + dt / .42f);
                l.at = Vector3.Lerp(l.from, flat, Ik.Smooth(l.step));
                lift += Mathf.Sin(l.step * Mathf.PI) * .045f * Big;
                spot = l.at;
            }
            else if (l.held) spot = l.at;
            else { l.off *= Mathf.Exp(-9 * dt); spot = flat + l.off; }
            bool hit = Ground(new Vector3(spot.x, At.y, spot.z), 1.1f, out var g);
            if (!hit || Mathf.Abs(g.point.y - At.y) > 1.05f) { l.gap = 0; continue; }
            Quaternion tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(frame.up, g.normal), Mathf.Clamp01(1 - lift / (.12f * Big)) * on);
            Vector3 want = new Vector3(spot.x, g.point.y, spot.z) + g.normal * l.rest + Vector3.up * lift;
            want = Vector3.Lerp(toe, want, on);
            Vector3 ankle = want + tilt * (l.ankle.position - toe), knee = l.knee.position - (l.hip.position + l.ankle.position) / 2;
            Quaternion turn = tilt * l.ankle.rotation;
            float leg_ = Vector3.Distance(l.hip.position, l.knee.position) + Vector3.Distance(l.knee.position, l.ankle.position);
            if (l.held) need = Mathf.Max(need, Vector3.Distance(l.hip.position, ankle) - leg_ * .975f);
            Ik.TwoBone(l.hip, l.knee, l.ankle, ankle, knee);
            l.ankle.rotation = turn;
            if (l.held) l.slid = new Vector2(l.toe.position.x - l.at.x, l.toe.position.z - l.at.z).magnitude;
            l.gap = l.toe.position.y - (g.point.y + g.normal.y * l.rest) - lift * on;
        }
        // a leg too short for its hole takes the body down
        // (it settles at one height: let up as soon as no leg was short it went up and down with every picture, and a nearly straight knee
        // flicks to and fro by centimetres for that)
        drop += (Mathf.Clamp(drop + need, 0, .17f * Big) - drop) * Ik.Ease(Speed < .1f ? .12f : need > 0 ? .05f : .35f, dt);
    }
    public float Slid(int i) => leg[i].slid;
    public float Gap(int i) => leg[i].gap;
    public bool Stands(int i) => leg[i].held && leg[i].step >= 1;
    public Vector3 Toe(int i) => leg[i].toe.position;

    // the pounce lands: people before it go down, small things fly
    void Bite()
    {
        Vector3 at = head.position + transform.forward * .5f;
        Person.Blast(at, 1.9f, 3.4f);
        if (Rider) Rider.Cuts(head.position - transform.forward * .5f, transform.forward, 1.9f, .45f, 60);
        Loose.Blast(at, 1.2f);
        if (Rider) Rider.cam.Shake(.05f);
    }

    // ---- where it is touched: a place on its hide, and which way the hide faces there
    public Vector3 Touch(string name, out Vector3 face)
    {
        var s = moves.spots[name];
        Vector3 p = Vector3.zero, n = Vector3.zero;
        for (int i = 0; i < s.share.Length; i++)
            for (int k = i * 4; k < i * 4 + 4; k++)
            {
                if (s.weight[k] <= 0) continue;
                int b = s.bone[k];
                Matrix4x4 m = bones[b].localToWorldMatrix * binds[b];
                float w = s.share[i] * s.weight[k];
                p += m.MultiplyPoint3x4(s.at[i]) * w;
                n += m.MultiplyVector(s.face[i]) * w;
            }
        face = n.normalized;
        return p;
    }
}
