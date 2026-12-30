using UnityEngine;

// Follows him; with the marker out it slides over his right shoulder, and aiming pulls it in and narrows the lens
// (00's engine/camera/director.ts, scaled to his height).
[DefaultExecutionOrder(10)]
public class FollowCam : MonoBehaviour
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
    float ride, rush;
    float shake, near = 3.4f, side, ads, kickPitch, round;
    Vector3 focus;
    Camera lens;

    void Start() { Yaw = target.eulerAngles.y; focus = target.position + Vector3.up * height; lens = GetComponent<Camera>(); Pivot = focus; }
    public void Shake(float amount) { shake = Mathf.Max(shake, amount); }
    public void Kick(float up, float across) { kickPitch += up * Mathf.Rad2Deg; Yaw += across * Mathf.Rad2Deg; }
    static float To(float v, bool on, float time) => Mathf.MoveTowards(v, on ? 1 : 0, Time.deltaTime / time);

    // round to his face, for the wardrobe
    public void Front() => round = Mathf.DeltaAngle(Yaw, target.eulerAngles.y + 180);
    public void Round(float dt, bool finger)
    {
        if (finger) round = 0;
        float left = Mathf.MoveTowards(round, 0, Mathf.Max(20, Mathf.Abs(round) * 5) * dt);
        Yaw += round - left;
        round = left;
    }

    // turning happens before anything aims
    public void Turn(bool armed, bool aiming)
    {
        side = To(side, armed, ShoulderTime);
        ads = To(ads, armed && aiming, AimTime);
        ride = To(ride, body.mount, RideTime);
        rush += ((body.mount ? Mathf.Clamp01((body.mount.Speed - 5) / 6) : 0) - rush) * Ik.Ease(.35f, Time.deltaTime);
        float half = Mathf.Tan((Fov + Rush * rush) / 2 * Mathf.Deg2Rad), now = half / (1 + (AimZoom - 1) * Ik.Smooth(ads));
        lens.fieldOfView = 2 * Mathf.Atan(now) * Mathf.Rad2Deg;
        // 00 turns .005 rad for each screen point, slower through a narrower lens
        Vector2 look = hud.Look * (Mathf.Lerp(.42f, .2865f, side) * now / half);
        Round(Time.deltaTime, look != Vector2.zero);
        Yaw += look.x;
        float kick = Mathf.Min(kickPitch, 40 * Time.deltaTime);
        kickPitch -= kick;
        Pitch = Mathf.Clamp(Pitch - look.y - kick, -58, 60);
    }

    void LateUpdate()
    {
        Vector3 want = (body.Down ? body.doll.Pelvis.position + Vector3.up * .45f : target.position + Vector3.up * Mathf.Lerp(height, RideHeight, Ik.Smooth(ride)));
        focus = Vector3.Lerp(focus, want, 1 - Mathf.Exp((body.armed ? -22 : Mathf.Lerp(-12, -16, ride)) * Time.deltaTime));
        float s = Ik.Smooth(side), a = Ik.Smooth(ads);
        Vector3 right = Quaternion.Euler(0, Yaw, 0) * Vector3.right, back = -Look, pivot = focus;
        if (s > 0)
        {
            float room = Physics.SphereCast(focus, .1f, right, out var w, Shoulder * s, Feet.World) ? w.distance : Shoulder * s;
            pivot += right * room;
        }
        Pivot = pivot;
        float far = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(distance, RideDistance, Ik.Smooth(ride)), ShoulderDistance, s), AimDistance, a * s);
        float free = Physics.SphereCast(pivot, .14f, back, out RaycastHit h, far, Feet.World) ? Mathf.Max(.55f, h.distance) : far;
        near = free < near ? free : Mathf.Lerp(near, free, 1 - Mathf.Exp(-5 * Time.deltaTime));
        shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * .25f);
        transform.position = pivot + back * near + Random.insideUnitSphere * shake;
        transform.rotation = Quaternion.LookRotation(-back);
    }
}
