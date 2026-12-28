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
        var p = new GameObject("Player", typeof(CapsuleCollider), typeof(Player), typeof(Hud), typeof(Body), typeof(Marker), typeof(Paint), typeof(Updater), typeof(Bombs)) { layer = 2 };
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
        body.jet = Pack(p.transform);

        var pl = p.GetComponent<Player>();
        var hud = p.GetComponent<Hud>();
        var f = cam.gameObject.AddComponent<FollowCam>();
        f.target = p.transform;
        f.hud = hud;
        f.body = body;
        hud.marks = Load<Shader>("Shaders/Mark.shader");
        hud.medium = Load<Font>("Fonts/Roboto-Medium.ttf");
        hud.strong = Load<Font>("Fonts/Roboto-Bold.ttf");
        hud.mono = Load<Font>("Fonts/DroidSansMono.ttf");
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
        pl.bombs = p.GetComponent<Bombs>();
        pl.bombs.player = pl;
        pl.bombs.plasma = Mat("plasma");
        pl.bombs.ball = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        pl.bombs.sparks = Bits("Embers", null, "ember", .5f);
        pl.chips = Bits("Chips", "Cube.fbx", "wood", 1.2f);
        Layer(p, 2);
    }

    // dead's jetpack, worn on the back of the chest
    static Jet Pack(Transform root)
    {
        const float S = .66f;
        var t = Fitted("jetpack", root, S, "back");
        var j = t.gameObject.AddComponent<Jet>();
        // its straps' inner face lies on his back, .097 behind the middle
        j.seat = new Vector3(0, .715f, -.097f + .099f * S * -1 + .012f);
        t.localPosition = j.seat;
        t.localRotation = j.seatTurn;
        j.loop = Load<AudioClip>("Sound/jetpack.wav");
        // the skin of the space the fire can reach; the fire itself is worked out inside it (Flame.shader)
        var hull = new Mesh { name = "flame" };
        const int n = 16, rings = 10;
        var v = new System.Collections.Generic.List<Vector3>();
        var tri = new System.Collections.Generic.List<int>();
        for (int k = 0; k < rings; k++)
        {
            float d = k / (rings - 1f), r = Mathf.Lerp(.05f, .118f, Mathf.Sqrt(d)) * (d > .8f ? 1 - (d - .8f) * 2.2f : 1);
            for (int a = 0; a < n; a++) v.Add(new Vector3(Mathf.Cos(a * 2 * Mathf.PI / n) * r, .014f - d * (Jet.Length * 1.1f + .014f), Mathf.Sin(a * 2 * Mathf.PI / n) * r));
        }
        v.Add(v[0] - Vector3.ProjectOnPlane(v[0], Vector3.up));
        v.Add(Vector3.up * v[n * (rings - 1)].y);
        for (int a = 0; a < n; a++)
        {
            int c = (a + 1) % n, e = n * (rings - 1);
            for (int k = 0; k < rings - 1; k++) { int i = k * n; tri.AddRange(new[] { i + a, i + c, i + n + a, i + c, i + n + c, i + n + a }); }
            tri.AddRange(new[] { n * rings, c, a, n * rings + 1, e + a, e + c });
        }
        hull.SetVertices(v);
        hull.SetTriangles(tri, 0);
        hull.bounds = new Bounds(Vector3.down * Jet.Length / 2, new Vector3(1.2f, Jet.Length * 1.6f, 1.2f));
        AssetDatabase.CreateAsset(hull, Out + "flame.asset");
        j.flames = new Renderer[2];
        for (int i = 0; i < 2; i++)
        {
            var o = new GameObject("Flame", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            o.transform.SetParent(t, false);
            o.transform.localPosition = new Vector3((i * 2 - 1) * .082f, -.2325f, -.035f) * S;
            o.GetComponent<MeshFilter>().sharedMesh = hull;
            var r = j.flames[i] = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mat("flame");
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.enabled = false;
        }
        var l = new GameObject("Glow", typeof(Light)).GetComponent<Light>();
        l.transform.SetParent(t, false);
        l.transform.localPosition = new Vector3(0, -.42f, -.12f);
        l.type = LightType.Point;
        l.color = new Color(1, .698f, .341f);
        l.range = 4.6f;
        l.enabled = false;
        j.glow = l;
        j.smoke = Bits("Smoke", null, "smoke", -.05f);
        j.sparks = Bits("Sparks", null, "spark", .35f);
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
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        var air = ps.limitVelocityOverLifetime;
        air.enabled = true;
        air.limit = 1000;
        if (mat != "smoke")
        {
            // embers: short bright lines along their way, that go out
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = .022f;
            r.lengthScale = 1.5f;
            air.drag = 1.2f;
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .5f), new GradientAlphaKey(0, 1) });
            fade.color = g;
            return ps;
        }
        r.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX });
        r.maxParticleSize = 2;
        air.drag = 1.6f;
        air.multiplyDragByParticleSize = false;
        air.multiplyDragByParticleVelocity = false;
        var turn = ps.rotationOverLifetime;
        turn.enabled = true;
        turn.z = new ParticleSystem.MinMaxCurve(-.8f, .8f);
        var grow = ps.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .7f, 0, 5), new Keyframe(1, 4, 1.5f, 0)));
        // lit by the fire where it leaves it
        g.SetKeys(new[] { new GradientColorKey(new Color(1, .78f, .55f), 0), new GradientColorKey(Color.white, .2f) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .1f), new GradientAlphaKey(.55f, .5f), new GradientAlphaKey(0, 1) });
        fade.color = g;
        return ps;
    }
}
