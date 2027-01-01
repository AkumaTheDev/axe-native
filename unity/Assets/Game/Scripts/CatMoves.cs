using System.IO;
using UnityEngine;

// The tiger's moves as blender/tiger.py wrote them (Resources/tiger/moves.bytes), and the mixing of them into one pose.
public class CatMoves
{
    public class Clip
    {
        public string name;
        // how long one round takes, how fast the ground goes by under it, how many keys
        public float length, speed;
        public int keys;
        public int[] bones;
        public Quaternion[] turn;
        public Vector3[] at;
        // for each key and paw: does it carry weight
        public byte[] down;
    }
    [System.Serializable] public class Spot { public float[] share; public Vector3[] at, face; public int[] bone; public float[] weight; }
    public readonly System.Collections.Generic.Dictionary<string, Clip> clips = new System.Collections.Generic.Dictionary<string, Clip>();
    public readonly System.Collections.Generic.Dictionary<string, Spot> spots = new System.Collections.Generic.Dictionary<string, Spot>();
    readonly Vector4[] turns;
    readonly Vector3[] places;
    readonly float[] sum;
    public readonly float[] Down = new float[4];

    static string Name(BinaryReader r) => System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
    static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    public CatMoves(byte[] file, int bones)
    {
        turns = new Vector4[bones]; places = new Vector3[bones]; sum = new float[bones];
        using var r = new BinaryReader(new MemoryStream(file));
        int n = r.ReadInt32();
        for (int i = 0; i < n; i++)
        {
            var c = new Clip { name = Name(r), length = r.ReadSingle(), speed = r.ReadSingle(), keys = r.ReadInt32() };
            c.bones = new int[r.ReadInt32()];
            for (int k = 0; k < c.bones.Length; k++) c.bones[k] = r.ReadInt32();
            int all = c.keys * c.bones.Length;
            c.turn = new Quaternion[all]; c.at = new Vector3[all];
            const float S = 1 / 32767f;
            for (int k = 0; k < all; k++) c.turn[k] = new Quaternion(r.ReadInt16() * S, r.ReadInt16() * S, r.ReadInt16() * S, r.ReadInt16() * S);
            for (int k = 0; k < all; k++) c.at[k] = V3(r);
            c.down = r.ReadBytes(c.keys * 4);
            clips[c.name] = c;
        }
        n = r.ReadInt32();
        for (int i = 0; i < n; i++)
        {
            string name = Name(r);
            int m = r.ReadInt32();
            var s = new Spot { share = new float[m], at = new Vector3[m], face = new Vector3[m], bone = new int[m * 4], weight = new float[m * 4] };
            for (int k = 0; k < m; k++)
            {
                s.share[k] = r.ReadSingle(); s.at[k] = V3(r); s.face[k] = V3(r);
                for (int j = 0; j < 4; j++) s.bone[k * 4 + j] = r.ReadInt32();
                for (int j = 0; j < 4; j++) s.weight[k * 4 + j] = r.ReadSingle();
            }
            spots[name] = s;
        }
    }

    public void Clear()
    {
        System.Array.Clear(turns, 0, turns.Length); System.Array.Clear(places, 0, places.Length); System.Array.Clear(sum, 0, sum.Length); System.Array.Clear(Down, 0, 4);
    }

    // part: how far through (0 to 1); a round one runs on from its end into its beginning. Bones no other move has (the face) keep the idle's in full
    public void Add(Clip c, float part, float w, bool round)
    {
        if (w <= 0) return;
        float k = round ? Mathf.Repeat(part, 1) * c.keys : Mathf.Clamp01(part) * (c.keys - 1);
        int a = Mathf.Min((int)k, c.keys - 1), b = round ? (a + 1) % c.keys : Mathf.Min(a + 1, c.keys - 1), n = c.bones.Length;
        float f = k - a;
        for (int i = 0; i < n; i++)
        {
            int o = c.bones[i];
            Quaternion p = c.turn[a * n + i], q = c.turn[b * n + i];
            float d = p.x * q.x + p.y * q.y + p.z * q.z + p.w * q.w, g = d < 0 ? -f : f;
            var v = new Vector4(p.x + (q.x * (d < 0 ? -1 : 1) - p.x) * f, p.y + (q.y * (d < 0 ? -1 : 1) - p.y) * f, p.z + (q.z * (d < 0 ? -1 : 1) - p.z) * f, p.w + (q.w * (d < 0 ? -1 : 1) - p.w) * f);
            turns[o] += v * (Vector4.Dot(turns[o], v) < 0 ? -w : w);
            places[o] += Vector3.LerpUnclamped(c.at[a * n + i], c.at[b * n + i], f) * w;
            sum[o] += w;
        }
        for (int i = 0; i < 4; i++) Down[i] += Mathf.Lerp(c.down[a * 4 + i], c.down[b * 4 + i], f) / 255 * w;
    }

    public void Write(Transform[] bones)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            if (sum[i] <= 0) continue;
            Vector4 v = turns[i].normalized;
            bones[i].localRotation = new Quaternion(v.x, v.y, v.z, v.w);
            bones[i].localPosition = places[i] / sum[i];
        }
    }
}
