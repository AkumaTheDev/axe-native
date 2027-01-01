using System;
using UnityEngine;

// Numbers packed small, written and read in the same order. What is broken or cut short reads as nothing and says so.
public class Wire
{
    public byte[] b;
    public int n, end;
    public bool Broken { get; private set; }
    public Wire(int size) { b = new byte[size]; }
    public void Clear() { n = 0; Broken = false; }
    public void Read(byte[] from, int at, int length) { b = from; n = at; end = at + length; Broken = at + length > from.Length; }

    public void Byte(int v) { b[n++] = (byte)v; }
    public void Short(int v) { b[n++] = (byte)v; b[n++] = (byte)(v >> 8); }
    public void Int(int v) { Short(v); Short(v >> 16); }
    // a place in the world, to a millimetre
    public const float Fine = 1024;
    public void Place(Vector3 p) { Int(Mathf.RoundToInt(p.x * Fine)); Int(Mathf.RoundToInt(p.y * Fine)); Int(Mathf.RoundToInt(p.z * Fine)); }
    // something within 31 m, to a millimetre
    public void Near(Vector3 p) { for (int i = 0; i < 3; i++) Short(Mathf.Clamp(Mathf.RoundToInt(p[i] * Fine), -32767, 32767)); }
    // a number between -most and most
    public void Part(float v, float most) => Short(Mathf.RoundToInt(Mathf.Clamp(v / most, -1, 1) * 32767));
    // a share from 0 to 1
    public void Share(float v) => Byte(Mathf.RoundToInt(Mathf.Clamp01(v) * 255));
    // a turn: the three smaller of its four numbers and which the largest is, 15 bits each: a hundredth of a degree
    public void Turn(Quaternion q)
    {
        int big = 0;
        for (int i = 1; i < 4; i++) if (Mathf.Abs(q[i]) > Mathf.Abs(q[big])) big = i;
        float s = q[big] < 0 ? -1 : 1;
        ulong all = (ulong)big;
        for (int i = 0, k = 2; i < 4; i++)
        {
            if (i == big) continue;
            all |= (ulong)Mathf.RoundToInt((Mathf.Clamp(q[i] * s * 1.41421356f, -1, 1) * .5f + .5f) * 32767) << k;
            k += 15;
        }
        for (int i = 0; i < 6; i++) Byte((int)(all >> i * 8) & 255);
    }

    bool Has(int k) { if (n + k <= end) return true; Broken = true; n = end; return false; }
    public int Byte() => Has(1) ? b[n++] : 0;
    public int UShort() { if (!Has(2)) return 0; n += 2; return b[n - 2] | b[n - 1] << 8; }
    public int Short() => (short)UShort();
    public int Int() { if (!Has(4)) return 0; n += 4; return b[n - 4] | b[n - 3] << 8 | b[n - 2] << 16 | b[n - 1] << 24; }
    public Vector3 Place() => new Vector3(Int() / Fine, Int() / Fine, Int() / Fine);
    public Vector3 Near() => new Vector3(Short() / Fine, Short() / Fine, Short() / Fine);
    public float Part(float most) => Short() / 32767f * most;
    public float Share() => Byte() / 255f;
    public Quaternion Turn()
    {
        if (!Has(6)) return Quaternion.identity;
        ulong all = 0;
        for (int i = 0; i < 6; i++) all |= (ulong)b[n++] << i * 8;
        int big = (int)(all & 3);
        var q = new Quaternion();
        float left = 1;
        for (int i = 0, k = 2; i < 4; i++)
        {
            if (i == big) continue;
            float v = ((all >> k & 32767) / 32767f * 2 - 1) / 1.41421356f;
            q[i] = v; left -= v * v; k += 15;
        }
        q[big] = Mathf.Sqrt(Mathf.Max(0, left));
        return q.normalized;
    }
}
