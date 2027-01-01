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
            World.Main.Tend(at, Vector3.ClampMagnitude(new Vector3(going.x, 0, going.z) * .8f, 14.7f), true, new Vector3(going.x, 0, going.z));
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

        // up the motorway at the fastest it goes, with no more pictures a second than the phone makes in there: what one can see of it is always there
        {
            const float Flat = 89, Rate = 45;
            float from = Motorway.Cross(1).at.y - 500, north = -(Motorway.Lanes + Motorway.Lane * 1.5f);
            Vector3 Up(float z) { Vector2 p = Motorway.At(z, north); return new Vector3(p.x, Land.Bare(p.x, p.y) + Roads.Over, p.y); }
            World.Main.Fill(Up(from), him.moves);
            World.Main.tarmac.Lay(Up(from), true);
            took.Clear();
            int hole = 0, looked = 0, deep = 0, swept = GC.CollectionCount(0); float least = 999;
            for (int f = 0; f < 15 * Rate; f++)
            {
                // (it gets there in some twenty seconds: here in three)
                float s = f / Rate, v = Mathf.Min(Flat, s * 30), z = from + (s < Flat / 30 ? s * s * 15 : Flat * Flat / 60 + (s - Flat / 30) * Flat);
                Vector3 at = Up(z), going = (Up(z + 1) - at).normalized * v;
                going.y = 0;
                var whole = System.Diagnostics.Stopwatch.StartNew();
                World.Main.Tend(at, Vector3.ClampMagnitude(going * .8f, 14.7f), true, v > 8 ? Vector3.ClampMagnitude(going, 80) : Vector3.zero);
                took.Add(whole.Elapsed.TotalMilliseconds);
                if (!World.Main.Firm(at)) deep++;
                if (f % 5 == 0)
                {
                    Physics.SyncTransforms();
                    for (float ahead = 0; ahead <= 140; ahead += 20)
                    {
                        Vector3 p = Up(z + ahead);
                        looked++;
                        if (Physics.RaycastAll(p + Vector3.up * 2, Vector3.down, 3).Any(h => Tarmac.Is(h.collider) && Mathf.Abs(h.point.y - p.y) < .08f)) continue;
                        least = Mathf.Min(least, ahead);
                        if (ahead <= 100) hole++;
                    }
                }
                while (whole.Elapsed.TotalMilliseconds < 1000 / Rate) System.Threading.Thread.Sleep(1);
            }
            Debug.Log($"AXE speed: rubbish is swept {GC.CollectionCount(0) - swept} times on the way");
            took.Sort();
            Debug.Log($"AXE speed: up the motorway at {Flat / 1.3f * 2.237f:0} mph on its clock with {Rate} pictures a second: the world takes {took.Average():0.0} ms of one, {took[(int)(took.Count * .99f)]:0.0} at the 99th, {took[took.Count - 1]:0.0} at most; within 100 m the road is missing {hole} of {looked} times, the ground under him {deep}; nearest gap {(least > 900 ? "none" : least + " m ahead")}");
            Need(hole == 0 && deep == 0, $"at full speed the motorway is missing {hole} of {looked} times, the ground {deep} times");
        }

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
                    kinds[n] = (t.lit + greens.each[k], t.cast + (k / greens.kinds.Length % 2 == 0 && greens.kinds[k % greens.kinds.Length].shadow ? greens.each[k] : 0));
                }
            }
        }
        Debug.Log($"AXE speed: thousands of triangles in a picture, and those that throw a shadow: {string.Join(", ", kinds.OrderByDescending(k => k.Value.lit).Select(k => $"{k.Key} {k.Value.lit / views / 1000f:0.0}/{k.Value.cast / views / 1000f:0.0}"))}; all {kinds.Values.Sum(k => k.lit) / views / 1000} / {kinds.Values.Sum(k => k.cast) / views / 1000}");
        // the forest as it is drawn beside itself with everything at its finest: to look at, and how much they differ
        int shot = 0;
        foreach (var p in new[] { home, On(80) + Vector3.right * 12, On(120) + Vector3.right * 14, On(200) + Vector3.left * 20 })
        {
            World.Main.Fill(p, him.moves);
            eye.fieldOfView = 52;
            eye.transform.position = new Vector3(p.x, Land.H(p.x, p.z) + 1.7f, p.z);
            eye.transform.rotation = Quaternion.Euler(9, 40 + shot * 90, 0);
            Color32[] Take(string file, float moved)
            {
                eye.transform.Rotate(0, moved * 52f / 1080, 0, Space.World);
                var t = Photo(1920, 1080);
                eye.transform.Rotate(0, -moved * 52f / 1080, 0, Space.World);
                if (file != null) System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, file + ".jpg"), t.EncodeToJPG(95));
                var c = t.GetPixels32(); UnityEngine.Object.DestroyImmediate(t); return c;
            }
            float Off(Color32[] a, Color32[] b) { double s = 0; for (int i = 0; i < a.Length; i++) { int d = a[i].g - b[i].g, e = a[i].r - b[i].r; s += d * d + e * e; } return Mathf.Sqrt((float)(s / a.Length)); }
            Greens.Whole = true;
            var real = Take($"91-forest-{shot}-whole", 0); var still = Take(null, .5f); int full = greens.Tris;
            Greens.Whole = false;
            var light = Take($"91-forest-{shot}-light", 0);
            Debug.Log($"AXE speed: forest {shot}: {full / 1000}k triangles at its finest, {greens.Tris / 1000}k as it is drawn; they differ by {Off(real, light):0.0}, half a point moved by {Off(real, still):0.0}");
            // and as the phone draws it, 720 lines high, where the lighter ones are used from nearer
            Color32[] Small(string file, float moved)
            {
                eye.transform.Rotate(0, moved * 52f / 720, 0, Space.World);
                var t = Photo(1600, 720);
                eye.transform.Rotate(0, -moved * 52f / 720, 0, Space.World);
                if (file != null) System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, file + ".jpg"), t.EncodeToJPG(95));
                var c = t.GetPixels32(); UnityEngine.Object.DestroyImmediate(t); return c;
            }
            Greens.Lines = .6f;
            Greens.Whole = true; var all_ = Small($"91-phone-{shot}-whole", 0); var half = Small(null, .5f); int most = greens.Tris, mostShade = greens.Shade;
            Greens.Whole = false; var few = Small($"91-phone-{shot}-light", 0);
            Debug.Log($"AXE speed: on the phone, forest {shot}: {most / 1000}k triangles and {mostShade / 1000}k for shadows at its finest, {greens.Tris / 1000}k and {greens.Shade / 1000}k as it is drawn; they differ by {Off(all_, few):0.0}, half a point moved by {Off(all_, half):0.0}");
            Need(Off(all_, few) < Off(all_, half) * .4f, $"the forest {shot} on the phone can be told from the whole one: {Off(all_, few):0.0} against {Off(all_, half):0.0}");
            Greens.Lines = 1;
            shot++;
        }
        // and everything else: what stands in the picture as a thing of its own
        var things = new Dictionary<string, (long lit, long cast, int pieces)>();
        foreach (var p in new[] { home, On(80), On(120) + Vector3.right * 14, On(200) + Vector3.left * 20 })
        {
            World.Main.Fill(p, him.moves);
            eye.transform.position = new Vector3(p.x, Land.H(p.x, p.z) + 1.9f, p.z);
            for (int a = 0; a < 360; a += 90) { eye.transform.rotation = Quaternion.Euler(6, a, 0); Census(things); }
        }
        Debug.Log($"AXE speed: the rest, thousands of triangles in a picture, those within reach of a shadow, pieces with their materials: {string.Join(", ", things.OrderByDescending(k => k.Value.lit).Take(24).Select(k => $"{k.Key} {k.Value.lit / 16000f:0.0}/{k.Value.cast / 16000f:0.0}/{k.Value.pieces / 16}"))}; all {things.Values.Sum(k => k.lit) / 16000} / {things.Values.Sum(k => k.cast) / 16000} / {things.Values.Sum(k => k.pieces) / 16}");

        int relief = 0;
        foreach (var p in new[] { home, On(80), On(120) + Vector3.right * 14, On(200) + Vector3.left * 20 })
        {
            World.Main.Fill(p, him.moves);
            eye.transform.position = new Vector3(p.x, Land.H(p.x, p.z) + 1.9f, p.z);
            for (int a = 0; a < 360; a += 90)
            {
                eye.transform.rotation = Quaternion.Euler(6, a, 0);
                using (var b = new UnityEngine.Rendering.CommandBuffer()) World.Main.Relief(b, eye.GetComponent<Rush>().mat, eye);
                relief += World.Main.Tris / 16;
            }
        }
        Debug.Log($"AXE speed: riding, the blur draws {relief / 1000}k triangles of the forest");
        World.Main.Fill(home, him.moves);

        // the car at its four finenesses, as large as on the phone
        if (!Ready()) return;
        var g = car_.GetComponent<LODGroup>();
        Debug.Log($"AXE speed: the car is {(car_.gameObject.activeInHierarchy ? "there" : "put away")}, {car_.shell.Count(r => r.enabled)} of {car_.shell.Length} pieces on, {g.GetLODs().Length} finenesses, drawn on layer {car_.shell[0].gameObject.layer}, seen by {eye.cullingMask:x}");
        car_.gameObject.SetActive(true);
        // how much each fineness differs from the finest where the car is, beside how much the finest differs from itself moved by half a point
        const int w = 1600, h = 720;
        foreach (var (name, x, y, z, fov) in new[] { ("drive", 0f, 1.9f, -6.2f, 52f), ("near", 1.5f, 1.4f, -3.6f, 52f), ("side", 4.2f, 1.1f, 1.2f, 52f), ("far", 3f, 1.8f, -11f, 52f) })
        {
            Color32[] Take(string file, float moved)
            {
                eye.fieldOfView = fov;
                eye.transform.position = By(x, y, z); eye.transform.LookAt(By(0, .1f, 0));
                eye.transform.Rotate(0, moved * fov / h, 0);
                var t = Photo(w, h);
                if (file != null) System.IO.File.WriteAllBytes(System.IO.Path.Combine(shots, file + ".jpg"), t.EncodeToJPG(93));
                var c = t.GetPixels32(); UnityEngine.Object.DestroyImmediate(t); return c;
            }
            foreach (var r in car_.shell) r.enabled = false;
            var none = Take(null, 0);
            foreach (var r in car_.shell) r.enabled = true;
            g.ForceLOD(0);
            var real = Take($"90-car-{name}-0", 0); var moved_ = Take(null, .5f);
            float Off(Color32[] a, Color32[] b)
            {
                double s = 0; int n = 0;
                for (int i = 0; i < a.Length; i++) if (Mathf.Abs(real[i].g - none[i].g) + Mathf.Abs(real[i].r - none[i].r) > 12) { n++; int d = a[i].g - b[i].g, e = a[i].r - b[i].r; s += d * d + e * e; }
                return Mathf.Sqrt((float)(s / Mathf.Max(1, n)));
            }
            string says = "";
            for (int l = 1; l < 3; l++) { g.ForceLOD(l); says += $", number {l} by {Off(real, Take($"90-car-{name}-{l}", 0)):0.0}"; }
            Debug.Log($"AXE speed: the car seen {name}: half a point moved it differs by {Off(real, moved_):0.0}{says}");
        }
        g.ForceLOD(-1);
        Rush.Goes(him, car_);
        int tris = 0;
        foreach (var r in Rush.Along) if (r.transform.IsChildOf(car_.transform)) { var m = r.GetComponent<MeshFilter>().sharedMesh; for (int i = 0; i < m.subMeshCount; i++) tris += (int)m.GetIndexCount(i) / 3; }
        Debug.Log($"AXE speed: the blur draws {tris} triangles of the car");
        Need(tris > 10000 && tris < 40000, $"the blur draws {tris} triangles of the car");
        Rush.Along.Clear();
    }

    static void Census(Dictionary<string, (long lit, long cast, int pieces)> into)
    {
        var view = GeometryUtility.CalculateFrustumPlanes(eye);
        // those of a thing with several finenesses that are not the one drawn from here
        var off = new HashSet<Renderer>();
        foreach (var g in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
        {
            float far = Vector3.Distance(g.transform.TransformPoint(g.localReferencePoint), eye.transform.position);
            Vector3 s = g.transform.lossyScale;
            float high = g.size * Mathf.Max(s.x, Mathf.Max(s.y, s.z)) * QualitySettings.lodBias / (2 * far * Mathf.Tan(eye.fieldOfView / 2 * Mathf.Deg2Rad));
            var l = g.GetLODs();
            int use = Array.FindIndex(l, x => high >= x.screenRelativeTransitionHeight);
            foreach (var x in l) foreach (var r in x.renderers) if (r) off.Add(r);
            if (use >= 0) foreach (var r in l[use].renderers) if (r) off.Remove(r);
        }
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || off.Contains(r) || r is ParticleSystemRenderer) continue;
            var m = r is SkinnedMeshRenderer k ? k.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
            if (!m) continue;
            long n = 0;
            for (int i = 0; i < m.subMeshCount; i++) n += (long)m.GetIndexCount(i) / 3;
            bool seen = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly && GeometryUtility.TestPlanesAABB(view, r.bounds);
            bool casts = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && r.bounds.SqrDistance(eye.transform.position) < 34 * 34;
            if (!seen && !casts) continue;
            var top = r.transform;
            while (top.parent && top.parent.name != "World" && top.parent.name != "Squares") top = top.parent;
            string name = top.name == "Ground" || top.name.StartsWith("Tree") || top.name.StartsWith("tree") ? top.name.Replace("(Clone)", "") : top.name.Replace("(Clone)", "") + "/" + r.name;
            into.TryGetValue(name, out var had);
            into[name] = (had.lit + (seen ? n : 0), had.cast + (casts ? n : 0), had.pieces + (seen ? r.sharedMaterials.Length : 0));
        }
    }
}
