using System.Collections.Generic;
using UnityEngine;

// The body from the dead repo (packages/body/src/muscle.ts): thirteen parts and twelve joints with muscles. Limp, bracing or pushing itself up, it is always
// the same skeleton as the drawn one. Angles keep dead's words: positive swings a hanging limb forward, elbows bend
// positive, knees negative.
public class Doll
{
    public const float HipK = 6000, ShoulderK = 3500, SpineK = 7000, NeckK = 2500, KneeK = 4500, ElbowK = 2200, AnkleK = 1400, Damp = 1.4f;
    public class Part { public string name; public Rigidbody body; public Collider shape; public ConfigurableJoint joint; public Vector3 centre, root; public Quaternion turn; public Transform bone; }
    public readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
    readonly List<Part> all = new List<Part>();
    readonly List<(Transform bone, Part part, Quaternion turn)> also = new List<(Transform, Part, Quaternion)>();
    readonly Transform hips, neck;
    readonly Vector3 hipsAt;
    readonly Quaternion neckTurn;
    public readonly float len, mass;
    public bool Live { get; private set; }
    public Transform Pelvis => parts["pelvis"].body.transform;

    // rest(bone): the bone's place in the T shape, seen from the player's feet
    public Doll(Transform model, System.Func<Transform, Matrix4x4> rest)
    {
        Transform F(string n) => Ik.Find(model, n);
        Vector3 At(string n) => rest(F(n)).GetColumn(3);
        Quaternion Rot(string n) => rest(F(n)).rotation;
        hips = F("hips");
        neck = F("neck");
        hipsAt = At("hips");
        neckTurn = Rot("neck");
        len = At("upper_leg.L").y / .928f;
        var holder = new GameObject("Doll").transform;
        all_ = holder.gameObject;
        float m3 = len * len * len;

        Part Add(string name, string bone, Part parent, Vector3 joint, Vector3 centre, Quaternion turn, float kg, System.Func<GameObject, Collider> shape, Vector2 x, float y, float z)
        {
            var o = new GameObject(name) { layer = 2 };
            o.transform.SetParent(holder, false);
            o.transform.position = centre;
            var p = new Part { name = name, bone = F(bone), centre = centre, root = joint - centre, turn = turn, shape = shape(o), body = o.AddComponent<Rigidbody>() };
            p.body.mass = kg * m3;
            p.body.interpolation = RigidbodyInterpolation.Interpolate;
            p.body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            p.body.solverIterations = 24;
            p.body.solverVelocityIterations = 8;
            p.body.maxAngularVelocity = 30;
            p.body.angularDamping = .05f;
            p.shape.sharedMaterial = new PhysicsMaterial(name) { dynamicFriction = .7f, staticFriction = .7f };
            if (parent != null)
            {
                bool hinge = y == 0;
                var j = p.joint = o.AddComponent<ConfigurableJoint>();
                j.connectedBody = parent.body;
                j.anchor = p.root;
                j.axis = Vector3.right;
                j.secondaryAxis = Vector3.up;
                j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
                j.angularXMotion = ConfigurableJointMotion.Limited;
                j.angularYMotion = j.angularZMotion = hinge ? ConfigurableJointMotion.Locked : ConfigurableJointMotion.Limited;
                j.lowAngularXLimit = new SoftJointLimit { limit = x.x * Mathf.Rad2Deg };
                j.highAngularXLimit = new SoftJointLimit { limit = x.y * Mathf.Rad2Deg };
                j.angularYLimit = new SoftJointLimit { limit = y * Mathf.Rad2Deg };
                j.angularZLimit = new SoftJointLimit { limit = z * Mathf.Rad2Deg };
                j.rotationDriveMode = hinge ? RotationDriveMode.XYAndZ : RotationDriveMode.Slerp;
                j.projectionMode = JointProjectionMode.PositionAndRotation;
                j.projectionDistance = .04f * len;
                j.projectionAngle = 12;
                j.enablePreprocessing = false;
            }
            parts[name] = p;
            all.Add(p);
            return p;
        }
        System.Func<GameObject, Collider> Box(float w, float h, float d) => o => { var c = o.AddComponent<BoxCollider>(); c.size = new Vector3(w, h, d); return c; };
        System.Func<GameObject, Collider> Rod(float r, float h) => o => { var c = o.AddComponent<CapsuleCollider>(); c.radius = r; c.height = h; return c; };
        System.Func<GameObject, Collider> Ball(float r) => o => { var c = o.AddComponent<SphereCollider>(); c.radius = r; return c; };

        float hipY = At("upper_leg.L").y;
        Vector3 spine = At("spine"), head = At("head");
        spine.x = head.x = 0;
        var pelvis = Add("pelvis", "hips", null, Vector3.zero, new Vector3(0, hipY + .032f * len, 0), Rot("hips"), 15, Box(.34f * len, .17f * len, .22f * len), default, 1, 1);
        float neckY = At("neck").y, tall = neckY - spine.y;
        var torso = Add("torso", "spine", pelvis, spine, spine + Vector3.up * (tall * .5f), Rot("spine"), 25, Box(.36f * len, tall, .23f * len), new Vector2(-.5f, .5f), .5f, .35f);
        Add("head", "head", torso, head, head + Vector3.up * .16f, Rot("head"), 5.5f, Ball(.165f), new Vector2(-.6f, .4f), 1.2f, .5f);
        foreach (int s in new[] { -1, 1 })
        {
            string k = s < 0 ? "L" : "R", hand = s < 0 ? "hand.l" : "hand.R";
            Vector3 a = At("upper_arm." + k), b = At("lower_arm." + k), c = At(hand), down = Vector3.down;
            float u = Vector3.Distance(a, b), f = Vector3.Distance(b, c) + .06f;
            // the T shape's arms brought down to the sides
            Quaternion uq = Quaternion.FromToRotation(b - a, down), fq = Quaternion.FromToRotation(c - b, down);
            var arm = Add("arm" + k, "upper_arm." + k, torso, a, a + down * (u / 2), uq * Rot("upper_arm." + k), 2, Rod(.036f, u + .03f), new Vector2(-.8f, 2.9f), 1.1f, 1.6f);
            var fore = Add("foreArm" + k, "lower_arm." + k, arm, a + down * u, a + down * (u + f / 2), fq * Rot("lower_arm." + k), 1.5f, Rod(.031f, f + .02f), new Vector2(-.05f, 2.6f), 0, 0);
            also.Add((F(hand), fore, fq * Rot(hand)));
            Vector3 h = At("upper_leg." + k), n = At("lower_leg." + k), t = At("foot." + k);
            var thigh = Add("thigh" + k, "upper_leg." + k, pelvis, h, (h + n) / 2, Rot("upper_leg." + k), 8, Rod(.052f, Vector3.Distance(h, n) + .03f), new Vector2(-.5f, 1.9f), .6f, 1f);
            var shin = Add("shin" + k, "lower_leg." + k, thigh, n, (n + t) / 2, Rot("lower_leg." + k), 3.3f, Rod(.043f, Vector3.Distance(n, t) + .02f), new Vector2(-2.2f, .05f), 0, 0);
            var foot = Add("foot" + k, "foot." + k, shin, t, new Vector3(t.x, .026f, t.z + .035f), Rot("foot." + k), 1.2f, Box(.075f, .05f, .19f), new Vector2(-.9f, .5f), 0, 0);
            foot.shape.sharedMaterial.dynamicFriction = foot.shape.sharedMaterial.staticFriction = 1.1f;
            also.Add((F("toes." + k), foot, Rot("toes." + k)));
        }
        // the ribs move as one with the chest
        foreach (string n in new[] { "chest", "upper_chest", "shoulder.L", "shoulder.R" }) also.Insert(0, (F(n), torso, Rot(n)));
        // his parts touch only the world, as dead's do; by layer, because pairs are forgotten when a shape is switched off
        Physics.IgnoreLayerCollision(2, 2, true);
        foreach (var p in all) p.body.gameObject.layer = p.shape.gameObject.layer = 2;
        foreach (var p in all) mass += p.body.mass;
        Freeze();
    }

