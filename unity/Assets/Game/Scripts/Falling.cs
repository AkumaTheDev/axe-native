using System.Collections.Generic;
using UnityEngine;

// The falling tree: its own weight on the last strip of wood, slowly at first and then faster and faster; the strip tears when the notch has
// closed. What is in its way takes it: people and he go down, windows burst, boxes and goods fly, thin trees or trees already cut go down
// with it, and one that is strong enough holds it, so that it hangs in it or slides off. Then it lies there.
public partial class ChopTree
{
    Rigidbody body;
    HingeJoint hinge;
    Vector3 fall, pivot;
    float age, rests, sinks, wasSpin, leaned;
    bool landed, torn, loud;
    // how far its longest boughs reach out; when it last leaned on another tree
    float crown, leant;
    int combs;
    public float Crown => crown;
    // what it met on its way, for checks
    public string Met = "";
    readonly HashSet<Object> struck = new HashSet<Object>();
    readonly Vector3[] was = new Vector3[Points];
    const int Points = 9;
    static readonly Collider[] near = new Collider[48];
    static readonly List<ChopTree> lying = new List<ChopTree>();
    public float Lean => top ? Vector3.Angle(top.up, Vector3.up) : 0;
    public bool Landed => landed;
    public bool Torn => torn;
    public Vector3 Fall => fall;
    public float Long => 14.5f * Size;

