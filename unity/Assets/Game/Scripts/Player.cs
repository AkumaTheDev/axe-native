using UnityEngine;

public partial class Player : MonoBehaviour
{
    public static Player Main;
    public Transform axeHead;
    public Renderer axe;
    public ParticleSystem chips;
    public Hud hud;
    public FollowCam cam;
    public Body body;
    public Marker marker;
    public Shots shots;
    public Bombs bombs;
    public Boomerang boom;
    public Delivery boxes;
    public World world;
    // a fall from this high (m) takes him off his feet; any less he lands on them, as 00 does
    public const float HighFall = 18;
    const float Rim = .9f;
    CapsuleCollider mover;
    SphereCollider shoe;
    readonly Collider[] near = new Collider[16];
    float cooldown, down, falling;
    bool stoodUp;
    ChopTree target;
    // with a box in his hands what he held hangs at his belt
    public bool Laden => body.moves != null && body.moves.Laden;
    public bool GunOut => body.armed && !Laden;
    // nothing in his hands: fire punches
    public bool Bare => body.bare && !Laden;
    enum Holds { Axe, Marker, Rifle, Rocket, Fists, Spark }
    // the way the weapon button goes round: the thrown axe comes right after the axe
    static readonly Holds[] Round_ = { Holds.Axe, Holds.Spark, Holds.Marker, Holds.Rifle, Holds.Rocket, Holds.Fists };
    Holds holds;
    // which of them he has in his hands, for the button that uses it
    public int Weapon => Aboard ? 7 : Rides ? 5 : body.spark ? 6 : (int)(body.bare ? Holds.Fists : body.armed ? Holds.Marker + body.which : Holds.Axe);
    public bool Down => body.Down;

    void Awake() { Main = this; }

    void Start()
    {
        Application.targetFrameRate = 60;
        Time.fixedDeltaTime = 1f / 60;
        mover = GetComponent<CapsuleCollider>();
        Sfx.Warm();
        // so that nothing stops for a moment when it is first seen
        Shader.WarmupAllShaders();
        Hold(Holds.Axe);
    }

    void Hold(Holds what)
    {
        holds = what;
        body.bare = what == Holds.Fists;
        axe.enabled = what == Holds.Axe;
        body.Take(what >= Holds.Marker && what <= Holds.Rocket ? what - Holds.Marker : -1);
        boom.Hold(what == Holds.Spark);
    }

    // something hit him, or he fell from high up
    public void Knock(Vector3 jolt)
    {
        if (body.Down || cooldown > 0) return;
        bombs.Drop();
        boxes.Drop();
        Unseat();
        body.Fall(body.flight.across + Vector3.up * body.flight.up, jolt);
        cooldown = 3;
        cam.Shake(.04f);
    }

    void FixedUpdate()
    {
        if (!body.Down) return;
        // getting up is something you ask for: the stick or any button
        if (body.Step(hud.Stick.magnitude > .25f || hud.Any)) stoodUp = true;
    }

    void Rise()
    {
        stoodUp = false;
        Up_();
        body.Stand(out var at, out float yaw);
        transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        body.moves.Place(at, yaw);
        body.flight.Read(body.moves);
    }

    // his axe, fist or boomerang on another player
    public bool Cuts(Vector3 from, Vector3 way, float far, float thick, float harm, bool blood = true)
    {
        if (!Online.Main) return false;
        var o = Online.Main.Met(from, way, far, thick, out var at, out int limb);
        if (o == null) return false;
        Online.Main.Strike(o, at, way, harm, blood, limb);
        return true;
    }

    void Update() { long since = Shares.Clock; Live(); Shares.Add("player", since); }
    void Live()
    {
        Mend(Time.deltaTime);
        if (stoodUp) Rise();
        cooldown -= Time.deltaTime;
        bool down = body.Down;
        boxes.Tick(Time.deltaTime);
        cam.Turn((GunOut || boom.phase == Boomerang.Phase.Draws || boom.phase == Boomerang.Phase.Throws) && !down, hud.Aim);
        if (body.spark) boom.Tick(hud.Held("square"), !down && !Laden && !Rides && !body.moves.Holds && body.moves.ThrowStage == 0, Mathf.Min(Time.deltaTime, 1f / 20));
        body.look = cam.Look;
        if (down)
        {
            // the empty shell follows the body, so everything that looks for him finds him
            Vector3 p = body.doll.Pelvis.position;
            if (Physics.Raycast(p, Vector3.down, out var g, 2, Feet.World)) p = g.point;
            transform.position = Vector3.Lerp(transform.position, p, 1 - Mathf.Pow(.75f, Time.deltaTime * 60));
            return;
        }
        if (place > 0 && trip != Trip.None && !rides) Spill();
        if (behind && !Held_) Lost();
        Choose();
        if (Aboard) { Driving(Mathf.Min(Time.deltaTime, 1f / 20)); return; }
        if (Rides) { Riding(Mathf.Min(Time.deltaTime, 1f / 20)); return; }
        var s = body.swing;
        bool free = !s.Busy && !boom.Busy && !body.moves.Holds && body.moves.ThrowStage == 0;
        // the triangle: a box in reach is taken, one in his hands is put down, and he gets on what he can ride
        if (hud.Pressed("triangle") && free && !boxes.Use() && !GetIn() && !GetOn() && !TryOn()) PushButton();
        // the weapon button: the axe, the one he throws, the paint marker, the rifle, the bazooka, his bare fists
        else if (hud.Pressed("weapon") && free && !Laden && seat == Seat.None && trip == Trip.None) Hold(Round_[(System.Array.IndexOf(Round_, holds) + 1) % Round_.Length]);
        Move();
        if (body.Down || Rides) return;
        if (Bare) Fists.Land(body, this, Time.deltaTime); else if (!body.spark) Swinging(s);
        if (GunOut) marker.Run(hud.Held("square") && !body.moves.Holds, hud.Aim && !body.moves.Holds, hud.Pressed("circle"), body.flight.across.magnitude);
    }

