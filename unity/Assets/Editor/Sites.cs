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
    const float Fine = .1f;

    static Bounds Whole(GameObject o)
    {
        var p = o.GetComponentsInChildren<MeshFilter>().SelectMany(f => { var to = f.transform.localToWorldMatrix; return f.sharedMesh.vertices.Select(v => to.MultiplyPoint3x4(v)); });
        Vector3 lo = Vector3.one * 1e6f, hi = -lo;
        foreach (var v in p) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
        return new Bounds((lo + hi) / 2, hi - lo);
    }

    // Every surface over each spot of a grid, sorted into sheets in which neighbours always belong together: a floor and the top of
    // the counter on it never touch. File: how many; then ceiling or not, count across x and z, the corner, the heights.
    static TextAsset Layers(string name, Collider[] solid, float low)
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

    static GameObject Shop()
    {
        room = new Cubemap(256, TextureFormat.RGBA32, true) { name = "room", filterMode = FilterMode.Trilinear };
        AssetDatabase.CreateAsset(room, Out + "room.asset");
        // the building stands ten degrees off its own axes; here it is squared up
        const float square = -10.12f;
        var root = new GameObject("shop").transform;
        var o = Make("shop", root, Vector3.zero, square);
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
        var s = root.gameObject.AddComponent<Site>();
        s.layers = Layers("shop_layers", fronts, -.45f);
        s.shop = true;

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
        return Prefab(root.gameObject, "shop");
    }
}
