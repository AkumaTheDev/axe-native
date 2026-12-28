using System.Collections.Generic;
using UnityEngine;

// A full map of one hand, measured from the model itself: every finger joint, how thick the flesh is along each bone and
// how high the palm stands. From it the hand works out how to hold any thing: where the thing seats in the palm, and how
// far each joint closes before its flesh touches. All in the hand's own directions: x to the fingertips, y to the thumb
// side, z out of the palm.
public class HandMap
{
    // a bar to hold: its middle, the way it runs, its wide direction, and its half sizes
    public struct Bar
    {
        public Vector3 mid, along, wide;
        public float half, thick, round, down, up;
        // how far a point is from its surface, negative inside
        public float Far(Vector3 p)
        {
            Vector3 d = p - mid, thin = Vector3.Cross(along, wide);
            float x = Mathf.Abs(Vector3.Dot(d, wide)) - half + round, y = Mathf.Abs(Vector3.Dot(d, thin)) - thick + round, z = Vector3.Dot(d, along);
            z = Mathf.Max(z - up, -down - z) + round;
            float ox = Mathf.Max(x, 0), oy = Mathf.Max(y, 0), oz = Mathf.Max(z, 0);
            return Mathf.Sqrt(ox * ox + oy * oy + oz * oz) + Mathf.Min(0, Mathf.Max(x, Mathf.Max(y, z))) - round;
        }
        public static Bar Of(Vector3 mid, Vector3 along, Vector3 wide, float half, float thick, float round, float down, float up)
        {
            along = along.normalized;
            wide = (wide - along * Vector3.Dot(wide, along)).normalized;
            return new Bar { mid = mid, along = along, wide = wide, half = half, thick = thick, round = round, down = down, up = up };
        }
    }
    public struct Turn { public Vector3 axis; public float degrees; }

    public static readonly string[] Names = { "index", "middle", "ring", "little", "thumb" };
    // [finger][0..2] joints, [3] the tip; flesh: middle line away from the bone (y, z) and its half thickness
    public readonly Vector3[][] joints = new Vector3[5][];
    readonly Vector3[][] shift = new Vector3[5][];
    readonly float[][] flesh = new float[5][];
    readonly List<Vector3> palm = new List<Vector3>();
    static readonly float[] Most = { 88, 105, 72 };
    const float Squeeze = .0012f;

