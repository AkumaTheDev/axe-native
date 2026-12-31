using UnityEngine;

// One wheel: the spring and damper it hangs on, and the patch of rubber on the ground, which first bends, then grips, then slides.
public class Tyre
{
    public Transform t;
    // the hub, in the car's own metres, as it stands at rest
    public Vector3 at;
    public bool steers, left;
    public float share, spin, angle, turn;
    // how far the spring is pressed past its rest, and what the tyre carries (N)
    public float squat, load;
    public bool Grounded { get; private set; }
    public RaycastHit hit;
    // how fast the rubber slides over the ground, and how much of its grip is used
    public float Slides { get; private set; }
    public float Used { get; private set; }
    public float Force { get; private set; }
    Vector2 bent;
    float was;

    public const float Length = .34f, Inertia = 2.9f;
    const float B = 12.5f, C = 1.45f;

    // looks for the ground under it: the lowest point of the wheel's rim meets it first
    public void Feel(Transform car, float round, float up, float down, float dt)
    {
        Vector3 y = car.up, from = car.TransformPoint(at) + y * (up + round * .5f);
        float far = up + round * 1.5f + down;
        Grounded = false;
        float best = far, w = round * .55f;
        Vector3 f = Quaternion.AngleAxis(turn, y) * car.forward;
        for (int i = -1; i <= 1; i++)
        {
            // the rim is this much higher there
            float lift = round - Mathf.Sqrt(round * round - i * i * w * w);
            if (!Physics.Raycast(from + f * (i * w), -y, out var h, far, Car.Road, QueryTriggerInteraction.Ignore) || h.normal.y < .2f) continue;
            float d = h.distance + lift;
            if (d < best) { best = d; hit = h; Grounded = true; }
        }
        float now = Mathf.Clamp(up + round * 1.5f - best, -down, up + round);
        squat = Grounded ? now : Mathf.MoveTowards(squat, -down, dt * 2.5f);
        Speed = Grounded ? (squat - was) / dt : 0;
        was = squat;
    }
    public float Speed { get; private set; }

    // the force the ground gives, in small steps, for a wheel that is driven and braked with these turning forces
    public Vector3 Grip(Vector3 v, Vector3 forward, float round, float drive, float brake, float mu, float heavier, float dt)
    {
        float inertia = Inertia + heavier;
        const int Parts = 8;
        float h = dt / Parts;
        if (!Grounded || load <= 0)
        {
            Slides = Used = Force = 0; bent = Vector2.zero;
            spin += drive / inertia * dt;
            spin = Mathf.MoveTowards(spin, 0, (brake + 3) / inertia * dt);
            angle += spin * dt;
            return Vector3.zero;
        }
        Vector3 n = hit.normal, f = Vector3.ProjectOnPlane(forward, n).normalized, r = Vector3.Cross(n, f);
        float along = Vector3.Dot(v, f), across = Vector3.Dot(v, r), most = mu * load;
        Vector2 sum = Vector2.zero;
        for (int i = 0; i < Parts; i++)
        {
            Vector2 slip = new Vector2(spin * round - along, -across);
            // the rubber bends with what it is dragged over, and springs back as fresh rubber comes round
            float rolls = Mathf.Max(Mathf.Abs(spin * round), Mathf.Abs(along));
            bent = (bent + slip * h) / (1 + rolls / Length * h);
            float b = bent.magnitude / Length, k = Mathf.Sin(C * Mathf.Atan(B * b));
            // once it slides it bends no further
            if (b > .5f) { bent *= .5f / b; b = .5f; }
            Vector2 p = b > 1e-6f ? bent / (b * Length) * (k * most) : Vector2.zero;
            // it dampens its own shaking when it hardly rolls, and most of all when it stands: with less the whole car swung on its tyres and
            // did not stop (61 mm after six seconds, tried out by itself)
            p += Vector2.ClampMagnitude(slip * (load * Mathf.Lerp(1.2f, .06f, rolls / 1.2f)), most * .25f) * Mathf.Clamp01(1 - rolls / 4);
            p = Vector2.ClampMagnitude(p, most);
            sum += p;
            spin += (drive - p.x * round) / inertia * h;
            float stop = (brake + load * .012f * round) / inertia * h;
            spin = Mathf.MoveTowards(spin, 0, stop);
            angle += spin * h;
            Used = k;
        }
        sum /= Parts;
        Slides = new Vector2(spin * round - along, across).magnitude;
        Force = sum.x;
        return f * sum.x + r * sum.y;
    }
    public void Rest() { spin = 0; bent = Vector2.zero; was = squat = 0; }
}
