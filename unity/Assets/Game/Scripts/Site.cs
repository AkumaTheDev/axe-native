using System.Collections.Generic;
using UnityEngine;

// A built place in the forest: its floors, wall tops and ceilings as 00's movement feels them, and its ladders.
public class Site : MonoBehaviour
{
    // made by the editor (Sites.cs): for each layer: ceiling or not, how many across x and z, the corner, the heights
    public TextAsset layers;
    public float step = .1f;
    // the foot of each ladder, and (x, z) the way out of it, y how high its top rung is
    public Vector3[] ladderFoot = new Vector3[0], ladderOut = new Vector3[0];
    public float[] rung = new float[0], first = new float[0];
    [System.NonSerialized] public int id;

    public void Tell(Moves m)
    {
        if (!layers) return;
        var b = layers.bytes;
        var f = new float[b.Length / 4];
        System.Buffer.BlockCopy(b, 0, f, 0, f.Length * 4);
        int turn = Mathf.RoundToInt(transform.eulerAngles.y / 90) & 3;
        Vector3 at = transform.position;
        for (int p = 1, k = 0; k < (int)f[0]; k++)
        {
            bool under = f[p] > .5f;
            int nx = (int)f[p + 1], nz = (int)f[p + 2];
            float x0 = f[p + 3], z0 = f[p + 4];
            p += 5;
            // the corners, turned with the place
            Quaternion q = Quaternion.Euler(0, turn * 90, 0);
            Vector3 a = q * new Vector3(x0, 0, z0), c = q * new Vector3(x0 + (nx - 1) * step, 0, z0 + (nz - 1) * step);
            Vector3 lo = Vector3.Min(a, c), hi = Vector3.Max(a, c);
            int wx = turn % 2 == 0 ? nx : nz, wz = turn % 2 == 0 ? nz : nx;
            var h = new float[wx * wz];
            Quaternion back = Quaternion.Inverse(q);
            for (int j = 0; j < wx; j++)
                for (int i = 0; i < wz; i++)
                {
                    Vector3 l = back * new Vector3(hi.x - j * step, 0, lo.z + i * step);
                    int u = Mathf.RoundToInt((l.x - x0) / step), v = Mathf.RoundToInt((l.z - z0) / step);
                    h[j * wz + i] = f[p + v * nx + u] + at.y;
                }
            m.Field(id, under, at.x + hi.x, at.z + lo.z, step, wz, wx, h);
            p += nx * nz;
        }
    }

    public void Ladders(Vector3 near, List<float> into)
    {
        for (int i = 0; i < ladderFoot.Length; i++)
        {
            Vector3 foot = transform.TransformPoint(ladderFoot[i]), way = transform.TransformDirection(new Vector3(ladderOut[i].x, 0, ladderOut[i].z));
            if ((foot - near).sqrMagnitude > 90) continue;
            Moves.Ladder(into, foot + way * .03f, way, .26f, foot.y + first[i], foot.y + ladderOut[i].y, rung[i]);
        }
    }
}
