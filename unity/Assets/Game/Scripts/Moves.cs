using System;
using System.Runtime.InteropServices;
using UnityEngine;

// 00's own movement, running as a library inside the game (libaxemove): the stick and buttons go in, every part of the body
// comes out. It speaks 00's space, x forward, y left, z up; here that is z, -x, y.
public class Moves
{
    const string Lib = "axemove";
    [DllImport(Lib)] static extern IntPtr axe_new(float[] m);
    [DllImport(Lib)] static extern void axe_free(IntPtr m);
    [DllImport(Lib)] static extern int axe_field(IntPtr m, int id, int under, float x, float y, float step, int nx, int ny, float[] z);
    [DllImport(Lib)] static extern int axe_drop(IntPtr m, int id);
    [DllImport(Lib)] static extern int axe_ladders(IntPtr m, int n, float[] c);
    [DllImport(Lib)] static extern int axe_place(IntPtr m, float x, float y, float z, float yaw);
    [DllImport(Lib)] static extern int axe_push(IntPtr m, float dx, float dy);
    [DllImport(Lib)] static extern int axe_ride(IntPtr m, float dx, float dy, float dz);
    [DllImport(Lib)] static extern int axe_bite(IntPtr m);
    [DllImport(Lib)] static extern int axe_step(IntPtr m, float dt, float[] i, float[] o);

    [DllImport(Lib)] static extern float axe_near(IntPtr m, float[] b, float half);
    [DllImport(Lib)] static extern int axe_grab(IntPtr m, float[] b, float half, float mass);
    [DllImport(Lib)] static extern int axe_let_go(IntPtr m);
    [DllImport(Lib)] static extern int axe_box(IntPtr m, float[] b);
    [DllImport(Lib)] static extern int axe_held(IntPtr m, float[] o);

    public const int Pelvis = 0, Torso = 1, Head = 2, Parts = 17;
    public static readonly int[] UpperArm = { 3, 6 }, Forearm = { 4, 7 }, Hand = { 5, 8 }, Thigh = { 9, 13 }, Shin = { 10, 14 }, Foot = { 11, 15 }, Toe = { 12, 16 };
    const int More = Parts * 7;
    enum In { Right, Ahead, Look, Pitch, Sprint, Walk, Strafe, Jump, Swing, Punch, Throw, Pack, Ceiling, Told, Face }

    IntPtr me;
    readonly float[] i = new float[16], o = new float[More + 40];
    bool warned;

    public Moves(float[] lengths)
    {
        me = axe_new(lengths);
        if (me == IntPtr.Zero) throw new Exception("00's movement did not start");
    }
    ~Moves() { if (me != IntPtr.Zero) axe_free(me); }

    static float Heading(float yaw) => -yaw * Mathf.Deg2Rad;
    public static Vector3 V(float x, float y, float z) => new Vector3(-y, z, x);

    // he stands on what is under this place, at most half a metre over it
    public void Place(Vector3 at, float yaw) { axe_place(me, at.z, -at.x, at.y + .5f, Heading(yaw)); Step(1e-5f); }

    // a piece of the world, felt under his feet: rows from the greatest x down, along each row z rising
    public void Field(int id, bool under, float xMost, float zLeast, float step, int alongZ, int alongX, float[] h) => axe_field(me, id, under ? 1 : 0, zLeast, -xMost, step, alongZ, alongX, h);
    public void Drop(int id) => axe_drop(me, id);
    // the ladders in reach, all of them each time
    readonly float[] rungs = new float[8 * 24];
    int ladders;
    public static void Ladder(System.Collections.Generic.List<float> into, Vector3 at, Vector3 way, float half, float bottom, float top, float step)
    {
        into.Add(at.z); into.Add(-at.x); into.Add(way.z); into.Add(-way.x); into.Add(half); into.Add(bottom); into.Add(top); into.Add(step);
    }
    public void Ladders(System.Collections.Generic.List<float> all)
    {
        int n = Mathf.Min(24, all.Count / 8);
        if (n == 0 && ladders == 0) return;
        for (int k = 0; k < n * 8; k++) rungs[k] = all[k];
        axe_ladders(me, ladders = n, rungs);
    }
    // something solid put him this much aside
    public void Push(Vector3 by) => axe_push(me, by.z, -by.x);
    // what he stands on takes him along, up or down with it
    public void Ride(Vector3 by) => axe_ride(me, by.z, -by.x, by.y);
    public void Bite() => axe_bite(me);

    // what the player asks: the stick as seen by the camera, or a velocity in the world with a way to face
    public void Ask(Vector2 stick, float yaw, float pitch, bool sprint, bool strafe, bool jump, bool swing, float ceiling)
    {
        Array.Clear(i, 0, i.Length);
        i[(int)In.Right] = stick.x; i[(int)In.Ahead] = stick.y;
        i[(int)In.Look] = Heading(yaw); i[(int)In.Pitch] = -pitch * Mathf.Deg2Rad;
        i[(int)In.Sprint] = sprint ? 1 : 0; i[(int)In.Strafe] = strafe ? 1 : 0;
        i[(int)In.Jump] = jump ? 1 : 0; i[(int)In.Swing] = swing ? 1 : 0;
        i[(int)In.Pack] = 1; i[(int)In.Ceiling] = ceiling;
        i[(int)In.Punch] = -1;
    }
    public void Tell(Vector3 speed, float yaw)
    {
        i[(int)In.Told] = 1; i[(int)In.Right] = speed.z; i[(int)In.Ahead] = -speed.x; i[(int)In.Face] = Heading(yaw);
    }

