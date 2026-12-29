using UnityEngine;

// What the hands do: the marker from the hip, at the shoulder or carried low (00's things/biped/anim/aim.rs), and the axe
// in the right fist, swung by 00's chop and sweep (Swing.cs).
public class Arms
{
    public const float Size = .60f;
    const float Low = -.7f, Blade = 48;
    readonly Hands hands;
    readonly Transform[] spine = new Transform[3];
    readonly Transform neck, head, axe, offArm;
    readonly Hands.Hold onAxe, onGrip, onFore, onPod, onBall;
    readonly Hands.Hold[] fist = new Hands.Hold[2];
    float lob;
    readonly Vector3 axeAt, axeHandle, axeEdge, axeHead;
    readonly Quaternion axeTurn;
    float hold, free;
    // 1 when both hands are for climbing
    public float Free => free;
    public Vector3 Muzzle { get; private set; }
    public Transform RightHand => hands.Hand(1);
    public Hands Hands => hands;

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

        // the marker's grip and trigger, its front grip, and the pod for refills (sizes from blender/gun.py)
        const float S = Size;
        seat = hands.Map(1).Seat(.018f * S);
        onGrip = hands.Take(1, new[] { HandMap.Bar.Of(seat, Y, X, .023f * S, .018f * S, .012f * S, .065f * S, .065f * S) },
            new[] { HandMap.Bar.Of(seat + X * (.06f * S) + Y * (.047f * S), Y, X, .004f * S, .003f * S, .002f * S, .03f * S, .03f * S), HandMap.Bar.Of(seat + Y * (.05f * S), X, Y, .02f * S, .015f * S, .006f * S, .1f, .03f) });
        onFore = hands.Take(0, new[] { HandMap.Bar.Of(hands.Map(0).Seat(.021f * S), Y, X, .021f * S, .021f * S, .021f * S, .055f * S, .055f * S) });
        onPod = hands.Take(0, new[] { HandMap.Bar.Of(hands.Map(0).Seat(.074f * S), Y, X, .074f * S, .074f * S, .074f * S, .15f * S, .13f * S) });
        onBall = hands.Take(0, new[] { HandMap.Bar.Of(hands.Map(0).Seat(Bombs.Size), Y, X, Bombs.Size, Bombs.Size, Bombs.Size, Bombs.Size * .6f, Bombs.Size * .6f) });
        for (int i = 0; i < 2; i++) fist[i] = hands.Fist(i);
        Debug.Log($"AXE marker finger gaps: grip {Gaps(onGrip)}, front {Gaps(onFore)}, pod {Gaps(onPod)} mm");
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
    public void Press(Delivery.Crate c, float yaw, float w)
    {
        if (w <= 0) return;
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
    public void Fist(bool armed, bool bare = false, float guard = 0)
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
        hands.Close(1, onAxe, (1 - hold) * (1 - Ik.Smooth(free)));
        if (armed && hold > 0) hands.Close(1, onGrip, hold);
    }

    // the middle of its head
    public Vector3 AxeHead => axe.TransformPoint(axeHead);

    // how far the axe has slipped from where his fist holds it
    public float Slip => Vector3.Distance(axe.localPosition, axeAt) * RightHand.lossyScale.x + Quaternion.Angle(axe.localRotation, axeTurn);
    public string Where => $"{axe.parent.name} at {axe.localPosition * 1000} scale {axe.localScale} in {RightHand.lossyScale} turned {axe.localEulerAngles}, bounds {axe.GetComponent<Renderer>().localBounds}, fist {hands.Point(1, onAxe.seat)}, handle {axe.GetComponent<Renderer>().bounds.center}, free {free} hold {hold}";

    public void Stow(bool on, float dt) => free = Mathf.MoveTowards(free, on ? 1 : 0, dt / (on ? .13f : .22f));

