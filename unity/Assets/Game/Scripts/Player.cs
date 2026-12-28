using UnityEngine;

public class Player : MonoBehaviour
{
    public static Player Main;
    public Animator anim;
    public Transform axeHead;
    public Renderer axe;
    public ParticleSystem chips;
    public Hud hud;
    public FollowCam cam;
    public Body body;
    public Marker marker;
    public float walkSpeed = 1.2f, runSpeed = 3.4f, edge = 27;
    const float HardLanding = 7.6f;
    CharacterController mover;
    float speed, stride, cooldown, down;
    bool gunOut, stoodUp;
    ChopTree target;
    public bool GunOut => gunOut;
    public bool Down => body.Down;

    void Awake() { Main = this; }

    void Start()
    {
        Application.targetFrameRate = 60;
        Time.fixedDeltaTime = 1f / 60;
        mover = GetComponent<CharacterController>();
        body.flight.ceiling = 16.5f;
        Sfx.Warm();
        Hold(false);
    }

    void Hold(bool gun)
    {
        gunOut = gun;
        body.armed = gun;
        axe.enabled = !gun;
        foreach (var r in body.gun.GetComponentsInChildren<Renderer>()) r.enabled = gun;
        if (gun) body.sim.Draw();
    }

    // something hit him, or he lets himself drop
    public void Knock(Vector3 jolt)
    {
        if (body.Down || cooldown > 0) return;
        body.swing.stage = Swing.Stage.Rest;
        body.Fall(body.flight.across + Vector3.up * body.flight.up, jolt);
        mover.enabled = false;
        cooldown = 3;
        Sfx.Thud(.6f);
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
        body.Stand(out var at, out float yaw);
        transform.SetPositionAndRotation(at + Vector3.up * .01f, Quaternion.Euler(0, yaw, 0));
        mover.enabled = true;
        var f = body.flight;
        f.stage = Flight.Stage.Ground;
        f.up = f.dip = f.dipSpeed = 0;
        f.thrust = false;
        // already pushing the stick: he gets up into a walk
        f.across = hud.Stick.magnitude > .3f ? transform.forward * walkSpeed : Vector3.zero;
    }

    void Update()
    {
        if (stoodUp) Rise();
        cooldown -= Time.deltaTime;
        bool down = body.Down;
        cam.Turn(gunOut && !down, hud.Aim);
        body.look = cam.Look;
        if (down)
        {
            // the empty shell follows the body, so everything that looks for him finds him
            Vector3 p = body.doll.Pelvis.position;
            if (Physics.Raycast(p, Vector3.down, out var g, 2, Feet.World)) p = g.point;
            transform.position = Vector3.Lerp(transform.position, p, 1 - Mathf.Pow(.75f, Time.deltaTime * 60));
            anim.SetFloat("speed", 0);
            anim.SetFloat("way", 1);
            return;
        }
        var s = body.swing;
        if (hud.Pressed("Y") && !s.Busy) { s.stage = Swing.Stage.Rest; Hold(!gunOut); Sfx.Click(); }
        if (hud.Pressed("B")) { Knock(transform.forward * (1.6f + speed * .5f)); if (body.Down) return; }
        if (!gunOut) Swinging(s);
        Move();
        if (gunOut) marker.Run(hud.Held("fire"), hud.Aim, hud.Pressed("X"), new Vector2(mover.velocity.x, mover.velocity.z).magnitude);
    }

