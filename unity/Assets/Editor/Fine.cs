using System.IO;
using UnityEngine;

// The world's own picture (Lens.cs), laid on a phone's screen: next to one with every point worked out, and when it goes coarser and finer.
public static partial class Build
{
    static void Finer()
    {
        eye.fieldOfView = 52;
        eye.transform.position = him.transform.position + him.transform.rotation * new Vector3(0, 1.6f, -3.4f);
        eye.transform.LookAt(him.transform.position + Vector3.up * 1.05f);
        const int W = 2672, H = 1200;
        var mat = new Material(Load<Shader>("Shaders/Sharp.shader"));
        Color32[] best = null;
        foreach (float f in Lens.Steps)
        {
            var small = Photo(Mathf.RoundToInt(W * f / 8) * 8, Mathf.RoundToInt(H * f / 8) * 8);
            small.Apply();
            small.filterMode = FilterMode.Bilinear; small.wrapMode = TextureWrapMode.Clamp;
            var rt = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32);
            var pic = new Texture2D(W, H, TextureFormat.RGB24, false);
            if (f == 1) pic = small;
            else
            {
                RenderTexture.active = rt;
                Lens.Lay(mat, small);
                pic.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                RenderTexture.active = null;
            }
            var c = pic.GetPixels32();
            best ??= c;
            double off = 0;
            for (int i = 0; i < c.Length; i += 7) off += Mathf.Abs(c[i].g - best[i].g);
            off /= c.Length / 7;
            Debug.Log($"AXE fine {f:0.00}: {off:0.0} of 255 off the finest");
            Need(off < 14, "a coarser picture is not the same picture");
            File.WriteAllBytes(Path.Combine(shots, $"35-fine-{f * 100:0}.jpg"), pic.EncodeToJPG(93));
        }
        Need(Lens.Next(2, 20, -1, false) == 3 && Lens.Next(5, 20, -1, false) == 5, "a slow phone does not get a coarser picture");
        Need(Lens.Next(2, 6, -1, false) == 1 && Lens.Next(0, 4, -1, false) == 0 && Lens.Next(2, 13, -1, false) == 2, "a fast phone does not get a finer picture, or too soon");
        Need(Lens.Next(3, 6, 2, true) == 3 && Lens.Next(2, 0, -1, false) == 2, "the picture goes to and fro");
    }
}