    // 00's controls (engine/input, things/player): the stick asks for a way and a speed, its rim sprints, aiming faces the look
    void Move()
    {
        var g = body.sim;
        var m = body.moves;
        var f = body.flight;
        float dt = Mathf.Min(Time.deltaTime, 1f / 20);
        Vector2 stick = hud.Stick;
        bool aiming = GunOut && hud.Aim, facing = GunOut && (aiming || hud.Held("square") || g.sinceShot < GunSim.HoldTicks);
        // boxing he squares up to where he looks
        bool drawn = body.spark && (boom.phase == Boomerang.Phase.Draws || boom.phase == Boomerang.Phase.Throws);
        bool boxing = Bare && !m.Holds && (hud.Held("square") || m.Guard > .5f);
        m.Ask(stick, cam.Yaw, cam.Pitch, stick.magnitude > Rim && !aiming, facing || boxing || drawn, hud.Held("cross"), !GunOut && !Bare && !body.spark && !Laden && !m.Holds && hud.Held("square"), 0);
        if (Bare) m.Fists(boxing && hud.Held("square"));
        // cutting a tree he steps in or back until the blade just reaches it, and turns to it
        if (target && body.swing.Busy)
        {
            Vector3 to = target.transform.position - transform.position;
            to.y = 0;
            float off = to.magnitude - (BladeReach + target.Face(transform.position));
            float want = body.swing.stage == Swing.Stage.Follow ? 0 : Mathf.Clamp(off * 9, -2.4f, 2.4f);
            m.Tell(to.normalized * want, Quaternion.LookRotation(to).eulerAngles.y);
        }
        if (seat == Seat.Goes) { Approach(m, dt); if (Rides) return; }
        if (trip != Trip.None) { Board(m, dt); if (Rides) return; }
        Pushes(m, stick, dt);
        // held, the arm stays cocked; let go, it throws
        if (bombs.Ready && !m.Holds && !Laden && hud.Held("bomb")) m.Throw();
        // the ladders in reach; a trunk is one when he jumps at it
        if (Laden) boxes.NoLadders(); else world.Ladders(m.At, f.Airborne);
        bool wasUp = f.Airborne;
        if (wasUp) falling = f.up;
        foreach (var c in cars) if (c) c.Feel(m);
        if (World.Main && World.Main.Yard) World.Main.Yard.Carry(m, dt);
        if (Tarmac.Main) Tarmac.Main.Bridges(m);
        Vector3 was = m.At;
        m.Step(dt);
        Keep(m, was);
        if (tiger && !m.Holds && mover && tiger.Aside(mover, m.At, out var aside)) { m.Push(aside); m.Step(0); }
        // nothing here lies under the open ground: should he ever be in it, he is put back on top
        float top = Land.H(m.At.x, m.At.z);
        if (m.At.y < top - .45f && !m.Holds) { boxes.Drop(); m.Place(new Vector3(m.At.x, top, m.At.z), m.Yaw); }
        boxes.Follow(dt);
        f.Read(m);
        if (m.LetGo) bombs.Throw(Aimed());
        transform.SetPositionAndRotation(m.At, Quaternion.Euler(0, m.Yaw, 0));
        if (wasUp && !f.Airborne)
        {
            if (f.fell > HighFall) { Knock(f.across * .3f + Vector3.down); return; }
            if (falling < -2) cam.Shake(-falling * .003f);
        }
    }

    // what the look is on, for a throw
    // (a check says it itself)
    [System.NonSerialized] public Vector3? aimAt;
    public Vector3 Aimed()
    {
        if (aimAt is Vector3 told) return told;
        Vector3 from = cam.Pivot, way = cam.Look;
        return from + way * (Glass.Ray(from, way, Bombs.Far, out var h) ? h.distance : Bombs.Far);
    }