    // every tree leans a little its own way
    Vector3 Own_ { get { float a = Mathf.Abs(id * 2.399f % 6.283f) + 1; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); } }

    // push: from another tree, if one brought it down
    public void Topple(Vector3 push)
    {
        if (falling) return;
        falling = true;
        if (World.Main) World.Main.Fell(id);
        if (TryGetComponent(out LODGroup near_)) near_.ForceLOD(0);
        // over the side where the wood is missing: what is left stands off the middle, and the weight hangs past it
        Vector3 to = Own_ * (thick * .35f), keep = Vector3.zero;
        foreach (var c in cuts) { Vector3 w = transform.TransformDirection(c.way); to += w * c.deep; keep -= w * (c.deep * .5f); }
        to += push;
        to.y = 0;
        fall = to.normalized;
        top.localRotation = Quaternion.identity; top.localPosition = Vector3.zero;
        pivot = transform.position + Vector3.up * cut + keep;
        foreach (var c in top.GetComponentsInChildren<Collider>()) c.enabled = false;

        // the trunk as a row of rounds, and the boughs that hold it off the ground
        float up = Low, end = 13.2f;
        const int Rods = 6;
        for (int i = 0; i < Rods; i++)
        {
            float a = Mathf.Lerp(up + .04f, end, i / (float)Rods), b = Mathf.Lerp(up + .04f, end, (i + 1) / (float)Rods), r = Round((a + b) / 2 * Size) / Size * .93f;
            var c = top.gameObject.AddComponent<CapsuleCollider>();
            c.direction = 1; c.center = Vector3.up * ((a + b) / 2); c.height = b - a + r; c.radius = r;
            if (i == 0) { c.height = b - a; }
            c.sharedMaterial = Rough;
        }
        for (int i = 0; i < 4; i++)
        {
            var c = top.gameObject.AddComponent<SphereCollider>();
            c.center = Vector3.up * (5.2f + i * 2.2f); c.radius = .50f - i * .09f;
            c.sharedMaterial = Rough;
        }
        // while it still turns on its own stump, the stump is not in its way: what is cut out between them has room for it
        low ??= Own(transform);
        Stumped(false);
        crown = 0;
        foreach (var f in top.GetComponentsInChildren<MeshFilter>())
        {
            if (!f.sharedMesh) continue;
            var bb = f.sharedMesh.bounds; Vector3 k = f.transform.lossyScale;
            crown = Mathf.Max(crown, Mathf.Max(bb.extents.x * k.x, bb.extents.z * k.z));
        }
        crown = Mathf.Min(crown, 4.5f * Size);
        body = top.gameObject.AddComponent<Rigidbody>();
        // green fir: 800 kg to the cubic metre, a trunk that tapers, and its boughs
        float len = Long - cut, m = 800 * Mathf.PI * thick * thick * len * .42f + 40 * len * Size;
        body.mass = m;
        body.centerOfMass = Vector3.up * (up + (14.5f - up) * .36f);
        float across = m * len * len / 14;
        body.inertiaTensor = new Vector3(across, m * thick * thick * 1.2f, across);
        body.inertiaTensorRotation = Quaternion.identity;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        body.maxDepenetrationVelocity = 1.5f;
        body.solverIterations = 12;
        body.linearDamping = .02f;
        body.angularDamping = .10f;
        // nothing makes it go round faster than its own weight would by the time it is down
        body.maxAngularVelocity = 1.5f * Mathf.Sqrt(29.4f / len);
        body.sleepThreshold = .02f;
        // it turns over the strip that is left
        hinge = top.gameObject.AddComponent<HingeJoint>();
        hinge.autoConfigureConnectedAnchor = false;
        hinge.anchor = top.InverseTransformPoint(pivot);
        hinge.connectedAnchor = pivot;
        hinge.axis = top.InverseTransformDirection(Vector3.Cross(Vector3.up, fall));
        hinge.enablePreprocessing = false;
        // the last fibres still hold a little, for a moment
        body.angularVelocity = Vector3.Cross(Vector3.up, fall) * (push.sqrMagnitude > 0 ? .35f : .07f);
        for (int i = 0; i < Points; i++) was[i] = Along(i);
        Sfx.Creaks(pivot);
        lying.RemoveAll(t => !t);
        lying.Add(this);
        // no more than a handful lie about; the oldest goes first
        if (lying.Count > 7) { if (lying[0].sinks <= 0) lying[0].sinks = .001f; }
    }
    static PhysicsMaterial rough;
    static PhysicsMaterial Rough => rough ? rough : rough = new PhysicsMaterial("trunk") { dynamicFriction = .75f, staticFriction = .85f, bounciness = .02f, bounceCombine = PhysicsMaterialCombine.Minimum };

    Vector3 Along(int i) => top.TransformPoint(Vector3.up * Mathf.Lerp(Low + .3f, 13.4f, i / (Points - 1f)));

    void FixedUpdate() { if (falling) Tick(Time.fixedDeltaTime); }
    public void Tick(float dt)
    {
        if (!body) return;
        age += dt;
        float lean = Lean;
        if (hinge)
        {
            // the notch is shut, or it was turned out of its place: the fibres tear
            if (lean > 58) Tear();
            else if (!loud && lean > 24) { loud = true; Sfx.Breaks(pivot, .5f); }
        }
        float spin = body.angularVelocity.magnitude;
        Meet(dt);
        // stopped short: it has come down on something
        if (!landed && lean > 25 && wasSpin > .45f && spin < wasSpin * .62f) Down(wasSpin);
        wasSpin = Mathf.Max(spin, wasSpin - dt * 2);
        rests = spin < .05f && body.linearVelocity.magnitude < .08f && lean > 25 ? rests + dt : 0;
        if (rests > 1.5f && !landed) Down(.3f);
        if (rests > 1.5f && !body.isKinematic) { if (hinge) Tear(); body.isKinematic = true; }
        if (age > 45 && !body.isKinematic && lean > 25) body.isKinematic = true;
        // it lies there until others have taken its place, or he is long gone
        if (body.isKinematic && sinks <= 0 && Player.Main && (Player.Main.transform.position - top.position).sqrMagnitude > 70 * 70) sinks = .001f;
        if (sinks <= 0) return;
        body.isKinematic = true;
        sinks += dt;
        top.position += Vector3.down * (.35f * dt);
        if (sinks > 4) { lying.Remove(this); top.gameObject.SetActive(false); enabled = false; }
    }

    void Stumped(bool solid)
    {
        foreach (var a in top.GetComponents<Collider>()) foreach (var b in low) if (a && b) Physics.IgnoreCollision(a, b, !solid);
    }
    void Tear()
    {
        if (torn) return;
        torn = true;
        Stumped(true);
        Glass.Kill(hinge);
        hinge = null;
        Sfx.Breaks(pivot);
        Notch.Torn(this, cuts, thick / Size, wood);
        if (!Litter.Main) return;
        for (int i = 0; i < 14; i++) { float s = Random.Range(.03f, .11f); Litter.Main.Throw(Litter.Kind.Chip, pivot + Random.insideUnitSphere * thick * .6f, (fall * Random.Range(-.6f, 1.2f) + Vector3.up * Random.Range(.8f, 2.4f) + Random.insideUnitSphere) * 1.4f, new Vector3(s, .006f, s * .22f)); }
    }

    // the blow as it lands: heard, felt, dust along its whole length and needles in the air
    void Down(float hard)
    {
        landed = true;
        float k = Mathf.Clamp01(hard / 1.4f) * Mathf.Clamp01(thick / .3f);
        Vector3 mid = Along(4);
        Sfx.Falls(mid, .35f + .65f * k);
        if (World.Main) World.Main.stir.Crash(transform.position, Vector3.ProjectOnPlane(top.up, Vector3.up).normalized, 10 * Size);
        var p = Player.Main;
        if (p) p.cam.Shake(.13f * k * Mathf.Clamp01(8 / Vector3.Distance(mid, p.transform.position)));
        Needles(70, 0);
        if (!p || !p.shots) return;
        for (int i = 1; i < Points; i++)
            for (int j = 0; j < 4; j++)
            {
                Vector3 at = Along(i) + new Vector3(Random.Range(-.8f, .8f), 0, Random.Range(-.8f, .8f));
                float g = Land.H(at.x, at.z);
                if (at.y - g > 2.2f) continue;
                at.y = g + .12f;
                p.shots.Dust(at, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(.3f, 1.3f), Random.Range(-1.6f, 1.6f)) * (.5f + k), Random.Range(.35f, .7f), Random.Range(.9f, 1.8f));
            }
    }

    // everything that the trunk sweeps through between one step and the next
    void Meet(float dt)
    {
        if (body.isKinematic || dt <= 0) return;
        var p = Player.Main;
        float lean = Lean;
        bool leans = false;
        for (int i = 0; i < Points; i++)
        {
            Vector3 a = was[i], b = Along(i);
            was[i] = b;
            Vector3 v = (b - a) / dt;
            float speed = v.magnitude;
            // lying against something it hardly moves, but it weighs on it all the same
            bool weighs = lean > 6 && age - leant > .12f;
            if (speed < .7f && !weighs) continue;
            Vector3 next = i + 1 < Points ? Along(i + 1) : b;
            float r = Round(Vector3.Distance(b, transform.position)), wide = r + (i > 2 ? .30f : .03f);
            // panes, from where this bit was to where it is, and a little ahead: the boughs come first
            if (Glass.Strike(a, b + v.normalized * wide, 1, v)) body.angularVelocity *= .995f;
            // the boughs reach far beyond the trunk: where that comes to rest on a wall, they go through the windows in it
            float up = Mathf.Lerp(Low + .3f, 13.4f, i / (Points - 1f));
            if (up > 3 && speed > .5f && (++combs + i) % 3 == 0)
            {
                float bough = crown * .85f * Mathf.Clamp01((14.5f - up) / 10), hangs = .8f;
                // ahead and to both sides, straight and hanging
                Vector3 on = new Vector3(v.x, 0, v.z).normalized;
                for (int k = 0; k < 6; k++) Glass.Strike(b, b + (Quaternion.AngleAxis((k % 3 - 1) * 34, Vector3.up) * on + Vector3.down * (k < 3 ? .25f : hangs)).normalized * bough, 1, v);
            }
            Loose.Crush(b, next, wide, v);
            int n = Physics.OverlapCapsuleNonAlloc(b, next, wide, near, ~0, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++)
            {
                var c = near[k];
                if (c.transform.IsChildOf(transform)) continue;
                var who = Person.Of(c);
                if (who) { if (speed > 1.5f && struck.Add(who)) { who.Fall(v * .55f); who.Wound(c, b, v, Mathf.Min(140, speed * 16), .8f); } continue; }
                var t = c.GetComponentInParent<ChopTree>();
                if (t && t != this && t.Stands && (weighs || !struck.Contains(t))) { leans = true; Bump(t, b, v, lean, struck.Add(t)); }
            }
            if (!p || p.Down || speed < .7f || struck.Contains(p)) continue;
            Vector3 low = p.transform.position + Vector3.up * .3f, high = low + Vector3.up * .85f;
            if (Gap(low, high, b, next) > r + .24f) continue;
            struck.Add(p);
            p.Knock(new Vector3(v.x, Mathf.Clamp(v.y, -1.5f, 2), v.z) * .7f + Vector3.up * .4f);
        }
        if (leans) leant = age;
    }
    // how near two lines come to each other, tried at a few places
    static float Gap(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        float least = 99;
        for (int i = 0; i <= 4; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / 4f), e = d - c;
            float k = e.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(p - c, e) / e.sqrMagnitude);
            least = Mathf.Min(least, Vector3.Distance(p, c + e * k));
        }
        return least;
    }

    // green wood breaks at some 40 N to the square millimetre: a trunk's strength goes with the third power of how thick it is, and with what the
    // axe has left of it. The blow is stopped within a tenth of a second
    void Bump(ChopTree t, Vector3 at, Vector3 v, float lean, bool first)
    {
        float up = Mathf.Max(.4f, at.y - t.transform.position.y - t.cut), arm = Mathf.Max(1, Vector3.Distance(at, pivot));
        float heavy = body.inertiaTensor.x / (arm * arm), pushes = heavy * v.magnitude / .1f * up + body.mass * 9.81f * body.centerOfMass.y * Size * Mathf.Sin(lean * Mathf.Deg2Rad) / arm * up, left = Mathf.Max(.05f, 1 - t.Through), bears = 40e6f * .785f * t.thick * t.thick * t.thick * left * left * left;
        if (first) { t.Needles(16, 0); Sfx.Breaks(at, .45f); }
        if (first || pushes >= bears) Met += $" {t.thick * 200:0} cm at {up:0.0} m, leaning {lean:0}, {pushes / bears:0.0} of what it bears;";
        if (pushes < bears) { if (first) t.Shiver(at, Mathf.Clamp(.4f + pushes / bears, .4f, 1)); return; }
        Vector3 way = new Vector3(v.x, 0, v.z).normalized;
        t.Topple(way * (t.thick * 2));
        body.angularVelocity *= .8f;
    }
    // run into by something of this weight: it is stopped within a fifth of a second
    public void Rammed(Vector3 at, Vector3 v, float heavy)
    {
        if (falling) return;
        float up = Mathf.Max(.5f, at.y - transform.position.y), pushes = heavy * v.magnitude / .2f * up;
        Needles(24, 0);
        if (pushes < Bears(thick, Through)) { Shiver(at - v, Mathf.Clamp01(.3f + pushes / Bears(thick, Through))); return; }
        v.y = 0;
        Topple(v.normalized * (thick * 2));
    }
    // how strong a blow it would take, for checks
    public static float Bears(float thick, float through) { float l = Mathf.Max(.05f, 1 - through); return 40e6f * .785f * thick * thick * thick * l * l * l; }
}
