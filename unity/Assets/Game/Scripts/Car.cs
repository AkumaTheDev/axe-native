using UnityEngine;

// The car: a body on four springs that the engine pushes over the ground by its tyres, and nothing else. It rolls, squats, dives, slides,
// spins its wheels, climbs what it has the grip for and is stopped by trees. Its size goes by him (source/car/sit.py): his head has to fit in.
public partial class Car : MonoBehaviour
{
    public static Car Main;
    public const float Big = 1.3f;
    // what its wheels stand on: everything solid but itself
    public const int Layer = 11, Road = ~(1 << 2 | 1 << Layer | Loose.Mask | 1 << Glass.Shards | 1 << Glass.Stop);
    public Rigidbody body;
    public Transform frame;
    // left and right in front, left and right behind
    public Transform[] wheels;
    public Transform wheel;
    public BoxCollider[] hull;
    public CarVoice voice;
    public Exhaust exhaust;
    public Tracks tracks;
    // what each of its materials looks like (Car.shader)
    public Vector4[] look, work;
    public float[] paint;
    void Tables() { Shader.SetGlobalVectorArray("_CarLook", look); Shader.SetGlobalVectorArray("_CarWork", work); Shader.SetGlobalFloatArray("_CarPaint", paint); }

    public Sheet sheet = new Sheet();
    public float Mass => sheet.mass;
    public float Round => sheet.round * Big;
    public float Up => sheet.up * Big;
    public float Down => sheet.down * Big;
    // the world is a third larger than life and the clock shows life's speed: to stop as the real one does from what the clock shows, its tyres
    // hold this much more while it brakes
    const float Bites = Big * 1.1f;

    public Motor motor { get; private set; }
    public Tyre[] tyres { get; private set; }
    public float Speed { get; private set; }
    public Vector3 Going => ghost ? going : body ? body.linearVelocity : Vector3.zero;
    public float Steer { get; private set; }
    public float Gas { get; private set; }
    public float Brake { get; private set; }
    public bool HandOn { get; private set; }
    // on the hand brake, standing: the gas only turns the engine
    public bool Revving { get; private set; }
    public bool Backing => motor.Back && Gas > 0;
    public bool Driven;
    public Vector3 At => transform.position;
    public float Yaw => transform.eulerAngles.y;
    // how far the steering column is drawn up and away for him to get in (enter.py's "away")
    [System.NonSerialized] public float Column;
    // and how far it has come to him once he sits: his arms are short
    [System.NonSerialized] public float ToHim;
    Vector3 wheelAt;
    float wantSteer, wantGo, still, wheelTurn;
    bool wantHand, holds;
    public int Standing { get; private set; }

    public void Setup()
    {
        if (tyres != null) return;
        if (!ghost && sheet.kind == 0) Main = this;
        motor = new Motor(sheet);
        tyres = new Tyre[4];
        for (int i = 0; i < 4; i++)
            tyres[i] = new Tyre { t = wheels[i], at = wheels[i].localPosition, steers = i < 2, left = i % 2 == 0, share = (i < 2 ? sheet.ahead : 1 - sheet.ahead) / 2 };
        wheelAt = wheel.localPosition;
        body.mass = Mass;
        body.centerOfMass = sheet.balance;
        float l = sheet.bulk.x * Big, w = sheet.bulk.y * Big, h = sheet.bulk.z * Big;
        body.inertiaTensor = new Vector3(l * l + h * h, l * l + w * w, w * w + h * h) * (Mass / 12);
        body.inertiaTensorRotation = Quaternion.identity;
        body.linearDamping = body.angularDamping = 0;
        body.maxAngularVelocity = 12;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        if (sheet.kind == 0) Tables();
        Rim = Quaternion.LookRotation(sheet.faces, new Vector3(0, sheet.faces.z, -sheet.faces.y));
        Doors();
        Lamps();
        if (Application.isPlaying) voice.Read();
    }
    void Start() { Setup(); }
    void OnDestroy() { if (Main == this) Main = null; }