    void Freeze() { Live = false; foreach (var p in all) { p.body.isKinematic = true; p.shape.enabled = false; } }
    public void Stop() => Freeze();
    GameObject all_;
    // with whoever it belonged to
    public void End() { if (all_) Object.Destroy(all_); }

    // takes over from the drawn pose, moving at v
    public void Start(Vector3 v)
    {
        var at = new Dictionary<Part, (Vector3, Quaternion)>();
        foreach (var p in all)
        {
            Quaternion q = p.bone.rotation * Quaternion.Inverse(p.turn);
            Vector3 c = p.joint ? p.bone.position - q * p.root : hips.position + q * (p.centre - hipsAt);
            at[p] = (c, q);
        }
        foreach (var p in all)
        {
            var (c, q) = at[p];
            p.body.transform.SetPositionAndRotation(c, q);
            p.body.position = c;
            p.body.rotation = q;
            p.shape.enabled = true;
            p.body.isKinematic = false;
            p.body.linearVelocity = v;
            p.body.angularVelocity = Vector3.zero;
        }
        Live = true;
    }

    // the drawn body follows the parts; w 1: entirely
    public void Write(float w)
    {
        var pelvis = parts["pelvis"];
        Transform pt = pelvis.body.transform;
        hips.position = Vector3.Lerp(hips.position, pt.position + pt.rotation * (hipsAt - pelvis.centre), w);
        void Put(Transform bone, Quaternion q) => bone.rotation = Quaternion.Slerp(bone.rotation, q, w);
        Put(hips, pt.rotation * pelvis.turn);
        Put(parts["torso"].bone, parts["torso"].body.transform.rotation * parts["torso"].turn);
        for (int i = also.Count - 1; i >= 0; i--) if (also[i].part == parts["torso"] && !also[i].bone.name.StartsWith("shoulder")) Put(also[i].bone, also[i].part.body.transform.rotation * also[i].turn);
        foreach (var a in also) if (a.bone.name.StartsWith("shoulder")) Put(a.bone, a.part.body.transform.rotation * a.turn);
        Put(neck, Quaternion.Slerp(parts["torso"].body.transform.rotation, parts["head"].body.transform.rotation, .5f) * neckTurn);
        foreach (var p in all) if (p.name != "pelvis" && p.name != "torso") Put(p.bone, p.body.transform.rotation * p.turn);
        foreach (var a in also) if (a.part != parts["torso"]) Put(a.bone, a.part.body.transform.rotation * a.turn);
    }

