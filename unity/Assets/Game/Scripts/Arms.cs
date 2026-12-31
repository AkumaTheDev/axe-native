using UnityEngine;

// What the hands do: the marker from the hip, at the shoulder or carried low (00's things/biped/anim/aim.rs), and the axe
// in the right fist, swung by 00's chop and sweep (Swing.cs).
public class Arms
{
    readonly Hands hands;
    readonly Transform[] spine = new Transform[3];
    readonly Transform neck, head, axe, offArm;
    readonly Hands.Hold onAxe, onBall, onSpark;
    // the particle axe lies in the same fist, its handle the same way
    readonly Vector3 sparkAt;
    readonly Quaternion sparkTurn;
    Transform spark;
    // for each gun: the firing hand, the other hand in front, and what that one takes to reload
    readonly Hands.Hold[] onGrip = new Hands.Hold[3], onFore = new Hands.Hold[3], onLoad = new Hands.Hold[3];
    readonly Hands.Hold[] fist = new Hands.Hold[2];
    float lob;
    readonly Vector3 axeAt, axeHandle, axeEdge, axeHead;
    readonly Quaternion axeTurn;
    float hold, free;
    // 1 when both hands are for climbing
    public float Free => free;
    public Vector3 Muzzle { get; private set; }
    // the way the gun points and its other two directions; where shells leave it and where the bazooka blows out behind
    public Vector3 Ahead { get; private set; } = Vector3.forward;
    public Vector3 Side { get; private set; } = Vector3.right;
    public Vector3 Port { get; private set; }
    public Vector3 Tail { get; private set; }
    // for checks: how deep the gun is in his head, and how far each palm is from what it holds
    public float Deep { get; private set; }
    public readonly float[] Miss = new float[2];
    public Transform RightHand => hands.Hand(1);
    public Hands Hands => hands;
    public Hands.Hold Fisted(int side) => fist[side];

