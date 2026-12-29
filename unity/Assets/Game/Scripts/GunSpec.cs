using UnityEngine;

// The guns he carries, by 00's own numbers (things/gun/items: paintball.ron, rifle.ron, rpg.ron). Places are in the gun's own
// metres as 00 has them: x right, y up, -z the way it points.
public class GunSpec
{
    public enum Kind { Paint, Bullet, Rocket }
    public string model;
    public Kind kind;
    public bool auto;
    public int mag, cooldown, reload, empty, draw;
    public float range, kick, kickMax, decay, hip, aim, move, aimed, climb, aimEase, hipEase;
    // where it is held: the anchor the hand carries it by, the middle of the grip, and how far that leans back
    public Vector3 muzzle, hold, grip;
    public float rake, size = .60f, low = -.7f, blade = 48, belt;
    // what moves in it: how far the bolt goes back and how long it takes home, how far the magazine drops, how far the warhead slides in
    public float cycle, cycleTime, drop, slide;
    // the look is thrown up and across by each shot of a burst (radians)
    public Vector2[] shove;

    public static readonly GunSpec[] All =
    {
        new GunSpec
        {
            model = "gun", kind = Kind.Paint, auto = true, mag = 100, cooldown = 8, reload = 120, empty = 150, draw = 16, range = 70,
            kick = .05f, kickMax = .4f, decay = .85f, hip = .03f, aim = .008f, move = .004f, aimed = .35f, climb = .004f, aimEase = .18f, hipEase = .22f,
            muzzle = new Vector3(0, .045f, -.545f), hold = new Vector3(0, -.06f, .105f), grip = new Vector3(0, -.075f, .1f), rake = .22f,
            shove = new[] { new Vector2(.004f, .0015f) },
        },
        new GunSpec
        {
            model = "rifle", kind = Kind.Bullet, auto = true, mag = 30, cooldown = 6, reload = 90, empty = 120, draw = 16, range = 160,
            kick = .16f, kickMax = 1.1f, decay = .88f, hip = .028f, aim = .004f, move = .004f, aimed = .35f, climb = .012f, aimEase = .16f, hipEase = .22f,
            muzzle = new Vector3(0, .03f, -.485f), hold = new Vector3(0, -.05f, .14f), grip = new Vector3(0, -.066f, .145f), rake = .33f, size = .62f,
            cycle = .05f, cycleTime = .06f, drop = .14f,
            shove = new[]
            {
                new Vector2(.011f, 0), new Vector2(.013f, .001f), new Vector2(.013f, .002f), new Vector2(.012f, .003f), new Vector2(.01f, .0045f), new Vector2(.009f, .005f),
                new Vector2(.008f, .0025f), new Vector2(.008f, -.002f), new Vector2(.008f, -.0045f), new Vector2(.008f, -.005f), new Vector2(.008f, -.002f), new Vector2(.008f, .002f),
            },
        },
        new GunSpec
        {
            model = "rpg", kind = Kind.Rocket, auto = false, mag = 1, cooldown = 30, reload = 150, empty = 150, draw = 24, range = 150,
            kick = .12f, kickMax = .2f, decay = .88f, hip = .02f, aim = .003f, move = .004f, aimed = .4f, climb = 0, aimEase = .14f, hipEase = .18f,
            muzzle = new Vector3(0, 0, -.76f), hold = new Vector3(0, -.1f, -.43f), grip = new Vector3(0, -.108f, -.43f), rake = .18f, low = .42f, blade = 26, belt = .27f,
            slide = .14f,
            shove = new[] { new Vector2(.045f, .01f) },
        },
    };
}

// The model of one of them, with the parts that move on it (00's apps/client/src/guns.rs, part_moves).
public class GunRig
{
    // a magazine goes out, is away, and comes home; a warhead is seated this share into the reload and takes so long to slide in
    public const float Out = .18f, Away = .55f, Home = .3f, SeatAt = .55f, SeatTime = .3f;
    public readonly Transform t;
    public readonly Transform bolt, mag, round;
    readonly Vector3 boltAt, magAt, roundAt;
    readonly Renderer[] all;
    public readonly GunSpec spec;
    bool shown = true;

