using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// "look speed" in ci/stage: that the world comes up in time while it is worked out beside the game, that no picture waits for it, and what
// the plants and the car cost the graphics chip.
public static partial class Build
{
    static void Swift()
    {
        Vector3 home = him.moves.At;
        // asking how high the ground is makes no rubbish
        float sum = 0;
        for (int i = 0; i < 2000; i++) sum += Land.H(i * .37f, i * .61f);
        long had = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
        for (int i = 0; i < 20000; i++) sum += Land.H(i * .037f, i * .061f);
        long more = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - had;
        Debug.Log($"AXE speed: 20000 times asked how high the ground is made {more / 1024} KB of rubbish ({sum:0})");
        Need(more < 200 * 1024, $"asking for the ground's height makes {more / 1024} KB of rubbish");

        // along the road past two roundabouts as fast as the car goes, the world made as it is on the phone
        const float Fast = 30;
        Vector3 On(float z) { float x = Roads.X(0, z); return new Vector3(x, Land.Bare(x, z) + Roads.Over, z); }
        World.Main.Fill(On(60), him.moves);
        var took = new List<double>();
        int soft = 0, bare = 0, asked = 0;
        var clock = new System.Diagnostics.Stopwatch();
        for (int f = 0; f < 13 * 60; f++)
        {
            float z = 60 + f * Fast / 60;
            Vector3 at = On(z), going = (On(z + 1) - at).normalized * Fast;
            clock.Restart();
            World.Main.Tend(at, Vector3.ClampMagnitude(new Vector3(going.x, 0, going.z) * .8f, 14.7f), f % 3 == 0);
            took.Add(clock.Elapsed.TotalMilliseconds);
            if (!World.Main.Firm(at)) soft++;
            if (f % 10 == 0)
            {
                Physics.SyncTransforms();
                foreach (float ahead in new[] { 0f, 50f })
                {
                    Vector3 p = On(z + ahead);
                    if (Roads.Round(p.x, p.z, out _) < Roads.Ring) continue;
                    asked++;
                    if (!Physics.RaycastAll(p + Vector3.up * 2, Vector3.down, 3).Any(h => Tarmac.Is(h.collider) && Mathf.Abs(h.point.y - p.y) < .05f)) bare++;
                }
            }
            while (clock.Elapsed.TotalMilliseconds < 16) System.Threading.Thread.Sleep(1);
        }
        took.Sort();
        Debug.Log($"AXE speed: {13 * Fast:0} m of road at {Fast * 3.6f:0} km/h: the world takes {took.Average():0.0} ms of a picture, {took[(int)(took.Count * .99f)]:0.0} at the 99th, {took[took.Count - 1]:0.0} at most; the ground missing {soft} times, the road {bare} of {asked} times");
        Need(soft == 0 && bare == 0, $"driving on, the ground under him is missing {soft} times and the road {bare} of {asked} times");

        // what the plants cost, seen along the road and in the forest
        var greens = World.Main.greens;
        var kinds = new Dictionary<string, (int lit, int cast)>();
        eye.fieldOfView = 60;
        int views = 0;
        foreach (var p in new[] { home, On(80), On(120) + Vector3.right * 14, On(200) + Vector3.left * 20 })
        {
            World.Main.Fill(p, him.moves);
            for (int a = 0; a < 360; a += 90)
            {
                eye.transform.position = new Vector3(p.x, Land.H(p.x, p.z) + 1.9f, p.z);
                eye.transform.rotation = Quaternion.Euler(6, a, 0);
                UnityEngine.Object.DestroyImmediate(Photo(320, 144));
                views++;
                for (int k = 0; k < greens.each.Length; k++)
                {
                    string n = greens.kinds[k % greens.kinds.Length].name;
                    kinds.TryGetValue(n, out var t);
                    kinds[n] = (t.lit + greens.each[k], t.cast + (k < greens.kinds.Length && greens.kinds[k].shadow ? greens.each[k] : 0));
                }
            }
        }
        Debug.Log($"AXE speed: thousands of triangles in a picture, and those that throw a shadow: {string.Join(", ", kinds.OrderByDescending(k => k.Value.lit).Select(k => $"{k.Key} {k.Value.lit / views / 1000f:0.0}/{k.Value.cast / views / 1000f:0.0}"))}; all {kinds.Values.Sum(k => k.lit) / views / 1000} / {kinds.Values.Sum(k => k.cast) / views / 1000}");
        World.Main.Fill(home, him.moves);

        // the car at its four finenesses, as large as on the phone
        if (!Ready()) return;
        var g = car_.GetComponent<LODGroup>();
        for (int l = 0; l < 3; l++)
        {
            g.ForceLOD(l);
            CarShot("90-car-drive-" + l, 0, 1.9f, -6.2f, 0, .5f, 2, 52, 1600, 720);
            CarShot("90-car-side-" + l, 4.2f, 1.1f, 1.2f, 0, .1f, 0, 52, 1600, 720);
        }
        g.ForceLOD(-1);
        Rush.Goes(him, car_);
        int tris = Rush.Along.Sum(r => r.GetComponent<MeshFilter>() ? (int)Enumerable.Range(0, r.GetComponent<MeshFilter>().sharedMesh.subMeshCount).Sum(i => (long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(i)) / 3 : 0);
        Debug.Log($"AXE speed: the blur draws {tris} triangles of the car");
        Need(tris > 10000 && tris < 60000, $"the blur draws {tris} triangles of the car");
        Rush.Along.Clear();
    }
}
