using System.Collections.Generic;
using UnityEngine;

// The top of the car, for him to climb on, stand on and walk over: bumper, bonnet, windscreen and roof as they really lie, measured on the
// model. 00 feels it under his feet as it feels the land; as the car rolls off it takes him along.
public partial class Car
{
    const float No = -9, Back_ = -2.4f, Each = .1f;
    // from the middle line outwards, and from the back bumper forwards: how high it is, in the car's own metres
    static readonly float[] Out_ = { 0, .15f, .3f, .45f, .6f, .7f, .8f, .88f };
    static readonly float[] top =
    {
        0.48f, 0.47f, 0.20f, 0.20f, 0.15f, No, No, No,
        0.66f, 0.65f, 0.62f, 0.60f, 0.49f, 0.21f, No, No,
        0.70f, 0.69f, 0.69f, 0.66f, 0.61f, 0.51f, 0.19f, No,
        0.76f, 0.75f, 0.74f, 0.72f, 0.68f, 0.57f, 0.43f, No,
        0.81f, 0.81f, 0.80f, 0.78f, 0.72f, 0.61f, 0.49f, 0.29f,
        0.93f, 0.93f, 0.92f, 0.90f, 0.77f, 0.64f, 0.52f, 0.41f,
        0.94f, 0.94f, 0.93f, 0.91f, 0.80f, 0.64f, 0.53f, 0.46f,
        0.95f, 0.95f, 0.95f, 0.93f, 0.84f, 0.63f, 0.54f, 0.49f,
        0.97f, 0.96f, 0.96f, 0.94f, 0.86f, 0.65f, 0.55f, 0.51f,
        1.03f, 0.98f, 0.97f, 0.95f, 0.88f, 0.67f, 0.55f, 0.51f,
        1.02f, 0.99f, 0.98f, 0.96f, 0.90f, 0.69f, 0.56f, 0.51f,
        1.00f, 0.99f, 0.99f, 0.97f, 0.91f, 0.71f, 0.57f, 0.51f,
        1.00f, 1.00f, 1.00f, 0.98f, 0.92f, 0.72f, 0.58f, 0.50f,
        1.01f, 1.01f, 1.00f, 0.99f, 0.93f, 0.74f, 0.59f, 0.49f,
        1.02f, 1.01f, 1.01f, 0.99f, 0.94f, 0.74f, 0.59f, 0.48f,
        1.02f, 1.02f, 1.01f, 1.00f, 0.95f, 0.75f, 0.59f, 0.46f,
        1.02f, 1.02f, 1.01f, 1.00f, 0.96f, 0.76f, 0.59f, 0.46f,
        1.02f, 1.02f, 1.02f, 1.00f, 0.96f, 0.77f, 0.59f, 0.46f,
        1.02f, 1.02f, 1.02f, 1.01f, 0.96f, 0.77f, 0.59f, 0.47f,
        1.02f, 1.02f, 1.02f, 1.00f, 0.97f, 0.78f, 0.59f, 0.47f,
        1.02f, 1.02f, 1.01f, 1.00f, 0.97f, 0.79f, 0.59f, 0.48f,
        1.02f, 1.02f, 1.01f, 1.00f, 0.97f, 0.80f, 0.59f, 0.48f,
        1.01f, 1.01f, 1.01f, 0.99f, 0.96f, 0.78f, 0.59f, 0.48f,
        1.01f, 1.00f, 1.00f, 0.99f, 0.96f, 0.78f, 0.58f, 0.48f,
        1.00f, 0.99f, 0.99f, 0.98f, 0.95f, 0.78f, 0.58f, 0.47f,
        0.98f, 0.98f, 0.97f, 0.96f, 0.94f, 0.78f, 0.58f, 0.47f,
        0.96f, 0.96f, 0.95f, 0.94f, 0.91f, 0.77f, 0.57f, 0.47f,
        0.93f, 0.92f, 0.92f, 0.90f, 0.88f, 0.77f, 0.57f, 0.46f,
        0.88f, 0.88f, 0.87f, 0.86f, 0.83f, 0.77f, 0.56f, 0.46f,
        0.84f, 0.83f, 0.82f, 0.81f, 0.78f, 0.76f, 0.55f, 0.44f,
        0.79f, 0.78f, 0.77f, 0.76f, 0.73f, 0.71f, 0.55f, 0.44f,
        0.73f, 0.73f, 0.72f, 0.70f, 0.67f, 0.66f, 0.54f, 0.44f,
        0.68f, 0.68f, 0.67f, 0.65f, 0.62f, 0.60f, 0.53f, 0.43f,
        0.62f, 0.62f, 0.61f, 0.59f, 0.56f, 0.54f, 0.53f, 0.43f,
        0.56f, 0.56f, 0.55f, 0.55f, 0.52f, 0.56f, 0.52f, 0.44f,
        0.52f, 0.54f, 0.52f, 0.56f, 0.55f, 0.55f, 0.51f, 0.45f,
        0.57f, 0.56f, 0.56f, 0.56f, 0.55f, 0.54f, 0.50f, 0.46f,
        0.56f, 0.56f, 0.55f, 0.55f, 0.54f, 0.53f, 0.49f, 0.45f,
        0.55f, 0.55f, 0.55f, 0.54f, 0.53f, 0.52f, 0.48f, 0.45f,
        0.54f, 0.54f, 0.54f, 0.53f, 0.52f, 0.51f, 0.47f, 0.44f,
        0.53f, 0.53f, 0.53f, 0.52f, 0.51f, 0.49f, 0.45f, 0.42f,
        0.52f, 0.52f, 0.51f, 0.51f, 0.49f, 0.48f, 0.43f, 0.39f,
        0.50f, 0.50f, 0.50f, 0.48f, 0.47f, 0.46f, 0.40f, 0.32f,
        0.48f, 0.48f, 0.48f, 0.46f, 0.44f, 0.43f, 0.36f, 0.24f,
        0.45f, 0.45f, 0.44f, 0.42f, 0.40f, 0.37f, 0.30f, 0.18f,
        0.41f, 0.40f, 0.40f, 0.38f, 0.34f, 0.28f, 0.19f, -0.17f,
        0.35f, 0.34f, 0.34f, 0.32f, 0.19f, 0.17f, No, No,
        0.28f, 0.27f, 0.27f, 0.23f, 0.14f, No, No, No,
        0.19f, -0.05f, No, No, No, No, No, No,
    };