    public void Place(Vector3 at, float yaw)
    {
        Setup();
        var turn = Quaternion.Euler(0, yaw, 0);
        if (Physics.Raycast(at + Vector3.up * 2, Vector3.down, out var h, 6, Road)) { at = h.point; turn = Quaternion.FromToRotation(Vector3.up, h.normal) * turn; }
        at += turn * Vector3.up * (Round - tyres[0].at.y + .02f);
        transform.SetPositionAndRotation(at, turn);
        body.isKinematic = waits = false;
        body.position = at; body.rotation = turn;
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        foreach (var t in tyres) t.Rest();
        motor.Rest();
        still = 0;
    }

    // go: 1 full gas .. -1 full brake, and backwards once it stands; steer: -1 left .. 1 right
    public void Drive(float go, float steer, bool hand) { wantGo = Mathf.Clamp(go, -1, 1); wantSteer = Mathf.Clamp(steer, -1, 1); wantHand = hand; }

    void FixedUpdate() { if (!ghost) Tick(Time.fixedDeltaTime); }

    // where nobody is near the ground is not solid: it holds still in the air of that until somebody comes back
    public bool waits = true;
    bool Waits()
    {
        bool holds = !Driven && World.Main && !World.Main.Firm(transform.position);
        if (holds && !waits && !body.isKinematic) { body.linearVelocity = body.angularVelocity = Vector3.zero; body.isKinematic = true; waits = true; Speed = 0; }
        else if (!holds && waits) { waits = false; body.isKinematic = false; body.WakeUp(); still = 0; }
        return holds;
    }

