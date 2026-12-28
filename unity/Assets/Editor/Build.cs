using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

// Puts the whole game together from code, takes check pictures, then builds the Android app.
public static class Build
{
    const string G = "Assets/Game/", Out = "Assets/Game/Made/", ScenePath = G + "Forest.unity";
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Color Mist = new Color(.76f, .64f, .47f);
    static Transform world;

    public static void All()
    {
        try
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(Out);
            Settings();
            MakeScene();
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) Pictures();
            else Debug.Log("AXE no graphics, skipping pictures");
            App();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    // Unity's own build servers call this first, then build the app themselves
    public static void Cloud()
    {
        AssetDatabase.Refresh();
        Directory.CreateDirectory(Out);
        Settings();
        MakeScene();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("AXE ready for the app build");
    }

    static void Settings()
    {
        var and = NamedBuildTarget.Android;
        PlayerSettings.companyName = "Schizodio";
        PlayerSettings.productName = "Schizo Axe";
        PlayerSettings.SetApplicationIdentifier(and, "io.schizod.axe");
        PlayerSettings.SetScriptingBackend(and, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.gpuSkinning = true;
        int n = int.TryParse(Environment.GetEnvironmentVariable("BUILD_NUMBER") ?? Environment.GetEnvironmentVariable("UCB_BUILD_NUMBER"), out int k) ? k : 1;
        PlayerSettings.Android.bundleVersionCode = n;
        PlayerSettings.bundleVersion = "0." + n;
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var input = so.FindProperty("activeInputHandler");
        if (input == null) throw new Exception("input setting not found");
        input.intValue = 0;
        so.ApplyModifiedPropertiesWithoutUndo();
        // ci/once.sh puts the permanent signature on afterwards
        PlayerSettings.Android.useCustomKeystore = false;
    }

    static T Load<T>(string path) where T : UnityEngine.Object
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(G + path);
        if (!a) throw new Exception("missing " + path);
        return a;
    }

    static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(G + "Textures/" + n + ".jpg") ?? AssetDatabase.LoadAssetAtPath<Texture2D>(G + "Textures/" + n + ".png");

