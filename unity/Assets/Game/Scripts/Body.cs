using System.Collections.Generic;
using UnityEngine;

// The whole body after the animation has played: feet and knees on the ground, hands on the marker, or the ragdoll.
[DefaultExecutionOrder(-10)]
public class Body : MonoBehaviour
{
    public Transform model, axe;
    // the marker, the rifle and the bazooka, in GunSpec's order; which one he has
    public Transform[] guns;
    [System.NonSerialized] public int which;
    [System.NonSerialized] public GunRig[] rigs;
    readonly GunSim[] sims = System.Array.ConvertAll(GunSpec.All, g => new GunSim(g));
    public GunSim sim => sims[which];
    public Transform gun => guns[which];
    public Jet jet;
    public SkinnedMeshRenderer skin;
    public Transform[] blobs;
    [System.NonSerialized] public bool armed, bare, spark;
    public Boomerang boom;
    public World world;
    // the box in his hands
    [System.NonSerialized] public Delivery.Crate load;
    bool laden;
    // the tiger under him, how far he is up on it, and the side he got on or off by
    public Tiger mount { get; private set; }
    [System.NonSerialized] public float hop;
    int mountSide;
    // the one before him, when he sits behind somebody
    public Guest front { get; private set; }
    public void Mount(Tiger t, int side, Guest before = null) { front = before; mount = t; mountSide = side; hop = t ? 0 : hop; if (!t) wear.Off_(); }
    // the car he is in, how far in he is, and how firmly his hands have the wheel
    public Car car { get; private set; }
    [System.NonSerialized] public float on, grip;
    public Wear wear_ => wear;
    // which seat of it (Driving.cs)
    public int place { get; private set; }
    public void Board(Car c, int at = 0) { car = c; place = at; on = grip = 0; jet.Away(c); if (!c) wear.Off_(); }
    // carried by something: how fast it goes, and where to
    public bool Carried => mount || car;
    public float CarrySpeed => mount ? mount.Speed : car ? Mathf.Abs(car.Speed) : 0;
    public Vector3 CarryGoing => mount ? mount.Going : car ? car.Going : Vector3.zero;
    public Component Carrier => mount ? mount : car;
    public Wear Pose_ => wear;
    public Moves moves;
    Wear wear;
    public readonly Flight flight = new Flight();
    public readonly Swing swing = new Swing(Mathf.Sqrt(Leg / 9.81f));
    // how far a cut is tipped to meet the notch in a trunk
    [System.NonSerialized] public float down;
    public const float Leg = .589f;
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
        feet = new Feet(model, blobs, Rest);
        wear = new Wear(model, Rest);
        moves = new Moves(wear.lengths);
        world.Fill(transform.position, moves);
        moves.Place(transform.position, transform.eulerAngles.y);
        // every skin point in the T shape, with the bone that moves it most
        var flesh = new List<KeyValuePair<Transform, Vector3>>();
        Matrix4x4 to = transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
        Vector3[] v = skin.sharedMesh.vertices;
        BoneWeight[] w = skin.sharedMesh.boneWeights;
        for (int i = 0; i < v.Length; i++) flesh.Add(new KeyValuePair<Transform, Vector3>(bones[w[i].boneIndex0], to.MultiplyPoint3x4(v[i])));
        arms = new Arms(model, new Hands(model, Rest, flesh), axe);
        arms.Skull(Rest, flesh);
        doll = new Doll(model, Rest);
        rigs = new GunRig[guns.Length];
        for (int i = 0; i < guns.Length; i++) rigs[i] = new GunRig(guns[i], GunSpec.All[i]);
        jet.Wear(transform, skin);
    }

    void Start() { Setup(); }

    // takes one of the guns in hand; less than nothing: none
    public void Take(int gun)
    {
        Setup();
        armed = gun >= 0;
        if (armed) { which = gun; sim.Draw(); }
        for (int i = 0; i < rigs.Length; i++) rigs[i].Show(i == gun);
    }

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

    // ---- hit by others (Online/Health.cs)
    Reeling reeling;
    int lain;
    public bool Dead => Down && acts.dead;
    public float Reels => reeling == null ? 0 : reeling.Left;
    public Vector3 Middle => Down ? doll.Pelvis.position : Pose_.Hips;
    // still on his feet
    public void Reel(Vector3 at, Vector3 dir, int limb, float much) { reeling ??= new Reeling(model); reeling.Hit(Middle, at, dir, limb, much); }
    // lying: a round throws the limb it goes into, turns it, and shakes the rest of him (Person.Wound)
    public void Struck(int limb, Vector3 at, Vector3 dir)
    {
        if (!Down) return;
        var p = doll.parts[Online.Limbs[limb]].body;
        // (told a moment ago: he has moved on since, so it is brought to the limb)
        at = p.worldCenterOfMass + Vector3.ClampMagnitude(at - p.worldCenterOfMass, .12f);
        p.linearVelocity += Vector3.ClampMagnitude(dir * (9 / Mathf.Max(p.mass, 1.5f)), 4.2f);
        p.angularVelocity += Vector3.ClampMagnitude(Vector3.Cross(at - p.worldCenterOfMass, dir) * 60, 9);
        doll.parts["torso"].body.linearVelocity += dir * .35f;
    }
    // it is over: he lies there as dead's do, 240 ticks
    public const int Lies = 240;
    public void Dies(bool inHead) { if (!Down) return; acts.dead = true; acts.inHead = inHead; lain = 0; }

    // called sixty times a second while down; true when he is back on his feet
    public bool Step(bool wantUp)
    {
        if (!Down) return false;
        if (++downTicks > 1) doll.parts["pelvis"].body.constraints = RigidbodyConstraints.None;
        if (acts.dead)
        {
            if (++lain == 66 && Blood.Main) Blood.Main.Pool(doll.Pelvis.position);
            restBase = downTicks;
            if (lain < Lies) { acts.Step(false); return false; }
            acts.dead = false;
        }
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

    void LateUpdate() { long since = Shares.Clock; Pose(Time.deltaTime); Shares.Add("body", since); }

    public void Pose(float dt)
    {
        if (!Down)
        {
            wear.Put(moves);
            if (mount)
            {
                wear.Astride(mount, arms.Hands, look, hop, mountSide, dt, front);
                feet.Hide();
            }
            else if (car)
            {
                wear.InCar(car, place, arms.Hands, on, 1 - Ik.Smooth(on * 9), look, grip, dt);
                feet.Hide();
            }
            else Afoot(dt);
            blend = Mathf.MoveTowards(blend, 0, dt / .35f);
        }
        else { feet.Hide(); reeling?.Stop(); }
        arms.Fist(armed, bare || Carried, Carried ? 0 : moves.Guard, which, spark, spark && boom.Away);
        if (!Down && !Carried) arms.Belt(moves.Turn(Moves.Pelvis), moves.Place(Moves.Pelvis), rigs[which], armed);
        if (Reels > 0)
        {
            // what he holds goes with his hand
            Transform held = armed ? gun : spark ? (boom.Away ? null : boom.held) : bare || Carried ? null : axe, hand = arms.RightHand;
            Vector3 there = held ? hand.InverseTransformPoint(held.position) : default;
            Quaternion turned = held ? Quaternion.Inverse(hand.rotation) * held.rotation : default;
            reeling.Put(dt, Carried, !armed);
            if (held) held.SetPositionAndRotation(hand.TransformPoint(there), hand.rotation * turned);
        }
        if (blend > 0) doll.Write(Down ? 1 : Ik.Smooth(blend));
        if (blend > 0 && armed && Down) gun.SetPositionAndRotation(arms.RightHand.TransformPoint(gunAt), arms.RightHand.rotation * gunTurn);
        // last of all, when his back is where it will be drawn
        jet.Ride();
        jet.Burn(!Down && flight.thrust, flight.across + Vector3.up * flight.up, dt);
    }

    // on his own feet
    void Afoot(float dt)
    {
        // his hands are for the wall, the ledge and the rungs: what he held hangs at his belt meanwhile
        bool holds = moves.Holds || moves.Laden;
        if (moves.Laden) laden = true; else if (arms.Free <= 0) laden = false;
        // with nothing in his hands both arms are 00's own
        if (bare) { }
        else if (!armed && laden) wear.Carry(moves, 1 - Ik.Smooth(arms.Free)); else if (!armed && arms.Free < .5f) wear.Carry(moves);
        feet.Plant(moves, dt);
        feet.Shade();
        arms.Aim(dt, armed && !holds, transform, look, sim, rigs[which], which);
        arms.Stow(holds, dt);
        if (spark) { if (!holds) arms.Throw(boom, transform, moves.Turn(Moves.Torso)); }
        else if (!armed && !bare) arms.Strike(swing, transform, moves.Turn(Moves.Torso), down);
        arms.Lob(moves.ThrowStage, dt);
        if (bare && load == null) arms.Clear(moves.Guard);
        if (load != null) arms.Press(load, moves.Yaw, moves.OnBox, feet.Drop);
        wear.Reaches(arms.Hands, dt);
        Points(dt);
    }

    // his left forefinger on something: where its tip is to be
    [System.NonSerialized] public Vector3? finger;
    Vector3 fingerAt;
    float fingers;
    Hands.Hold pointing;
    // how far the tip is from it, for checks
    public float FingerOff { get; private set; }
    void Points(float dt)
    {
        if (finger is Vector3 f) fingerAt = fingers <= 0 ? f : Vector3.Lerp(fingerAt, f, Ik.Ease(.03f, dt));
        fingers = Mathf.MoveTowards(fingers, finger != null ? 1 : 0, dt / .26f);
        if (fingers <= 0) return;
        var h = arms.Hands;
        float k = Ik.Smooth(fingers);
        if (pointing == null) { pointing = h.Fist(0); for (int i = 0; i < 3; i++) pointing.fingers[i] = h.Straight(0, i); }
        Vector3 from = h.Shoulder(0).position, way = (fingerAt - from).normalized;
        h.Close(0, pointing, k);
        h.Reach(0, fingerAt - way * .1f, h.Turned(0, way, Vector3.up), Vector3.down * .9f - transform.right * .4f, k);
        // (the last bone ends a centimetre and a half before the tip)
        for (int i = 0; i < 3 && k > .99f; i++) h.Nudge(0, fingerAt - way * .015f - h.Finger(0, 2).position);
        FingerOff = Vector3.Distance(h.Finger(0, 2).position, fingerAt - way * .015f);
    }
}