    public Arms(Transform m, Hands hands, Transform axe)
    {
        this.hands = hands;
        this.axe = axe;
        spine[0] = Ik.Find(m, "spine"); spine[1] = Ik.Find(m, "chest"); spine[2] = Ik.Find(m, "upper_chest");
        neck = Ik.Find(m, "neck"); head = Ik.Find(m, "head"); offArm = Ik.Find(m, "upper_arm.L");
        Vector3 X = Vector3.right, Y = Vector3.up;

        // the axe: how thick its handle is where he holds it, then the handle is laid into the palm
        var mesh = axe.GetComponent<MeshFilter>().sharedMesh;
        Vector3 size = mesh.bounds.size, longest = size.x > size.y && size.x > size.z ? X : size.y > size.z ? Y : Vector3.forward;
        var at = new System.Collections.Generic.List<Vector3>();
        foreach (var v in mesh.vertices) at.Add(hands.In(1, axe.TransformPoint(v)));
        Vector3 way = hands.In(1, axe.TransformPoint(longest)) - hands.In(1, axe.position);
        way = way.normalized * Mathf.Sign(way.y);
        Vector3 lo = Vector3.one * 9, hi = -lo;
        float butt = 9, top = -9;
        foreach (var p in at)
        {
            float a = Vector3.Dot(p, way);
            butt = Mathf.Min(butt, a); top = Mathf.Max(top, a);
            if (Mathf.Abs(p.y) < .06f) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
        }
        float half = (hi.x - lo.x) / 2, thick = (hi.z - lo.z) / 2;
        Vector3 seat = hands.Map(1).Seat(thick), mid = (lo + hi) / 2;
        mid.y = seat.y;
        // held near the end of the handle
        Vector3 shift = seat - mid + way * (seat.y - .095f - butt);
        Vector3 World(Vector3 p) => hands.Point(1, p) - hands.Hand(1).position;
        axe.position += World(shift);
        axeAt = axe.localPosition;
        axeTurn = axe.localRotation;
        onAxe = hands.Take(1, new[] { HandMap.Bar.Of(seat, way, X, half, thick, Mathf.Min(half, thick) * .75f, .3f, .6f) });
        // the edge: the side of the head that stands out furthest from the handle
        Vector3 edge = Vector3.zero;
        foreach (var p in at)
        {
            Vector3 off = p - mid - way * Vector3.Dot(p - mid, way);
            if (Vector3.Dot(p, way) > top - .16f && off.sqrMagnitude > edge.sqrMagnitude) edge = off;
        }
        int heads = 0;
        var own = mesh.vertices;
        for (int i = 0; i < at.Count; i++) if (Vector3.Dot(at[i], way) > top - .16f) { axeHead += own[i]; heads++; }
        axeHead /= heads;
        Quaternion inv = Quaternion.Inverse(hands.Hand(1).rotation);
        axeHandle = inv * World(way).normalized;
        axeEdge = inv * World(edge).normalized;
        Debug.Log($"AXE handle {half * 2000:0} x {thick * 2000:0} mm, moved {shift * 1000} mm into the palm, edge {edge * 1000}, finger gaps {Gaps(onAxe)} mm");

        const float Thick = Boomerang.Height * .051f;
        Vector3 bar = hands.Map(1).Seat(Thick), up_ = World(way).normalized, out_ = Vector3.ProjectOnPlane(World(edge), up_).normalized;
        onSpark = hands.Take(1, new[] { HandMap.Bar.Of(bar, way, X, Thick, Thick, Thick, .3f, .6f) });
        sparkAt = axe.InverseTransformPoint(hands.Point(1, bar) - up_ * .095f);
        sparkTurn = Quaternion.Inverse(axe.rotation) * Quaternion.LookRotation(Vector3.Cross(out_, up_), up_);
        Debug.Log($"AXE the axe is {(top - butt) * 1000:0} mm long, the particle axe {Boomerang.Height * 1000:0}; finger gaps {Gaps(onSpark)} mm");

        // each gun's grip and trigger, what the other hand holds, and what it reloads with (sizes from blender/gun.py and guns.py)
        Hands.Hold Take(int side, float half, float thick, float round, float up, float down, float size, params HandMap.Bar[] trigger) =>
            hands.Take(side, new[] { HandMap.Bar.Of(hands.Map(side).Seat(thick * size), Y, X, half * size, thick * size, round * size, up * size, down * size) }, trigger.Length > 0 ? trigger : null);
        HandMap.Bar[] Trigger(float thick, float ahead, float up, float under, float S)
        {
            Vector3 q = hands.Map(1).Seat(thick * S);
            return new[] { HandMap.Bar.Of(q + X * (ahead * S) + Y * (up * S), Y, X, .004f * S, .003f * S, .002f * S, .03f * S, .03f * S), HandMap.Bar.Of(q + Y * (under * S), X, Y, .02f * S, .015f * S, .006f * S, .1f, .03f) };
        }
        float a0 = GunSpec.All[0].size, a1 = GunSpec.All[1].size, a2 = GunSpec.All[2].size;
        onGrip[0] = Take(1, .023f, .018f, .012f, .065f, .065f, a0, Trigger(.018f, .06f, .047f, .05f, a0));
        onFore[0] = Take(0, .021f, .021f, .021f, .055f, .055f, a0);
        onLoad[0] = Take(0, .074f, .074f, .074f, .15f, .13f, a0);
        onGrip[1] = Take(1, .024f, .015f, .010f, .050f, .050f, a1, Trigger(.015f, .077f, .032f, .047f, a1));
        onFore[1] = Take(0, .023f, .025f, .012f, .085f, .085f, a1);
        onLoad[1] = Take(0, .034f, .0135f, .008f, .07f, .09f, a1);
        onGrip[2] = Take(1, .021f, .015f, .008f, .055f, .055f, a2, Trigger(.015f, .045f, .034f, .05f, a2));
        onFore[2] = Take(0, .020f, .020f, .020f, .050f, .050f, a2);
        onLoad[2] = Take(0, .046f, .046f, .046f, .05f, .07f, a2);
        onBall = hands.Take(0, new[] { HandMap.Bar.Of(hands.Map(0).Seat(Bombs.Size), Y, X, Bombs.Size, Bombs.Size, Bombs.Size, Bombs.Size * .6f, Bombs.Size * .6f) });
        for (int i = 0; i < 2; i++) fist[i] = hands.Fist(i);
        for (int i = 0; i < 3; i++) Debug.Log($"AXE {GunSpec.All[i].model} finger gaps: grip {Gaps(onGrip[i])}, front {Gaps(onFore[i])}, reload {Gaps(onLoad[i])} mm");
    }
    public static string Gaps(Hands.Hold h) => string.Join(" ", System.Array.ConvertAll(h.gaps, g => (g * 1000).ToString("0.0")));

