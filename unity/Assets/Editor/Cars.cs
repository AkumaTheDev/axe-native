using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The car put together from its file (blender/car.py): every part a thing of its own on its own hinge, in four finenesses. The file is locked
// in ci/car.bin; without it (nobody gave the key) the game is built without a car.
public static partial class Build
{
    [Serializable] class CarPart { public string name, sub; public int lod, verts, faces, at; }
    [Serializable] class CarHead { public CarPart[] parts; public int[] grid, layers, kind; }
    const string CarAt = G + "Car/";
    static bool CarHere => File.Exists(CarAt + "car.bytes");
    static readonly string[] CarLeaves = { "door_dside_f", "door_dside_r", "door_pside_f", "door_pside_r", "bonnet", "boot" };

    // a list of numbers out of the file's heading, which Unity's own reader does not do in lists of lists
    static float[] Numbers(string s, string key)
    {
        int a = s.IndexOf("\"" + key + "\""), b = s.IndexOf('[', a), depth = 0, e = b;
        do { if (s[e] == '[') depth++; else if (s[e] == ']') depth--; e++; } while (depth > 0);
        return s.Substring(b, e - b).Replace("[", " ").Replace("]", " ").Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    }

    // triangle, circle, cross, square, in the colours of the buttons (blender/car.py)
    static readonly Color32[] Shapes = { new Color32(0, 228, 135, 255), new Color32(255, 55, 55, 255), new Color32(0, 180, 255, 255), new Color32(247, 131, 201, 255) };

    static Material CarMat(string sub, string file = "car")
    {
        string key = file + "_" + sub;
        if (mats.TryGetValue(key, out var m) && m) return m;
        m = new Material(Load<Shader>(sub == "glass" ? "Shaders/CarGlass.shader" : "Shaders/Car.shader")) { name = key };
        if (sub != "glass")
        {
            m.SetTexture("_Pics", Load<Texture2DArray>($"Car/{file}_{(sub.StartsWith("fine") ? "fine" : "wide")}.png"));
            m.SetTexture("_Bumps", Load<Texture2DArray>("Car/car_bump.png"));
            if (sub.EndsWith("holes")) { m.SetFloat("_Holes", 1); m.EnableKeyword("_HOLES"); m.renderQueue = 2450; }
        }
        AssetDatabase.CreateAsset(m, Out + key + ".mat");
        return mats[key] = m;
    }

    static Material PlateMat()
    {
        if (mats.TryGetValue("plate", out var m) && m) return m;
        m = new Material(Load<Shader>("Shaders/Plate.shader")) { name = "plate" };
        AssetDatabase.CreateAsset(m, Out + "plate.mat");
        return mats["plate"] = m;
    }