    public void Tick(float dt)
    {
        Setup();
        if (dt <= 0 || Waits()) return;
        if (!Driven) { wantGo = 0; wantSteer = Mathf.MoveTowards(wantSteer, 0, dt); wantHand = true; }
        // left alone and at rest it is a thing that stands there, and costs nothing
        if (body.isKinematic) { if (!Driven) return; body.isKinematic = false; body.WakeUp(); still = 0; }
        Vector3 v = body.linearVelocity, up = transform.up;
        float ahead = Vector3.Dot(v, transform.forward), fast = v.magnitude;
        Speed = ahead;
        Vector3 felt = transform.InverseTransformDirection((v - wentAt) / dt);
        wentAt = v;
        Pull = Vector3.Lerp(Pull, Vector3.ClampMagnitude(felt, 14), Ik.Ease(.12f, dt));

        // the pedals
        // come to a stand with no foot on anything it holds itself, as the real one does (Audi hold assist), until the gas is touched
        holds = Driven && Mathf.Abs(wantGo) < .05f && (holds ? fast < 1.5f : fast < .35f);
        HandOn = wantHand || holds;
        bool on = motor.On && !motor.Starting;
        if (wantGo > .05f && motor.Back && ahead > -1.2f) motor.Reverse(false);
        if (wantGo < -.05f && !motor.Back && ahead < .6f && on) motor.Reverse(true);
        float gas = motor.Back ? Mathf.Max(0, -wantGo) : Mathf.Max(0, wantGo), brake = motor.Back ? Mathf.Max(0, wantGo) : Mathf.Max(0, -wantGo);
        if (motor.Back && ahead < -14) gas = 0;
        if (!on) gas = 0;
        Gas = Mathf.MoveTowards(Gas, gas, dt * (gas > Gas ? 6 : 10));
        Brake = Mathf.MoveTowards(Brake, brake, dt * (brake > Brake ? 7 : 12));

        // the wheel goes over quicker than hands do at a walk, slower at speed; and never so far that the front only ploughs
        float most = sheet.turns / (1 + Mathf.Max(0, fast - 4) * .105f), slide = fast > 5 ? Mathf.Atan2(Vector3.Dot(v, transform.right), Mathf.Abs(ahead)) * Mathf.Rad2Deg : 0;
        // in a slide the front wheels are let point where it goes
        float to = wantSteer * most + (ahead > 5 ? Mathf.Clamp(slide * .75f, -24, 24) : 0);
        Steer = Mathf.MoveTowards(Steer, Mathf.Clamp(to, -sheet.turns, sheet.turns), dt * Mathf.Lerp(150, 70, fast / 40));

        // the ground under each wheel, and what the springs give back
        Standing = 0;
        foreach (var t in tyres)
        {
            t.turn = t.steers ? Turned(Steer, t.left) : 0;
            t.Feel(transform, Round, Up, Down, dt);
            if (t.Grounded) Standing++;
        }
        float each = Mass / 4, k = each * Mathf.Pow(2 * Mathf.PI * sheet.nods, 2), rest = each * 9.81f / k, c = 2 * Mathf.Sqrt(k * each);
        for (int i = 0; i < 4; i++)
        {
            var t = tyres[i];
            t.load = 0;
            if (!t.Grounded) continue;
            float bar = (t.squat - tyres[i ^ 1].squat) * sheet.roll * (i < 2 ? 1.1f : .8f);
            // at the end of its way there is hard rubber
            float over = Mathf.Max(0, t.squat - Up * .8f), stop = over * k * 6;
            t.load = Mathf.Clamp((t.squat + rest) * k + Mathf.Clamp(t.Speed, -4, 4) * c * (t.Speed > 0 ? sheet.damp : sheet.rebound) + bar + stop, 0, Mass * 9.81f * 2.2f);
        }
        // engine and gearbox
        float spin = 0, slips = 0, fastest = 0;
        foreach (var t in tyres) { spin += t.spin * t.share; if (t.Grounded) slips = Mathf.Max(slips, Mathf.Abs(t.spin * Round) - Mathf.Abs(ahead)); fastest = Mathf.Max(fastest, Mathf.Abs(t.spin)); }
        // it takes some of the gas away when the wheels only dig
        float held = HandOn ? 1 : Mathf.Lerp(1, .25f, Mathf.InverseLerp(2.2f, 7, slips));
        Revving = wantHand && Driven && fast < .6f && !motor.Back;
        float drive = motor.Step(Gas * held, spin, slips > 5, dt, Revving);
        if (HandOn && fast < 1 && !Driven || holds) drive = 0;
        float heavier = sheet.weight * motor.Ratio * motor.Ratio / 4 * (motor.On && !motor.Changing ? .5f : .05f);

        float apart = tyres[0].spin - tyres[1].spin, behind = tyres[2].spin - tyres[3].spin;
        for (int i = 0; i < 4; i++)
        {
            var t = tyres[i];
            // the pair on an axle helps the one that still grips
            float turn = drive * t.share - Mathf.Clamp((i < 2 ? apart : behind) * (t.left ? 90 : -90), -700, 700);
            float mu = t.Grounded ? Grips(t.hit.collider) * sheet.grip : 1, stop = Brake * sheet.brakes * (i < 2 ? .31f : .19f);
            if (!motor.Back) mu *= Mathf.Lerp(1, Bites, Brake);
            // rolling, a wheel is never braked harder than its rubber can hold, so it does not lock and still steers
            if (fast > 3 && t.Grounded) stop = Mathf.Min(stop, Mathf.Max(.02f, mu * t.load * Round * (Mathf.Abs(t.spin * Round) < Mathf.Abs(ahead) * .8f ? .5f : 1.0f)));
            if (HandOn && i > 1) stop += sheet.hand * .5f;
            if (holds) stop += 2600;
            Vector3 at = t.Grounded ? t.hit.point : transform.TransformPoint(t.at), way = Quaternion.AngleAxis(t.turn, up) * transform.forward;
            Vector3 there = body.GetPointVelocity(at);
            if (t.Grounded && t.hit.rigidbody) there -= t.hit.rigidbody.GetPointVelocity(at);
            Vector3 f = t.Grip(there, way, Round, turn, stop, mu, heavier, dt);
            if (!t.Grounded) continue;
            // the push of the ground goes through the springs' own joints: it makes the car lean, but not somersault
            Vector3 through = Vector3.Lerp(at, transform.TransformPoint(new Vector3(t.at.x, body.centerOfMass.y, t.at.z)), .22f);
            body.AddForceAtPosition(t.hit.normal * t.load, at);
            body.AddForceAtPosition(f, through);
            if (t.hit.rigidbody && !t.hit.rigidbody.isKinematic) t.hit.rigidbody.AddForceAtPosition(-f - t.hit.normal * Mathf.Min(t.load, 4000), at);
        }
        // the air
        body.AddForce(-v * (fast * sheet.drag) - up * (Standing > 1 ? fast * fast * sheet.presses : 0));
        // in the air it keeps from turning over quite so fast
        if (Standing == 0) body.AddTorque(-body.angularVelocity * (Mass * 1.1f));
        // and it comes down on its wheels rather than on its roof
        if (Standing < 3 && Driven && up.y > -.2f) body.AddTorque(Vector3.Cross(up, Vector3.up) * (Mass * 9) - Vector3.ProjectOnPlane(body.angularVelocity, up) * (Mass * 1.4f));
        Righted(dt);
        still = !Driven && fast < .05f && body.angularVelocity.sqrMagnitude < .0004f ? still + dt : 0;
        if (still > .8f) { body.linearVelocity = body.angularVelocity = Vector3.zero; body.isKinematic = true; Speed = 0; }
    }