    // while he throws, his left arm is 00's again and its hand is round the bomb until it lets go
    public void Lob(int stage, float dt)
    {
        lob = Mathf.MoveTowards(lob, stage == 0 ? 0 : 1, dt / (stage == 0 ? .25f : .12f));
        if (stage == 1 || stage == 2) hands.Close(0, onBall, Ik.Smooth(lob));
    }
    public Vector3 Palm => hands.Point(0, onBall.seat);

    // both palms flat on the sides of the box he carries, where 00 has them: its hands are blocks, his have their own thickness
    // sunk: how far his hips have come down on a slope, which the box has not
    public void Press(Delivery.Crate c, float yaw, float w, float sunk)
    {
        if (w <= 0) return;
        // raised over a desk his hands go with it
        Vector3 up = c.away + Vector3.up * sunk;
        if (up.sqrMagnitude > 1e-6f) for (int i = 0; i < 2; i++) hands.Nudge(i, up * w);
        Quaternion q = c.t.rotation * c.lie;
        q *= Quaternion.AngleAxis(Mathf.Round(Mathf.DeltaAngle(q.eulerAngles.y, yaw) / 90) * 90, Vector3.up);
        for (int i = 0; i < 2; i++)
        {
            Vector3 way = q * (i == 0 ? Vector3.left : Vector3.right);
            float off = Vector3.Dot(c.t.position + way * Delivery.Half - hands.Palm(i), way);
            hands.Nudge(i, way * (Mathf.Clamp(off, -.12f, .12f) * w));
        }
    }

