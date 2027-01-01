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

    // one part of a gun as a mesh of its own, where it sits in the gun and at life size
    static Mesh Baked(Transform gun, string part)
    {
        var f = gun.GetComponentsInChildren<MeshFilter>().First(x => x.name.StartsWith(part));
        var m = UnityEngine.Object.Instantiate(f.sharedMesh);
        m.name = part;
        Matrix4x4 to = Matrix4x4.Scale(Vector3.one / GunSpec.All.First(g => g.model == gun.name).size) * gun.worldToLocalMatrix * f.transform.localToWorldMatrix;
        m.vertices = m.vertices.Select(v => to.MultiplyPoint3x4(v)).ToArray();
        m.normals = m.normals.Select(v => to.MultiplyVector(v).normalized).ToArray();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, Out + part + ".asset");
        return m;
    }

    static void Hero(Camera cam)
    {
        var p = new GameObject("Player", typeof(CapsuleCollider), typeof(Player), typeof(Hud), typeof(Body), typeof(Marker), typeof(Shots), typeof(Blood), typeof(Glass), typeof(Litter), typeof(Paint), typeof(Updater), typeof(Account), typeof(Wardrobe), typeof(Bombs), typeof(Delivery)) { layer = 2 };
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
        Closet(p, m.transform, body);
        var axe = rs.First(r => r.sharedMaterial == Mat("axe"));
        body.axe = axe.transform;
        // the model in the holder is made life size; the marker is held a little smaller to suit his arms
        body.guns = GunSpec.All.Select(g => Fitted(g.model, p.transform, g.size, "forward")).ToArray();
        body.world = world.GetComponent<World>();
        body.world.who = p.transform;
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
        var rush = cam.gameObject.AddComponent<Rush>();
        rush.mat = Mat("rush");
        rush.body = body;
        var speed = cam.gameObject.AddComponent<Speed>();
        speed.player = pl;
        speed.lens = cam.GetComponent<Lens>();
        hud.marks = Load<Shader>("Shaders/Mark.shader");
        hud.keyShader = Load<Shader>("Shaders/Key.shader");
        hud.keyGlow = Load<Texture2D>("Textures/hud_keys.png");
        hud.weapons = Tex("hud_weapons");
        hud.burger = Tex("hud_burger");
        hud.medium = Load<Font>("Fonts/Roboto-Medium.ttf");
        hud.strong = Load<Font>("Fonts/Roboto-Bold.ttf");
        hud.mono = Load<Font>("Fonts/DroidSansMono.ttf");
        hud.player = pl;
        hud.updater = p.GetComponent<Updater>();
        hud.account = p.GetComponent<Account>();
        var coins = hud.coins = new GameObject("Coins", typeof(Coins)).GetComponent<Coins>();
        coins.where = Load<TextAsset>("Resources/coins.txt");
        coins.gold = Mat("coin");
        coins.glints = Bits("Glints", null, "spark", .5f);
        coins.player = pl;
        coins.account = hud.account;
        var eggs = hud.eggs = coins.gameObject.AddComponent<Eggs>();
        eggs.coins = coins;
        eggs.shell = Mat("egg");
        eggs.glints = coins.glints;
        hud.holder = coins.gameObject.AddComponent<Holder>();
        hud.holder.account = hud.account;
        pl.axe = axe;
        pl.hud = hud;
        pl.world = body.world;
        pl.cam = f;
        pl.body = body;
        pl.marker = p.GetComponent<Marker>();
        pl.marker.body = body;
        pl.marker.cam = f;
        pl.marker.paint = p.GetComponent<Paint>();
        pl.marker.balls = Bits("Balls", "Sphere.fbx", "drop", 0);
        pl.marker.paint.wet = Mat("wet");
        pl.marker.paint.spray = Bits("Spray", "Sphere.fbx", "drop", 1.3f);
        var sh = pl.shots = pl.marker.shots = p.GetComponent<Shots>();
        sh.player = pl;
        sh.flash = Mat("flash"); sh.tracer = Mat("tracer"); sh.hole = Mat("hole"); sh.scorch = Mat("scorch"); sh.crack = Mat("crack"); sh.brass = Mat("brass"); sh.gun = Mat("gun");
        sh.warhead = Baked(body.guns[2], "round");
        sh.fire = Bits("Fire", null, "burn", -.12f);
        sh.smoke = Bits("Gun smoke", null, "smoke", -.03f);
        sh.dust = Bits("Dust", null, "smoke", .05f);
        sh.chips = Bits("Splinters", "Cube.fbx", "chip", 1);
        sh.grit = Bits("Grit", "Cube.fbx", "grit", 1);
        sh.embers = Bits("Fragments", null, "ember", 1);
        var bl = p.GetComponent<Blood>();
        bl.stain = Mat("stain"); bl.drop = Mat("drops");
        var gl = p.GetComponent<Glass>();
        gl.sheet = Mat("cracked"); gl.edge = Mat("crackedge"); gl.dice = Mat("dice");
        var lit = p.GetComponent<Litter>();
        lit.glass = Mat("bits"); lit.wood = Mat("chip"); lit.bark = Mat("bark"); lit.leaf = Mat("needle");
        body.boom = pl.boom = p.gameObject.AddComponent<Boomerang>();
        pl.boom.player = pl; pl.boom.dots = Mat("dots");
        pl.bombs = p.GetComponent<Bombs>();
        pl.bombs.player = pl;
        pl.bombs.plasma = Mat("plasma");
        pl.bombs.ball = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        pl.bombs.sparks = Bits("Embers", null, "ember", .5f);
        // the box he delivers: solid, as heavy as 00's cubes, and kept aside to be copied
        var box = new GameObject("Carton", typeof(BoxCollider), typeof(Rigidbody));
        Make("carton_0", box.transform, Vector3.zero);
        var body3 = box.GetComponent<Rigidbody>();
        body3.mass = Delivery.Mass;
        body3.isKinematic = true;
        body3.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        box.GetComponent<BoxCollider>().size = Vector3.one * Delivery.Edge;
        Vector3 big = Whole(box).size;
        if ((big - Vector3.one * Delivery.Edge).magnitude > .01f) throw new Exception("the box is not as big as it should be: " + big);
        box.SetActive(false);
        pl.boxes = p.GetComponent<Delivery>();
        pl.boxes.player = pl;
        pl.boxes.carton = box;
        pl.boxes.glow = Mat("beacon");
        pl.chips = Bits("Chips", "Cube.fbx", "chip", 1.2f);
        Layer(p, 2);
        MakeTiger(pl);
        MakeCar(pl);
        Crowd(pl, body);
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
        main.maxParticles = mat == "smoke" ? 700 : 400;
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
        if (mat != "smoke" && mat != "burn")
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
        if (name == "Fire" || name == "Dust" || name == "Gun smoke")
        {
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(name == "Fire" ? 1 : .6f, 0), new GradientAlphaKey(1, .08f), new GradientAlphaKey(.6f, .5f), new GradientAlphaKey(0, 1) });
            fade.color = g;
            return ps;
        }
        // lit by the fire where it leaves it
        g.SetKeys(new[] { new GradientColorKey(new Color(1, .78f, .55f), 0), new GradientColorKey(Color.white, .2f) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .1f), new GradientAlphaKey(.55f, .5f), new GradientAlphaKey(0, 1) });
        fade.color = g;
        return ps;
    }
}
