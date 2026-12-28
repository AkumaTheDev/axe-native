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
    [DllImport(Lib)] static extern int axe_ground(IntPtr m, float x, float y, float step, int n, int layers, float[] z);
    [DllImport(Lib)] static extern int axe_place(IntPtr m, float x, float y, float yaw);
    [DllImport(Lib)] static extern int axe_push(IntPtr m, float dx, float dy);
    [DllImport(Lib)] static extern int axe_bite(IntPtr m);
    [DllImport(Lib)] static extern int axe_step(IntPtr m, float dt, float[] i, float[] o);

    public const int Pelvis = 0, Torso = 1, Head = 2, Parts = 17;
    public static readonly int[] UpperArm = { 3, 6 }, Forearm = { 4, 7 }, Hand = { 5, 8 }, Thigh = { 9, 13 }, Shin = { 10, 14 }, Foot = { 11, 15 }, Toe = { 12, 16 };
    const int More = Parts * 7;
    enum In { Right, Ahead, Look, Pitch, Sprint, Walk, Strafe, Jump, Swing, Punch, Throw, Pack, Ceiling, Told, Face }

    public const int GroundSide = 731;
    public const float GroundStep = .08f;

    IntPtr me;
    readonly float[] i = new float[16], o = new float[More + 32];
    bool warned;

    public Moves(float[] lengths, float[] heights)
    {
        me = axe_new(lengths);
        if (me == IntPtr.Zero) throw new Exception("00's movement did not start");
        float half = (GroundSide - 1) * GroundStep / 2;
        if (heights != null) axe_ground(me, -half, -half, GroundStep, GroundSide, heights.Length / (GroundSide * GroundSide), heights);
    }
    ~Moves() { if (me != IntPtr.Zero) axe_free(me); }

    static float Heading(float yaw) => -yaw * Mathf.Deg2Rad;
    public static Vector3 V(float x, float y, float z) => new Vector3(-y, z, x);

    public void Place(Vector3 at, float yaw) { axe_place(me, at.z, -at.x, Heading(yaw)); Step(1e-5f); }
    // something solid put him this much aside
    public void Push(Vector3 by) => axe_push(me, by.z, -by.x);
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
    }
    public void Tell(Vector3 speed, float yaw)
    {
        i[(int)In.Told] = 1; i[(int)In.Right] = speed.z; i[(int)In.Ahead] = -speed.x; i[(int)In.Face] = Heading(yaw);
    }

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
        if (well || warned) return;
        warned = true;
        Debug.LogError("AXE 00's movement stopped");
    }

    float More_(int k) => o[More + k];
    public Vector3 At => V(More_(0), More_(1), More_(3) + Mathf.Max(0, More_(4)));
    public float Yaw => -More_(2) * Mathf.Rad2Deg;
    public float Ground => More_(3);
    public float Up => Airborne ? More_(5) : 0;
    public int Stage => (int)More_(6);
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
    public Vector3 Place(int part) => V(o[part * 7], o[part * 7 + 1], o[part * 7 + 2]);
    // turned from standing straight, facing along z
    public Quaternion Turn(int part) { int k = part * 7 + 3; return new Quaternion(o[k + 2], -o[k + 3], -o[k + 1], o[k]); }
}
