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
public static partial class Build
{
    const string G = "Assets/Game/", Out = "Assets/Game/Made/", ScenePath = G + "Forest.unity";
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Color Mist = new Color(.70f, .69f, .61f);
    static readonly Color PaintColour = new Color(1, .04f, .30f);
    static Transform world;

    public static void All()
    {
        try
        {
            AssetDatabase.Refresh();
            Library();
            Directory.CreateDirectory(Out);
            Settings();
            MakeScene();
            Shades();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) throw new Exception("no graphics, no check pictures");
            // (the cloud's machines share the work: one makes the app, the others do the checks. Without SHARE all is done here, one after another)
            string share = Environment.GetEnvironmentVariable("SHARE") ?? "";
            if (share != "app") Look();
            // "look ..." in ci/stage: only the checks and their pictures; "app": the app follows if all is right; "app wear": the same, with every picture of that part
            if (File.ReadAllText("../ci/stage").Trim().Split(' ')[0] != "app") { Debug.Log("AXE looked, not building the app yet"); EditorApplication.Exit(3); return; }
            if (wrong.Count > 0) throw new Exception("not released: " + string.Join("; ", wrong));
            if (share != "" && share != "app") { Debug.Log($"AXE share {share} is done"); EditorApplication.Exit(3); return; }
            App();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    // every drawing of ours is put into the phones' own language before anything else: what does not go into it is drawn wrong there and nowhere else
    static void Shades()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        int many = 0; var bad = new List<string>();
        string[][] sets = { new[] { "DIRECTIONAL" }, new[] { "DIRECTIONAL", "FOG_EXP2", "SHADOWS_SCREEN" }, new[] { "DIRECTIONAL", "FOG_EXP2", "VERTEXLIGHT_ON" } };
        foreach (string guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Game/Shaders" }))
        {
            var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(guid));
            var knows = new HashSet<string>(s.keywordSpace.keywordNames);
            var data = ShaderUtil.GetShaderData(s);
            for (int k = 0; k < data.SubshaderCount; k++)
                for (int p = 0; p < data.GetSubshader(k).PassCount; p++)
                    foreach (var set in sets)
                        foreach (string own in new[] { null, "SLABS" })
                        {
                            if (own != null && !knows.Contains(own)) continue;
                            var words = new List<string>();
                            foreach (string w in set) if (knows.Contains(w)) words.Add(w);
                            if (own != null) words.Add(own);
                            var made = data.GetSubshader(k).GetPass(p).CompileVariant(UnityEditor.Rendering.ShaderType.Fragment, words.ToArray(), UnityEditor.Rendering.ShaderCompilerPlatform.Vulkan, BuildTarget.Android);
                            many++;
                            foreach (var m in made.Messages) if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) bad.Add($"{s.name} [{string.Join(" ", words)}]: {m.message} at line {m.line}");
                        }
        }
        Debug.Log($"AXE drawings: {many} tried for the phone in {clock.Elapsed.TotalSeconds:0} s, {bad.Count} do not go");
        if (bad.Count > 0) throw new Exception("drawings that no phone can use: " + string.Join("; ", bad));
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

