using System.Collections.Generic;
using UnityEngine;

// The whole body after the animation has played: feet and knees on the ground, hands on the marker, or the ragdoll.
[DefaultExecutionOrder(-10)]
public class Body : MonoBehaviour
{
    public Transform model, gun, axe;
    public Jet jet;
    public SkinnedMeshRenderer skin;
    public Transform[] blobs;
    [System.NonSerialized] public GunSim sim = new GunSim();
    [System.NonSerialized] public bool armed;
    public readonly Flight flight = new Flight(Leg);
    public readonly Swing swing = new Swing(Leg);
    // how far a cut is tipped to meet the notch in a trunk
    [System.NonSerialized] public float down;
    public const float Leg = .56f;
    Air air;
    [System.NonSerialized] public Vector3 look = Vector3.forward;
    public Feet feet;
    public Arms arms;
    public Doll doll;
    DollActs acts;
    float blend;
    int downTicks, restBase;
    Vector3 gunAt;
    Quaternion gunTurn;

    public bool Down => acts != null;
    public DollActs.Phase Phase => acts.phase;
    Transform[] bones;
    Matrix4x4[] binds;

    // where a bone is in the T shape, seen from the player's feet
    Matrix4x4 Rest(Transform bone)
    {
        int i = System.Array.IndexOf(bones, bone);
        if (i < 0) throw new System.Exception("the skin does not use " + bone.name);
        Matrix4x4 m = transform.worldToLocalMatrix * skin.transform.localToWorldMatrix * binds[i].inverse;
        Vector3 p = m.GetColumn(3);
        return Matrix4x4.TRS(p, m.rotation, Vector3.one);
    }

    public void Setup()
    {
        if (feet != null) return;
        bones = skin.bones;
        binds = skin.sharedMesh.bindposes;
        feet = new Feet(transform, model, blobs);
        air = new Air(model);
        // every skin point in the T shape, with the bone that moves it most
        var flesh = new List<KeyValuePair<Transform, Vector3>>();
        Matrix4x4 to = transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
        Vector3[] v = skin.sharedMesh.vertices;
        BoneWeight[] w = skin.sharedMesh.boneWeights;
        for (int i = 0; i < v.Length; i++) flesh.Add(new KeyValuePair<Transform, Vector3>(bones[w[i].boneIndex0], to.MultiplyPoint3x4(v[i])));
        arms = new Arms(model, new Hands(model, Rest, flesh), axe);
        doll = new Doll(model, Rest);
    }

    void Start() { Setup(); }

    // dead's dollCrash (packages/body/src/doll.ts): what struck him sweeps the legs away and leaves the chest behind, so
    // he pivots over it; the momentum is only shared out differently, never added
    public void Fall(Vector3 speed, Vector3 jolt)
    {
        if (Down) return;
        gunAt = arms.RightHand.InverseTransformPoint(gun.position);
        gunTurn = Quaternion.Inverse(arms.RightHand.rotation) * gun.rotation;
        doll.Start(speed + jolt);
        Vector3 flat = new Vector3(jolt.x, 0, jolt.z);
        float hard = flat.magnitude, sweep = .6f * hard;
        if (hard > 1e-3f)
        {
            foreach (string n in new[] { "thighL", "thighR", "shinL", "shinR" }) doll.parts[n].body.linearVelocity += flat / hard * sweep + Vector3.up * (.25f * hard);
            foreach (string n in new[] { "torso", "head" }) doll.parts[n].body.linearVelocity -= flat / hard * (sweep * 17.6f / 30.3f);
        }
        // the hips are held for the one step after the body is laid out, or the joints fly apart
        doll.parts["pelvis"].body.constraints = RigidbodyConstraints.FreezeAll;
        acts = new DollActs(doll);
        blend = 1;
        downTicks = restBase = 0;
    }

    // called sixty times a second while down; true when he is back on his feet
    public bool Step(bool wantUp)
    {
        if (!Down) return false;
        if (++downTicks > 1) doll.parts["pelvis"].body.constraints = RigidbodyConstraints.None;
        bool done = acts.Step(wantUp);
        if (acts.Resting) restBase = downTicks;
        if (!done && downTicks - restBase <= 600) return false;
        acts = null;
        doll.Stop();
        return true;
    }

    // he stands where his feet are, facing the way his chest does
    public void Stand(out Vector3 at, out float yaw)
    {
        Vector3 f = (doll.parts["footL"].body.position + doll.parts["footR"].body.position) / 2, p = doll.Pelvis.position;
        at = new Vector3(f.x, p.y, f.z);
        at.y = Physics.Raycast(at, Vector3.down, out var h, 2.5f, Feet.World, QueryTriggerInteraction.Ignore) ? h.point.y : p.y - .55f;
        Vector3 fwd = doll.Pelvis.forward;
        yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
    }

    void LateUpdate() { Pose(Time.deltaTime); }

    // the run clip is bent far over: the back straightens and he looks where he runs
    Transform[] back;
    void Upright(float w)
    {
        back ??= new[] { Ik.Find(model, "spine"), Ik.Find(model, "chest"), Ik.Find(model, "neck"), Ik.Find(model, "head") };
        float[] by = { -9, -9, -8, -10 };
        if (w > 0) for (int i = 0; i < 4; i++) Ik.Turn(back[i], transform.right, by[i] * w);
    }

    public void Pose(float dt)
    {
        if (!Down)
        {
            Upright(flight.Airborne ? 0 : Mathf.InverseLerp(1.4f, 3.4f, flight.across.magnitude));
            air.Run(dt, flight, transform, armed);
            feet.Dip = flight.dip;
            feet.Run(dt, !flight.Airborne);
            arms.Aim(dt, armed, transform, look, sim, gun);
            if (!armed) arms.Strike(swing, transform, down);
            blend = Mathf.MoveTowards(blend, 0, dt / .35f);
        }
        else feet.Hide();
        arms.Fist(armed);
        jet.Burn(!Down && flight.thrust, dt);
        if (blend <= 0) return;
        doll.Write(Down ? 1 : Ik.Smooth(blend));
        if (armed && Down) gun.SetPositionAndRotation(arms.RightHand.TransformPoint(gunAt), arms.RightHand.rotation * gunTurn);
    }
}