    // on the road past the shop, in the left lane as one drives here, the driver's side towards where he starts
    static void MakeCar(Player p)
    {
        if (!CarHere) { Debug.Log("AXE car: not here, the game is built without it"); return; }
        Vector3 cat = p.tiger.transform.position;
        for (float z = 2; z > -16; z -= 1)
        {
            float k = Roads.Slope(false, 0, z), n = 1 / Mathf.Sqrt(1 + k * k);
            Vector3 way = new Vector3(k * n, 0, n), place = new Vector3(Roads.X(0, z), 0, z) + new Vector3(-way.z, 0, way.x) * 1.75f;
            if ((new Vector2(place.x, place.z) - new Vector2(cat.x, cat.z)).magnitude < 5) continue;
            p.car = Drivable(new Sheet(), At(place.x, place.z), Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            p.cars = new[] { p.car };
            if (VanHere) p.cars = new[] { p.car, Parked(VanSheet(), -46) };
            Vector3 from = place - way * 3.2f, to = place + way * 22;
            p.body.world.lane = new Vector4(from.x, from.z, to.x, to.z);
            Debug.Log($"AXE car: on the road, {place.magnitude:0} m from the start");
            return;
        }
        throw new Exception("no place for the car");
    }

    // another one at the side of the same road, further on
    static Car Parked(Sheet s, float z)
    {
        float k = Roads.Slope(false, 0, z), n = 1 / Mathf.Sqrt(1 + k * k);
        Vector3 way = new Vector3(k * n, 0, n), place = new Vector3(Roads.X(0, z), 0, z) + new Vector3(-way.z, 0, way.x) * 1.9f;
        return Drivable(s, At(place.x, place.z), Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
    }

    // fire and smoke in the two pipes under its tail; the skin of the fire is the jetpack's
    static void Pipes(Car car, Transform frame)
    {
        var x = car.exhaust = car.gameObject.AddComponent<Exhaust>();
        var hull = AssetDatabase.LoadAssetAtPath<Mesh>(Out + "flame.asset");
        if (!hull) throw new Exception("no fire for the car's pipes");
        x.flames = new Renderer[2];
        for (int i = 0; i < 2; i++)
        {
            var o = new GameObject("Backfire", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            o.transform.SetParent(frame, false);
            o.transform.localPosition = new Vector3((i * 2 - 1) * .35f, -.08f, -2.40f);
            o.transform.localRotation = Quaternion.Euler(90, 0, 0);
            o.transform.localScale = Vector3.one * 1.25f;
            o.GetComponent<MeshFilter>().sharedMesh = hull;
            var r = x.flames[i] = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mat("flame");
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.enabled = false;
        }
        var l = x.glow = new GameObject("Backfire glow", typeof(Light)).GetComponent<Light>();
        l.transform.SetParent(frame, false);
        l.transform.localPosition = new Vector3(0, -.05f, -2.7f);
        l.type = LightType.Point; l.color = new Color(1, .62f, .28f); l.range = 3; l.enabled = false;
        x.smoke = Bits("Exhaust", null, "smoke", -.03f);
        x.sparks = Bits("Exhaust sparks", null, "spark", .3f);
    }

    // a pane mirrors as well at its edge as in its middle: only strips of glass a few millimetres wide keep what rims.py says of them. (It says
    // it corner by corner, and in a large pane that ran from the edge far in, as if the glass were fogged.)
    static void Panes_(List<Vector3> v, List<Vector3> n, List<Color32> c, int[] t)
    {
        var up = new Dictionary<(Vector3Int, Vector3Int), int>();
        var of = new Dictionary<int, int>();
        var top = new List<int>();
        Vector3Int Near(Vector3 p, float k) => Vector3Int.RoundToInt(p * k);
        int Root(int i) { while (top[i] != i) i = top[i] = top[top[i]]; return i; }
        foreach (int i in t)
        {
            if (of.ContainsKey(i)) continue;
            var key = (Near(v[i], 5000), Near(n[i], 12));
            if (!up.TryGetValue(key, out int g)) { up[key] = g = top.Count; top.Add(g); }
            of[i] = g;
        }
        for (int i = 0; i < t.Length; i += 3) { int a = Root(of[t[i]]); top[Root(of[t[i + 1]])] = a; top[Root(of[t[i + 2]])] = Root(a); }
        var area = new float[top.Count]; var box = new Bounds[top.Count]; var had = new bool[top.Count];
        for (int i = 0; i < t.Length; i += 3)
        {
            int g = Root(of[t[i]]);
            area[g] += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude / 2;
            for (int k = 0; k < 3; k++) if (had[g]) box[g].Encapsulate(v[t[i + k]]); else { box[g] = new Bounds(v[t[i + k]], Vector3.zero); had[g] = true; }
        }
        int wide = 0, dull = 0;
        foreach (var (i, g_) in of)
        {
            int g = Root(g_);
            if (area[g] / Mathf.Max(box[g].size.magnitude, 1e-4f) < .03f) { dull++; continue; }
            if (c[i].g < 250) wide++;
            c[i] = new Color32(c[i].r, 255, c[i].b, c[i].a);
        }
        Debug.Log($"AXE car: glass of {of.Count} corners, {wide} at the edges of panes made as clear as their middle, {dull} on thin rims");
    }

    // the side windows go down: which of them a corner belongs to (1 to 4), and how high it lies above its door's sill. (The mirrors' small glass is
    // on the other side of the door's hinge.)
    static Vector2 Above(string sub, string name, Vector3 p, bool van)
    {
        int door = Array.IndexOf(CarLeaves, name);
        if (van) return sub == "glass" && door is 0 or 2 && sub == "glass" && p.z < -.1f && Mathf.Abs(p.x) < .1f ? new Vector2(door + 1, p.y - .185f + (p.z + .125f) * .268f) : Vector2.zero;
        if (sub != "glass" || door < 0 || door > 3 || p.x * (door < 2 ? 1 : -1) < .05f) return Vector2.zero;
        bool front = name.EndsWith("_f");
        return new Vector2(door + 1, p.y - (front ? .367f + (-.17f - p.z) * .0464f : .413f + (-.12f - p.z) * .0286f));
    }

    static Car Drivable(Sheet sheet, Vector3 at, float yaw)
    {
        bool van = sheet.kind == 1;
        string file = van ? "van" : "car";
        var b = File.ReadAllBytes(CarAt + file + ".bytes");
        int size = BitConverter.ToInt32(b, 4), data = 8 + size;
        string text = System.Text.Encoding.UTF8.GetString(b, 8, size);
        var head = JsonUtility.FromJson<CarHead>(text);
        Vector3 Bone(string n) { var v = Numbers(text.Substring(text.IndexOf("\"bones\"")), n); return new Vector3(v[0], v[1], v[2]); }

        var root = new GameObject(van ? "Van" : "Car", typeof(Rigidbody), typeof(Car)) { layer = Car.Layer };
        var car = root.GetComponent<Car>();
        car.sheet = sheet;
        car.body = root.GetComponent<Rigidbody>();
        var frame = car.frame = new GameObject("Frame").transform;
        frame.SetParent(root.transform, false);
        frame.localScale = Vector3.one * Car.Big;
        var at_ = new Dictionary<string, Transform>();
        Transform Joint(string name, Vector3 p, Transform under)
        {
            if (at_.TryGetValue(name, out var t)) return t;
            t = new GameObject(name).transform;
            t.SetParent(under, false);
            t.localPosition = p;
            return at_[name] = t;
        }
        Joint("body", Vector3.zero, frame);
        foreach (var n in CarLeaves) Joint(n, Bone(n), frame);
        Joint("seat", Bone("seat_dside_f") + global::Seated.Slide, frame);
        Joint("steeringwheel", Bone("steeringwheel"), frame);
        string[] hubs = { "wheel_lf", "wheel_rf", "wheel_lr", "wheel_rr" };
        // the wheels hang on the car itself, which is not stretched: they move in its real metres
        car.wheels = hubs.Select(n => { var t = Joint(n, Bone(n) * Car.Big, root.transform); t.localScale = Vector3.one * Car.Big; return t; }).ToArray();
        car.wheel = at_["steeringwheel"];

        var lods = new List<Renderer>[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        int tris = 0;
        foreach (var part in head.parts.GroupBy(p => (p.name, p.lod)))
        {
            var mesh = new Mesh { name = $"{file}_{part.Key.name}_{part.Key.lod}", indexFormat = IndexFormat.UInt32 };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector4>(); var c = new List<Color32>(); var sill = new List<Vector2>();
            var idx = new List<int[]>(); var use = new List<Material>();
            foreach (var p in part.OrderBy(x => x.sub))
            {
                int o = data + p.at, first = v.Count;
                float F(int i, int k) => BitConverter.ToSingle(b, o + (i * 12 + k) * 4);
                for (int i = 0; i < p.verts; i++)
                {
                    v.Add(new Vector3(F(i, 0), F(i, 1), F(i, 2))); n.Add(new Vector3(F(i, 3), F(i, 4), F(i, 5)));
                    uv.Add(new Vector4(F(i, 6), F(i, 7), F(i, 8), F(i, 9)));
                    c.Add(new Color(F(i, 10), F(i, 11), 0, 1)); sill.Add(Above(p.sub, part.Key.name, v[v.Count - 1], van));
                }
                var t = new int[p.faces * 3];
                Buffer.BlockCopy(b, o + p.verts * 48, t, 0, t.Length * 4);
                for (int i = 0; i < t.Length; i++) t[i] += first;
                if (p.sub == "glass") Panes_(v, n, c, t);
                idx.Add(t); use.Add(CarMat(p.sub, file));
            }
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetColors(c);
            if (sill.Any(x => x.x > 0)) mesh.SetUVs(1, sill);
            mesh.subMeshCount = idx.Count;
            for (int i = 0; i < idx.Count; i++) mesh.SetTriangles(idx[i], i);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            AssetDatabase.CreateAsset(mesh, Out + mesh.name + ".asset");
            foreach (var on in part.Key.name == "wheel" ? car.wheels : new[] { at_[part.Key.name] })
            {
                var o = new GameObject($"{part.Key.name}_{part.Key.lod}", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
                o.transform.SetParent(on, false);
                o.GetComponent<MeshFilter>().sharedMesh = mesh;
                var r = o.GetComponent<MeshRenderer>();
                r.sharedMaterials = use.ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off;
                lods[part.Key.lod].Add(r);
                if (part.Key.lod == 0) tris += idx.Sum(x => x.Length / 3);
                // a coarse one throws the shadow for all of them
                if (part.Key.lod != 2) continue;
                var s = UnityEngine.Object.Instantiate(o, on, false);
                s.name = part.Key.name + "_shade";
                var q = s.GetComponent<MeshRenderer>();
                q.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                q.receiveShadows = false;
            }
        }
        // its number plates: behind on the boot, in front on the grille (the places are measured on the model)
        var plates = root.AddComponent<Plate>();
        if (van) plates.key = "plate van";
        Renderer Plated(string name, Transform on, Vector3 p, Quaternion turn, float bend)
        {
            var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            var body = Plate.Body(bend);
            AssetDatabase.CreateAsset(body, Out + file + name + ".asset");
            o.GetComponent<MeshFilter>().sharedMesh = body;
            o.transform.SetParent(on, false);
            o.transform.SetPositionAndRotation(frame.TransformPoint(p), frame.rotation * turn);
            o.transform.localScale = Vector3.one;
            var r = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = PlateMat();
            r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var l in lods.Take(3)) l.Add(r);
            return r;
        }
        // (on the van one lies on the left one of its back doors, which is not quite square to it, and one on the bumper)
        if (van)
        {
            plates.back = Plated("plate_back", at_["door_dside_r"], new Vector3(-.437f, .2435f, -3.4887f), Quaternion.Euler(0, 2.8f, 0), 0);
            plates.front = Plated("plate_front", at_["body"], new Vector3(0, -.0065f, 3.5474f), Quaternion.Euler(0, 180, 0), 0);
        }
        else
        {
        plates.back = Plated("plate_back", at_["boot"], new Vector3(0, .335f, -2.3522f), Quaternion.Euler(16.3f, 0, 0), .0069f);
        plates.front = Plated("plate_front", at_["body"], new Vector3(0, .068f, 2.404f), Quaternion.Euler(0, 180, 0), 0);
        }
        // (what the lamps are told goes to all but the plates, which have their own picture)
        car.shell = lods.SelectMany(x => x).Where(r => !r.name.StartsWith("plate_")).ToArray();
        // (the van's shades ask its own list which picture is cut out)
        if (van) car.shell = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.name.StartsWith("plate_")).ToArray<Renderer>();
        var group = root.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.17f, lods[0].ToArray()), new LOD(.09f, lods[1].ToArray()), new LOD(.04f, lods[2].ToArray()), new LOD(.006f, lods[3].ToArray()) });
        group.RecalculateBounds();
        group.localReferencePoint = Vector3.up * (van ? 1.1f : .5f);
        group.size = van ? 3.4f : 2;

        // what is solid of it
        BoxCollider Box(Transform on, Vector3 lo, Vector3 hi) { var o = new GameObject("Solid", typeof(BoxCollider)) { layer = Car.Layer }; o.transform.SetParent(on, false); var x = o.GetComponent<BoxCollider>(); x.center = (lo + hi) / 2; x.size = hi - lo; return x; }
        var slick = new PhysicsMaterial("car") { dynamicFriction = .35f, staticFriction = .4f, bounciness = .08f };
        AssetDatabase.CreateAsset(slick, Out + file + ".physicMaterial");
        if (van) car.hull = VanHull(frame, Box, out car.lids);
        else car.hull = new[]
        {
            Box(frame, new Vector3(-.93f, -.20f, -1.28f), new Vector3(.93f, .40f, 2.22f)),
            Box(frame, new Vector3(-.80f, .40f, -1.28f), new Vector3(.80f, .56f, 1.95f)),
            Box(frame, new Vector3(-.62f, .56f, -1.28f), new Vector3(.62f, .98f, .35f)),
            // the boot is hollow: its floor, its two sides, the shelf and the roof over that
            Box(frame, new Vector3(-.93f, -.20f, -2.28f), new Vector3(.93f, .24f, -1.28f)),
            Box(frame, new Vector3(-.93f, .24f, -2.28f), new Vector3(-.50f, .40f, -1.28f)),
            Box(frame, new Vector3(.50f, .24f, -2.28f), new Vector3(.93f, .40f, -1.28f)),
            Box(frame, new Vector3(-.80f, .40f, -2.10f), new Vector3(-.50f, .60f, -1.28f)),
            Box(frame, new Vector3(.50f, .40f, -2.10f), new Vector3(.80f, .60f, -1.28f)),
            Box(frame, new Vector3(-.60f, .60f, -2.08f), new Vector3(.60f, .65f, -1.28f)),
            Box(frame, new Vector3(-.62f, .65f, -1.62f), new Vector3(.62f, .98f, -1.28f)),
        };
        if (!van)
        // the lid itself: its upright part and the back window, told from its hinge at (0, .92, -1.65)
        car.lids = new[]
        {
            Box(at_["boot"], new Vector3(-.62f, -.68f, -.66f), new Vector3(.62f, -.27f, -.53f)),
            Box(at_["boot"], new Vector3(-.58f, -.27f, -.50f), new Vector3(.58f, -.04f, -.10f)),
        };
        car.hull = car.hull.Concat(car.lids).ToArray();
        foreach (var x in car.hull) x.sharedMaterial = slick;
        car.leaves = van ? VanLeaves(at_, Bone, Box) : CarLeaves.Select((n, i) =>
        {
            var t = at_[n];
            bool left = n.Contains("dside"), door = i < 4, front = n.EndsWith("_f");
            var l = new Car.Leaf { t = t, axis = door ? Vector3.up : Vector3.right, most = door ? (left ? 1 : -1) * (front ? 68 : 62) : i == 4 ? -58 : 74 };
            l.sweep = (door ? front ? 1.12f : .95f : i == 4 ? 1.1f : .95f) * Car.Big;
            // the bonnet's front edge and the boot's lip
            if (!door) l.outer = l.inner = i == 4 ? new Vector3(0, -.17f, 1.12f) : new Vector3(0, -.34f, -.66f);
            if (door)
            {
                l.box = Box(t, new Vector3(-.07f, -.25f, front ? -1.10f : -.92f), new Vector3(.07f, .55f, -.05f));
                l.box.enabled = false;
                var h = Bone("handle_" + n.Substring(5)) - Bone(n);
                l.outer = h;
                l.inner = new Vector3(left ? .10f : -.10f, .17f, front ? -.52f : -.45f);
            }
            return l;
        }).ToArray();

        // how the steering wheel is tipped: its middle's own facing
        var rim = head.parts.First(p => p.name == "steeringwheel" && p.lod == 0);
        var look = Numbers(text, "mats");
        int rows = head.kind.Length, shapes = 0;
        car.look = new Vector4[80]; car.work = new Vector4[80]; car.paint = new float[80];
        if (rows > 80) throw new Exception($"{rows} materials on the car");
        for (int i = 0; i < rows; i++)
        {
            car.look[i] = new Vector4(look[i * 8], look[i * 8 + 1], look[i * 8 + 2], look[i * 8 + 3]);
            car.work[i] = new Vector4(look[i * 8 + 4], look[i * 8 + 5], look[i * 8 + 6], look[i * 8 + 7]);
            car.paint[i] = head.kind[i] == 1 ? 1 : 0;
            // the four shapes: deeper in colour and not so bright that the film would turn them all to white and cyan
            foreach (var c in Shapes)
            {
                Color l = ((Color)c).linear;
                if (car.work[i].w < .9f || car.work[i].x > 0 || Mathf.Abs(l.r - car.look[i].x) + Mathf.Abs(l.g - car.look[i].y) + Mathf.Abs(l.b - car.look[i].z) > .03f) continue;
                car.look[i] = new Vector4(Mathf.Pow(l.r, 1.5f), Mathf.Pow(l.g, 1.5f), Mathf.Pow(l.b, 1.5f), 0);
                car.work[i].w = .27f;
                shapes++;
            }
        }
        if (van) { var f = Numbers(text, "rim"); car.sheet.faces = new Vector3(0, -f[1], -f[2]).normalized; }
        else if (shapes != 4) throw new Exception($"{shapes} of the four shapes on the car");
        car.tracks = root.AddComponent<Tracks>();
        car.tracks.mark = Mat("skid");
        car.tracks.clods = Bits("Clods", "Cube.fbx", "clod", 1);
        car.tracks.dust = Bits("Dust", null, "smoke", .1f);
        if (!van) Pipes(car, frame);
        var voice = new GameObject("Engine", typeof(AudioSource), typeof(CarVoice));
        voice.transform.SetParent(root.transform, false);
        var src = voice.GetComponent<AudioSource>();
        src.spatialBlend = 0; src.loop = true; src.playOnAwake = true; src.dopplerLevel = 0;
        car.voice = voice.GetComponent<CarVoice>();
        car.voice.file = Load<TextAsset>($"Car/{file}sound.bytes");
        car.Setup();
        car.Place(at, yaw);
        Debug.Log($"AXE {file}: {tris} triangles close by, {head.parts.Length} pieces, {rows} materials, stands at {root.transform.position}");
        return car;
    }
}