    // how high its top is over a place in its own metres; false beside it and over an open lid
    public bool Top(float x, float z, out float y)
    {
        y = 0;
        x = Mathf.Abs(x);
        bool own = sheet.top != null && sheet.top.Length > 0;
        var outs = own ? sheet.topOut : Out_; var top = own ? sheet.top : Car.top;
        int Cols = outs.Length, Rows_ = top.Length / Cols;
        float v = (z - (own ? sheet.topBack : Back_)) / Each;
        if (x >= outs[Cols - 1] || v < 0 || v >= Rows_ - 1) return false;
        // (two doors behind are no part of its top)
        if (!sheet.twin && z < sheet.lip + .64f && Open(Part.Boot) || z > (own ? leaves[(int)Part.Bonnet].home.z : .95f) && Open(Part.Bonnet)) return false;
        int i = 0, j = (int)v;
        while (x >= outs[i + 1]) i++;
        float u = (x - outs[i]) / (outs[i + 1] - outs[i]), a = top[j * Cols + i], b = top[j * Cols + i + 1], c = top[(j + 1) * Cols + i], d = top[(j + 1) * Cols + i + 1];
        v -= j;
        if (a == No || b == No || c == No || d == No) return false;
        y = Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        return true;
    }
    // in the space for its load, where one can stand (in its own metres)
    bool Loads(Vector3 p) => sheet.walkIn && p.y < sheet.roof - .3f && Mathf.Abs(p.x) < sheet.side && p.z > sheet.lip - .1f && p.z < sheet.berths[0].z + .4f;
    public bool Inside(Vector3 at) { Vector3 p = frame.InverseTransformPoint(at); return Loads(p) && p.y > sheet.floor - .15f; }
    // the height of its top in the world, straight under or over a place
    public bool Top(Vector3 at, out float y)
    {
        y = 0;
        Vector3 down = frame.InverseTransformVector(Vector3.down), p = frame.InverseTransformPoint(at);
        if (down.y > -.3f) return false;
        // in its load space: the floor of that, as long as its doors are open or he is in there
        if (Loads(p))
        {
            if (!Open(Part.Boot) && !Open(Part.BackLeft) && !Open(Part.BackRight) && p.y < sheet.floor - .15f) return false;
            y = frame.TransformPoint(new Vector3(p.x, sheet.floor, p.z)).y;
            return true;
        }
        float high = sheet.half.y > 3 ? 1.6f : .6f;
        for (int k = 0; k < 3; k++)
        {
            Vector3 q = p + down * ((high - p.y) / down.y);
            if (!Top(q.x, q.z, out high)) return false;
            y = frame.TransformPoint(new Vector3(q.x, high, q.z)).y;
        }
        return true;
    }
    // is he on it or over it: then its sides do not push him off
    public static bool Under(Collider k, Vector3 at)
    {
        if (k.gameObject.layer != Layer || !k.attachedRigidbody || !k.attachedRigidbody.TryGetComponent(out Car c)) return false;
        // (in there its walls stop him as any walls do)
        if (c.Inside(at)) return k.name == "Floor";
        return c.Top(at, out float y) && at.y > y - .3f;
    }