    void Move()
    {
        var g = body.sim;
        var f = body.flight;
        float dt = Mathf.Min(Time.deltaTime, 1f / 20);
        Vector2 stick = hud.Stick;
        Vector3 dir = Quaternion.Euler(0, cam.Yaw, 0) * new Vector3(stick.x, 0, stick.y);
        bool moving = stick.magnitude > .1f, aiming = gunOut && hud.Aim;
        float want = !moving ? 0 : stick.magnitude < .65f || aiming ? walkSpeed : runSpeed, way = 1;
        if (moving) dir.Normalize();
        // cutting a tree he steps in or back until the blade just reaches it, and turns to it
        if (target && body.swing.Busy)
        {
            Vector3 to = target.transform.position - transform.position;
            to.y = 0;
            float off = to.magnitude - (BladeReach + target.thick);
            dir = to.normalized * Mathf.Sign(off);
            want = body.swing.stage == Swing.Stage.Follow ? 0 : Mathf.Min(2.4f, Mathf.Abs(off) * 9);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 620 * dt);
            way = off < 0 ? -1 : 1;
        }
        bool facing = gunOut && (aiming || hud.Held("fire") || g.sinceShot < GunSim.HoldTicks);
        if (facing)
        {
            // he faces the crosshair; the legs turn towards where he walks, or step backwards
            float legs = moving ? Mathf.DeltaAngle(cam.Yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg) : 0;
            if (Mathf.Abs(legs) > 105) { legs = Mathf.DeltaAngle(180, legs); way = -1; }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, cam.Yaw + Mathf.Clamp(legs, -60, 60), 0), 620 * dt);
        }
        else if (moving && !(target && body.swing.Busy)) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), (f.Airborne ? 300 : 620) * dt);
        f.Button(hud.Held("A"));
        float floor = Physics.Raycast(transform.position + Vector3.up * .5f, Vector3.down, out var under, 60, Feet.World) ? under.distance - .5f : 0;
        bool wasUp = f.Airborne;
        float falling = f.up;
        f.Step(dt, mover.isGrounded, floor, moving || target ? dir : Vector3.zero, want, target && body.swing.Busy ? 60 : 20);
        if (wasUp && !f.Airborne)
        {
            if (falling < -HardLanding) { Knock(f.across * .3f + Vector3.down); return; }
            if (falling < -2) { Sfx.Thud(Mathf.Min(.5f, -falling * .08f)); cam.Shake(-falling * .003f); }
        }
        Vector3 from = transform.position;
        var hit = mover.Move((f.across + Vector3.up * (f.Airborne ? f.up : -2)) * dt);
        // a wall takes the speed that went into it, a branch or ceiling the climb
        if ((hit & CollisionFlags.Sides) != 0) { Vector3 real = (transform.position - from) / Mathf.Max(dt, 1e-4f); real.y = 0; f.across = Vector3.ClampMagnitude(real, f.across.magnitude); }
        if ((hit & CollisionFlags.Above) != 0) f.up = Mathf.Min(0, f.up);
        Vector3 p = transform.position, flat = new Vector3(p.x, 0, p.z);
        if (flat.magnitude > edge) mover.Move(flat.normalized * edge - flat);
        speed = f.across.magnitude;
        anim.SetFloat("speed", f.Airborne ? Mathf.Min(speed, walkSpeed) : speed);
        anim.SetFloat("way", Mathf.MoveTowards(anim.GetFloat("way"), f.Airborne ? .1f : way, dt * 8));
        // footsteps, by distance walked
        if (!f.Airborne) stride += speed * dt;
        if (stride > Mathf.Lerp(.52f, .95f, speed / runSpeed)) { stride = 0; Sfx.Step(.22f + .1f * speed); }
    }

    // how far in front of him the blade lands (measured from 00's sweep on his arm and this axe)
    const float BladeReach = .84f;

    void Swinging(Swing s)
    {
        if (hud.Pressed("fire")) s.Press();
        if (!s.Busy) target = null;
        bool hit = s.Step(Mathf.Min(Time.deltaTime, 1f / 20), out bool began);
        if (began)
        {
            target = body.flight.Airborne ? null : ChopTree.Nearest(transform.position, transform.forward, 1.9f);
            // a level blade lands at .72 above his feet: the cut is tipped down to the notch
            down = target ? Mathf.Clamp(Mathf.Atan2(transform.position.y + (s.chop ? .80f : .72f) - target.transform.position.y - target.cut, .85f) * Mathf.Rad2Deg, -8, 26) : 0;
            Sfx.Whoosh();
        }
        body.down = down;
        if (!hit || !target) return;
        s.bit = true;
        Sfx.Chop();
        Vector3 out_ = transform.position - target.transform.position;
        out_.y = 0;
        chips.transform.position = target.transform.position + Vector3.up * target.cut + out_.normalized * target.thick;
        chips.transform.rotation = Quaternion.LookRotation(out_.normalized + Vector3.up * .8f);
        chips.Emit(22);
        cam.Shake(.05f);
        if (target.Hit(transform.position)) hud.wood++;
    }
}
