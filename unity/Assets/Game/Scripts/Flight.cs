using UnityEngine;

// Jump, air, landing and jetpack from 00's things/biped/anim/air.rs and drive.rs, in the body's own units: the squat, an arc
// set by its height and time, a moment of hang at the top, a quicker fall, coyote time, and a pack that pushes rather than
// lifts: hold jump off the ground and it thrusts, let go and you fall.
public class Flight
{
    public enum Stage { Ground, Squat, Air }
    const float G = 9.81f, JumpHeight = 1, JumpRise = 1.2f, FallGravity = 1.6f, ReleaseGravity = 3, HangBand = .15f, HangGravity = .5f, FallMax = 4;
    const float Squat = 3f / 60, SquatDepth = .08f, SquatSpring = 3, Buffer = .1f, Coyote = .1f, LandW = 5, LandZeta = .6f, LandDeepest = .25f, LandHard = 2.1f;
    const float ShapeTau = .15f, AirIn = .25f, AirOut = .6f, AirControl = .4f;
    const float Thrust = 22f / 13, ThrustMaxUp = 3.6f, ThrustKick = .72f, ThrustSteer = 7.5f / 13, ThrustMaxH = 4.6f, ThrustDrag = .907f, Burn = 12, Refuel = 5;

    public Stage stage;
    public float t, up, dip, dipSpeed, shape, spent;
    public bool jumped, thrust, pack = true;
    public Vector3 across;
    // the pack thins out here, just over the treetops, and never pushes past it
    public float ceiling = 1e9f;
    float buffer;
    bool held, fromAir;
    readonly float leg, beat, g, v0, root;

    public Flight(float leg)
    {
        this.leg = leg;
        beat = Mathf.Sqrt(leg / G);
        root = Mathf.Sqrt(leg * G);
        float rise = JumpRise * beat;
        g = 2 * JumpHeight * leg / (rise * rise);
        v0 = g * rise;
    }
    public bool Airborne => stage == Stage.Air;
    public float Takeoff => v0;

    public void Button(bool now) { if (now && !held) buffer = Buffer; held = now; }

    // touched the ground: the knees give by how hard it was
    public void Land()
    {
        float hard = LandHard * root;
        dipSpeed += up * Mathf.Clamp01(-up / hard);
        stage = Stage.Ground; t = 0; up = 0; fromAir = true; thrust = false;
    }

    public void Step(float dt, bool ground, float height, Vector3 wish, float want, float push)
    {
        if (stage == Stage.Air) { if (ground && up <= 0 && t > .02f) Land(); }
        else if (!ground && stage == Stage.Ground) { stage = Stage.Air; t = 0; jumped = false; shape = .5f; up = Mathf.Min(0, up); }
        if (stage == Stage.Ground && buffer > 0) { stage = Stage.Squat; t = 0; buffer = 0; }
        t += dt;
        buffer = Mathf.Max(0, buffer - dt);
        if (stage != Stage.Air)
        {
            thrust = false;
            up = 0;
            float w = stage == Stage.Squat ? SquatSpring / Squat : LandW / beat, z = stage == Stage.Squat ? 1 : LandZeta, to = stage == Stage.Squat ? -SquatDepth * leg : 0;
            // small steps keep the stiff spring steady at any frame rate
            for (int i = 0; i < 4; i++) { dipSpeed += (w * w * (to - dip) - 2 * z * w * dipSpeed) * dt / 4; dip += dipSpeed * dt / 4; }
            if (dip < -LandDeepest * leg) { dip = -LandDeepest * leg; dipSpeed = Mathf.Max(0, dipSpeed); }
            if (stage == Stage.Ground) spent = Mathf.Max(0, spent - dt / Refuel);
            else if (t >= Squat) { stage = Stage.Air; t = 0; jumped = true; shape = 0; up = v0; }
        }
        else
        {
            dip = Mathf.Min(0, dip) * Mathf.Max(0, 1 - 14 * dt);
            dipSpeed = 0;
            if (!jumped && t < Coyote && buffer > 0) { jumped = true; buffer = 0; up = v0; }
            float s;
            if (pack && held && t >= Coyote && spent < 1)
            {
                if (!thrust) up += ThrustKick * root;
                thrust = true; jumped = false;
                spent = Mathf.Min(1, spent + dt / Burn);
                float most = ThrustMaxUp * root * Mathf.Clamp01((ceiling - height) / 3);
                up = up > most ? Mathf.Max(most, up - 2 * g * dt) : Mathf.Min(most, up + (Thrust - 1) * g * dt);
                s = .5f * Mathf.Clamp01(1 - up / (ThrustMaxUp * root));
            }
            else
            {
                thrust = false;
                float k = up > 0 ? (!jumped || held ? (jumped && up < HangBand * v0 ? HangGravity : 1) : ReleaseGravity)
                    : jumped && held && -up < HangBand * v0 ? HangGravity : FallGravity;
                up = Mathf.Max(up - k * g * dt, -FallMax * root);
                s = up > 0 ? .5f * Mathf.Max(0, 1 - up / v0) : .5f + .5f * Smooth(-2 * up / v0);
            }
            shape += (1 - Mathf.Exp(-dt / (ShapeTau * beat))) * (s - shape);
        }
        // across the ground: a push towards the speed asked for, two fifths of it in the air; under thrust you lean and wait
        if (thrust)
        {
            across = (across + wish * (ThrustSteer * g * dt)) * Mathf.Exp(-ThrustDrag * dt);
            float h = across.magnitude, most = ThrustMaxH * root;
            if (h > most) across *= most / h;
        }
        else
        {
            Vector3 dv = wish * want - across;
            float lim = push * dt * (Airborne ? AirControl : 1), n = dv.magnitude;
            across += n > lim ? dv * (lim / n) : dv;
        }
    }

    static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

    // how much of the air pose shows; its arc is 'shape': 0 leaving, .5 the top, 1 reaching for the ground
    public float Show => stage == Stage.Air ? Smooth(t / (AirIn * beat)) : fromAir && stage == Stage.Ground ? 1 - Smooth(t / (AirOut * beat)) : 0;
    public float WindUp => stage == Stage.Squat ? Smooth(t / Squat) : stage == Stage.Air && jumped ? 1 - Show : 0;
    public float Crouch => Mathf.Clamp(-dip / leg / SquatDepth, 0, 2.5f);
    // standing jump or running leap
    public float Leap => Smooth((across.magnitude / root - .4f) / .8f);
}