    // ---- what 00 is told of it, whenever he is near and it has moved
    int Id => int.MaxValue - 7 - sheet.kind;
    const float Fine_ = .1f;
    static float[] over = new float[0];
    Moves felt;
    Matrix4x4 feltAt;
    int feltLids;
    public void Feel(Moves m)
    {
        bool near = gameObject.activeInHierarchy && !Driven && (m.At - frame.position).sqrMagnitude < (sheet.half.y > 3 ? 81 : 49) && frame.up.y > .7f;
        if (!near) { if (felt != null) { felt.Drop(Id); felt = null; } return; }
        var now = frame.localToWorldMatrix;
        int lids = (Open(Part.Boot) ? 1 : 0) + (Open(Part.Bonnet) ? 2 : 0) + (sheet.twin && Open(Part.BackLeft) ? 4 : 0) + (sheet.twin && Open(Part.BackRight) ? 16 : 0) + (sheet.walkIn && frame.InverseTransformPoint(m.At).y < sheet.roof - .3f ? 8 : 0);
        bool carried = false;
        if (felt == m && lids == feltLids)
        {
            float moved = 0;
            for (int k = 0; k < 4; k++) { Vector3 p = new Vector3(k < 2 ? -1 : 1, 1, k % 2 == 0 ? -sheet.half.y : sheet.half.y); moved = Mathf.Max(moved, (now.MultiplyPoint3x4(p) - feltAt.MultiplyPoint3x4(p)).sqrMagnitude); }
            if (moved < 4e-6f) return;
            // standing on it he goes where it goes
            if (!m.Airborne && Top(m.At, out float y) && Mathf.Abs(m.At.y - y) < .25f)
            {
                Vector3 by = (now * feltAt.inverse).MultiplyPoint3x4(m.At) - m.At;
                by.y = 0;
                if (by.sqrMagnitude < 4) { m.Push(by); carried = true; }
            }
        }
        if (felt != null) felt.Drop(Id);
        felt = m; feltAt = now; feltLids = lids;
        Vector3 side = frame.TransformVector(Vector3.right * sheet.half.x), long_ = frame.TransformVector(Vector3.forward * sheet.half.y), mid = frame.position;
        float wx = Mathf.Abs(side.x) + Mathf.Abs(long_.x), wz = Mathf.Abs(side.z) + Mathf.Abs(long_.z);
        int nx = Mathf.CeilToInt(2 * wx / Fine_) + 1, nz = Mathf.CeilToInt(2 * wz / Fine_) + 1;
        if (over.Length != nx * nz) over = new float[nx * nz];
        for (int j = 0, q = 0; j < nx; j++)
            for (int i = 0; i < nz; i++) over[q++] = Top(new Vector3(mid.x + wx - j * Fine_, sheet.walkIn ? m.At.y + .3f : mid.y, mid.z - wz + i * Fine_), out float y) ? y : float.NaN;
        m.Field(Id, false, mid.x + wx, mid.z - wz, Fine_, nz, nx, over);
        // 00 looks for the ground anew only where he sets a foot: carried up or down a hill standing still, he is set on it again
        if (carried && !m.Laden && m.Across.sqrMagnitude < .04f && Top(m.At, out float now_) && Mathf.Abs(m.At.y - now_) > .03f) m.Place(new Vector3(m.At.x, now_ - .48f, m.At.z), m.Yaw);
    }
}