    static Material Mat(string key)
    {
        if (mats.TryGetValue(key, out var m)) return m;
        if (key == "wood") { m = new Material(Shader.Find("Standard")) { color = new Color(.62f, .43f, .25f) }; m.SetFloat("_Glossiness", .15f); }
        else if (key == "hair") m = new Material(Load<Shader>("Shaders/Hair.shader")) { mainTexture = Tex("hair") };
        else if (key == "eyes" || key == "mouth") m = new Material(Load<Shader>("Shaders/Face.shader")) { mainTexture = Tex(key) };
        else if (key == "body") { m = new Material(Shader.Find("Standard")) { mainTexture = Tex("body") }; m.SetFloat("_Glossiness", .3f); }
        else
        {
            bool leaf = key == "fern_02" || key == "shrub_sorrel_01" || key == "fir_sapling_twigs";
            m = new Material(Load<Shader>(leaf ? "Shaders/Leaf.shader" : "Shaders/Prop.shader")) { mainTexture = Tex(key + "_diff") };
            if (!m.mainTexture) throw new Exception("no texture for " + key);
            m.SetTexture("_BumpMap", Tex(key + "_nor"));
            if (!leaf) m.SetTexture("_RoughTex", Tex(key + "_rough"));
            if (key == "ground") m.color = new Color(.62f, .70f, .42f);
            if (key == "bark") m.color = new Color(.80f, .76f, .73f);
            if (key == "fir_sapling_twigs") m.color = new Color(.95f, 1.1f, .8f);
        }
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, Out + key + ".mat");
        return mats[key] = m;
    }

    static GameObject Make(string model, Transform parent, Vector3 pos, float yaw = 0, float scale = 1, float tilt = 0)
    {
        var o = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Models/" + model + ".fbx"));
        foreach (var r in o.GetComponentsInChildren<Renderer>(true))
        {
            string mesh = r is SkinnedMeshRenderer s ? s.sharedMesh.name : r.GetComponent<MeshFilter>().sharedMesh.name;
            string n = r.name.Contains("__") ? r.name : mesh;
            int i = n.LastIndexOf("__");
            // a model with one mesh is named after its file
            string key = i >= 0 ? n.Substring(i + 2) : Single(model);
            r.sharedMaterials = Enumerable.Repeat(Mat(key), r.sharedMaterials.Length).ToArray();
        }
        o.transform.SetParent(parent, false);
        o.transform.position = pos;
        o.transform.rotation = Quaternion.Euler(Random.Range(-tilt, tilt), yaw, Random.Range(-tilt, tilt)) * o.transform.rotation;
        o.transform.localScale *= scale;
        return o;
    }

    static string Single(string model)
    {
        if (model == "clump") return "shrub_sorrel_01";
        int i = model.LastIndexOf('_');
        return i > 0 && char.IsDigit(model[model.Length - 1]) ? model.Substring(0, i) : throw new Exception("no material name in " + model);
    }

    static float H(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        return (Mathf.PerlinNoise(x * .09f + 40, z * .09f + 70) - .5f) * 2.4f * Mathf.Clamp01((r - 2) / 8)
             + (Mathf.PerlinNoise(x * .6f + 9, z * .6f + 3) - .5f) * .14f * Mathf.Clamp01(r / 2)
             + Mathf.Max(0, r - 26) * .22f;
    }

    static Vector3 At(float x, float z, float sink = 0) => new Vector3(x, H(x, z) - sink, z);

    static void Ground()
    {
        const int n = 160;
        const float size = 96;
        var v = new Vector3[(n + 1) * (n + 1)];
        var uv = new Vector2[v.Length];
        var t = new int[n * n * 6];
        for (int j = 0, i = 0; j <= n; j++)
            for (int k = 0; k <= n; k++, i++)
            {
                float a = k * 2f / n - 1, b = j * 2f / n - 1;
                float x = a * Mathf.Pow(Mathf.Abs(a), .35f) * size / 2, z = b * Mathf.Pow(Mathf.Abs(b), .35f) * size / 2;
                v[i] = At(x, z);
                uv[i] = new Vector2(x, z) / 2.6f;
            }
        for (int j = 0, q = 0; j < n; j++)
            for (int k = 0; k < n; k++)
            {
                int a = j * (n + 1) + k;
                foreach (int s in new[] { a, a + n + 1, a + 1, a + 1, a + n + 1, a + n + 2 }) t[q++] = s;
            }
        var m = new Mesh { name = "ground", indexFormat = IndexFormat.UInt32, vertices = v, uv = uv, triangles = t };
        m.RecalculateNormals();
        m.RecalculateTangents();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, Out + "ground.asset");
        var o = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        o.transform.SetParent(world);
        o.GetComponent<MeshFilter>().sharedMesh = o.GetComponent<MeshCollider>().sharedMesh = m;
        o.GetComponent<MeshRenderer>().sharedMaterial = Mat("ground");
        o.isStatic = true;
    }

    static void Static(GameObject o)
    {
        foreach (var t in o.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    static void Tree(float x, float z, bool far)
    {
        int k = Random.Range(0, 4);
        float s = Random.Range(.9f, 1.25f), yaw = Random.value * 360;
        var o = new GameObject("Tree");
        o.transform.SetParent(world);
        o.transform.position = At(x, z);
        Make($"trunk{k}_base", o.transform, o.transform.position, yaw, s);
        var top = new GameObject("Top").transform;
        top.SetParent(o.transform, false);
        Make($"trunk{k}_top", top, o.transform.position, yaw, s);
        for (int i = 0; i < 2; i++)
        {
            var crown = Make("fir_far", top, o.transform.position + Vector3.up * (4.6f + i * 3.6f) * s, Random.value * 360, (6.2f - i * 1.4f) * s);
            foreach (var r in crown.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = i == 0 && !far ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
        if (far) { Static(o); return; }
        var c = o.AddComponent<CapsuleCollider>();
        c.radius = .36f * s;
        c.height = 1.4f;
        c.center = Vector3.up * .3f;
        var high = top.gameObject.AddComponent<CapsuleCollider>();
        high.radius = .28f * s;
        high.height = 8;
        high.center = Vector3.up * 5;
        o.AddComponent<ChopTree>().top = top;
    }

    static void Forest()
    {
        var trees = new List<Vector2>();
        for (int i = 0; i < 6000 && trees.Count < 74; i++)
        {
            var p = Random.insideUnitCircle * 26;
            if (p.magnitude < 3.6f || Mathf.Abs(p.x) < 1.5f && p.y > 0 && p.y < 15 || trees.Any(t => Vector2.Distance(t, p) < 2.9f)) continue;
            trees.Add(p);
            Tree(p.x, p.y, false);
        }
        for (int i = 0; i < 150; i++)
        {
            float a = Random.value * 6.283f, r = Random.Range(28f, 42f);
            Tree(Mathf.Cos(a) * r, Mathf.Sin(a) * r, true);
        }
        bool Free(float x, float z, float d) => trees.All(t => Vector2.Distance(t, new Vector2(x, z)) > d);
        for (int i = 0; i < 90; i++)
        {
            var p = Random.insideUnitCircle * 38;
            if (p.magnitude < 6 || !Free(p.x, p.y, 1.2f)) continue;
            Static(Make(p.magnitude > 24 ? "fir_far" : Random.value < .5f ? "fir_a" : "fir_b", world, At(p.x, p.y, .04f), Random.value * 360, Random.Range(1.3f, p.magnitude > 24 ? 5 : 2.6f), 3));
        }
        string[] big = { "rock_moss_set_01_0", "rock_moss_set_01_3", "rock_moss_set_01_4", "dead_tree_trunk_0" };
        string[] small = { "rock_moss_set_02_0", "rock_moss_set_02_1", "rock_moss_set_02_3", "rock_moss_set_02_4" };
        for (int i = 0; i < 70; i++)
        {
            var p = Random.insideUnitCircle * 28;
            bool b = i < 16;
            if (p.magnitude < (b ? 5 : 2.4f) || !Free(p.x, p.y, b ? 2 : .8f)) continue;
            var o = Make((b ? big : small)[Random.Range(0, 4)], world, At(p.x, p.y, b ? .1f : .05f), Random.value * 360, b ? Random.Range(.5f, 1f) : Random.Range(.15f, .6f), b ? 3 : 10);
            Static(o);
            if (b)
                foreach (var f in o.GetComponentsInChildren<MeshFilter>()) { var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; c.convex = true; }
        }
        for (int i = 0; i < 520; i++)
        {
            var p = Random.insideUnitCircle * 30;
            if (p.magnitude < 1.4f || Mathf.PerlinNoise(p.x * .2f + 5, p.y * .2f + 8) < .42f || !Free(p.x, p.y, .45f)) continue;
            Static(Make("fern_02_" + (Random.value < .7f ? Random.value < .5f ? 0 : 3 : Random.Range(1, 3)), world, At(p.x, p.y, .01f), Random.value * 360, Random.Range(.7f, 1.4f), 8));
        }
        for (int i = 0; i < 170; i++)
        {
            var p = Random.insideUnitCircle * 20;
            if (p.magnitude < .8f) continue;
            var o = Make("clump", world, At(p.x, p.y), Random.value * 360, Random.Range(.8f, 1.4f), 5);
            Static(o);
            foreach (var r in o.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static AnimatorController Moves(out AnimationClip walk)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(G + "Models/hero.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
        Debug.Log("AXE clips " + string.Join(", ", clips.Select(c => $"{c.Key} {c.Value.length:0.00}s")));
        walk = clips["walk"];
        var a = AnimatorController.CreateAnimatorControllerAtPath(Out + "hero.controller");
        a.AddParameter("speed", AnimatorControllerParameterType.Float);
        var move = a.CreateBlendTreeInController("Move", out BlendTree tree);
        tree.blendParameter = "speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(clips["idle"], 0);
        tree.AddChild(walk, 1.2f);
        tree.AddChild(clips["run"], 3.4f);
        var sm = a.layers[0].stateMachine;
        var swing = sm.AddState("Swing");
        swing.motion = clips["swing"];
        sm.defaultState = move;
        var back = swing.AddTransition(move);
        back.hasExitTime = true;
        back.exitTime = .86f;
        back.duration = .14f;
        return a;
    }

    static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new Exception("no bone " + name);

    static void Hero(Camera cam)
    {
        var p = new GameObject("Player", typeof(CharacterController), typeof(Player), typeof(Hud)) { layer = 2 };
        p.transform.position = At(0, 0) + Vector3.up * .05f;
        var body = p.GetComponent<CharacterController>();
        body.height = 1.45f;
        body.radius = .27f;
        body.center = Vector3.up * .76f;
        body.stepOffset = .3f;
        var m = Make("hero", p.transform, p.transform.position);
        Vector3 toes = Find(m.transform, "toes.L").position - Find(m.transform, "toes.L").parent.position;
        toes.y = 0;
        m.transform.rotation = Quaternion.Inverse(Quaternion.LookRotation(toes.z > 0 ? Vector3.forward : Vector3.back)) * m.transform.rotation;
        var rs = m.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        Debug.Log($"AXE hero size {b.size} feet {b.min.y - p.transform.position.y:0.00} toes {toes} meshes {string.Join(",", rs.Select(r => r.name))}");
        if (b.size.y < 1.2f || b.size.y > 2.2f) throw new Exception("hero is the wrong size " + b.size);
        foreach (var s in m.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
        if (!m.TryGetComponent(out Animator anim)) anim = m.AddComponent<Animator>();
        anim.runtimeAnimatorController = Moves(out _);
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        m.AddComponent<Alive>().eyes = rs.First(r => r.sharedMaterial == Mat("eyes"));
        var axe = rs.First(r => r.sharedMaterial == Mat("axe")).transform;
        Vector3 hand = Find(m.transform, "hand.R").position;
        var head = new GameObject("AxeHead").transform;
        head.SetParent(axe, false);
        head.position = axe.GetComponent<MeshFilter>().sharedMesh.vertices.Select(axe.TransformPoint).OrderByDescending(v => (v - hand).sqrMagnitude).First();
        var pl = p.GetComponent<Player>();
        var hud = p.GetComponent<Hud>();
        var f = cam.gameObject.AddComponent<FollowCam>();
        f.target = p.transform;
        f.hud = hud;
        pl.anim = anim;
        pl.axeHead = head;
        pl.hud = hud;
        pl.cam = f;
        pl.chips = Chips();
    }

    static ParticleSystem Chips()
    {
        var o = new GameObject("Chips", typeof(ParticleSystem));
        var ps = o.GetComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = main.playOnAwake = false;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4);
        main.startSize = new ParticleSystem.MinMaxCurve(.015f, .05f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1);
        main.startRotation3D = true;
        main.gravityModifier = 1.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var e = ps.emission;
        e.enabled = false;
        var s = ps.shape;
        s.angle = 32;
        s.radius = .04f;
        var r = o.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        r.sharedMaterial = Mat("wood");
        return ps;
    }

    static void MakeScene()
    {
        mats.Clear();
        Random.InitState(11);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        world = new GameObject("World").transform;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.52f, .50f, .44f);
        RenderSettings.ambientEquatorColor = new Color(.42f, .38f, .30f);
        RenderSettings.ambientGroundColor = new Color(.15f, .14f, .09f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Mist;
        RenderSettings.fogDensity = .042f;
        var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1, .78f, .52f);
        sun.intensity = 2.3f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .88f;
        sun.shadowNormalBias = .3f;
        sun.transform.rotation = Quaternion.Euler(34, 212, 0);
        Ground();
        Forest();
        var c = new GameObject("Camera", typeof(Camera), typeof(AudioListener), typeof(Film)) { tag = "MainCamera" }.GetComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Mist;
        c.fieldOfView = 52;
        c.nearClipPlane = .08f;
        c.farClipPlane = 70;
        c.allowHDR = c.allowMSAA = true;
        c.GetComponent<Film>().shader = Load<Shader>("Shaders/Film.shader");
        Hero(c);
        c.transform.position = At(0, 0) + new Vector3(0, 1.6f, -3.4f);
        c.transform.LookAt(At(0, 0) + Vector3.up * 1.05f);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        int tri = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Sum(m => (int)m.sharedMesh.GetIndexCount(0) / 3);
        Debug.Log($"AXE scene made, {tri} triangles in the whole forest");
    }

    static void Pictures()
    {
        string dir = Environment.GetEnvironmentVariable("SHOTS") ?? "shots";
        Directory.CreateDirectory(dir);
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 30;
        var cam = Camera.main;
        var hero = UnityEngine.Object.FindFirstObjectByType<Alive>().gameObject;
        var clips = AssetDatabase.LoadAllAssetsAtPath(G + "Models/hero.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
        Vector3 at = hero.transform.parent.position;
        void Shot(string name, string clip, float t, Vector3 from, float up)
        {
            clips[clip].SampleAnimation(hero, t);
            // the editor does not move skinned bodies between pictures, so photograph a frozen copy of the pose
            var frozen = new List<GameObject>();
            foreach (var skin in hero.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var pose = new Mesh();
                skin.BakeMesh(pose, true);
                var copy = new GameObject("pose", typeof(MeshFilter), typeof(MeshRenderer));
                copy.transform.SetParent(skin.transform, false);
                copy.GetComponent<MeshFilter>().sharedMesh = pose;
                copy.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                frozen.Add(copy);
                skin.enabled = false;
            }
            cam.transform.position = at + from;
            cam.transform.LookAt(at + Vector3.up * up);
            var rt = new RenderTexture(1280, 592, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 592, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 592), 0, 0);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            foreach (var copy in frozen) UnityEngine.Object.DestroyImmediate(copy);
            foreach (var skin in hero.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.enabled = true;
        }
        Shot("1-play", "idle", 0, new Vector3(0, 1.6f, -3.4f), 1.05f);
        Shot("2-front", "walk", .3f, new Vector3(.9f, 1.2f, 2.6f), .85f);
        Shot("3-swing", "swing", 13f / 30, new Vector3(1.9f, 1.3f, 1.9f), .8f);
        Shot("4-run", "run", .5f, new Vector3(-2.6f, 1.1f, .6f), .8f);
        Shot("5-up", "idle", 0, new Vector3(0, .5f, -3.2f), 2.4f);
        Debug.Log("AXE pictures done");
    }

    static void App()
    {
        EditorSceneManager.OpenScene(ScenePath);
        string apk = Environment.GetEnvironmentVariable("APK") ?? "schizo-axe.apk";
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = apk, target = BuildTarget.Android, options = BuildOptions.CompressWithLz4HC });
        Debug.Log($"AXE app {r.summary.result} {r.summary.totalErrors} errors, {r.summary.totalSize >> 20} MB");
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("app build failed");
    }
}