    // his head is far bigger than 00's: how big, in its own bone's space
    Vector3 skullAt, skull;
    public void Skull(System.Func<Transform, Matrix4x4> rest, System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Transform, Vector3>> flesh)
    {
        Matrix4x4 to = rest(head).inverse;
        Vector3 lo = Vector3.one * 9, hi = -lo;
        foreach (var p in flesh)
        {
            if (p.Key != head) continue;
            Vector3 v = Quaternion.Inverse(rest(head).rotation) * (p.Value - (Vector3)rest(head).GetColumn(3));
            lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v);
        }
        skullAt = (lo + hi) / 2; skull = (hi - lo) / 2;
        Debug.Log($"AXE his head is {skull * 2000} mm about {skullAt * 1000}");
    }
    // how far (m) a point is inside it, and the way out
    public float InHead(Vector3 p, float round, out Vector3 way)
    {
        Vector3 v = Quaternion.Inverse(head.rotation) * (p - head.position) - skullAt, wide = skull + Vector3.one * round;
        Vector3 q = new Vector3(v.x / wide.x, v.y / wide.y, v.z / wide.z);
        float far = q.magnitude;
        way = far > 1e-4f ? head.rotation * v.normalized : root.forward;
        return far >= 1 || far < 1e-4f ? 0 : v.magnitude * (1 / far - 1);
    }
    Transform root => axe.root;
    const float Knuckles = .045f;
    // 00 punches at the height of its chin, which is inside his head: a stretched arm comes down from the shoulder as a whole until
    // its fist passes under his face, a bent one goes round it; the wrists stay in line with the arms, as a punch lands
    public void Clear(float guard)
    {
        for (int i = 0; i < 2; i++)
        {
            Transform up = hands.Shoulder(i);
            Vector3 way = Vector3.ProjectOnPlane(hands.Palm(i) - up.position, Vector3.up);
            float k = Ik.Smooth(Mathf.InverseLerp(.55f, .8f, hands.Stretch(i))) * guard;
            if (k > 0 && way.sqrMagnitude > 1e-4f)
            {
                Vector3 across = Vector3.Cross(Vector3.up, way.normalized);
                float need = 0;
                for (float a = 0; a <= 50; a += 2)
                {
                    need = a;
                    Vector3 p = up.position + Quaternion.AngleAxis(a, across) * (hands.Palm(i) - up.position);
                    if (InHead(p, Knuckles, out _) <= 0) break;
                }
                Ik.Turn(up, across, need * k);
            }
            for (int n = 0; n < 4; n++)
            {
                if (guard > 0) hands.Lock(i, Ik.Smooth(guard));
                float deep = InHead(hands.Palm(i), Knuckles, out var out_);
                if (deep > 0) hands.Nudge(i, out_ * deep);
            }
        }
    }
    public Vector3 Elbow(int side) => hands.Elbow(side);

    // the axe rides in the fist; the animation knows nothing of the palm
    public void Fist(bool armed, bool bare = false, float guard = 0, int gun = 0, bool dots = false, bool gone = false)
    {
        axe.localPosition = axeAt;
        axe.localRotation = axeTurn;
        if (bare)
        {
            // open hands hang loose; the guard closes them
            float w = Ik.Smooth(guard) * (1 - Ik.Smooth(free));
            hands.Close(0, fist[0], w * (1 - Ik.Smooth(lob)));
            hands.Close(1, fist[1], w);
            return;
        }
        hands.Close(1, dots ? onSpark : onAxe, (1 - hold) * (1 - Ik.Smooth(free)) * (gone ? .4f : 1));
        if (armed && hold > 0) hands.Close(1, onGrip[gun], hold);
    }

    public void Take(Transform t)
    {
        spark = t;
        t.SetParent(axe, false);
        t.localPosition = sparkAt; t.localRotation = sparkTurn;
        Vector3 s = axe.lossyScale;
        t.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
    }
    public Vector3 SparkHand => hands.Point(1, onSpark.seat);
    public Vector3 SparkMiddle => spark.TransformPoint(Boomerang.Points().bounds.center);
    // the throw is the overhead chop, let go of on the way down; then the hand goes out to what comes back
    public void Throw(Boomerang b, Transform root, Quaternion chestTurn)
    {
        float w = Ik.Smooth(b.Shows);
        // (the chop's places: 0 beside him, 1 drawn back over the shoulder, 2 struck, 3 through; it leaves his hand a little past his head)
        const float Leaves = 1.62f;
        if (w > 0) Cut(b.phase == Boomerang.Phase.Draws ? w : b.Swung < Boomerang.Gone ? Mathf.Lerp(1, Leaves, b.Swung / Boomerang.Gone) : Mathf.Lerp(Leaves, 3, (b.Swung - Boomerang.Gone) / (1 - Boomerang.Gone)), true, w, root, chestTurn, -10);
        w = Ik.Smooth(b.Reaches);
        if (w <= 0) return;
        Vector3 to = b.flying.position - hands.Shoulder(1).position;
        // never across his face
        Vector3 own = Quaternion.Inverse(root.rotation) * to.normalized;
        own.x = Mathf.Max(own.x, .25f); own.z = Mathf.Max(own.z, .1f); own.y = Mathf.Clamp(own.y, -.5f, .6f);
        to = root.rotation * own.normalized;
        hands.Grab(1, hands.Shoulder(1).position + to * (hands.ArmLength(1) * .9f), (to + Vector3.up * .5f).normalized, (Vector3.up - root.right * .3f).normalized, onSpark, Vector3.down + root.right * .3f, w);
    }

    // the middle of its head
    public Vector3 AxeHead => axe.TransformPoint(axeHead);

    // how far the axe has slipped from where his fist holds it
    public float Slip => Vector3.Distance(axe.localPosition, axeAt) * RightHand.lossyScale.x + Quaternion.Angle(axe.localRotation, axeTurn);
    public string Where => $"{axe.parent.name} at {axe.localPosition * 1000} scale {axe.localScale} in {RightHand.lossyScale} turned {axe.localEulerAngles}, bounds {axe.GetComponent<Renderer>().localBounds}, fist {hands.Point(1, onAxe.seat)}, handle {axe.GetComponent<Renderer>().bounds.center}, free {free} hold {hold}";

    public void Stow(bool on, float dt) => free = Mathf.MoveTowards(free, on ? 1 : 0, dt / (on ? .13f : .22f));

    // through his belt: the axe on the right, its head at his hip and its handle down his thigh; the marker on the same side, its nose down
    public void Belt(Quaternion pelvis, Vector3 mid, GunRig rig, bool armed)
    {
        float w = Ik.Smooth(free);
        if (w <= 0) return;
        Transform h = RightHand;
        if (armed)
        {
            Transform gun = rig.t;
            Quaternion q = pelvis * Quaternion.LookRotation(new Vector3(.10f, -1, -.18f), new Vector3(0, -.2f, 1));
            mid -= q * Vector3.forward * (rig.spec.belt * rig.spec.size);
            gun.SetPositionAndRotation(Vector3.Lerp(gun.position, mid + pelvis * new Vector3(.185f, .02f, -.01f), hold > .01f ? w : 1), Quaternion.Slerp(gun.rotation, q, hold > .01f ? w : 1));
            return;
        }
        Quaternion hand = pelvis * Quaternion.LookRotation(new Vector3(.05f, 1, .12f), new Vector3(.12f, 0, -1)) * Quaternion.Inverse(Quaternion.LookRotation(axeHandle, axeEdge));
        Vector3 at = mid + pelvis * new Vector3(.205f, -.27f, -.03f) + hand * Vector3.Scale(axeAt, h.lossyScale);
        axe.SetPositionAndRotation(Vector3.Lerp(axe.position, at, w), Quaternion.Slerp(axe.rotation, hand * axeTurn, w));
    }

    // 00's swing for the arm, fitted to his own grip (00's movement turns the trunk); down: degrees the cut is tipped to meet something low
    public void Strike(Swing s, Transform root, Quaternion chestTurn, float down)
    {
        if (!s.On) return;
        s.Now(out float at, out float w);
        if (w <= 0) return;
        Cut(at, s.chop, w, root, chestTurn, down);
    }
    void Cut(float at, bool chop, float w, Transform root, Quaternion chestTurn, float down)
    {
        Swing.Place(at, chop, hands.ArmLength(1), down, out var hand, out var handle, out var edge, out var elbow);
        // the cut goes the way his chest is turned, level with the ground
        Vector3 front = Vector3.ProjectOnPlane(chestTurn * Vector3.forward, Vector3.up);
        Quaternion chest = front.sqrMagnitude > .01f ? Quaternion.LookRotation(front) : root.rotation;
        Vector3 W(Vector3 v) => chest * new Vector3(-v.y, v.z, v.x);
        Quaternion rot = Quaternion.LookRotation(W(handle), W(edge)) * Quaternion.Inverse(Quaternion.LookRotation(axeHandle, axeEdge));
        hands.Reach(1, hands.Shoulder(1).position + W(hand), rot, W(elbow), w);
    }

    // root: which way he faces; look: where the crosshair looks; pose weights come from the gun
    // how far the gun has come to his left shoulder, by how much each hand misses its place; how busy that hand is with a reload
    float near, taken;
    int had;
    public void Aim(float dt, bool armed, Transform root, Vector3 look, GunSim g, GunRig rig, int which)
    {
        hold += ((armed ? 1 : 0) - hold) * Ik.Ease(.07f, dt);
        if (hold < .01f) { hold = 0; return; }
        var p = g.spec;
        float S = p.size, up = Mathf.Max(g.aimW, g.hipW), k = g.aimW / Mathf.Max(1e-5f, g.aimW + g.hipW), reload = g.ReloadWeight, drawn = Ik.Smooth(1 - g.draw / (float)p.draw);
        up *= 1 - reload;
        float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, pitch = Mathf.Asin(Mathf.Clamp(look.y, -1, 1));
        float twist = Mathf.Clamp(Mathf.DeltaAngle(root.eulerAngles.y, yaw), -75, 75) * up, face = (root.eulerAngles.y + twist) * Mathf.Deg2Rad;
        Vector3 ahead = new Vector3(Mathf.Sin(face), 0, Mathf.Cos(face)), right = Vector3.Cross(Vector3.up, ahead);
        foreach (var b in spine)
        {
            Ik.Turn(b, Vector3.up, (twist + p.blade) / 3 * hold);
            Ik.Turn(b, right, -pitch * Mathf.Rad2Deg * .22f * up * hold);
        }
        Ik.Turn(neck, Vector3.up, -p.blade * .45f * hold);
        Ik.Turn(head, Vector3.up, -p.blade * .45f * hold);
        Ik.Turn(head, right, (-pitch * .3f * up + .22f * reload) * Mathf.Rad2Deg * hold);
        float lowDip = p.low - .5f * (1 - drawn);
        Vector3 low = ahead * Mathf.Cos(lowDip) + Vector3.up * Mathf.Sin(lowDip);
        float tilt = p.kind == GunSpec.Kind.Rocket ? .12f : -.25f;
        Vector3 rest = ahead * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt);
        Vector3 dir = Vector3.Lerp(Vector3.Lerp(low, look, up * drawn), rest, reload).normalized;
        float arm = hands.ArmLength(1);
        float kick = g.shots > 0 ? Mathf.Exp(-(g.sinceShot + g.part) * (p.kind == GunSpec.Kind.Rocket ? .10f : .22f)) : 0;
        float back = p.kind == GunSpec.Kind.Rocket ? .045f : p.kind == GunSpec.Kind.Bullet ? .020f : .014f, lift = p.kind == GunSpec.Kind.Rocket ? .13f : .035f;
        dir = (dir + Vector3.up * (lift * kick)).normalized;
        Vector3 z = (Vector3.up - dir * dir.y).normalized;
        z = Quaternion.AngleAxis((p.kind == GunSpec.Kind.Rocket ? 8 : 28) * reload, dir) * z;
        Vector3 x = Vector3.Cross(z, dir);
        Vector3 grip = hands.Shoulder(1).position + dir * (Mathf.Lerp(.62f, .66f, k * up) * arm) - Vector3.up * (Mathf.Lerp(.5f, .28f, k * up) * arm) + right * .055f - dir * (back * kick);
        Vector3 G(Vector3 at) => grip + (x * at.x + z * (at.y - p.hold.y) - dir * (at.z - p.hold.z)) * S;
        // a long one goes past his big head, not through it
        Deep = 0;
        if (p.kind != GunSpec.Kind.Paint)
            for (int turn = 0; turn < 5; turn++)
            {
                float deep = 0;
                Vector3 off = Vector3.zero;
                float from = p.kind == GunSpec.Kind.Rocket ? -.95f : -.48f, to = p.kind == GunSpec.Kind.Rocket ? .40f : .43f;
                for (int i = 0; i <= 16; i++)
                {
                    float at = Mathf.Lerp(from, to, i / 16f), round = p.kind == GunSpec.Kind.Rocket ? (at > .3f ? .07f : .045f) * S : .035f * S;
                    float d = InHead(G(new Vector3(0, 0, at)), round, out var way);
                    if (d > deep) { deep = d; off = Vector3.ProjectOnPlane(way, dir).normalized * d; }
                }
                Deep = deep;
                if (deep < .001f || turn == 4) break;
                grip += off * 1.15f;
            }
        // his arms are short: when the other hand would not reach its place on a long gun, the gun comes nearer to it, as far as his right hand
        // can follow; the bazooka only a little, for the tube runs close past his head
        if (p.kind != GunSpec.Kind.Paint)
        {
            float q = GunRig.Into(g);
            Vector3 home = p.kind == GunSpec.Kind.Rocket ? new Vector3(0, -.1f, -.265f) : q > .1f ? new Vector3(0, -.10f, -.055f) : new Vector3(0, .008f, -.165f);
            if (had != which) { had = which; near = 0; }
            if (taken < .5f || q < 0) near = Mathf.Clamp(near + (Miss[0] - 1.5f * Miss[1] - .004f) * Ik.Ease(.12f, dt), 0, p.kind == GunSpec.Kind.Rocket ? .022f : .16f);
            grip += (hands.Shoulder(0).position - G(home)).normalized * near;
        }
        rig.t.SetPositionAndRotation(G(Vector3.zero), Quaternion.LookRotation(dir, z));
        rig.Move(g);
        Muzzle = G(p.muzzle);
        Port = G(new Vector3(.03f, .036f, -.02f));
        Tail = G(new Vector3(0, 0, .4f));
        Ahead = dir; Side = x;
        hands.Grab(1, G(p.grip), dir - z * p.rake, z + dir * p.rake, onGrip[which], right - Vector3.up * .8f - dir * .3f, hold);
        if (p.kind != GunSpec.Kind.Paint) hands.Nudge(1, Vector3.ClampMagnitude(G(p.grip) - hands.Point(1, onGrip[which].seat), .06f) * hold);
        Miss[1] = Vector3.Distance(hands.Point(1, onGrip[which].seat), G(p.grip));

        // the other hand: in front, or busy with the refill, the magazine or the next warhead
        float s = GunRig.Into(g), busy;
        Vector3 fore, foreWay, foreThumb, load, loadWay, loadThumb;
        switch (p.kind)
        {
            case GunSpec.Kind.Bullet:
                busy = s < 0 ? 0 : Ik.Smooth(Mathf.Clamp01(s / .12f)) * (1 - Ik.Smooth(Mathf.Clamp01((s - .87f) / .25f)));
                // under the wood, palm up; the magazine from the left
                fore = new Vector3(0, .008f, -.165f); foreWay = x; foreThumb = dir;
                load = new Vector3(0, -.10f, -.055f) + GunRig.MagAt(p, s);
                loadThumb = z * .88f - dir * .47f; loadWay = (dir * .88f + z * .47f) * .6f + x * .7f;
                break;
            case GunSpec.Kind.Rocket:
                float seat = GunRig.SeatAt * g.reloadLen / 60f;
                busy = s < 0 ? 0 : Ik.Smooth(Mathf.Clamp01((s - .15f) / .35f)) * (1 - Ik.Smooth(Mathf.Clamp01((s - seat - GunRig.SeatTime - .05f) / .3f)));
                fore = new Vector3(0, -.1f, -.265f); foreWay = dir * .8f - z * .1f + x * .55f; foreThumb = z;
                GunRig.RoundAt(g, s, out var off);
                load = new Vector3(0, 0, -.70f) + off; loadWay = x; loadThumb = dir;
                break;
            default:
                busy = reload;
                float tip = Mathf.Sin(g.ReloadShare * Mathf.PI * 5) * .012f * reload;
                fore = new Vector3(0, -.062f, -.1f); foreWay = dir * .8f - z * .1f + x * .55f; foreThumb = z;
                load = new Vector3(0, .17f + tip, .05f); loadWay = z * .95f + x * .15f; loadThumb = -dir;
                break;
        }
        var left = Hands.Mix(onFore[which], onLoad[which], busy);
        float held = hold * (1 - Ik.Smooth(lob));
        Vector3 mid = Vector3.Lerp(G(fore), G(load), busy);
        hands.Grab(0, mid, Vector3.Slerp(foreWay.normalized, loadWay.normalized, busy), Vector3.Slerp(foreThumb.normalized, loadThumb.normalized, busy), left, -Vector3.up - right * .4f, held);
        hands.Close(0, left, held);
        // a wrist at its limit leaves the palm beside its place: the whole hand goes the rest of the way, as far as the arm lets it
        if (p.kind != GunSpec.Kind.Paint) hands.Nudge(0, Vector3.ClampMagnitude(mid - hands.Point(0, left.seat), .06f) * held);
        Vector3 palm = hands.Point(0, left.seat);
        Miss[0] = Vector3.Distance(palm, mid);
        // what it carries to his belt and back stays in it
        taken = busy;
        if (busy > .5f && s >= 0) rig.Carry(palm - mid);
    }
}
