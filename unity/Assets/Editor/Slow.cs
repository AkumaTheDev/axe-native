using System;
using UnityEngine;

// "look time" in ci/stage: what a check picture costs on the cloud machine, which has no graphics card, and which part of it is dear.
public static partial class Build
{
    static int smooth = Lens.Best;
    static void Slow()
    {
        double Took(Action a) { var c = System.Diagnostics.Stopwatch.StartNew(); a(); return c.Elapsed.TotalMilliseconds; }
        void Try(string where, string what, int w = 1280, int h = 592)
        {
            Texture2D pic = null;
            double all = 0;
            for (int i = 0; i < 4; i++) { double one = Took(() => pic = Photo(w, h)); if (i > 0) all += one / 3; }
            Debug.Log($"AXE slow {where} {what}: {all:0} ms, and {Took(() => pic.EncodeToJPG(90)):0} ms to write it");
            UnityEngine.Object.DestroyImmediate(pic);
        }
        void Every(string where)
        {
            Try(where, "as it is");
            smooth = 1; Try(where, "edges not smoothed"); smooth = 4; Try(where, "edges smoothed twice as well"); smooth = Lens.Best;
            Try(where, "half as wide and high", 640, 296);
            QualitySettings.shadows = ShadowQuality.Disable; Try(where, "no shadows"); QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.Medium; Try(where, "coarse shadows"); QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.lodBias = .5f; Try(where, "coarse trees"); QualitySettings.lodBias = 1.6f;
        }
        var cores = SystemInfo.processorCount;
        Debug.Log($"AXE slow: {cores} cores, {SystemInfo.graphicsDeviceName}, {SystemInfo.systemMemorySize} MB");
        eye.fieldOfView = 52;
        eye.transform.position = him.transform.position + new Vector3(0, 1.6f, -3.4f);
        eye.transform.LookAt(him.transform.position + Vector3.up);
        Every("forest");
        var shop = Find(Land.Place.Shop, Vector2.zero);
        Vector3 door = new Vector3(Land.Door.x, shop.height + .1f, Land.Door.y);
        Stand(door + new Vector3(.2f, 0, 3), 0);
        eye.transform.position = door + new Vector3(5.2f, 2.2f, 1.6f);
        eye.transform.LookAt(door + new Vector3(-4, 1, 9));
        Every("shop");
        Debug.Log($"AXE slow a second of walking: {Took(() => Play(60, .56f)):0} ms");
    }
}