    // the inner wheel of a bend turns further than the outer one
    float Turned(float steer, bool left)
    {
        if (Mathf.Abs(steer) < .01f) return steer;
        float Long = sheet.axles * Big, Wide = sheet.track * Big;
        float r = Long / Mathf.Tan(steer * Mathf.Deg2Rad);
        return Mathf.Atan(Long / (r + (left ? .5f : -.5f) * Wide)) * Mathf.Rad2Deg;
    }

    // rubber on the forest's floor, on boards and on stone
    static float Grips(Collider on) => Tarmac.Is(on) ? 1.08f : Named.Ground(on) ? .92f : Named.Is(on, Named.Of.Rock) ? .85f : 1.08f;

    // on its roof or its side with somebody in it: it is helped back on to its wheels
    float lies;
    void Righted(float dt)
    {
        lies = Driven && transform.up.y < .35f && body.linearVelocity.sqrMagnitude < 2 ? lies + dt : 0;
        if (lies < 1.6f) return;
        lies = 0;
        Place(transform.position + Vector3.up * .5f, Yaw);
    }

    // ---- what is seen of it
    void LateUpdate() { long since = Shares.Clock; Show(Time.deltaTime); Shares.Add("car", since); }
    public void Show(float dt)
    {
        if (tyres == null) return;
        foreach (var t in tyres)
        {
            t.t.localPosition = t.at + Vector3.up * Mathf.Clamp(t.squat, -Down, Up);
            t.t.localRotation = Quaternion.AngleAxis(t.turn, Vector3.up) * Quaternion.AngleAxis(t.angle * Mathf.Rad2Deg % 360, Vector3.right) * (t.left ? Quaternion.identity : Quaternion.Euler(0, 180, 0));
        }
        wheelTurn = Steer * 5.4f;
        wheel.localRotation = Rim * Quaternion.AngleAxis(-wheelTurn, Vector3.forward) * Quaternion.Inverse(Rim);
        wheel.localPosition = wheelAt + new Vector3(0, .03f, .08f) * Column + new Vector3(0, -.05f, -.05f) * Ik.Smooth(ToHim);
        if (tracks) tracks.Show(this, dt);
        if (exhaust) exhaust.Show(this, dt);
        Heard_(dt);
        Swing(dt);
        Windows(dt);
        Light(dt);
    }
    // how the steering wheel is tipped (sit.py measured it), and how far it is turned
    public Quaternion Rim { get; private set; }
    // what the bends and the pedals do to what sits in it (m/s2, in its own directions)
    public Vector3 Pull { get; private set; }
    Vector3 wentAt;
    public float WheelTurn => wheelTurn;
}