    public GunRig(Transform t, GunSpec spec)
    {
        this.t = t;
        this.spec = spec;
        all = t.GetComponentsInChildren<Renderer>(true);
        foreach (var r in all)
        {
            string n = r.name;
            if (n.StartsWith("bolt")) { bolt = r.transform; boltAt = t.InverseTransformPoint(bolt.position); }
            else if (n.StartsWith("mag")) { mag = r.transform; magAt = t.InverseTransformPoint(mag.position); }
            else if (n.StartsWith("round")) { round = r.transform; roundAt = t.InverseTransformPoint(round.position); }
        }
    }

    public void Show(bool on) { shown = on; foreach (var r in all) r.enabled = on; }

    // seconds into the reload, or below nothing when there is none
    public static float Into(GunSim g) => g.reload > 0 ? (g.reloadLen - g.reload) / 60f : -1;
    static float Bump(float k) => k <= 0 || k >= 1 ? 0 : Mathf.Sin(k * Mathf.PI);
    // how far the magazine is from its well: down out of it, to his belt and back up with a full one
    public static Vector3 MagAt(GunSpec g, float s)
    {
        if (s < 0 || s > Away + Home) return Vector3.zero;
        float o = s < Out ? s / Out : s < Away ? 1 : 1 - (s - Away) / Home, belt = Bump((s - Out * .6f) / (Away + Home * .4f - Out * .6f));
        return new Vector3(-.06f, -.26f, .16f) * belt + Vector3.down * (g.drop * o);
    }
    // the next warhead: brought up from his belt to before the tube, then pushed home; false while there is none
    public static bool RoundAt(GunSim g, float s, out Vector3 off)
    {
        off = Vector3.zero;
        if (s < 0) return g.mag > 0;
        float seat = SeatAt * g.reloadLen / 60f, up = Mathf.Clamp01((s - seat + .5f) / .45f);
        off = Vector3.back * (g.spec.slide * (1 - Mathf.Clamp01((s - seat) / SeatTime)));
        off += new Vector3(-.12f, -.42f, .30f) * (1 - Ik.Smooth(up));
        return up > 0;
    }

    // the magazine or warhead stays with the hand that has it, while it is out of the gun
    public void Carry(Vector3 by)
    {
        if (mag && (mag.position - t.TransformPoint(magAt)).magnitude > .03f) mag.position += by;
        if (round && (round.position - t.TransformPoint(roundAt)).magnitude > spec.slide * spec.size * 1.05f) round.position += by;
    }

    // 00's -z is the way it points, Unity's is +z
    static Vector3 Turned(Vector3 v) => new Vector3(v.x, v.y, -v.z);

    public void Move(GunSim g)
    {
        float s = Into(g), size = spec.size;
        if (bolt)
        {
            float t0 = g.shots > 0 ? (g.sinceShot + g.part) / 60f : 9, back = t0 < spec.cycleTime ? 1 - t0 / spec.cycleTime : 0;
            // after an empty magazine the action is worked once
            if (s >= 0 && g.reloadLen == spec.empty) back = Mathf.Max(back, Mathf.Sin(Mathf.Clamp01((s - 1.25f) / .3f) * Mathf.PI));
            bolt.position = t.TransformPoint(boltAt + Vector3.back * (spec.cycle * size * back));
        }
        if (mag) mag.position = t.TransformPoint(magAt + Turned(MagAt(spec, s)) * size);
        if (round)
        {
            bool here = RoundAt(g, s, out var off);
            round.GetComponent<Renderer>().enabled = shown && here;
            round.position = t.TransformPoint(roundAt + Turned(off) * size);
        }
    }
}