    // 00's movement: one copy for the phone, one for these check pictures (ci/move.sh unpacks them)
    static void Library()
    {
        foreach (string path in new[] { "Assets/Plugins/Android/arm64-v8a/libaxemove.so", "Assets/Plugins/x86_64/libaxemove.so" })
        {
            var p = AssetImporter.GetAtPath(path) as PluginImporter ?? throw new Exception("no " + path);
            bool phone = path.Contains("arm64");
            p.SetCompatibleWithAnyPlatform(false);
            p.SetCompatibleWithPlatform(BuildTarget.Android, phone);
            p.SetCompatibleWithEditor(!phone);
            if (phone) p.SetPlatformData(BuildTarget.Android, "CPU", "ARM64");
            else { p.SetEditorData("OS", "Linux"); p.SetEditorData("CPU", "x86_64"); }
            p.SaveAndReimport();
        }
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
        // drawn beside the game and not after it, and the rubbish swept up a little at a time. No pacing: a picture of 17 ms made it hold all of them
        // at 30 a second, then at 15, with the phone waiting half the time (log of 2 January, build 53), and it did not let go again
        PlayerSettings.Android.optimizedFramePacing = false;
        PlayerSettings.SetMobileMTRendering(and, true);
        PlayerSettings.gcIncremental = true;
        PlayerSettings.enableFrameTimingStats = true;
        // Unity leaves the phone one coarse shadow picture for everything in sight, with hard steps at its edges; so it is as in the check pictures
        var tier = UnityEditor.Rendering.EditorGraphicsSettings.GetTierSettings(BuildTargetGroup.Android, UnityEngine.Rendering.GraphicsTier.Tier3);
        tier.cascadedShadowMaps = true;
        // half as much to carry for every point of the picture, and nothing in it needs a see-through share
        tier.hdrMode = UnityEngine.Rendering.CameraHDRMode.R11G11B10;
        UnityEditor.Rendering.EditorGraphicsSettings.SetTierSettings(BuildTargetGroup.Android, UnityEngine.Rendering.GraphicsTier.Tier3, tier);
        // solid shapes are worked out here, not on the phone while he runs
        PlayerSettings.bakeCollisionMeshes = true;
        Time.fixedDeltaTime = 1f / 60;
        // some checks take the steps by hand; one that broke off once left it so, and in the next app nobody could fall
        Physics.simulationMode = SimulationMode.FixedUpdate;
        Physics.defaultSolverIterations = 12;
        Physics.defaultSolverVelocityIterations = 4;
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
        Material New(string shader) => new Material(Load<Shader>("Shaders/" + shader + ".shader"));
        Texture2D Must(string n) => Tex(n) ?? throw new Exception("no texture " + n);
        Material Shroom(Color light, float spots)
        {
            var s = New("Shroom");
            s.mainTexture = Must(key + "_diff");
            if (Tex(key + "_nor")) s.SetTexture("_BumpMap", Tex(key + "_nor"));
            s.SetColor("_Light", light);
            s.SetFloat("_Spots", spots);
            return s;
        }
        switch (key)
        {
            case "beacon": m = New("Beacon"); break;
            case "rush": m = New("Rush"); m.enableInstancing = true; break;
            case "coin": m = New("Coin"); m.mainTexture = Must("coin_diff"); m.SetTexture("_BumpMap", Must("coin_nor")); m.enableInstancing = true; break;
            case "egg": m = New("Coin"); m.mainTexture = Must("egg_diff"); m.SetTexture("_BumpMap", Must("egg_nor")); m.enableInstancing = true; break;
            case "wood": m = New("Wood"); m.SetTexture("_Noise", Noise()); break;
            case "chip": m = New("Wood"); m.SetTexture("_Noise", Noise()); m.SetFloat("_Chip", 1); break;
            case "needle": m = new Material(Shader.Find("Standard")) { color = new Color(.17f, .24f, .08f) }; m.SetFloat("_Glossiness", .2f); break;
            case "hair": m = New("Hair"); m.mainTexture = Must("hair"); break;
            case "eyes": case "mouth": m = New("Face"); m.mainTexture = Must(key); break;
            case "body": m = new Material(Shader.Find("Standard")) { mainTexture = Must("body") }; m.SetFloat("_Glossiness", .3f); break;
            case "person_1": case "person_2": case "person_3": m = New("Person"); m.mainTexture = Must(key + "_diff"); break;
            case "body_bare": m = new Material(Mat("body")) { mainTexture = Load<Texture2D>("Resources/wear/body_bare.jpg") }; break;
            case "wear_eyes": case "wear_brows": case "wear_mouth":
                m = New("Face"); m.mainTexture = Load<Texture2D>("Resources/wear/eyes_shut.png");
                // which part of the face piece the picture covers (blender/art.py)
                m.mainTextureScale = key == "wear_eyes" ? new Vector2(1, 1.25f) : key == "wear_brows" ? new Vector2(1, 2.857143f) : new Vector2(2.666667f, 2.5f);
                m.mainTextureOffset = key == "wear_eyes" ? new Vector2(0, -.15625f) : key == "wear_brows" ? new Vector2(0, -1.785714f) : new Vector2(-.833333f, 0);
                m.renderQueue = key == "wear_brows" ? 2992 : 2991;
                break;
            case "wear_cloth": case "wear_vest":
                m = new Material(Shader.Find("Standard")) { mainTexture = Load<Texture2D>("Resources/wear/top_slm-tshirt.jpg") }; m.SetFloat("_Glossiness", .15f);
                if (key == "wear_vest") { m.SetFloat("_Mode", 1); m.SetFloat("_Cutoff", .5f); m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450; }
                break;
            case "wear_sheet": case string skin when skin.StartsWith("wear_skin_"): m = new Material(Shader.Find("Standard")) { mainTexture = Must(key) }; m.SetFloat("_Glossiness", key == "wear_sheet" ? .2f : .3f); break;
            case "tiger": m = New("Fur"); m.mainTexture = Must("tiger_diff"); m.SetTexture("_BumpMap", Must("tiger_nor")); break;
            case "stain": m = New("Blood"); break;
            case "drops": m = New("Drops"); break;
            case "gun": m = New("Gun"); m.SetTexture("_Noise", Noise()); break;
            case "flash": m = New("Flash"); break;
            case "snap": m = New("Flash"); m.SetColor("_Color", new Color(.92f, .96f, 1)); m.SetColor("_Edge", new Color(.55f, .70f, 1)); m.SetFloat("_Power", 4); break;
            case "tracer": m = New("Flash"); m.SetFloat("_Line", 1); m.SetFloat("_Power", 2.2f); break;
            case "burn": m = New("Burn"); m.SetTexture("_Noise", Noise()); break;
            case "hole": m = New("Scar"); m.SetTexture("_Noise", Noise()); break;
            case "scorch": m = New("Scar"); m.SetFloat("_Kind", 1); m.SetTexture("_Noise", Noise()); break;
            case "crack": m = New("Scar"); m.SetFloat("_Kind", 2); m.SetTexture("_Noise", Noise()); break;
            case "cracked": m = New("Cracked"); m.SetTexture("_Noise", Noise()); break;
            case "crackedge": m = New("Crack"); break;
            case "dice": m = New("Dice"); break;
            case "bits": m = New("Bits"); break;
            case "dots": m = New("Spark"); break;
            case "brass": m = new Material(Shader.Find("Standard")) { color = new Color(.79f, .60f, .27f) }; m.SetFloat("_Metallic", .85f); m.SetFloat("_Glossiness", .62f); break;
            case "grit": m = new Material(Shader.Find("Standard")) { color = new Color(.34f, .29f, .22f) }; m.SetFloat("_Glossiness", .1f); break;
            case "wet": m = New("Wet"); m.mainTexture = Must("splat"); m.color = PaintColour; break;
            case "drop": m = New("Drop"); m.color = PaintColour; break;
            case "blob": m = New("Blob"); break;
            case "flame": m = New("Flame"); m.SetTexture("_Noise", Noise()); m.SetFloat("_Length", Jet.Length); break;
            case "smoke": m = New("Smoke"); m.color = new Color(1, 1, 1, .55f); m.SetTexture("_Noise", Noise()); break;
            case "spark": m = New("Spark"); m.color = new Color(1, .55f, .18f); break;
            case "ember": m = New("Spark"); break;
            case "plasma": m = New("Plasma"); m.SetTexture("_Noise", Noise()); break;
            case "spore": m = New("Spark"); break;
            case "picture": m = New("Picture"); m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Out + "pictures_diff.png"); break;
            case "weedleaf": m = New("Plant"); m.mainTexture = Must("weedleaf_diff"); m.color = new Color(.86f, .90f, .80f); m.SetFloat("_Glow", .55f); break;
            case "weedbud": m = New("Plant"); m.mainTexture = Must("weedbud_diff"); m.SetTexture("_BumpMap", Must("weedbud_nor")); m.SetFloat("_Flower", 1); m.SetFloat("_Glow", .35f); m.color = new Color(1.15f, 1.2f, 1.05f); break;
            case "shroombell": m = New("Shroom"); m.SetFloat("_Made", 1); m.SetColor("_Light", new Color(.10f, .95f, .72f) * 1.5f); break;
            case "shroomagaric": m = Shroom(new Color(1, .42f, .20f) * 1.2f, .9f); break;
            case "shroomoyster": m = Shroom(new Color(.12f, .42f, 1) * 1.6f, 0); break;
            case "shroomparasol": m = Shroom(new Color(.62f, .22f, 1) * 1.4f, .35f); break;
            case "fort_wall": case "fort_trim": case "pier_planks": case "pier_poles":
                m = New("Stone");
                m.mainTexture = Must(key + "_diff"); m.SetTexture("_BumpMap", Must(key + "_nor")); m.SetTexture("_RoughTex", Must(key + "_rough")); m.SetTexture("_MossTex", Must("ground_diff"));
                if (key.StartsWith("pier")) m.SetFloat("_Moss", .6f);
                break;
            case string shop when shop.StartsWith("shop_"): m = ShopMat(key); break;
            case string ware when ware.StartsWith("ware_"): m = WareMat(key); break;
            case string drip when drip.StartsWith("drip_"): m = DripMat(key); break;
            case string two when two.StartsWith("two_"): m = TwoMat(key); break;
            case string dn when dn.StartsWith("dn_"): m = DipMat(key); break;
            case string ml when ml.StartsWith("ml_"): m = MallMat(key); break;
            case string yard when yard.StartsWith("yard_"): m = YardMat(key); break;
            case "fir": m = New("Fir"); m.color = new Color(.86f, .92f, .90f); m.SetFloat("_Glow", .4f); m.mainTexture = Must("fir_diff"); m.SetTexture("_BumpMap", Must("fir_nor")); break;
            case "sky": m = New("Sky"); m.SetColor("_Mist", Mist); break;
            case "road":
                m = New("Road"); m.mainTexture = Must("road_diff"); m.SetTexture("_BumpMap", Must("road_nor")); m.SetTexture("_Worn", Must("road_worn_diff")); m.SetTexture("_Data", Must("road_data"));
                break;
            // (the same surface with slabs on it; what is dirty where comes from the noise of the road's stones)
            case "pave":
                m = New("Road"); m.mainTexture = Must("pave_diff"); m.SetTexture("_BumpMap", Must("pave_nor")); m.SetTexture("_Worn", Must("road_data")); m.SetTexture("_Data", Must("pave_data"));
                m.EnableKeyword("SLABS");
                break;
            case "signs": m = new Material(Shader.Find("Standard")) { mainTexture = Must("signs_diff") }; m.SetFloat("_Glossiness", .25f); break;
            case "streets": m = new Material(Shader.Find("Standard")) { mainTexture = Must("streets_diff") }; m.SetFloat("_Glossiness", .35f); break;
            case "works": m = New("Works"); m.mainTexture = Must("concrete_diff"); m.SetTexture("_BumpMap", Must("concrete_nor")); m.SetTexture("_RoughTex", Must("concrete_rough")); m.SetTexture("_Signs", Must("mway_signs")); break;
            case "signals": m = New("Signal"); m.mainTexture = Must("signals_diff"); m.SetTexture("_BumpMap", Must("signals_nor")); m.SetTexture("_RoughTex", Must("signals_rough")); break;
            case "skid": m = New("Skid"); m.mainTexture = Must("road_data"); break;
            case "clod": m = new Material(Shader.Find("Standard")) { color = new Color(.13f, .095f, .06f) }; m.SetFloat("_Glossiness", .12f); break;
            case "ground":
                m = New("Ground");
                m.mainTexture = Must("ground_diff"); m.SetTexture("_BumpMap", Must("ground_nor")); m.SetTexture("_RoughTex", Must("ground_rough"));
                m.SetTexture("_LitterTex", Must("litter_diff")); m.SetTexture("_LitterBump", Must("litter_nor"));
                m.SetColor("_Moss", new Color(.57f, .64f, .43f)); m.SetColor("_Litter", new Color(.72f, .64f, .55f));
                break;
            default:
                bool leaf = key == "fern_02" || key == "shrub_sorrel_01" || key == "grass_medium_01";
                m = New(leaf ? "Leaf" : key == "bark" ? "Bark" : "Prop");
                m.mainTexture = Must(key + "_diff");
                m.SetTexture("_BumpMap", Must(key + "_nor"));
                if (!leaf) m.SetTexture("_RoughTex", Must(key + "_rough"));
                if (key == "bark") m.color = new Color(.80f, .76f, .73f);
                if (key == "seats") { m.color = new Color(1.25f, 1.32f, 1.42f); m.SetFloat("_Screen", 1.7f); }
                if (key == "carton") m.color = new Color(1.16f, 1.22f, 1.30f);
                if (key == "grass_medium_01") m.color = new Color(1.25f, 1.3f, .95f);
                break;
        }
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, Out + key + ".mat");
        return mats[key] = m;
    }

    // smooth noise in three directions that repeats without a seam: what tears the fire and the smoke
    static Texture3D noise;
    static Texture3D Noise()
    {
        if (noise) return noise;
        const int n = 48;
        var r = new System.Random(5);
        var p = new byte[n * n * n];
        var v = new float[p.Length];
        float amp = 1;
        for (int cells = 4; cells <= 16; cells *= 2, amp *= .5f)
        {
            var g = new Vector3[cells * cells * cells];
            for (int i = 0; i < g.Length; i++) g[i] = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1).normalized;
            for (int z = 0, q = 0; z < n; z++)
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++, q++)
                    {
                        Vector3 at = new Vector3(x, y, z) * cells / n;
                        int ix = (int)at.x, iy = (int)at.y, iz = (int)at.z;
                        Vector3 f = at - new Vector3(ix, iy, iz);
                        float D(int a, int b, int c) => Vector3.Dot(g[(ix + a) % cells + cells * ((iy + b) % cells + cells * ((iz + c) % cells))], f - new Vector3(a, b, c));
                        float S(float t) => t * t * t * (t * (t * 6 - 15) + 10);
                        float u = S(f.x), w = S(f.y), k = S(f.z);
                        v[q] += amp * Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(D(0, 0, 0), D(1, 0, 0), u), Mathf.Lerp(D(0, 1, 0), D(1, 1, 0), u), w), Mathf.Lerp(Mathf.Lerp(D(0, 0, 1), D(1, 0, 1), u), Mathf.Lerp(D(0, 1, 1), D(1, 1, 1), u), w), k);
                    }
        }
        for (int i = 0; i < p.Length; i++) p[i] = (byte)Mathf.Clamp(128 + v[i] * 190, 0, 255);
        noise = new Texture3D(n, n, n, TextureFormat.R8, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
        noise.SetPixelData(p, 0);
        noise.Apply(true);
        AssetDatabase.CreateAsset(noise, Out + "noise.asset");
        return noise;
    }

    static GameObject Make(string model, Transform parent, Vector3 pos, float yaw = 0, float scale = 1, float tilt = 0)
    {
        var o = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>((model.StartsWith("two") || model.StartsWith("dn") || model.StartsWith("ml_") ? "Car/" : "Models/") + model + ".fbx"));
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
        if (model.StartsWith("clump")) return "shrub_sorrel_01";
        if (model.StartsWith("grass")) return "grass_medium_01";
        if (model.StartsWith("dry")) return "dry_branches_medium_01";
        if (model.StartsWith("fir")) return "fir";
        if (model == "ladder") return "pier_poles";
        if (model.StartsWith("shroom")) return model == "shroom_2" ? "shroomagaric" : model == "shroom_3" ? "shroomoyster" : model == "shroom_4" ? "shroomparasol" : "shroombell";
        if (model == "gun" || model == "rifle" || model == "rpg" || model == "jetpack") return "gun";
        int i = model.LastIndexOf('_');
        return i > 0 && char.IsDigit(model[model.Length - 1]) ? model.Substring(0, i) : throw new Exception("no material name in " + model);
    }

    static void MakeScene()
    {
        mats.Clear();
        Random.InitState(11);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        world = new GameObject("World").transform;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.50f, .54f, .56f);
        RenderSettings.ambientEquatorColor = new Color(.38f, .39f, .34f);
        RenderSettings.ambientGroundColor = new Color(.14f, .13f, .09f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Mist;
        RenderSettings.fogDensity = .025f;
        var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1, .90f, .76f);
        sun.intensity = 1.75f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .9f;
        sun.shadowNormalBias = .25f;
        sun.shadowBias = .03f;
        sun.transform.rotation = Quaternion.Euler(36, 205, 0);
        Mat("sky").SetVector("_SunDir", -sun.transform.forward);
        RenderSettings.skybox = Mat("sky");
        RenderSettings.sun = sun;
        Forest();
        var c = new GameObject("Camera", typeof(Camera), typeof(AudioListener), typeof(Film)) { tag = "MainCamera" }.GetComponent<Camera>();
        c.clearFlags = CameraClearFlags.Skybox;
        c.backgroundColor = Mist;
        c.fieldOfView = 52;
        c.nearClipPlane = .06f;
        c.farClipPlane = 280;
        c.allowHDR = c.allowMSAA = true;
        c.GetComponent<Film>().shader = Load<Shader>("Shaders/Film.shader");
        c.GetComponent<Film>().sun = sun.transform;
        c.gameObject.AddComponent<Lens>().shader = Load<Shader>("Shaders/Sharp.shader");
        Hero(c);
        c.transform.position = At(0, 0) + new Vector3(0, 1.6f, -3.4f);
        c.transform.LookAt(At(0, 0) + Vector3.up * 1.05f);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        int Tris(IEnumerable<MeshFilter> f) => f.Sum(m => (int)m.sharedMesh.GetIndexCount(0) / 3);
        var all = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
        Debug.Log($"AXE scene made, {Tris(all)} triangles in all, {Tris(all.Where(m => m.transform.position.magnitude < 14 && !m.name.Contains("far")))} within 14 m, {all.Length} pieces");
    }

    static void App()
    {
        EditorSceneManager.OpenScene(ScenePath);
        if (Physics.simulationMode != SimulationMode.FixedUpdate || Time.fixedDeltaTime > .02f || Time.timeScale != 1) throw new Exception("the game's physics would not run by itself");
        string apk = Environment.GetEnvironmentVariable("APK") ?? "schizo-axe.apk";
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = apk, target = BuildTarget.Android, options = BuildOptions.CompressWithLz4HC });
        Debug.Log($"AXE app {r.summary.result} {r.summary.totalErrors} errors, {r.summary.totalSize >> 20} MB");
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded || r.summary.totalErrors > 0) throw new Exception("app build failed");
    }
}
