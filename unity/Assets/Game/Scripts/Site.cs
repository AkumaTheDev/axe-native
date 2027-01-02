using System.Collections.Generic;
using UnityEngine;

// A built place in the forest: its floors, wall tops and ceilings as 00's movement feels them, and its ladders.
public class Site : MonoBehaviour
{
    // made by the editor (Sites.cs): for each layer: ceiling or not, how many across x and z, the corner, the heights
    public TextAsset layers;
    // the same with no glass in its windows: used once he has broken one large enough to go through
    public TextAsset broken;
    [System.NonSerialized] public int spare;
    int also = -1;
    public void Open()
    {
        if (!broken) return;
        layers = broken; broken = null;
        sheets = null; told = 0; read = 1;
        also = id; id = spare;
    }
    public float step = .1f;
    public bool shop, ware, store, two, dip, king;
    // a shop in the high street: its number there, from 1
    [System.NonSerialized] public int room;
    // what is drawn only from near by: the small things on its shelves, and all that is in its rooms
    public Renderer[] small = new Renderer[0], rooms = new Renderer[0];
    bool near_ = true, by = true;
    public void Seen(float off)
    {
        if (small.Length + rooms.Length == 0) return;
        bool a = off < (near_ ? 24 : 22), b = off < (by ? 62 : 58);
        if (a != near_) { near_ = a; foreach (var r in small) r.enabled = a; }
        if (b != by) { by = b; foreach (var r in rooms) r.enabled = b; }
    }
    public void Forget(Moves m) { m.Drop(id); if (also >= 0) m.Drop(also); }
    // the foot of each ladder, and (x, z) the way out of it, y how high its top rung is
    public Vector3[] ladderFoot = new Vector3[0], ladderOut = new Vector3[0];
    public float[] rung = new float[0], first = new float[0];
    [System.NonSerialized] public int id;

    // one sheet at a time, so that no frame waits for a whole castle; false when all are told
    float[] sheets;
    int told, read = 1;
    public bool Tell(Moves m)
    {
        if (!layers) return false;
        if (sheets == null)
        {
            var b = layers.bytes;
            sheets = new float[b.Length / 4];
            System.Buffer.BlockCopy(b, 0, sheets, 0, sheets.Length * 4);
            return true;
        }
        if (told >= (int)sheets[0]) { sheets = null; layers = null; if (also >= 0) { m.Drop(also); also = -1; } return false; }
        told++;
        var f = sheets;
        int p = read, turn = Mathf.RoundToInt(transform.eulerAngles.y / 90) & 3;
        Vector3 at = transform.position;
        bool under = f[p] > .5f;
        int nx = (int)f[p + 1], nz = (int)f[p + 2];
        float x0 = f[p + 3], z0 = f[p + 4];
        p += 5;
        read = p + nx * nz;
        // the corners, turned with the place
        Quaternion q = Quaternion.Euler(0, turn * 90, 0);
        Vector3 a = q * new Vector3(x0, 0, z0), c = q * new Vector3(x0 + (nx - 1) * step, 0, z0 + (nz - 1) * step);
        Vector3 lo = Vector3.Min(a, c), hi = Vector3.Max(a, c);
        int wx = turn % 2 == 0 ? nx : nz, wz = turn % 2 == 0 ? nz : nx;
        var h = new float[wx * wz];
        // which spot of the sheet each place is: the first one, and how it moves along each way
        for (int j = 0; j < wx; j++)
            for (int i = 0; i < wz; i++)
            {
                int u, v;
                if (turn == 0) { u = nx - 1 - j; v = i; }
                else if (turn == 1) { u = nx - 1 - i; v = nz - 1 - j; }
                else if (turn == 2) { u = j; v = nz - 1 - i; }
                else { u = i; v = j; }
                h[j * wz + i] = f[p + v * nx + u] + at.y;
            }
        m.Field(id, under, at.x + hi.x, at.z + lo.z, step, wz, wx, h);
        return true;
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
