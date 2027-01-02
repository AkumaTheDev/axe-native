using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The built places: the owner's dispensary, the old fort, the lookout. Each is made solid, and its floors, tops and ceilings are
// measured for 00's movement (Site.cs hands them over).
public static partial class Build
{

    static Bounds Whole(GameObject o)
    {
        var p = o.GetComponentsInChildren<MeshFilter>().SelectMany(f => { var to = f.transform.localToWorldMatrix; return f.sharedMesh.vertices.Select(v => to.MultiplyPoint3x4(v)); });
        Vector3 lo = Vector3.one * 1e6f, hi = -lo;
        foreach (var v in p) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
        return new Bounds((lo + hi) / 2, hi - lo);
    }

    // Every surface over each spot of a grid, sorted into sheets in which neighbours always belong together: a floor and the top of
    // the counter on it never touch. File: how many; then ceiling or not, count across x and z, the corner, the heights.
    static TextAsset Layers(string name, Collider[] solid, float low, float Fine = .1f)
    {
        Physics.SyncTransforms();
        var b = solid[0].bounds;
        foreach (var c in solid) b.Encapsulate(c.bounds);
        int nx = Mathf.CeilToInt(b.size.x / Fine) + 3, nz = Mathf.CeilToInt(b.size.z / Fine) + 3;
        float x0 = b.min.x - Fine, z0 = b.min.z - Fine;
        var up = new List<float>[nx * nz]; var down = new List<float>[nx * nz];
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                List<float> Through(bool rise)
                {
                    var l = new List<float>();
                    foreach (var c in solid)
                    {
                        float y = rise ? low : b.max.y + 1;
                        for (int guard = 0; guard < 40; guard++)
                        {
                            // a hair off the grid, so no ray runs along a seam
                            if (!c.Raycast(new Ray(new Vector3(x0 + i * Fine + .0013f, y, z0 + j * Fine + .0017f), rise ? Vector3.up : Vector3.down), out var h, 60)) break;
                            if (h.point.y > low - .001f && Mathf.Abs(h.normal.y) > .2f) l.Add(h.point.y);
                            y = h.point.y + (rise ? .004f : -.004f);
                        }
                    }
                    l.Sort();
                    return l;
                }
                up[j * nx + i] = Through(false);
                down[j * nx + i] = Through(true);
            }
        // tops something lies on are no floor, nor are ceilings with no room beneath
        for (int q = 0; q < up.Length; q++)
        {
            var u = up[q];
            var d = down[q];
            var floors = u.Where((y, k) => !(k + 1 < u.Count && u[k + 1] - y < .45f) && !d.Any(c => c > y + .02f && c - y < .45f)).ToList();
            var ceils = d.Where(c => { float f = u.Where(y => y < c - .02f).DefaultIfEmpty(low).Max(); return c - f > .8f; }).ToList();
            up[q] = floors; down[q] = ceils;
        }
        // a floor goes on a little way into the wall beside it, or his feet would find a gap there
        for (int pass = 0; pass < 2; pass++)
        {
            var more = new List<(int, float)>();
            var got = new Dictionary<int, List<float>>();
            for (int j = 1; j < nz - 1; j++)
                for (int i = 1; i < nx - 1; i++)
                {
                    int q = j * nx + i;
                    if (up[q].Count == 0) continue;
                    float top = up[q].Max();
                    foreach (int s in new[] { q - 1, q + 1, q - nx, q + nx })
                        foreach (float y in up[s])
                            if (top > y + .45f && !up[q].Any(o => Mathf.Abs(o - y) < .3f) && !(got.TryGetValue(q, out var g) && g.Any(o => Mathf.Abs(o - y) < .3f))) { more.Add((q, y)); if (g == null) got[q] = g = new List<float>(); g.Add(y); }
                }
            foreach (var m in more) up[m.Item1].Add(m.Item2);
        }
        var file = new List<float> { 0 };
        int sheets = 0, pieces = 0;
        void Sort(List<float>[] at, bool under)
        {
            // which connected piece each surface belongs to
            var piece = at.Select(l => l.Select(_ => -1).ToArray()).ToArray();
            var made = new List<List<(int q, int k)>>();
            // one piece never lies twice over the same spot
            var last = Enumerable.Repeat(-1, at.Length).ToArray();
            for (int q0 = 0; q0 < at.Length; q0++)
                for (int k0 = 0; k0 < at[q0].Count; k0++)
                {
                    if (piece[q0][k0] >= 0) continue;
                    var one = new List<(int q, int k)> { (q0, k0) };
                    int id = made.Count;
                    piece[q0][k0] = last[q0] = id;
                    for (int n = 0; n < one.Count; n++)
                    {
                        var (q, k) = one[n];
                        int x = q % nx, z = q / nx;
                        void To(int s)
                        {
                            if (last[s] == id) return;
                            for (int m = 0; m < at[s].Count; m++)
                                if (piece[s][m] < 0 && Mathf.Abs(at[s][m] - at[q][k]) < .26f) { piece[s][m] = last[s] = id; one.Add((s, m)); return; }
                        }
                        if (x > 0) To(q - 1); if (x < nx - 1) To(q + 1); if (z > 0) To(q - nx); if (z < nz - 1) To(q + nx);
                    }
                    made.Add(one);
                }
            // the pieces go together on as few sheets as they fit on without touching
            var sheet = new List<(float[] h, int[] own)>();
            foreach (var (one, id) in made.Select((m, i) => (m, i)).Where(m => m.m.Count > (under ? 30 : 5)).OrderByDescending(m => m.m.Count))
            {
                pieces++;
                bool Fits(int[] own)
                {
                    foreach (var (q, _) in one)
                    {
                        int x = q % nx, z = q / nx;
                        for (int dz = -1; dz <= 1; dz++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int a = x + dx, c = z + dz;
                                if (a >= 0 && c >= 0 && a < nx && c < nz && own[c * nx + a] >= 0) return false;
                            }
                    }
                    return true;
                }
                int s = sheet.FindIndex(t => Fits(t.own));
                if (s < 0) { s = sheet.Count; sheet.Add((Enumerable.Repeat(float.NaN, nx * nz).ToArray(), Enumerable.Repeat(-1, nx * nz).ToArray())); }
                foreach (var (q, k) in one) { sheet[s].h[q] = at[q][k]; sheet[s].own[q] = id; }
            }
            foreach (var (h, own) in sheet)
            {
                int i0 = nx, i1 = 0, j0 = nz, j1 = 0;
                for (int q = 0; q < h.Length; q++) if (own[q] >= 0) { i0 = Math.Min(i0, q % nx); i1 = Math.Max(i1, q % nx); j0 = Math.Min(j0, q / nx); j1 = Math.Max(j1, q / nx); }
                if (i1 <= i0 || j1 <= j0) continue;
                file.AddRange(new[] { under ? 1f : 0, i1 - i0 + 1, j1 - j0 + 1, x0 + i0 * Fine, z0 + j0 * Fine });
                for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) file.Add(h[j * nx + i]);
                sheets++;
            }
        }
        Sort(up, false);
        int tops = sheets;
        Sort(down, true);
        file[0] = sheets;
        var bytes = new byte[file.Count * 4];
        Buffer.BlockCopy(file.ToArray(), 0, bytes, 0, bytes.Length);
        System.IO.File.WriteAllBytes(Out + name + ".bytes", bytes);
        AssetDatabase.ImportAsset(Out + name + ".bytes");
        Debug.Log($"AXE {name}: {nx} x {nz} spots, {pieces} pieces on {tops} sheets of floor and {sheets - tops} of ceiling, {bytes.Length >> 10} KB");
        return AssetDatabase.LoadAssetAtPath<TextAsset>(Out + name + ".bytes");
    }

    // a holder with the model's middle over it
    static Transform Centred(string model, float yaw, out GameObject o)
    {
        var root = new GameObject(model).transform;
        o = Make(model, root, Vector3.zero, yaw);
        var b = Whole(o);
        o.transform.position -= new Vector3(b.center.x, 0, b.center.z);
        Debug.Log($"AXE {model} {b.size}, middle was {b.center}, lowest {b.min.y:0.00}");
        return root;
    }

    // rungs .19 apart; 'sink' puts its top where it is wanted
    static void Ladder(Transform root, Vector3 foot, float yaw, float sink, float top)
    {
        var o = Make("ladder", root, foot - Vector3.up * sink, yaw);
        o.name = "Ladder";
        var s = root.GetComponent<Site>();
        float first = .2f - sink;
        while (first < .15f) first += .19f;
        s.ladderFoot = s.ladderFoot.Append(foot).ToArray();
        Vector3 way = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        s.ladderOut = s.ladderOut.Append(new Vector3(way.x, top, way.z)).ToArray();
        s.rung = s.rung.Append(.19f).ToArray();
        s.first = s.first.Append(first).ToArray();
    }

    static GameObject Lookout()
    {
        var root = Centred("lookout", 0, out var o);
        Solid(o);
        var s = root.gameObject.AddComponent<Site>();
        s.layers = Layers("lookout_layers", o.GetComponentsInChildren<Collider>(), -.3f);
        float end = Whole(o).max.z;
        Ladder(root, new Vector3(0, 0, end + .06f), 0, 1.33f, 1.92f);
        return Prefab(root.gameObject, "lookout");
    }

    static GameObject Fort()
    {
        var root = Centred("fort", 0, out var o);
        Solid(o);
        var s = root.gameObject.AddComponent<Site>();
        var solid = o.GetComponentsInChildren<Collider>();
        s.layers = Layers("fort_layers", solid, -1.2f);
        // the ladder up the inner wall: its face is felt for from the yard
        Physics.SyncTransforms();
        float z = 3, face = -99, top = 0;
        foreach (var c in solid)
            for (float y = .4f; y < 4; y += .4f) if (c.Raycast(new Ray(new Vector3(2.6f, y, z), Vector3.left), out var h, 3)) face = Mathf.Max(face, h.point.x);
        foreach (var c in solid)
        {
            if (c.Raycast(new Ray(new Vector3(face - .35f, 12, z), Vector3.down), out var t, 14)) top = Mathf.Max(top, t.point.y);
        }
        Debug.Log($"AXE fort ladder at {face:0.00}, up to {top:0.00}");
        if (face < -5 || top < 3 || top > 5.6f) throw new Exception("no wall for the fort's ladder");
        Vector3 foot = new Vector3(face + .07f, 0, z);
        float sink = 3.92f + 10 * .19f - top - .55f;
        sink = Mathf.Round(sink / .19f) * .19f;
        Ladder(root, foot, 90, sink, top - .08f);
        Make("ladder", root, foot + Vector3.up * (10 * .19f - sink), 90).name = "Ladder";
        return Prefab(root.gameObject, "fort");
    }

    // ---- the dispensary
    static Cubemap room;
    static readonly Dictionary<string, float> shine = new Dictionary<string, float> { { "shell_neon", 2.6f }, { "shell_led", 1.8f }, { "shell_cookies2", 1.1f }, { "fridge_cj_sprunk_front2", 1.1f } };

    static Material ShopMat(string key)
    {
        string t = key.Substring(5);
        bool glass = t.Contains("glass") || t == "shell_win";
        var m = new Material(Load<Shader>("Shaders/" + (glass ? "Glass" : "Shop") + ".shader"));
        m.mainTexture = Tex(key) ?? throw new Exception("no texture " + key);
        m.SetTexture("_Room", room);
        if (glass) { if (t.Contains("fridge")) m.SetColor("_Tint", new Color(.8f, .92f, .95f, .06f)); return m; }
        if (t == "out_neon") { m.shader = Load<Shader>("Shaders/Neon.shader"); return m; }
        m.SetTexture("_LightTex", Tex("shop_light") ?? throw new Exception("no light"));
        bool Is(params string[] n) => n.Any(t.Contains);
        void Polish(float gloss, float mirror) { m.SetFloat("_Gloss", gloss); m.SetFloat("_Mirror", mirror); }
        if (t == "shell_floor") { m.SetTexture("_BumpMap", Tex("shop_shell_floor_n")); m.SetTexture("_GlossTex", Tex("shop_shell_floor_s")); Polish(.92f, .05f); }
        else if (t == "out_blue") { m.SetTexture("_BumpMap", Tex("shop_out_blue_n")); Polish(.45f, .04f); }
        else if (Is("out_roof")) Polish(.05f, .01f);
        else if (Is("chrome", "aluminium", "galvanised", "metal")) Polish(.75f, .35f);
        else if (Is("plank_wood")) Polish(.35f, .03f);
        else if (Is("wall")) Polish(.12f, .02f);
        else if (Is("plate")) Polish(.55f, .04f);
        else Polish(.42f, .04f);
        if (t == "shell_cookies") m.SetFloat("_Pull", .035f);
        if (shine.TryGetValue(t, out float s)) m.SetFloat("_Shine", s);
        if ((Is("shell_cookies", "logo", "door_bud") || t == "plate3_c16") && t != "shell_cookies2") { m.SetFloat("_Cut", .4f); m.SetOverrideTag("RenderType", "TransparentCutout"); }
        return m;
    }

    const float Sill = .032f;

    // The two doors came as part of the whole: each is taken out and hung on its hinge again. 'at' takes a place in the model to the holder's.
    static void Leaves(Transform root, GameObject o, Func<float, float, float, Vector3> at)
    {
        // hinges and free ends as blender/shop.py hangs them, in the building's straight axes
        Vector3 Place(float x, float y)
        {
            const float a = 10.12f * Mathf.Deg2Rad;
            return at(-(x * Mathf.Cos(a) + y * Mathf.Sin(a)), 0, -(y * Mathf.Cos(a) - x * Mathf.Sin(a)));
        }
        Vector3[] hinge = { Place(-.35f, .72f), Place(.70f, -.38f) }, end = { Place(.698f, .72f), Place(.70f, .652f) }, inside = { Place(0, 3) - Place(0, 0), Place(3, 0) - Place(0, 0) };
        var door = root.gameObject.AddComponent<Door>();
        door.leaf = new Transform[2];
        door.open = new float[2];
        for (int i = 0; i < 2; i++)
        {
            var h = door.leaf[i] = new GameObject("Door").transform;
            h.SetParent(root, false);
            h.localPosition = hinge[i];
            // it opens inwards
            Vector3 along = end[i] - hinge[i];
            door.open[i] = Vector3.Dot(Quaternion.Euler(0, 90, 0) * along, inside[i]) > 0 ? 90 : -90;
        }
        int count = 0;
        foreach (var f in o.GetComponentsInChildren<MeshFilter>().Where(f => f.name.Contains("shop_door_")).ToArray())
        {
            var m = f.sharedMesh;
            var to = root.worldToLocalMatrix * f.transform.localToWorldMatrix;
            Vector3[] v = m.vertices.Select(p => to.MultiplyPoint3x4(p)).ToArray(), n = m.normals.Select(p => to.MultiplyVector(p).normalized).ToArray();
            // as they came, they reach 17 cm down through the floor; they end a finger's breadth above it
            for (int i = 0; i < v.Length; i++) v[i].y = Mathf.Max(v[i].y, Sill);
            Vector2[] uv = m.uv, lit = m.uv2;
            Color[] own = m.colors;
            int[] t = m.triangles;
            // pieces that hang together, by welded places
            var link = Enumerable.Range(0, v.Length).ToArray();
            int Root(int i) { while (link[i] != i) i = link[i] = link[link[i]]; return i; }
            var same = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++) { var key = Vector3Int.RoundToInt(v[i] * 500); if (same.TryGetValue(key, out int j)) link[Root(i)] = Root(j); else same[key] = i; }
            for (int i = 0; i < t.Length; i += 3) { link[Root(t[i])] = Root(t[i + 1]); link[Root(t[i + 1])] = Root(t[i + 2]); }
            var mids = Enumerable.Range(0, v.Length).GroupBy(Root).ToDictionary(g => g.Key, g => { Vector3 s = Vector3.zero; foreach (int i in g) s += v[i]; return s / g.Count(); });
            float Off(Vector3 p, int d) { p.y = 0; Vector3 a = hinge[d], b = end[d]; a.y = b.y = 0; float k = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude); return Vector3.Distance(p, Vector3.Lerp(a, b, k)); }
            for (int d = 0; d < 2; d++)
            {
                var pick = new List<int>();
                for (int i = 0; i < t.Length; i += 3) { Vector3 c = mids[Root(t[i])]; if ((Off(c, 0) <= Off(c, 1) ? 0 : 1) == d) { pick.Add(t[i]); pick.Add(t[i + 1]); pick.Add(t[i + 2]); } }
                if (pick.Count == 0) continue;
                var one = new Mesh { name = f.name + d, vertices = v.Select(p => p - hinge[d]).ToArray(), normals = n, uv = uv, uv2 = lit, colors = own, triangles = pick.ToArray() };
                one.RecalculateTangents();
                one.RecalculateBounds();
                AssetDatabase.CreateAsset(one, $"{Out}{f.name}_{d}.asset");
                var g = new GameObject(f.name, typeof(MeshFilter), typeof(MeshRenderer));
                g.transform.SetParent(door.leaf[d], false);
                g.GetComponent<MeshFilter>().sharedMesh = one;
                g.GetComponent<MeshRenderer>().sharedMaterial = f.GetComponent<Renderer>().sharedMaterial;
                g.GetComponent<MeshRenderer>().shadowCastingMode = f.GetComponent<Renderer>().shadowCastingMode;
                count += pick.Count / 3;
                if (f.name.Contains("aluminium"))
                {
                    // the leaf is solid when it stands still
                    var size = new Bounds(v[pick[0]] - hinge[d], Vector3.zero);
                    foreach (int i in pick) size.Encapsulate(v[i] - hinge[d]);
                    var pane = door.leaf[d].gameObject.AddComponent<BoxCollider>();
                    pane.center = size.center; pane.size = size.size;
                    Debug.Log($"AXE door {d} is {size.size.x:0.00} x {size.size.y:0.00} x {size.size.z:0.00}");
                    if (Mathf.Min(size.size.x, size.size.z) > .1f || Mathf.Max(size.size.x, size.size.z) > 1.1f) throw new Exception("a door is not as big as it should be");
                }
                Debug.Log($"AXE door {d} {f.name}: {pick.Count / 3} triangles, {one.bounds.min} to {one.bounds.max}");
            }
            Object.DestroyImmediate(f.gameObject);
        }
        if (count < 60) throw new Exception("the shop's doors were not found");
        // the boxes to be delivered: two on the floor against the wall under the posters and one on top of them
        for (int k = 0; k < 3; k++)
        {
            var b = new GameObject("Stock" + k).transform;
            b.SetParent(root, false);
            b.localPosition = Place(k == 0 ? 7.52f : k == 1 ? 7.93f : 7.71f, k == 1 ? 11.67f : 11.65f) + Vector3.up * (k == 2 ? Delivery.Edge * 1.5f + .023f : Delivery.Half + .022f);
            b.localRotation = Quaternion.Euler(0, k == 0 ? 7 : k == 1 ? 13 : 19, 0);
        }

        // the side door has pictures of its own; it hangs at its right edge, seen from outside, and swings in
        var mine = o.GetComponentsInChildren<MeshFilter>().Where(f => f.name.Contains("shop_side_")).ToArray();
        if (mine.Length != 3) throw new Exception("the shop's side door was not found");
        var side = new GameObject("SideDoor").AddComponent<Door>();
        side.transform.SetParent(root, false);
        var hang = new GameObject("Door").transform;
        hang.SetParent(side.transform, false);
        hang.localPosition = Place(6.946f, -5.03f);
        Vector3 reach = Place(5.724f, -5.03f) - hang.localPosition;
        side.leaf = new[] { hang };
        side.open = new[] { Vector3.Dot(Quaternion.Euler(0, 90, 0) * reach, Place(0, 3) - Place(0, 0)) > 0 ? 90f : -90f };
        foreach (var f in mine)
        {
            var to = hang.worldToLocalMatrix * f.transform.localToWorldMatrix;
            var one = Object.Instantiate(f.sharedMesh);
            one.name = f.name + "_leaf";
            one.vertices = one.vertices.Select(p => to.MultiplyPoint3x4(p)).ToArray();
            one.normals = one.normals.Select(p => to.MultiplyVector(p).normalized).ToArray();
            one.RecalculateTangents();
            one.RecalculateBounds();
            AssetDatabase.CreateAsset(one, $"{Out}{one.name}.asset");
            var g = new GameObject(f.name, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(hang, false);
            g.GetComponent<MeshFilter>().sharedMesh = one;
            g.GetComponent<MeshRenderer>().sharedMaterial = f.GetComponent<Renderer>().sharedMaterial;
            g.GetComponent<MeshRenderer>().shadowCastingMode = f.GetComponent<Renderer>().shadowCastingMode;
            if (f.name.Contains("metal"))
            {
                var pane = hang.gameObject.AddComponent<BoxCollider>();
                pane.center = one.bounds.center; pane.size = one.bounds.size;
                Debug.Log($"AXE side door is {pane.size} about {pane.center}");
                if (Mathf.Min(pane.size.x, pane.size.z) > .1f || Mathf.Max(pane.size.x, pane.size.z) > 1.25f) throw new Exception("the side door is not as big as it should be");
            }
            Object.DestroyImmediate(f.gameObject);
        }
    }

    // What stands on the tables (blender/loose.py): each thing gets a body and a shape of its own, asleep and unseen, and all of them
    // together are drawn as one mesh a material until something is hit (Loose.cs).
    const int Stood = 1000;
    static void Things(Transform root, Vector3 middle, float square, string model = "shop_loose", int least_ = 150, int trays = 25, (Vector3 at, Quaternion turn)[] laptops = null)
    {
        bool shop = model == "shop_loose";
        string own_ = shop ? "" : model + "_";
        var o = Make(model, root, Vector3.zero, square);
        o.transform.position -= middle;
        var on = new GameObject("Loose").transform;
        on.SetParent(root, false);
        var loose = on.gameObject.AddComponent<global::Loose>();
        var all = new List<global::Loose.Piece>();
        var kinds = new List<Material>();
        var big = new List<(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<Vector2> lit, List<Color> own, List<int> t)>();
        // (the phones lean on their stands, a plate at the back of each: mall.py)
        PhysicsMaterial grip = null;
        if (model == "ml_moon_loose") { grip = new PhysicsMaterial("grip") { dynamicFriction = .9f, staticFriction = 1, bounciness = 0, frictionCombine = PhysicsMaterialCombine.Maximum }; AssetDatabase.CreateAsset(grip, $"{Out}{own_}grip.asset"); }
        var feet = (v: new List<Vector3>(), uv: new List<Vector2>(), t: new List<int>());
        var floor = new Dictionary<int, float>();
        var named = new HashSet<int>();
        foreach (var g in o.GetComponentsInChildren<MeshFilter>().GroupBy(f => f.name.Substring(0, f.name.IndexOf("__"))).OrderBy(g => g.Key).ToArray())
        {
            // i012_03_jar: which one, on which tray, what it is
            string[] name = g.Key.Split('_');
            int tray = int.Parse(name[1]);
            named.Add(tray);
            string kind = name[2];
            var parts = g.Select(f => (f, to: root.worldToLocalMatrix * f.transform.localToWorldMatrix)).ToArray();
            var pts = parts.SelectMany(p => p.f.sharedMesh.vertices.Select(q => p.to.MultiplyPoint3x4(q))).ToArray();
            // (a phone that leans is held by its own stand until something hits it: nothing that happens to another wakes it)
            if (kind == "phone" && pts.Max(p => p.y) - pts.Min(p => p.y) >= .05f) tray = Stood + all.Count;
            // turned the way it lies squarest
            float yaw = 0, least = float.MaxValue;
            Bounds In(float a)
            {
                var q = Quaternion.Euler(0, -a, 0);
                var r = new Bounds(q * pts[0], Vector3.zero);
                foreach (var p in pts) r.Encapsulate(q * p);
                return r;
            }
            for (float a = 0; a < 90; a += .5f) { var r = In(a); if (r.size.x * r.size.z < least) { least = r.size.x * r.size.z; yaw = a; } }
            var size = In(yaw);
            Vector3 at = Quaternion.Euler(0, yaw, 0) * size.center;
            var t = new GameObject(g.Key, typeof(MeshFilter), typeof(MeshRenderer), typeof(Rigidbody), typeof(Thing)) { layer = global::Loose.Layer };
            t.transform.SetParent(on, false);
            t.transform.localPosition = at;
            t.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var back = Matrix4x4.TRS(at, t.transform.localRotation, Vector3.one).inverse;
            var piece = new global::Loose.Piece { tray = tray, foot = new Vector2(size.size.x, size.size.z), under = kind == "tray" ? 0 : 1 };
            List<int> sheet = new List<int>(), start = new List<int>(), count = new List<int>();
            var mine = new Mesh { name = g.Key };
            List<Vector3> mv = new List<Vector3>(), mn = new List<Vector3>();
            List<Vector2> mu = new List<Vector2>(), ml = new List<Vector2>();
            var mc = new List<Color>();
            var sub = new List<int[]>();
            foreach (var (f, to) in parts)
            {
                var m = f.sharedMesh;
                var mat = f.GetComponent<Renderer>().sharedMaterial;
                int k = kinds.IndexOf(mat);
                if (k < 0) { k = kinds.Count; kinds.Add(mat); big.Add((new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<Vector2>(), new List<Color>(), new List<int>())); }
                Vector3[] v = m.vertices.Select(p => to.MultiplyPoint3x4(p)).ToArray(), n = m.normals.Select(p => to.MultiplyVector(p).normalized).ToArray();
                if (m.colors.Length != v.Length || m.uv2.Length != v.Length) throw new Exception(g.Key + " has no light");
                var b = big[k];
                sheet.Add(k); start.Add(b.t.Count); count.Add(m.triangles.Length);
                b.t.AddRange(m.triangles.Select(i => i + b.v.Count));
                b.v.AddRange(v); b.n.AddRange(n); b.uv.AddRange(m.uv); b.lit.AddRange(m.uv2); b.own.AddRange(m.colors);
                sub.Add(m.triangles.Select(i => i + mv.Count).ToArray());
                mv.AddRange(v.Select(p => back.MultiplyPoint3x4(p))); mn.AddRange(n.Select(p => back.MultiplyVector(p))); mu.AddRange(m.uv); ml.AddRange(m.uv2); mc.AddRange(m.colors);
            }
            mine.SetVertices(mv); mine.SetNormals(mn); mine.SetUVs(0, mu); mine.SetUVs(1, ml); mine.SetColors(mc);
            mine.subMeshCount = sub.Count;
            for (int i = 0; i < sub.Count; i++) mine.SetTriangles(sub[i], i);
            mine.RecalculateTangents();
            mine.RecalculateBounds();
            AssetDatabase.CreateAsset(mine, $"{Out}{own_}thing_{g.Key}.asset");
            t.GetComponent<MeshFilter>().sharedMesh = mine;
            var r_ = t.GetComponent<MeshRenderer>();
            r_.sharedMaterials = parts.Select(p => p.f.GetComponent<Renderer>().sharedMaterial).ToArray();
            r_.shadowCastingMode = ShadowCastingMode.Off;
            r_.enabled = false;

            // its shape
            Vector3 s = mine.bounds.size, c = mine.bounds.center;
            void Box(Vector3 mid, Vector3 wide) { var x = t.AddComponent<BoxCollider>(); x.center = mid; x.size = wide; }
            if (kind == "tray")
            {
                // a floor and four rims, so that things lie in it
                const float Rim = .017f, Floor = .003f;
                Box(c + Vector3.down * (s.y / 2 - Floor / 2), new Vector3(s.x - Rim, Floor, s.z - Rim));
                for (int e = -1; e < 2; e += 2) { Box(c + Vector3.right * (e * (s.x - Rim) / 2), new Vector3(Rim, s.y, s.z)); Box(c + Vector3.forward * (e * (s.z - Rim) / 2), new Vector3(s.x - Rim * 2, s.y, Rim)); }
                floor[tray] = at.y - s.y / 2;
            }
            else if (kind == "box" || kind == "parcel" || kind == "pack" || kind == "phone" && s.y < .05f) { float thick = Mathf.Max(s.y, .012f); Box(c + Vector3.up * (thick - s.y) / 2, new Vector3(s.x, thick, s.z)); }      // (a leaflet is no thickness at all)
            else { var x = t.AddComponent<MeshCollider>(); x.convex = true; x.sharedMesh = mine; if (kind == "phone") x.sharedMaterial = grip; }
            var body = t.GetComponent<Rigidbody>();
            body.mass = kind == "tray" ? .4f : kind == "jar" ? .16f : kind == "tub" ? .09f : kind == "box" ? .10f : kind == "parcel" ? 1.2f : kind == "open" ? .4f : kind == "tech" ? .7f : kind == "pack" ? .2f : kind == "phone" ? .12f : .05f;
            body.linearDamping = .05f; body.angularDamping = kind == "weed" ? 3 : 1.2f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.isKinematic = true;
            var thing = t.GetComponent<Thing>();
            thing.of = loose; thing.tray = tray; thing.body = body;
            piece.thing = thing;
            // its shadow under it, on the table or in the tray
            float low = at.y - s.y / 2;
            int q0 = feet.v.Count, big0 = feet.t.Count;
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = new Vector3((i % 2 - .5f) * s.x * 1.35f, 0, (i / 2 - .5f) * s.z * 1.35f);
                feet.v.Add(new Vector3(at.x, low + .0015f, at.z) + t.transform.localRotation * corner);
                feet.uv.Add(new Vector2(i % 2, i / 2));
            }
            feet.t.AddRange(new[] { q0, q0 + 2, q0 + 1, q0 + 1, q0 + 2, q0 + 3 });
            sheet.Add(-1); start.Add(big0); count.Add(6);
            piece.sheet = sheet.ToArray(); piece.start = start.ToArray(); piece.count = count.ToArray();
            all.Add(piece);
        }
        Func<float, float, float, Vector3> place = (x, y, z) => Quaternion.Euler(0, square, 0) * new Vector3(x, y, z) - middle;
        Laptops(root, laptops ?? desks.Select(d => (Straight(place, d.x, d.y, .7505f), Facing(place, d.turn))).ToArray(), on, loose, all, feet.v, feet.uv, feet.t);
        Object.DestroyImmediate(o);
        MeshFilter Sheet(string name, Mesh m, Material mat)
        {
            AssetDatabase.CreateAsset(m, $"{Out}{own_}{name}.asset");
            var x = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            x.transform.SetParent(on, false);
            x.GetComponent<MeshFilter>().sharedMesh = m;
            var r = x.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return x.GetComponent<MeshFilter>();
        }
        var sheets = new List<MeshFilter>();
        for (int k = 0; k < kinds.Count; k++)
        {
            var b = big[k];
            var m = new Mesh { name = "things_" + k, indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(b.v); m.SetNormals(b.n); m.SetUVs(0, b.uv); m.SetUVs(1, b.lit); m.SetColors(b.own); m.SetTriangles(b.t, 0);
            m.RecalculateTangents(); m.RecalculateBounds();
            sheets.Add(Sheet("things_" + k, m, kinds[k]));
        }
        var soft = new Mesh { name = "things_shade" };
        soft.SetVertices(feet.v); soft.SetUVs(0, feet.uv); soft.SetTriangles(feet.t, 0); soft.RecalculateNormals(); soft.RecalculateBounds();
        loose.shade = Mat("blob");
        sheets.Add(Sheet("things_shade", soft, loose.shade));
        sheets.Last().GetComponent<Renderer>().receiveShadows = false;
        foreach (var p in all) p.sheet = p.sheet.Select(k => k < 0 ? sheets.Count - 1 : k).ToArray();
        loose.all = all.ToArray(); loose.sheets = sheets.ToArray();
        Debug.Log($"AXE things on the tables: {all.Count} on {all.Select(p => p.tray).Distinct().Count()} trays, {kinds.Count} materials, {big.Sum(b => b.t.Count) / 3} triangles");
        if (all.Count < least_ || (shop ? floor.Count : all.Select(p => p.tray).Where(t => t < Stood).Concat(named).Distinct().Count()) != trays) throw new Exception("the things on the tables were not found: " + model);
    }

    // every pane of a place that can break: its windows, and the toughened ones of its doors
    static void Glaze(Transform root, Site s, int count, float tall = 2.2f)
    {
        int n = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (r.sharedMaterial.shader.name != "Axe/Glass" || r.name.Contains("fridge") || r.GetComponentInParent<global::Loose>(true)) continue;      // (goods of glass are things, not panes)
            var g = r.gameObject.AddComponent<Glazing>();
            // the leaf of a door it hangs in, if it does
            var leaf = root.GetComponentsInChildren<Door>(true).SelectMany(d => d.leaf).FirstOrDefault(l => r.transform.IsChildOf(l));
            g.hard = leaf;
            g.leaf = leaf;
            g.site = s;
            g.stop = root.GetComponentsInChildren<Collider>().Where(c => c.name.Contains("pane")).ToArray();
            Vector2 big = Vector2.zero, small = Vector2.one * 99;
            for (int i = 0; i < g.Count; i++) { big = Vector2.Max(big, g.Size(i)); small = Vector2.Min(small, g.Size(i)); }
            Debug.Log($"AXE glass {r.name}: {g.Count} panes of {small} to {big}, {(g.hard ? "toughened" : "window glass")}, scale {r.transform.lossyScale}");
            if (small.x < .5f || small.y < .7f || big.x > 2.5f || big.y > tall || (r.transform.lossyScale - Vector3.one).magnitude > .01f) throw new Exception("a pane is not as big as it should be in " + r.name);
            n += g.Count;
        }
        if (n != count) throw new Exception($"{n} panes in {root.name} and not {count}");
    }

    // its house number is 2027 (blender/number.py): the one it came with is taken off its walls
    static void Number(GameObject shop, Transform root, float square)
    {
        var f = shop.GetComponentsInChildren<MeshFilter>().First(m => m.name == "shop__shop_out_black");
        var mesh = Object.Instantiate(f.sharedMesh);
        mesh.name = f.sharedMesh.name;
        var v = mesh.vertices; var t = mesh.triangles; var left = new List<int>();
        bool High(int i) => f.transform.TransformPoint(v[i]).y > 4.8f;
        for (int i = 0; i < t.Length; i += 3) if (!(High(t[i]) && High(t[i + 1]) && High(t[i + 2]))) { left.Add(t[i]); left.Add(t[i + 1]); left.Add(t[i + 2]); }
        Debug.Log($"AXE number: {(t.Length - left.Count) / 3} triangles of the old number gone, {left.Count / 3} left");
        if (t.Length - left.Count < 3000 || left.Count != 96) throw new Exception("the shop's old number is not where it was");
        mesh.SetTriangles(left, 0);
        AssetDatabase.CreateAsset(mesh, Out + "shop_black.asset");
        f.sharedMesh = mesh;
        Make("shop_number", root, Vector3.zero, square).transform.SetParent(shop.transform, true);
    }

    static GameObject Shop()
    {
        room = new Cubemap(256, TextureFormat.RGBA32, true) { name = "room", filterMode = FilterMode.Trilinear };
        AssetDatabase.CreateAsset(room, Out + "room.asset");
        // the building stands ten degrees off its own axes; here it is squared up
        const float square = -10.12f;
        var root = new GameObject("shop").transform;
        var o = Make("shop", root, Vector3.zero, square);
        Number(o, root, square);
        var solid = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Models/shop_solid.fbx"));
        solid.transform.SetParent(root, false);
        solid.transform.rotation = Quaternion.Euler(0, square, 0) * solid.transform.rotation;
        solid.name = "Solid";
        foreach (var f in solid.GetComponentsInChildren<MeshFilter>())
        {
            var wall = f.gameObject.AddComponent<MeshCollider>();
            wall.sharedMesh = f.sharedMesh;
            if (f.name.Contains("pane")) wall.convex = true;
            Object.DestroyImmediate(f.GetComponent<Renderer>());
        }
        // a surface only stops what comes at its face, and many walls here are a single sheet: another stands back to back with it
        var fronts = solid.GetComponentsInChildren<Collider>();
        if (fronts.Count(c => c.name.Contains("pane")) != 6) throw new Exception("the shop's glass is not solid");
        foreach (var f in solid.GetComponentsInChildren<MeshFilter>())
        {
            if (f.name.Contains("pane")) continue;
            var back = new Mesh { name = f.name + "_back", indexFormat = f.sharedMesh.indexFormat, vertices = f.sharedMesh.vertices, triangles = f.sharedMesh.triangles.Reverse().ToArray() };
            AssetDatabase.CreateAsset(back, Out + back.name + ".asset");
            f.gameObject.AddComponent<MeshCollider>().sharedMesh = back;
        }
        var b = Whole(o);
        // the plot's middle, seen from the door, as Land.cs has it (a quarter turn there)
        Vector3 middle = Quaternion.Euler(0, -90, 0) * new Vector3(-6.62f, 0, 4.39f);
        Debug.Log($"AXE shop {b.size} middle {b.center}, taken as {middle}");
        Vector3 most = b.max - middle, least = b.min - middle;
        if (Mathf.Max(most.x, -least.x) > 10.8f || Mathf.Max(most.z, -least.z) > 12.8f || b.size.x < 19 || b.size.z < 21) throw new Exception("the shop is not where its plot is");
        o.transform.position -= middle; solid.transform.position -= middle;
        Shadows(o, ShadowCastingMode.TwoSided);
        foreach (var r in o.GetComponentsInChildren<Renderer>()) if (r.sharedMaterial.shader.name == "Axe/Glass") r.shadowCastingMode = ShadowCastingMode.Off;
        Leaves(root, o, (x, y, z) => Quaternion.Euler(0, square, 0) * new Vector3(x, y, z) - middle);
        Things(root, middle, square);
        var s = root.gameObject.AddComponent<Site>();
        var brief = new List<Collider>();
        var chairs = Chairs(root, (x, y, z) => Quaternion.Euler(0, square, 0) * new Vector3(x, y, z) - middle, brief);
        s.layers = Layers("shop_layers", fronts.Concat(chairs).ToArray(), -.45f);
        s.broken = Layers("shop_broken", fronts.Where(x => !x.name.Contains("pane")).Concat(chairs).ToArray(), -.45f);
        foreach (var gone in brief) Object.DestroyImmediate(gone);
        s.shop = true;
        foreach (var stop in fronts.Where(x => x.name.Contains("pane"))) stop.gameObject.layer = Glass.Stop;
        Glaze(root, s, 50);

        // the room as it stands in the forest, photographed all round for what is polished
        var spot = new List<Land.Spot>();
        Land.Near(Land.Door.x, Land.Door.y, 1, spot);
        var here = spot.First(p => p.place == Land.Place.Shop);
        root.SetPositionAndRotation(new Vector3(here.at.x, here.height + .1f, here.at.y), Quaternion.Euler(0, here.turn, 0));
        Vector3 In(float x, float y, float z) => root.TransformPoint(Quaternion.Euler(0, square, 0) * new Vector3(x, y, z) - middle);
        Vector3 mid = In(-6.5f, 1.7f, -1.5f);
        var cam = new GameObject("Photo", typeof(Camera)).GetComponent<Camera>();
        cam.transform.position = mid;
        cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.backgroundColor = Mist; cam.clearFlags = CameraClearFlags.SolidColor;
        if (!cam.RenderToCubemap(room)) throw new Exception("no picture of the room");
        room.Apply(true);
        Object.DestroyImmediate(cam.gameObject);
        EditorUtility.SetDirty(room);
        // its walls, for where a mirrored ray ends
        Vector3 a = In(-13.2f, 0, -8.5f), c = In(3.6f, 3.6f, 6.6f), lo = Vector3.Min(a, c), hi = Vector3.Max(a, c);
        foreach (var m in mats.Where(m => m.Key.StartsWith("shop_") && m.Value.shader.name == "Axe/Shop").Select(m => m.Value))
        {
            m.SetVector("_RoomAt", mid);
            m.SetVector("_RoomHalf", new Vector3(Mathf.Max(hi.x - mid.x, mid.x - lo.x), 2.2f, Mathf.Max(hi.z - mid.z, mid.z - lo.z)));
            EditorUtility.SetDirty(m);
        }
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Hire(root, (x, y, z) => Quaternion.Euler(0, square, 0) * new Vector3(x, y, z) - middle);
        return Prefab(root.gameObject, "shop");
    }
}