    // 00's carrying (things/biped/carry.rs): he stoops to a box, lifts it before him, holds it, and lets it go. The box is told and
    // read as where it is, how it is turned, its speed and its turning speed (radians)
    public enum Carry { None, Reach, Lift, Hold, Release }
    public struct Load { public Vector3 at, speed, spin; public Quaternion turn; }
    readonly float[] box = new float[13], held = new float[15];
    void Tell(Load b)
    {
        box[0] = b.at.z; box[1] = -b.at.x; box[2] = b.at.y;
        box[3] = b.turn.w; box[4] = -b.turn.z; box[5] = b.turn.x; box[6] = -b.turn.y;
        box[7] = b.speed.z; box[8] = -b.speed.x; box[9] = b.speed.y;
        box[10] = -b.spin.z; box[11] = b.spin.x; box[12] = -b.spin.y;
    }
    // how far past his front its near side is; false when it is out of his reach
    public bool Near(Vector3 at, float half, out float gap)
    {
        box[0] = at.z; box[1] = -at.x; box[2] = at.y;
        gap = axe_near(me, box, half);
        return gap < 1e8f;
    }
    // 0 taken, 1 too heavy, 2 too big
    public int Grab(Load b, float half, float mass) { Tell(b); int why = axe_grab(me, box, half, mass); axe_held(me, held); return why; }
    public void Release() { axe_let_go(me); axe_held(me, held); }
    public void Box(Load b) { Tell(b); axe_box(me, box); }
    public Carry Carrying => (Carry)(int)held[0];
    // both hands are full
    public bool Laden => Carrying is Carry.Reach or Carry.Lift or Carry.Hold;
    public float OnBox => held[1];
    public Load Held => new Load { at = V(held[2], held[3], held[4]), turn = new Quaternion(held[7], -held[8], -held[6], held[5]), speed = V(held[9], held[10], held[11]), spin = new Vector3(held[13], -held[14], -held[12]) };

    // 00's bare fists (anim/punch.rs): each press throws the next of jab, cross, hook, hook and uppercut; between them the guard is up
    public void Fists(bool press) => i[(int)In.Punch] = press ? 1 : 0;
    public int Punches => (int)More_(28);
    public int PunchSide => (int)More_(29);
    public float Guard => More_(30);
    // the fist hurts what it meets now
    public bool FistLive => More_(31) > .5f;
    public int PunchStage => (int)More_(21);

    // 00's overhand throw (anim/lob.rs) with the left hand, the free one: held it stays wound back, let go it throws
    public void Throw() => i[(int)In.Throw] = 2;
    public int ThrowStage => (int)More_(22);
    // the hand opened in this step
    public bool LetGo { get; private set; }

    public void Step(float dt)
    {
        int was = ThrowStage;
        bool well = axe_step(me, dt, i, o) == 1;
        LetGo = ThrowStage == 3 && (was == 1 || was == 2);
        axe_held(me, held);
        if (well || warned) return;
        warned = true;
        Debug.LogError("AXE 00's movement stopped");
    }

    float More_(int k) => o[More + k];
    public Vector3 At => V(More_(0), More_(1), More_(3) + (Holds ? More_(4) : Mathf.Max(0, More_(4))));
    public float Yaw => -More_(2) * Mathf.Rad2Deg;
    public float Ground => More_(3);
    public float Up => Airborne ? More_(5) : 0;
    public int Stage => (int)More_(6);
    // 00's own stages: pulling up, running along a wall, on a ladder, hanging by the hands
    public bool Mantling => Stage == 3;
    public bool WallRun => Stage == 4;
    public bool Climbing => Stage == 5;
    public bool Hanging => Stage == 7;
    // his hands are on the world, and it holds him: nothing pushes him aside
    public bool Holds => Mantling || WallRun || Climbing || Hanging;
    public bool Thrust => More_(7) > .5f;
    public float Spent => More_(8);
    public Vector3 Across => V(More_(9), More_(10), 0);
    public bool Planted(int side) => More_(12 + side) > .5f;
    public int SwingStage => (int)More_(14);
    public float SwingTime => More_(15);
    public bool Chop => More_(16) > .5f;
    public float Beat => More_(18);
    public float Leg => More_(19);
    public bool Airborne => More_(20) > .5f;
    // on a slope 00 poses his legs as on level ground (things/biped/anim.rs `rise`), and Feet sets them on the slope: how far the ground
    // under a foot lies over that level, how high the level is there, and how steeply it rises along his way
    public float Lie(int side) => More_(32 + side);
    public float Grade => More_(34);
    public float Level(int side) => More_(35 + side);
    public Vector3 Place(int part) => V(o[part * 7], o[part * 7 + 1], o[part * 7 + 2]);
    // the wall he runs along: the way out of it
    public Vector3 WallOut => V(More_(25), More_(26), 0);
    // turned from standing straight, facing along z
    public Quaternion Turn(int part) { int k = part * 7 + 3; return new Quaternion(o[k + 2], -o[k + 3], -o[k + 1], o[k]); }
}
