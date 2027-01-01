using UnityEngine;

// Follows him; with the marker out it slides over his right shoulder, and aiming pulls it in and narrows the lens
// (00's engine/camera/director.ts, scaled to his height).
[DefaultExecutionOrder(10)]
public partial class FollowCam : MonoBehaviour
{
    public Transform target;
    public Hud hud;
    public Body body;
    public float distance = 3.4f, height = 1.15f;
    const float Shoulder = .42f, ShoulderDistance = 2.35f, ShoulderTime = .25f, AimDistance = 1.75f, AimTime = .35f, AimZoom = 1.384f, Fov = 52;
    public float Yaw { get; private set; }
    public float Pitch { get; private set; } = 9;
    // where the crosshair's ray starts and goes
    public Vector3 Pivot { get; private set; }
    public Vector3 Look => Quaternion.Euler(Pitch, Yaw, 0) * Vector3.forward;
    // on the tiger it stands further back and higher, and the lens opens with the speed
    const float RideDistance = 5.7f, RideHeight = 2.05f, RideTime = .6f, Rush = 8;
    // behind the car: further off still, and it swings round behind it by itself when nobody turns it
    const float CarDistance = 7.4f, CarHeight = 1.55f, Patience = 1.1f;
    float drives, untouched, long_ = 2.42f;
    static int Solid => Feet.World & ~(1 << Car.Layer);
    float ride, rush;
    float shake, near = 3.4f, side, ads, kickPitch, round;
    Vector3 focus;
    Camera lens;

    void Start() { Yaw = target.eulerAngles.y; focus = target.position + Vector3.up * height; lens = GetComponent<Camera>(); Pivot = focus; }
    public void Shake(float amount) { shake = Mathf.Max(shake, amount); }
    public void Kick(float up, float across) { kickPitch += up * Mathf.Rad2Deg; Yaw += across * Mathf.Rad2Deg; }
    static float To(float v, bool on, float time, float dt) => Mathf.MoveTowards(v, on ? 1 : 0, dt / time);

    // round to his face, for the wardrobe
    public void Front() => round = Mathf.DeltaAngle(Yaw, target.eulerAngles.y + 180);
    public void Round(float dt, bool finger)
    {
        if (finger) round = 0;
        float left = Mathf.MoveTowards(round, 0, Mathf.Max(20, Mathf.Abs(round) * 5) * dt);
        Yaw += round - left;
        round = left;
    }

    void Modes(bool armed, bool aiming, float dt)
    {
        side = To(side, armed, ShoulderTime, dt);
        ads = To(ads, armed && aiming, AimTime, dt);
        ride = To(ride, body.Carried, RideTime, dt);
        if (body.car) long_ = body.car.sheet.half.y;
        drives = To(drives, body.car, RideTime, dt);
        rush += (Mathf.Clamp01((body.CarrySpeed - 5) / (body.car ? 22 : 6)) * (body.car ? 1.5f : 1) - rush) * Ik.Ease(.35f, dt);
    }
    // for the checks: looked at from there, at once or as time goes on
    public void See(float yaw, float pitch, bool armed, float dt)
    {
        Yaw = yaw; Pitch = pitch;
        bool now = dt <= 0;
        // (a shake from before has died away by then)
        if (now) shake = 0;
        Modes(armed, false, now ? 9 : dt);
        Follow(now ? 1e-4f : dt, now);
    }

    // turning happens before anything aims
    public void Turn(bool armed, bool aiming)
    {
        Modes(armed, aiming, Time.deltaTime);
        float half = Mathf.Tan((Fov + Rush * rush) / 2 * Mathf.Deg2Rad), now = half / (1 + (AimZoom - 1) * Ik.Smooth(ads));
        lens.fieldOfView = 2 * Mathf.Atan(now) * Mathf.Rad2Deg;
        // 00 turns .005 rad for each screen point, slower through a narrower lens
        Vector2 look = hud.Look * (Mathf.Lerp(.42f, .2865f, side) * now / half);
        Round(Time.deltaTime, look != Vector2.zero);
        Yaw += look.x;
        Behind(look != Vector2.zero);
        float kick = Mathf.Min(kickPitch, 40 * Time.deltaTime);
        kickPitch -= kick;
        Pitch = Mathf.Clamp(Pitch - look.y - kick, -58, 60);
    }

    void Behind(bool finger)
    {
        untouched = finger || !body.car ? 0 : untouched + Time.deltaTime;
        if (!body.car || untouched < Patience || body.CarrySpeed < 2) return;
        Vector3 v = body.car.Going;
        // in a slide it looks where the car goes more than where its nose points; backwards it stays where it is
        if (body.car.Speed < 0) return;
        float to = Mathf.LerpAngle(body.car.Yaw, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, .4f), k = Mathf.Clamp01((untouched - Patience) / .8f) * Mathf.Clamp01(body.CarrySpeed / 9);
        Yaw += Mathf.DeltaAngle(Yaw, to) * Ik.Ease(.42f, Time.deltaTime) * k;
        Pitch += (11 - Pitch) * Ik.Ease(1.1f, Time.deltaTime) * k;
    }

    void LateUpdate() { Follow(Time.deltaTime, false); }

    void Follow(float dt, bool now)
    {
        Vector3 from = body.Down ? body.doll.Pelvis.position : target.position + Vector3.up * .6f;
        Vector3 want = (body.Down ? from + Vector3.up * .45f : target.position + Vector3.up * Mathf.Lerp(height, Mathf.Lerp(RideHeight, CarHeight + Mathf.Max(0, long_ - 2.42f) * .55f, Ik.Smooth(drives)), Ik.Smooth(ride)));
        focus = now ? want : Vector3.Lerp(focus, want, 1 - Mathf.Exp((body.armed ? -22 : Mathf.Lerp(-12, Mathf.Lerp(-16, -30, drives), ride)) * dt));
        int solid = body.car ? Solid : Feet.World;
        // it trails behind him: a trunk or a corner he has just passed must not come in between
        if (Physics.Linecast(from, focus, out var c, solid, QueryTriggerInteraction.Ignore)) focus = Vector3.MoveTowards(c.point, from, Ball);
        float s = Ik.Smooth(side), a = Ik.Smooth(ads);
        Vector3 right = Quaternion.Euler(0, Yaw, 0) * Vector3.right, pivot = focus;
        if (s > 0)
        {
            // (so far from a wall that the camera still has room to go back from there)
            float room = Physics.SphereCast(focus, Ball, right, out var w, Shoulder * s + .06f, solid, QueryTriggerInteraction.Ignore) ? Mathf.Clamp(w.distance - .06f, 0, Shoulder * s) : Shoulder * s;
            pivot += right * room;
        }
        float far = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(distance, Mathf.Lerp(RideDistance, CarDistance + Mathf.Max(0, long_ - 2.42f) * 1.6f, Ik.Smooth(drives)), Ik.Smooth(ride)), ShoulderDistance, s), AimDistance, a * s);
        Settle(pivot, far, dt, now);
    }
}