    // through his belt: the axe on the right, its head at his hip and its handle down his thigh; the marker on the same side, its nose down
    public void Belt(Quaternion pelvis, Vector3 mid, Transform gun, bool armed)
    {
        float w = Ik.Smooth(free);
        if (w <= 0) return;
        Transform h = RightHand;
        if (armed)
        {
            Quaternion q = pelvis * Quaternion.LookRotation(new Vector3(.10f, -1, -.18f), new Vector3(0, -.2f, 1));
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
        Swing.Place(at, s.chop, hands.ArmLength(1), down, out var hand, out var handle, out var edge, out var elbow);
        // the cut goes the way his chest is turned, level with the ground
        Vector3 front = Vector3.ProjectOnPlane(chestTurn * Vector3.forward, Vector3.up);
        Quaternion chest = front.sqrMagnitude > .01f ? Quaternion.LookRotation(front) : root.rotation;
        Vector3 W(Vector3 v) => chest * new Vector3(-v.y, v.z, v.x);
        Quaternion rot = Quaternion.LookRotation(W(handle), W(edge)) * Quaternion.Inverse(Quaternion.LookRotation(axeHandle, axeEdge));
        hands.Reach(1, hands.Shoulder(1).position + W(hand), rot, W(elbow), w);
    }

    // root: which way he faces; look: where the crosshair looks; pose weights come from the gun
    public void Aim(float dt, bool armed, Transform root, Vector3 look, GunSim g, Transform gun)
    {
        hold += ((armed ? 1 : 0) - hold) * Ik.Ease(.07f, dt);
        if (hold < .01f) { hold = 0; return; }
        float up = Mathf.Max(g.aimW, g.hipW), k = g.aimW / Mathf.Max(1e-5f, g.aimW + g.hipW), reload = g.ReloadWeight, drawn = Ik.Smooth(1 - g.draw / (float)GunSim.DrawTicks);
        up *= 1 - reload;
        float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, pitch = Mathf.Asin(Mathf.Clamp(look.y, -1, 1));
        float twist = Mathf.Clamp(Mathf.DeltaAngle(root.eulerAngles.y, yaw), -75, 75) * up, face = (root.eulerAngles.y + twist) * Mathf.Deg2Rad;
        Vector3 ahead = new Vector3(Mathf.Sin(face), 0, Mathf.Cos(face)), right = Vector3.Cross(Vector3.up, ahead);
        foreach (var b in spine)
        {
            Ik.Turn(b, Vector3.up, (twist + Blade) / 3 * hold);
            Ik.Turn(b, right, -pitch * Mathf.Rad2Deg * .22f * up * hold);
        }
        Ik.Turn(neck, Vector3.up, -Blade * .45f * hold);
        Ik.Turn(head, Vector3.up, -Blade * .45f * hold);
        Ik.Turn(head, right, (-pitch * .3f * up + .22f * reload) * Mathf.Rad2Deg * hold);
        float lowDip = Low - .5f * (1 - drawn);
        Vector3 low = ahead * Mathf.Cos(lowDip) + Vector3.up * Mathf.Sin(lowDip);
        Vector3 rest = ahead * Mathf.Cos(-.25f) + Vector3.up * Mathf.Sin(-.25f);
        Vector3 dir = Vector3.Lerp(Vector3.Lerp(low, look, up * drawn), rest, reload).normalized;
        float arm = hands.ArmLength(1);
        float kick = Mathf.Exp(-g.sinceShot * .22f) * (g.shots > 0 ? 1 : 0);
        dir = (dir + Vector3.up * (.035f * kick)).normalized;
        Vector3 z = (Vector3.up - dir * dir.y).normalized;
        z = Quaternion.AngleAxis(28 * reload, dir) * z;
        Vector3 x = Vector3.Cross(z, dir);
        Vector3 grip = hands.Shoulder(1).position + dir * (Mathf.Lerp(.62f, .66f, k * up) * arm) - Vector3.up * (Mathf.Lerp(.5f, .28f, k * up) * arm) + right * .055f - dir * (.014f * kick);
        Vector3 G(float gx, float gy, float gz) => grip + (x * gx + z * (gy + .06f) - dir * (gz - .105f)) * Size;
        gun.SetPositionAndRotation(G(0, 0, 0), Quaternion.LookRotation(dir, z));
        Muzzle = G(0, .045f, -.545f);
        hands.Grab(1, G(0, -.075f, .1f), dir - z * .22f, z + dir * .22f, onGrip, right - Vector3.up * .8f - dir * .3f, hold);
        // refilling, the left hand goes to the pod and tips the balls in
        float tip = Mathf.Sin(g.ReloadShare * Mathf.PI * 5) * .012f * reload;
        var left = Hands.Mix(onFore, onPod, reload);
        float off = hold * (1 - Ik.Smooth(lob));
        Vector3 fingers = Vector3.Slerp(dir * .8f - z * .1f + x * .55f, z * .95f + x * .15f, reload), thumb = Vector3.Slerp(z, -dir, reload);
        hands.Grab(0, Vector3.Lerp(G(0, -.062f, -.1f), G(0, .17f + tip, .05f), reload), fingers, thumb, left, -Vector3.up - right * .4f, off);
        hands.Close(0, left, off);
    }
}
