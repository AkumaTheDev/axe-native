using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Puts the hero together: his moves, body, axe, marker, jetpack, and everything the player script needs.
public static partial class Build
{
    static System.Collections.Generic.Dictionary<string, AnimationClip> Clips() =>
        AssetDatabase.LoadAllAssetsAtPath(G + "Models/hero.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);

    static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new Exception("no bone " + name);

    static void Layer(GameObject o, int layer) { foreach (var t in o.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }

    // a model made for x right, y up, z forward, standing where it should without the importer's own turn getting in the way
    static Transform Fitted(string model, Transform parent, float size, string mustReach)
    {
        var holder = new GameObject(model).transform;
        holder.SetParent(parent, false);
        var o = Make(model, holder, holder.position);
        o.transform.localScale *= size;
        Vector3 lo = Vector3.one * 9, hi = -lo;
        foreach (var f in o.GetComponentsInChildren<MeshFilter>())
            foreach (var v in f.sharedMesh.vertices) { Vector3 p = holder.InverseTransformPoint(f.transform.TransformPoint(v)); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
        Debug.Log($"AXE {model} from {lo} to {hi}");
        if (mustReach == "forward" && hi.z < -lo.z || mustReach == "back" && hi.z > -lo.z || hi.y - lo.y > 1) throw new Exception(model + " is the wrong way round");
        return holder;
    }

    // the real height of the ground, and of the rocks and wood lying on it, for 00's feet: two maps, the second empty where
    // nothing lies (00's x is z here, its y is -x)
    static TextAsset Heights()
    {
        const int n = global::Moves.GroundSide;
        const float step = global::Moves.GroundStep, half = (n - 1) * step / 2;
        var z = new float[2 * n * n];
        Physics.SyncTransforms();
        var all = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
        var ground = all.First(c => c.name == "Ground");
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                z[j * n + i] = ground.Raycast(new Ray(new Vector3(half - j * step, 40, i * step - half), Vector3.down), out var h, 80) ? h.point.y : 0;
                z[n * n + j * n + i] = float.NaN;
            }
        int found = 0;
        foreach (var c in all)
        {
            if (c == ground || c.gameObject.layer == 2 || c.GetComponentInParent<ChopTree>()) continue;
            var b = c.bounds;
            int i0 = Mathf.Max(0, Mathf.CeilToInt((b.min.z + half) / step)), i1 = Mathf.Min(n - 1, Mathf.FloorToInt((b.max.z + half) / step));
            int j0 = Mathf.Max(0, Mathf.CeilToInt((half - b.max.x) / step)), j1 = Mathf.Min(n - 1, Mathf.FloorToInt((half - b.min.x) / step));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                    if (c.Raycast(new Ray(new Vector3(half - j * step, 40, i * step - half), Vector3.down), out var h, 80) && h.point.y > z[j * n + i])
                    {
                        int k = n * n + j * n + i;
                        z[k] = float.IsNaN(z[k]) ? h.point.y : Mathf.Max(z[k], h.point.y);
                        found++;
                    }
        }
        var bytes = new byte[z.Length * 4];
        Buffer.BlockCopy(z, 0, bytes, 0, bytes.Length);
        System.IO.File.WriteAllBytes(Out + "heights.bytes", bytes);
        AssetDatabase.ImportAsset(Out + "heights.bytes");
        Debug.Log($"AXE heights: {n} x {n}, {found} on rocks and wood");
        return AssetDatabase.LoadAssetAtPath<TextAsset>(Out + "heights.bytes");
    }

    static void Hero(Camera cam)
    {
        var p = new GameObject("Player", typeof(CapsuleCollider), typeof(Player), typeof(Hud), typeof(Body), typeof(Marker), typeof(Paint), typeof(Updater)) { layer = 2 };
        p.transform.position = At(0, 0) + Vector3.up * .05f;
        // what trunks and big rocks meet; anything lower than its bottom he steps onto
        var mover = p.GetComponent<CapsuleCollider>();
        mover.isTrigger = true;
        mover.radius = .24f;
        mover.height = 1.1f;
        mover.center = Vector3.up * .9f;
        var m = Make("hero", p.transform, p.transform.position);
        Vector3 toes = Find(m.transform, "toes.L").position - Find(m.transform, "toes.L").parent.position;
        toes.y = 0;
        m.transform.rotation = Quaternion.Inverse(Quaternion.LookRotation(toes.z > 0 ? Vector3.forward : Vector3.back)) * m.transform.rotation;
        var rs = m.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        Debug.Log($"AXE hero size {b.size} feet {b.min.y - p.transform.position.y:0.00} toes {toes} meshes {string.Join(",", rs.Select(r => r.name))}");
        if (b.size.y < 1.2f || b.size.y > 2.2f) throw new Exception("hero is the wrong size " + b.size);
        foreach (var s in m.GetComponentsInChildren<SkinnedMeshRenderer>()) { s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; }
        // 00 moves him; the old standing clip only gives the fingers their resting curl
        Clips()["idle"].SampleAnimation(m, 0);
        if (m.TryGetComponent(out Animator anim)) UnityEngine.Object.DestroyImmediate(anim);
        m.AddComponent<Alive>().eyes = rs.First(r => r.sharedMaterial == Mat("eyes"));

        var body = p.GetComponent<Body>();
        body.model = m.transform;
        body.skin = m.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.sharedMaterial == Mat("body"));
        var axe = rs.First(r => r.sharedMaterial == Mat("axe"));
        body.axe = axe.transform;
        // the model in the holder is made life size; the marker is held a little smaller to suit his arms
        body.gun = Fitted("gun", p.transform, Arms.Size, "forward");
        body.heights = Heights();
        body.blobs = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Shade";
            q.transform.SetParent(p.transform, false);
            q.transform.localScale = new Vector3(.15f, .27f, 1);
            q.GetComponent<Renderer>().sharedMaterial = Mat("blob");
            q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            body.blobs[i] = q.transform;
        }
        body.jet = Pack(Find(m.transform, "upper_chest"), p.transform);

        var pl = p.GetComponent<Player>();
        var hud = p.GetComponent<Hud>();
        var f = cam.gameObject.AddComponent<FollowCam>();
        f.target = p.transform;
        f.hud = hud;
        f.body = body;
        hud.art = Tex("hud") ?? throw new Exception("no buttons picture");
        hud.player = pl;
        hud.updater = p.GetComponent<Updater>();
        pl.axe = axe;
        pl.hud = hud;
        pl.cam = f;
        pl.body = body;
        pl.marker = p.GetComponent<Marker>();
        pl.marker.body = body;
        pl.marker.cam = f;
        pl.marker.paint = p.GetComponent<Paint>();
        pl.marker.balls = Bits("Balls", "Sphere.fbx", "drop", 0);
        pl.marker.paint.wet = Mat("wet");
        pl.marker.paint.spray = Bits("Spray", "Sphere.fbx", "drop", 1.3f);
        pl.chips = Bits("Chips", "Cube.fbx", "wood", 1.2f);
        Layer(p, 2);
    }

