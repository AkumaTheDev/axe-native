using UnityEngine;

// A person at work in the office chair: the feet on its ring, the hands on the laptop's keys, and now and then leaning back with the arms
// on the rests. Knocked over he leaves it (Person.Drop), and gets back in from beside it.
public partial class Person
{
    // the chair's own measures (blender/seats.py)
    const float Seat = .45f, Ring = .205f, Rests = .592f, RestsOut = .226f;
    // from the cushion to the joints of the thighs
    const float Thick = .072f;
    Transform chair, laptop;
    Vector3 from, keys;
    float sat, type, turnIn;
    bool works;
    Transform[] thigh, shin, foot, toe;

    public bool Sits => chair;
    public bool Settled => chair && sat >= 1;
    // the laptop is where he left it
    public bool AtWork => laptop && laptop.gameObject.activeInHierarchy && (laptop.position - keys).sqrMagnitude < .03f * .03f && laptop.up.y > .98f;
    public Vector3 Screen => keys + Vector3.up * .11f;

    public void Sit(Transform on, Transform at, bool already)
    {
        if (!Ready || Down || chair == on) return;
        if (thigh == null)
        {
            Transform[] Two(string n) => new[] { Ik.Find(model, n + ".L"), Ik.Find(model, n + ".R") };
            thigh = Two("upper_leg"); shin = Two("lower_leg"); foot = Two("foot"); toe = Two("toes");
        }
        // the first time it is where it belongs
        if (laptop != at) { laptop = at; if (at) keys = at.position; }
        chair = on;
        from = moves.At - on.position;
        from.y = 0;
        sat = already ? 1 : 0;
        works = Random.value < .5f;
        type = works ? 1 : 0;
        turnIn = Random.Range(2f, 6f);
        route.Clear();
        moves.Place(new Vector3(on.position.x, moves.At.y, on.position.z), on.eulerAngles.y);
        transform.SetPositionAndRotation(moves.At, Quaternion.Euler(0, moves.Yaw, 0));
        face = moves.Yaw;
        There = true;
    }

    // where the palms go: on the keys, or on the chair's arms
    void Palm(int i, float t, float time, out Vector3 at, out Vector3 fingers, out Vector3 back)
    {
        Vector3 f = transform.forward, r = transform.right * (i == 0 ? -1 : 1);
        // the hands go up and down by turns, with short stops
        float busy = Mathf.Clamp01(Mathf.Sin(time * .9f + i) * 3 + 1.6f), tap = Mathf.Abs(Mathf.Sin(time * 9 + i * 1.7f)) * .007f * busy;
        Vector3 key = keys + Vector3.up * (.020f + tap) - f * .035f + r * (.062f + .012f * Mathf.Sin(time * 2.3f + i * 2) * busy);
        Vector3 rest = chair.position + Vector3.up * Rests + r * RestsOut + f * .055f;
        at = Vector3.Lerp(rest, key, t) + Vector3.up * (.05f * Mathf.Sin(t * Mathf.PI));
        fingers = Vector3.Slerp(f - Vector3.up * .12f, f - r * .22f - Vector3.up * .12f, t).normalized;
        back = Vector3.up;
    }

    void AtDesk(float dt)
    {
        sat = Mathf.MoveTowards(sat, 1, dt / .9f);
        float s = Ik.Smooth(sat);
        if ((turnIn -= dt) < 0) { works = !works; turnIn = works ? Random.Range(7f, 15f) : Random.Range(3f, 6f); }
        type = Mathf.MoveTowards(type, works && AtWork && sat >= 1 ? 1 : 0, dt / .7f);
        float t = Ik.Smooth(type), time = Time.time + stretch;
        if (!Application.isPlaying) stretch += dt;
        Vector3 f = transform.forward, r = transform.right, c = chair.position;
        // down into the seat, over its arm when he comes from beside it
        Vector3 seat = c + Vector3.up * (Seat + Thick) - (thigh[0].position + thigh[1].position) / 2;
        hips.position += seat * s + from * (1 - s) + Vector3.up * (.09f * Mathf.Sin(s * Mathf.PI));
        for (int i = 0; i < 2; i++)
        {
            Vector3 ankle = c + f * .205f + r * (i == 0 ? -.082f : .082f) + Vector3.up * (Ring + rest[foot[i]].GetColumn(3).y);
            Ik.TwoBone(thigh[i], shin[i], foot[i], ankle, f + Vector3.up * .6f, s);
            foot[i].rotation = Quaternion.Slerp(foot[i].rotation, transform.rotation * rest[foot[i]].rotation, s);
            toe[i].rotation = Quaternion.Slerp(toe[i].rotation, transform.rotation * rest[toe[i]].rotation, s);
        }
        // to the keys he leans as far as his arms are short of them; else he sits back
        float want = -8;
        for (; want < 34; want += 1.5f)
        {
            bool far = false;
            for (int i = 0; i < 2; i++)
            {
                Palm(i, 1, time, out var at, out var fingers, out var back);
                Vector3 wrist = at - Quaternion.LookRotation(fingers, back) * palm[i];
                far |= (wrist - spine.position - Quaternion.AngleAxis(want, r) * (arm[i].position - spine.position)).magnitude > armLong * .97f;
            }
            if (!far) break;
        }
        lean = Mathf.Lerp(-8, want, t) * s;
        Ik.Turn(spine, r, lean);
        Slip = 0;
        for (int i = 0; i < 2; i++)
        {
            Palm(i, t, time, out var at, out var fingers, out var back);
            Reach(i, at, fingers, back, s);
            if (s >= 1) Slip = Mathf.Max(Slip, (hand[i].position + hand[i].rotation * Quaternion.Inverse(flat[i]) * palm[i] - at).magnitude);
        }
        feet.Hide();
    }
    float stretch;
    // how far the hands are off what they lie on, and whether that is the keys
    public float Slip { get; private set; }
    public float Typing => type;
    // for the pictures: at the keys, or sitting back
    public void Work(bool on) { works = on; turnIn = 1e3f; }
}