    // ---- muscles ----
    static JointDrive Drive(float k, float slack) => new JointDrive { positionSpring = Mathf.Max(k, 1e-3f), positionDamper = Damp * 2 * Mathf.Sqrt(k) * slack, maximumForce = float.MaxValue, useAcceleration = true };
    void Track(string part, Quaternion target, float k, float tone)
    {
        var j = parts[part].joint;
        j.targetRotation = Quaternion.Inverse(target);
        j.slerpDrive = Drive(k * tone, 1);
    }
    void Bend(string part, float angle, float k, float tone)
    {
        var j = parts[part].joint;
        j.targetRotation = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.right);
        j.angularXDrive = Drive(k * tone, 1);
    }
    public void Apply(Pose p, float core, float arms, float legs, float gain = 1)
    {
        // a smaller body needs quicker muscles (dead's DOLL_MUSCLE_SCALE / height)
        gain /= len;
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? "L" : "R";
            Track("arm" + s, p.shoulder[i], ShoulderK * gain, arms);
            Bend("foreArm" + s, p.elbow[i], ElbowK * gain, arms);
            Track("thigh" + s, p.hip[i], HipK * gain, legs);
            Bend("shin" + s, p.knee[i], KneeK * gain, legs);
            Bend("foot" + s, p.ankle[i], AnkleK * gain, legs);
        }
        Track("torso", p.spine, SpineK * gain, core);
        Track("head", p.neck, NeckK * gain, core);
    }

    // the shape the body is in right now
    public Pose Read()
    {
        Quaternion Rel(string a, string b) => Quaternion.Inverse(parts[a].body.rotation) * parts[b].body.rotation;
        float Hinge(string a, string b) { Quaternion q = Rel(a, b); return -2 * Mathf.Atan2(q.x, q.w); }
        var p = new Pose { spine = Rel("pelvis", "torso"), neck = Rel("torso", "head") };
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? "L" : "R";
            p.shoulder[i] = Rel("torso", "arm" + s);
            p.elbow[i] = Wrap(Hinge("arm" + s, "foreArm" + s));
            p.hip[i] = Rel("pelvis", "thigh" + s);
            p.knee[i] = Wrap(Hinge("thigh" + s, "shin" + s));
            p.ankle[i] = Wrap(Hinge("shin" + s, "foot" + s));
        }
        return p;
    }
    static float Wrap(float a) => Mathf.Repeat(a + Mathf.PI, Mathf.PI * 2) - Mathf.PI;

    // dead's leash: a part torn further than twice its rest reach is hauled back
    public void Leash()
    {
        Vector3 c = parts["pelvis"].body.position;
        float max = 1.9f * len;
        foreach (var p in all)
        {
            Vector3 d = p.body.position - c;
            if (d.magnitude <= max) continue;
            p.body.position = c + d.normalized * max;
            float outward = Vector3.Dot(p.body.linearVelocity, d.normalized);
            if (outward > 0) p.body.linearVelocity -= d.normalized * outward;
        }
    }

    // One shape of the body. Index 0 is left, 1 right.
    public class Pose
    {
        public Quaternion[] shoulder = new Quaternion[2], hip = new Quaternion[2];
        public float[] elbow = new float[2], knee = new float[2], ankle = new float[2];
        public Quaternion spine, neck;

        public Pose Mirror()
        {
            Quaternion M(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);
            return new Pose { shoulder = new[] { M(shoulder[1]), M(shoulder[0]) }, hip = new[] { M(hip[1]), M(hip[0]) }, elbow = new[] { elbow[1], elbow[0] }, knee = new[] { knee[1], knee[0] }, ankle = new[] { ankle[1], ankle[0] }, spine = M(spine), neck = M(neck) };
        }

        public static Pose Lerp(Pose a, Pose b, float t)
        {
            var p = new Pose { spine = Quaternion.Slerp(a.spine, b.spine, t), neck = Quaternion.Slerp(a.neck, b.neck, t) };
            for (int i = 0; i < 2; i++)
            {
                p.shoulder[i] = Quaternion.Slerp(a.shoulder[i], b.shoulder[i], t);
                p.hip[i] = Quaternion.Slerp(a.hip[i], b.hip[i], t);
                p.elbow[i] = Mathf.Lerp(a.elbow[i], b.elbow[i], t);
                p.knee[i] = Mathf.Lerp(a.knee[i], b.knee[i], t);
                p.ankle[i] = Mathf.Lerp(a.ankle[i], b.ankle[i], t);
            }
            return p;
        }
    }

    // dead's rotation words, turned round for Unity (which is mirrored front to back)
    static Quaternion Axis(Vector3 a, float r) => Quaternion.AngleAxis(r * Mathf.Rad2Deg, a);
    public static Quaternion Swing(float pitch, float splay) => Axis(Vector3.forward, splay) * Axis(Vector3.right, -pitch);
    public static Quaternion Spine(float pitch, float twist = 0, float tilt = 0) => Axis(Vector3.up, -twist) * Axis(Vector3.forward, tilt) * Axis(Vector3.right, -pitch);
}