    // dead's jetpack, worn on the back of the chest
    static Jet Pack(Transform chest, Transform root)
    {
        const float S = .66f;
        var t = Fitted("jetpack", root, S, "back");
        // its straps' inner face lies on his back, .097 behind the middle
        t.position = root.position + new Vector3(0, .715f, -.097f + .099f * S * -1 + .012f);
        t.rotation = root.rotation;
        var j = t.gameObject.AddComponent<Jet>();
        j.flames = new Transform[2];
        var cone = new Mesh { name = "flame" };
        const int n = 20, rings = 9;
        var v = new Vector3[(n + 1) * rings];
        var nor = new Vector3[v.Length];
        var uv = new Vector2[v.Length];
        var tri = new int[n * (rings - 1) * 6];
        for (int k = 0, i = 0; k < rings; k++)
            for (int a = 0; a <= n; a++, i++)
            {
                float d = k / (rings - 1f), r = .028f * Mathf.Sqrt(Mathf.Max(0, 1 - d)) * (1 + .5f * Mathf.Sin(d * Mathf.PI)), g = a * 2 * Mathf.PI / n;
                v[i] = new Vector3(Mathf.Cos(g) * r, -d * .28f, Mathf.Sin(g) * r);
                nor[i] = new Vector3(Mathf.Cos(g), -.12f, Mathf.Sin(g)).normalized;
                uv[i] = new Vector2(a / (float)n, d);
            }
        for (int k = 0, q = 0; k < rings - 1; k++)
            for (int a = 0; a < n; a++) { int i = k * (n + 1) + a; foreach (int s in new[] { i, i + 1, i + n + 1, i + 1, i + n + 2, i + n + 1 }) tri[q++] = s; }
        cone.vertices = v; cone.normals = nor; cone.uv = uv; cone.triangles = tri;
        cone.RecalculateBounds();
        AssetDatabase.CreateAsset(cone, Out + "flame.asset");
        for (int i = 0; i < 2; i++)
        {
            var o = new GameObject("Flame", typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(t, false);
            o.transform.localPosition = new Vector3((i * 2 - 1) * .082f, -.2325f, -.035f) * S;
            o.GetComponent<MeshFilter>().sharedMesh = cone;
            o.GetComponent<MeshRenderer>().sharedMaterial = Mat("flame");
            o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            o.SetActive(false);
            j.flames[i] = o.transform;
        }
        var l = new GameObject("Glow", typeof(Light)).GetComponent<Light>();
        l.transform.SetParent(t, false);
        l.transform.localPosition = new Vector3(0, -.36f, -.1f);
        l.type = LightType.Point;
        l.color = new Color(1, .55f, .2f);
        l.range = 3.2f;
        l.enabled = false;
        j.glow = l;
        j.smoke = Bits("Smoke", null, "smoke", -.06f);
        t.SetParent(chest, true);
        return j;
    }

    // small things thrown about, one by one, by the scripts
    static ParticleSystem Bits(string name, string mesh, string mat, float gravity)
    {
        var o = new GameObject(name, typeof(ParticleSystem)) { layer = 2 };
        var ps = o.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = main.playOnAwake = false;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4);
        main.startSize = new ParticleSystem.MinMaxCurve(.015f, .05f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1);
        main.startRotation3D = mesh == "Cube.fbx";
        main.gravityModifier = gravity;
        main.maxParticles = 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = ps.emission;
        e.enabled = false;
        var s = ps.shape;
        s.angle = 32;
        s.radius = .04f;
        var r = o.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Mat(mat);
        if (mesh != null) { r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Resources.GetBuiltinResource<Mesh>(mesh); return ps; }
        r.shadowCastingMode = ShadowCastingMode.Off;
        var grow = ps.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .5f, 1, 2.6f));
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1, .8f, .6f), 0), new GradientColorKey(Color.white, .25f) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(0, 1) });
        fade.color = g;
        return ps;
    }
}
