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

    static Material CarMat(string sub)
    {
        string key = "car_" + sub;
        if (mats.TryGetValue(key, out var m) && m) return m;
        m = new Material(Load<Shader>(sub == "glass" ? "Shaders/CarGlass.shader" : "Shaders/Car.shader")) { name = key };
        if (sub != "glass")
        {
            m.SetTexture("_Pics", Load<Texture2DArray>(sub.StartsWith("fine") ? "Car/car_fine.png" : "Car/car_wide.png"));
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

    // on open ground in his sight, the driver's side towards him, and room in front of it
    static void MakeCar(Player p)
    {
        if (!CarHere) { Debug.Log("AXE car: not here, the game is built without it"); return; }
        Vector3 cat = p.tiger.transform.position;
        float best = -1, turned = 0, clear = 0;
        Vector3 place = Vector3.zero;
        for (float d = 7.5f; d < 22; d += .75f)
            for (int k = 0; k < 15; k++)
            {
                float a = (k % 2 == 0 ? -1 : 1) * (12 + (k + 1) / 2 * 8) * Mathf.Deg2Rad;
                Vector3 s = new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d);
                if ((new Vector2(s.x, s.z) - new Vector2(cat.x, cat.z)).magnitude < 5) continue;
                for (int y = 0; y < 4; y++)
                {
                    // its left side looks at the start, give or take
                    float yaw = Mathf.Atan2(-s.x, -s.z) * Mathf.Rad2Deg + 90 + (y % 2 == 0 ? 1 : -1) * (y + 1) / 2 * 22;
                    Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward, l = Quaternion.Euler(0, yaw, 0) * Vector3.left;
                    float lo = 1e9f, hi = -1e9f;
                    bool good = true;
                    int q = -2;
                    for (; q <= 4 && good; q++) { Vector3 w = s + f * (q * 1.6f); good = Tiger.Open(w) && Tiger.Open(w + l * 1.4f); if (q > 2) continue; float h = H(w.x, w.z); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
                    if (!good || hi - lo > .55f) continue;
                    // of all the places the one with the longest open way ahead, and rather a near one
                    for (; q < 26 && Tiger.Open(s + f * (q * 1.6f)); q++) { }
                    float worth = q * 1.6f - d * .5f;
                    if (worth > best) { best = worth; place = s; turned = yaw; clear = q * 1.6f; }
                }
            }
        if (best >= 0)
        {
            p.car = Drivable(At(place.x, place.z), turned);
            Vector3 way = Quaternion.Euler(0, turned, 0) * Vector3.forward, from = place - way * 3.2f, to = place + way * clear;
            p.body.world.lane = new Vector4(from.x, from.z, to.x, to.z);
            Debug.Log($"AXE car: {clear:0} m of open way before it, {place.magnitude:0} m from the start");
            return;
        }
        throw new Exception("no place for the car");
    }

    static Car Drivable(Vector3 at, float yaw)
    {
        var b = File.ReadAllBytes(CarAt + "car.bytes");
        int size = BitConverter.ToInt32(b, 4), data = 8 + size;
        string text = System.Text.Encoding.UTF8.GetString(b, 8, size);
        var head = JsonUtility.FromJson<CarHead>(text);
        Vector3 Bone(string n) { var v = Numbers(text.Substring(text.IndexOf("\"bones\"")), n); return new Vector3(v[0], v[1], v[2]); }

        var root = new GameObject("Car", typeof(Rigidbody), typeof(Car)) { layer = Car.Layer };
        var car = root.GetComponent<Car>();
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
            var mesh = new Mesh { name = $"car_{part.Key.name}_{part.Key.lod}", indexFormat = IndexFormat.UInt32 };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector4>(); var c = new List<Color32>();
            var idx = new List<int[]>(); var use = new List<Material>();
            foreach (var p in part.OrderBy(x => x.sub))
            {
                int o = data + p.at, first = v.Count;
                float F(int i, int k) => BitConverter.ToSingle(b, o + (i * 12 + k) * 4);
                for (int i = 0; i < p.verts; i++)
                {
                    v.Add(new Vector3(F(i, 0), F(i, 1), F(i, 2))); n.Add(new Vector3(F(i, 3), F(i, 4), F(i, 5)));
                    uv.Add(new Vector4(F(i, 6), F(i, 7), F(i, 8), F(i, 9)));
                    c.Add(new Color(F(i, 10), F(i, 10), F(i, 10), 1));
                }
                var t = new int[p.faces * 3];
                Buffer.BlockCopy(b, o + p.verts * 48, t, 0, t.Length * 4);
                for (int i = 0; i < t.Length; i++) t[i] += first;
                idx.Add(t); use.Add(CarMat(p.sub));
            }
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetColors(c);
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
        Renderer Plated(string name, Transform on, Vector3 p, Quaternion turn)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
            o.name = name; o.layer = 2;
            o.transform.SetParent(on, false);
            o.transform.SetPositionAndRotation(frame.TransformPoint(p), frame.rotation * turn);
            o.transform.localScale = new Vector3(.520f, .111f, 1);
            var r = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = PlateMat();
            r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var l in lods.Take(3)) l.Add(r);
            return r;
        }
        plates.back = Plated("plate_back", at_["boot"], new Vector3(0, .335f, -2.372f), Quaternion.Euler(15.5f, 0, 0));
        plates.front = Plated("plate_front", at_["body"], new Vector3(0, .068f, 2.408f), Quaternion.Euler(0, 180, 0));
        // (what the lamps are told goes to all but the plates, which have their own picture)
        car.shell = lods.SelectMany(x => x).Where(r => !r.name.StartsWith("plate_")).ToArray();
        var group = root.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.17f, lods[0].ToArray()), new LOD(.09f, lods[1].ToArray()), new LOD(.04f, lods[2].ToArray()), new LOD(.006f, lods[3].ToArray()) });
        group.RecalculateBounds();
        group.localReferencePoint = Vector3.up * .5f;
        group.size = 2;

        // what is solid of it
        BoxCollider Box(Transform on, Vector3 lo, Vector3 hi) { var o = new GameObject("Solid", typeof(BoxCollider)) { layer = Car.Layer }; o.transform.SetParent(on, false); var x = o.GetComponent<BoxCollider>(); x.center = (lo + hi) / 2; x.size = hi - lo; return x; }
        var slick = new PhysicsMaterial("car") { dynamicFriction = .35f, staticFriction = .4f, bounciness = .08f };
        AssetDatabase.CreateAsset(slick, Out + "car.physicMaterial");
        car.hull = new[]
        {
            Box(frame, new Vector3(-.93f, -.20f, -2.28f), new Vector3(.93f, .40f, 2.22f)),
            Box(frame, new Vector3(-.80f, .40f, -2.10f), new Vector3(.80f, .56f, 1.95f)),
            Box(frame, new Vector3(-.62f, .56f, -1.75f), new Vector3(.62f, .98f, .35f)),
        };
        foreach (var x in car.hull) x.sharedMaterial = slick;
        car.leaves = CarLeaves.Select((n, i) =>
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
        if (shapes != 4) throw new Exception($"{shapes} of the four shapes on the car");
        var voice = new GameObject("Engine", typeof(AudioSource), typeof(CarVoice));
        voice.transform.SetParent(root.transform, false);
        var src = voice.GetComponent<AudioSource>();
        src.spatialBlend = 0; src.loop = true; src.playOnAwake = true; src.dopplerLevel = 0;
        car.voice = voice.GetComponent<CarVoice>();
        car.voice.file = Load<TextAsset>("Car/carsound.bytes");
        car.Setup();
        car.Place(at, yaw);
        Debug.Log($"AXE car: {tris} triangles close by, {head.parts.Length} pieces, {rows} materials, stands at {root.transform.position}");
        return car;
    }
}