    // joints: 5 x 3 places; skin: every skin point with the finger it belongs to (5 = the hand itself)
    public HandMap(Vector3[][] at, List<KeyValuePair<int, Vector3>> skin)
    {
        for (int i = 0; i < 5; i++)
        {
            Vector3[] j = joints[i] = new Vector3[4];
            for (int k = 0; k < 3; k++) j[k] = at[i][k];
            Vector3 way = (j[2] - j[0]).normalized;
            float end = 0;
            foreach (var s in skin) if (s.Key == i) end = Mathf.Max(end, Vector3.Dot(s.Value - j[2], way));
            // the fingertip's own middle, as far as the skin goes
            j[3] = j[2] + way * Mathf.Max(.012f, end);
            shift[i] = new Vector3[3];
            flesh[i] = new float[3];
            float all = 0;
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = j[k], b = j[k + 1], d = (b - a).normalized;
                float len = (b - a).magnitude, lo = 9, hi = -9, left = 9, right = -9;
                foreach (var s in skin)
                {
                    if (s.Key != i) continue;
                    float x = Vector3.Dot(s.Value - a, d);
                    if (x < -.005f || x > len + (k < 2 ? .005f : -.004f)) continue;
                    Vector3 off = s.Value - a - d * x;
                    lo = Mathf.Min(lo, off.z); hi = Mathf.Max(hi, off.z); left = Mathf.Min(left, off.y); right = Mathf.Max(right, off.y);
                }
                if (hi - lo > .008f) { shift[i][k] = new Vector3(0, i == 4 ? (left + right) / 2 : 0, (lo + hi) / 2); flesh[i][k] = (hi - lo) / 2; all = flesh[i][k]; }
            }
            // the thumb's skin runs into the web of the palm: only its own roundness counts
            if (i == 4) for (int k = 0; k < 3; k++) { flesh[i][k] = Mathf.Min(flesh[i][k], .0120f - .0008f * k); shift[i][k] = new Vector3(0, 0, -.005f); }
            // too few skin points on a bone: its neighbour's thickness
            for (int n = 0; n < 2; n++)
                for (int k = 0; k < 3; k++)
                    if (flesh[i][k] == 0) { int o = k > 0 && flesh[i][k - 1] > 0 ? k - 1 : Mathf.Min(k + 1, 2); flesh[i][k] = flesh[i][o]; shift[i][k] = shift[i][o]; }
        }
        foreach (var s in skin) if (s.Key != 4 && s.Value.z > 0 && s.Value.x < joints[1][0].x + .008f) palm.Add(s.Value);
    }

    // how high the palm stands at a distance from the wrist
    public float Palm(float x)
    {
        // a straight line through the palm's skin points
        float n = 0, sx = 0, sz = 0, xx = 0, xz = 0;
        foreach (var p in palm) { n++; sx += p.x; sz += p.z; xx += p.x * p.x; xz += p.x * p.z; }
        float slope = (n * xz - sx * sz) / Mathf.Max(1e-9f, n * xx - sx * sx);
        return (sz - slope * sx) / n + slope * x;
    }

    // where the middle of a bar this thick lies when it is pressed into the palm, just behind the knuckles
    public Vector3 Seat(float thick)
    {
        float x = (joints[0][0].x + joints[1][0].x + joints[2][0].x + joints[3][0].x) / 4 - .010f;
        return new Vector3(x, (joints[0][0].y + joints[3][0].y) / 2, Palm(x) + thick - Squeeze);
    }

    static Vector3 Spin(Vector3 v, Vector3 k, float degrees)
    {
        float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
        return v * c + Vector3.Cross(k, v) * s + k * (Vector3.Dot(k, v) * (1 - c));
    }

    static float Far(Bar[] bars, Vector3 p)
    {
        float d = 9;
        foreach (var b in bars) d = Mathf.Min(d, b.Far(p));
        return d;
    }

    // how far the flesh along one bone is from the bars
    float Gap(Bar[] bars, Vector3[] j, int i, int k, Vector3 bone)
    {
        float d = 9;
        for (int s = 1; s <= 5; s++) d = Mathf.Min(d, Far(bars, Vector3.Lerp(j[k], j[k + 1], s / 5f - (k == 2 && s == 5 ? .15f : 0)) + bone) - flesh[i][k]);
        return d;
    }

    // closes the hand on the bars: fifteen turns, finger by finger, base to tip; trigger: what the first finger rests on
    public Turn[] Hold(Bar[] bars, Bar[] trigger, out float[] gaps)
    {
        var turns = new Turn[15];
        gaps = new float[5];
        var shut = new Vector3[5][];
        for (int i = 0; i < 4; i++)
        {
            Bar[] on = i == 0 && trigger != null ? trigger : bars;
            Vector3[] j = (Vector3[])joints[i].Clone();
            // a finger bends in the plane it already lies in
            Vector3 lie = (j[2] - j[0]).normalized, axis = Vector3.Cross(lie, new Vector3(0, 0, 1)).normalized;
            float bent = 0;
            gaps[i] = 9;
            for (int k = 0; k < 3; k++)
            {
                Vector3[] from = (Vector3[])j.Clone();
                float a = 0;
                for (float t = 0; t <= Most[k]; t += 1)
                {
                    for (int q = k + 1; q < 4; q++) j[q] = j[k] + Spin(from[q] - from[k], axis, t);
                    if (Gap(on, j, i, k, Spin(shift[i][k], axis, bent + t)) < -Squeeze) break;
                    a = t;
                }
                for (int q = k + 1; q < 4; q++) j[q] = j[k] + Spin(from[q] - from[k], axis, a);
                bent += a;
                gaps[i] = Mathf.Min(gaps[i], Gap(on, j, i, k, Spin(shift[i][k], axis, bent)));
                turns[i * 3 + k] = new Turn { axis = axis, degrees = a };
            }
            shut[i] = j;
        }
        Thumb(bars, shut[0], turns, out gaps[4]);
        return turns;
    }

    // the thumb closes from the other side, its pad on the far face beside the first finger
    void Thumb(Bar[] bars, Vector3[] first, Turn[] turns, out float gap)
    {
        Bar b = bars[0];
        // the far face of the bar, level with the gap above the first finger
        Vector3 level = b.mid + b.along * ((joints[0][0].y + .017f - b.mid.y) / Mathf.Max(.3f, b.along.y));
        Vector3 goal = level, out1 = new Vector3(0, 0, 1);
        for (int i = 0; i < 40 && b.Far(goal) < flesh[4][2]; i++) goal += out1 * .002f;
        // the thumb's own middle line, not its bones, which lie near the surface
        var j0 = new Vector3[4];
        for (int q = 0; q < 4; q++) j0[q] = joints[4][q] + shift[4][Mathf.Min(q, 2)];
        Vector3 way = (j0[3] - j0[0]).normalized, a1 = Vector3.Cross(way, new Vector3(0, 0, 1)).normalized, a2 = Vector3.Cross(way, a1);
        var j = new Vector3[4];
        Vector3 bend = a1;
        float Cost(float[] x)
        {
            Vector3 k0 = a1 * x[0] + a2 * x[1];
            float t0 = k0.magnitude;
            k0 = t0 > 1e-4f ? k0 / t0 : a1;
            bend = Spin(a1, k0, t0);
            for (int q = 0; q < 4; q++) j[q] = j0[0] + Spin(j0[q] - j0[0], k0, t0);
            Vector3 p1 = j[1], p2 = j[2], p3 = j[3];
            j[2] = p1 + Spin(p2 - p1, bend, x[2]);
            j[3] = j[2] + Spin(p3 - p2, bend, x[2] + x[3]);
            Vector3 pad = Vector3.Lerp(j[2], j[3], .7f);
            float c = (pad - goal).sqrMagnitude * 1e4f;
            for (int k = 0; k < 3; k++)
                for (int s = 1; s <= 4; s++)
                {
                    Vector3 p = Vector3.Lerp(j[k], j[k + 1], s / 4f);
                    float into = flesh[4][k] - Squeeze - Far(bars, p);
                    if (into > 0) c += into * into * 6e4f;
                    // and it lies beside the first finger, not in it
                    for (int m = 0; m < 3; m++)
                    {
                        Vector3 d = first[m + 1] - first[m];
                        float u = Mathf.Clamp01(Vector3.Dot(p - first[m], d) / d.sqrMagnitude), near = flesh[4][k] + flesh[0][m] - .004f - (p - first[m] - d * u).magnitude;
                        if (near > 0) c += near * near * 3e4f;
                    }
                }
            for (int q = 0; q < 4; q++) c += x[q] * x[q] * 6e-5f;
            c += Mathf.Max(0, t0 - 75) * .5f + Mathf.Max(0, -x[2]) * .5f + Mathf.Max(0, x[2] - 60) * .5f + Mathf.Max(0, -x[3]) * .5f + Mathf.Max(0, x[3] - 75) * .5f;
            return c;
        }
        float[] best = null;
        float score = 1e9f;
        // from several starting shapes, so it does not get stuck in a poor one
        foreach (var start in new[] { new float[] { 20, 0, 15, 15 }, new float[] { 45, 25, 30, 40 }, new float[] { 45, -25, 30, 40 }, new float[] { 10, 40, 40, 50 }, new float[] { 10, -40, 40, 50 } })
        {
            float now = Cost(start);
            for (float step = 16; step > .4f; step *= .7f)
                for (int round = 0; round < 5; round++)
                    for (int q = 0; q < 4; q++)
                        foreach (float s in new[] { step, -step })
                        {
                            start[q] += s;
                            float c = Cost(start);
                            if (c < now) now = c; else start[q] -= s;
                        }
            if (now < score) { score = now; best = start; }
        }
        Cost(best);
        Vector3 k1 = a1 * best[0] + a2 * best[1];
        float turn = k1.magnitude;
        turns[12] = new Turn { axis = turn > 1e-4f ? k1 / turn : a1, degrees = turn };
        turns[13] = new Turn { axis = bend, degrees = best[2] };
        turns[14] = new Turn { axis = bend, degrees = best[3] };
        gap = 9;
        for (int s = 1; s <= 4; s++) gap = Mathf.Min(gap, Far(bars, Vector3.Lerp(j[2], j[3], s / 4f)) - flesh[4][2]);
    }

    public override string ToString()
    {
        string s = $"palm {Palm(.05f):0.000} {Palm(.08f):0.000}";
        for (int i = 0; i < 5; i++) s += $" | {Names[i]} bones {(joints[i][1] - joints[i][0]).magnitude * 1000:0} {(joints[i][2] - joints[i][1]).magnitude * 1000:0} {(joints[i][3] - joints[i][2]).magnitude * 1000:0} mm, flesh {flesh[i][0] * 1000:0.0} {flesh[i][1] * 1000:0.0} {flesh[i][2] * 1000:0.0} mm at {shift[i][0].z * 1000:0.0} {shift[i][1].z * 1000:0.0} {shift[i][2].z * 1000:0.0}";
        return s;
    }
}