    // What he may not pass: whatever he stands in puts him aside, and nothing upright may lie between where he was and where he is,
    // however far one slow frame carries him. While he climbs only glass stops him.
    readonly RaycastHit[] met = new RaycastHit[24];
    public bool Keep(Moves m, Vector3 was)
    {
        bool hit = !m.Holds && Walls(m);
        const float Thin = .1f;
        for (int turn = 0; turn < 3; turn++)
        {
            Vector3 by = m.At - was;
            float far = by.magnitude;
            if (new Vector2(by.x, by.z).sqrMagnitude < 1e-6f) return hit;
            by /= far;
            Vector3 low = was + Vector3.up * (.45f + Thin), high = was + Vector3.up * (1.15f - Thin);
            int n = Physics.CapsuleCastNonAlloc(low, high, Thin, by, met, far, Feet.World, QueryTriggerInteraction.Ignore);
            int first = -1;
            for (int i = 0; i < n; i++)
            {
                var h = met[i];
                if (h.distance <= 0 || Mathf.Abs(h.normal.y) > .5f || Named.Ground(h.collider) || h.collider.transform.IsChildOf(transform) || Car.Under(h.collider, m.At)) continue;
                if (m.Holds && !Named.Is(h.collider, Named.Of.Pane)) continue;
                if (first < 0 || h.distance < met[first].distance) first = i;
            }
            if (first < 0) return hit;
            Vector3 side = met[first].normal;
            side.y = 0;
            side.Normalize();
            float over = -Vector3.Dot(by * (far - met[first].distance), side);
            m.Push(side * (Mathf.Max(over, 0) + .01f));
            m.Step(0);
            hit = true;
        }
        return hit;
    }

    // trunks, walls and big rocks put him aside; 00 slides him along them
    // true when something pushed him
    public bool Walls(Moves m)
    {
        if (!mover) mover = GetComponent<CapsuleCollider>();
        for (int turn = 0; turn < 2; turn++)
        {
            Vector3 at = m.At, push = Vector3.zero;
            Vector3 low = at + mover.center - Vector3.up * (mover.height / 2 - mover.radius), high = at + mover.center + Vector3.up * (mover.height / 2 - mover.radius);
            int n = Physics.OverlapCapsuleNonAlloc(low, high, mover.radius, near, Feet.World, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!Named.Ground(near[i]) && !Car.Under(near[i], at) && Physics.ComputePenetration(mover, at, Quaternion.identity, near[i], near[i].transform.position, near[i].transform.rotation, out var way, out float deep))
                {
                    way.y = 0;
                    if (way.sqrMagnitude > .04f) push += way.normalized * deep;
                }
            // down at the roots of a tree his shoes are what meets it
            n = m.Airborne ? 0 : Physics.OverlapSphereNonAlloc(at + Vector3.up * .29f, .27f, near, Feet.World, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (!Named.Is(near[i], Named.Of.Base)) continue;
                if (!shoe) { shoe = gameObject.AddComponent<SphereCollider>(); shoe.isTrigger = true; shoe.radius = .27f; }
                if (Physics.ComputePenetration(shoe, at + Vector3.up * .29f, Quaternion.identity, near[i], near[i].transform.position, near[i].transform.rotation, out var way, out float deep) && way.y < .8f)
                {
                    way.y = 0;
                    push += way.normalized * deep;
                }
            }
            if (push.sqrMagnitude < 1e-8f) return turn > 0;
            m.Push(Vector3.ClampMagnitude(push, .3f));
            m.Step(0);
        }
        return true;
    }

    // how far in front of him the blade lands (measured from 00's sweep on his arm and this axe)
    const float BladeReach = .84f;

    Vector3 headWas;
    void Swinging(Swing s)
    {
        bool hit = s.Read(body.moves, out bool began);
        if (!s.Busy) target = null;
        if (began)
        {
            target = body.flight.Airborne ? null : ChopTree.Nearest(transform.position, transform.forward, 1.9f);
            // a level blade lands at .72 above his feet: the cut is tipped down to the notch
            down = target ? Mathf.Clamp(Mathf.Atan2(transform.position.y + (s.chop ? .80f : .72f) - target.transform.position.y - target.cut, .85f) * Mathf.Rad2Deg, -8, 26) : 0;
            // no tree: the cut goes for what stands on a table before him
            if (!target && !body.flight.Airborne && Loose.Aim(transform.position, transform.forward, s.chop ? .80f : .72f, out float tip)) down = tip;
        }
        body.down = down;
        Loose.Cut(s, body.arms.AxeHead, transform.forward, Time.deltaTime);
        // and any window its head goes through
        Vector3 now = body.arms.AxeHead;
        if (s.stage == Swing.Stage.Strike && Time.deltaTime > 0) Glass.Strike(transform.position + Vector3.up * .75f + Vector3.ProjectOnPlane(headWas - transform.position, Vector3.up) * .3f, now, 1, (now - headWas) / Time.deltaTime, .16f);
        headWas = now;
        if (hit && !target) { Person.Cut(transform.position, transform.forward); Cuts(transform.position + Vector3.up * .75f, transform.forward, 1.5f, .25f, 55); }
        if (!hit || !target) return;
        s.bit = true;
        body.moves.Bite();
        cam.Shake(.05f);
        target.Hit(transform.position);
    }
}
