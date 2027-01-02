using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Before the app is built: runs the real scripts in the made scene, photographs them, and measures feet, hands and ragdoll.
public static partial class Build
{
    static string shots;
    static Camera eye;
    static Body him;
    static Alive alive;
    const float Tick = 1f / 60;

    static float face;
    static bool shoved;
    // what would make a build not worth releasing
    static readonly List<string> wrong = new List<string>();
    // how many times something was checked: as many on the way to an app as with all the pictures
    static int needs;
    static void Need(bool good, string what) { needs++; if (good) return; wrong.Add(what); Debug.LogError("AXE WRONG " + what); }

    // some steps of the real movement with everything on top, as in the game: the stick ahead by this much, and the buttons
    static float beat = Tick;
    static void Play(int steps, float stick = 0, bool sprint = false, bool jump = false, bool swing = false, Action<int> each = null, bool throws = false)
    {
        for (int i = 0; i < steps; i++)
        {
            each?.Invoke(i);
            if (!him.Down)
            {
                him.moves.Ask(new Vector2(0, stick), face, 0, sprint, him.armed, jump, swing, 0);
                if (throws) him.moves.Throw();
                World.Main.Fill(him.moves.At, him.moves);
                World.Main.Ladders(him.moves.At, him.flight.Airborne);
                Vector3 was = him.moves.At;
                him.moves.Step(beat);
                shoved = who.Keep(him.moves, was);
                who.boxes.Follow(beat);
                him.flight.Read(him.moves);
                him.swing.Read(him.moves, out _);
                him.transform.SetPositionAndRotation(him.moves.At, Quaternion.Euler(0, him.moves.Yaw, 0));
            }
            Physics.SyncTransforms();
            him.Pose(beat);
            World.Main.stir.Tick(him.transform, beat);
            alive.Swing(beat);
        }
    }

    // the bomb and the sparks and smoke, which the editor does not move by itself
    static Player who;
    static void Loose(int steps, Vector3 speed)
    {
        for (int i = 0; i < steps; i++)
        {
            if (him.flight.thrust) him.jet.Bits(speed, Tick);
            who.bombs.Tick(Tick);
            var bl = who.GetComponent<Blood>();
            bl.Ready();
            bl.Tick(Tick);
            who.shots.Tick(Tick);
            if (Litter.Main) Litter.Main.Tick(Tick);
            if (Glass.Main) Glass.Main.Tick(Tick);
            foreach (var ps in new[] { him.jet.smoke, him.jet.sparks, who.bombs.sparks, who.shots.fire, who.shots.smoke, who.shots.dust, who.shots.chips, who.shots.grit, who.shots.embers, bl.drops, bl.mist }) ps.Simulate(Tick, false, false, false);
        }
    }

    // the jetpack stays on his back: where it is on the shirt, and that it faces the way his back does
    static float worstDrift, worstLean;
    static void Worn(string when)
    {
        float d = him.jet.Drift() * 1000, lean = Vector3.Angle(him.jet.transform.up, Ik.Find(him.model, "neck").position - Ik.Find(him.model, "chest").position);
        worstDrift = Mathf.Max(worstDrift, d); worstLean = Mathf.Max(worstLean, lean);
        Debug.Log($"AXE jetpack {when}: the shirt under it moved {d:0.0} mm, it leans {lean:0} degrees from his spine");
    }

    // Everything that grows is handed to one camera for one picture; the editor would pile it up, so each picture has a camera of its own.
    static string heaviest;
    static int most;
    static bool few;
    static readonly HashSet<string> Always = new HashSet<string> { "01-play", "31-account-out", "31-account-wallets", "34-panel", "44-inside", "62-hall", "91-person-1", "99-rocket", "93-sit-quarter", "94-run-2", "99-ride-play" };
    static bool Wanted(string name) => !few || Always.Contains(name);
    static Texture2D Photo(int w, int h, Action after = null)
    {
        var cam = UnityEngine.Object.Instantiate(eye);
        cam.tag = "Untagged";
        World.Main.Draw(cam);
        if (World.Main.greens.Tris > most) { most = World.Main.greens.Tris; heaviest = $"{most} triangles of {World.Main.greens.Drawn} plants at most in a picture"; }
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = smooth };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        after?.Invoke();
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(cam.gameObject);
        // (hundreds of pictures are taken: what each was drawn in goes at once)
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        return tex;
    }

    // the screen with its buttons, as large as a phone's
    static void Screen(string name, string[] held, Vector2? thumb, Vector2 stick, int w = 2400, int h = 1080, float dpi = 420)
    {
        eye.fieldOfView = 52;
        eye.transform.position = him.transform.position + him.transform.rotation * new Vector3(0, 1.6f, -3.4f);
        eye.transform.LookAt(him.transform.position + Vector3.up * 1.05f);
        // (without a picture the buttons are still drawn, in case that goes wrong)
        if (!Wanted(name)) { var blank = RenderTexture.GetTemporary(w, h); RenderTexture.active = blank; who.hud.Paint(w, h, dpi, held, thumb, stick); RenderTexture.active = null; RenderTexture.ReleaseTemporary(blank); return; }
        File.WriteAllBytes(Path.Combine(shots, name + ".jpg"), Photo(w, h, () => who.hud.Paint(w, h, dpi, held, thumb, stick)).EncodeToJPG(92));
    }

    // how many points of the axe are inside his head (a ball as wide as his skull, from its back) or his body
    static Vector3 skull;
    static float skullSize;
    static int InFace()
    {
        Transform head = Ik.Find(him.model, "head");
        Quaternion turn = Quaternion.Inverse(him.moves.Turn(Moves.Head));
        if (skullSize == 0)
        {
            var mesh = him.skin.sharedMesh;
            int bone = Array.IndexOf(him.skin.bones, head);
            var b = new Bounds();
            bool any = false;
            Matrix4x4 to = head.localToWorldMatrix * mesh.bindposes[bone];
            Vector3[] v = mesh.vertices;
            BoneWeight[] w = mesh.boneWeights;
            for (int i = 0; i < v.Length; i++)
            {
                if (w[i].boneIndex0 != bone) continue;
                Vector3 p = turn * (to.MultiplyPoint3x4(v[i]) - head.position);
                if (any) b.Encapsulate(p); else { b = new Bounds(p, Vector3.zero); any = true; }
            }
            skullSize = Mathf.Min(b.extents.x, b.extents.y) * .9f;
            skull = new Vector3(b.center.x, b.center.y, b.min.z + b.extents.x);
            Debug.Log($"AXE head {b.size} round {b.center}, checked as a ball of {skullSize:0.00}");
        }
        int n = 0;
        Vector3 hip = Ik.Find(him.model, "hips").position, spine = Ik.Find(him.model, "neck").position - hip;
        foreach (var v in him.axe.GetComponent<MeshFilter>().sharedMesh.vertices)
        {
            Vector3 p = him.axe.TransformPoint(v), q = p - hip;
            q -= spine * Mathf.Clamp01(Vector3.Dot(q, spine) / spine.sqrMagnitude);
            if ((turn * (p - head.position) - skull).magnitude < skullSize || q.magnitude < .08f) n++;
        }
        return n;
    }

    static void Stand(float x, float z, float yaw) => Stand(new Vector3(x, H(x, z), z), yaw);
    static void Stand(Vector3 at, float yaw)
    {
        face = yaw;
        World.Main.Fill(at, him.moves);
        him.moves.Place(at, yaw);
        him.transform.SetPositionAndRotation(him.moves.At, Quaternion.Euler(0, yaw, 0));
        Physics.SyncTransforms();
    }

    static void Shot(string name, Vector3 from, Vector3 at, float fov = 40, int w = 960, int h = 444)
    {
        if (!Wanted(name)) return;
        eye.fieldOfView = fov;
        eye.transform.position = from;
        eye.transform.LookAt(at);
        var tex = Frozen(() => Photo(w, h));
        File.WriteAllBytes(Path.Combine(shots, name + ".jpg"), tex.EncodeToJPG(90));
        UnityEngine.Object.DestroyImmediate(tex);
    }
    // what this program holds of the machine's memory
    static int Held()
    {
        try { foreach (string l in File.ReadLines("/proc/self/status")) if (l.StartsWith("VmRSS")) return int.Parse(new string(l.Where(char.IsDigit).ToArray())) / 1024; } catch (IOException) { }
        return 0;
    }
    static Texture2D Frozen(Func<Texture2D> photo)
    {
        // the editor does not move skinned bodies between pictures, so photograph a frozen copy of the pose
        var frozen = new List<GameObject>();
        var skins = alive.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled).Concat(Person.all.Where(p => p && p.skin.enabled).SelectMany(p => p.GetComponentsInChildren<SkinnedMeshRenderer>())).Concat(who.tiger ? who.tiger.GetComponentsInChildren<SkinnedMeshRenderer>() : new SkinnedMeshRenderer[0]).ToArray();
        foreach (var skin in skins)
        {
            var pose = new Mesh();
            skin.BakeMesh(pose, true);
            var copy = new GameObject("pose", typeof(MeshFilter), typeof(MeshRenderer));
            copy.transform.SetParent(skin.transform, false);
            copy.GetComponent<MeshFilter>().sharedMesh = pose;
            copy.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            var dots = new MaterialPropertyBlock();
            skin.GetPropertyBlock(dots);
            copy.GetComponent<MeshRenderer>().SetPropertyBlock(dots);
            copy.GetComponent<MeshRenderer>().forceRenderingOff = skin.forceRenderingOff;
            frozen.Add(copy);
            skin.enabled = false;
        }
        var tex = photo();
        foreach (var copy in frozen) { UnityEngine.Object.DestroyImmediate(copy.GetComponent<MeshFilter>().sharedMesh); UnityEngine.Object.DestroyImmediate(copy); }
        foreach (var skin in skins) skin.enabled = true;
        return tex;
    }
    // seen from a side of him: right, up, forward
    static void Shot(string name, float x, float y, float z, float up, float fov = 40, int w = 960, int h = 444)
    {
        Transform t = him.transform;
        Shot(name, t.position + t.rotation * new Vector3(x, y, z), t.position + Vector3.up * up, fov, w, h);
    }
    static void Close(string name, Vector3 at, float x, float y, float z, float fov = 24) => Shot(name, at + him.transform.rotation * new Vector3(x, y, z), at, fov, 480, 444);

    // the attack button with each thing he can hold
    static void Button()
    {
        Stand(0, 0, 0);
        Play(20);
        string[] what = { "axe", "marker", "rifle", "rocket", "fists" };
        for (int k = 0; k < 5; k++)
        {
            him.bare = k == 4;
            him.Take(k == 0 || k == 4 ? -1 : k - 1);
            him.axe.GetComponent<Renderer>().enabled = k == 0;
            Play(30);
            Need(who.Weapon == k, "the attack button shows the wrong weapon for " + what[k]);
            Screen("30-button-" + what[k], k == 2 ? new[] { "square" } : new string[0], null, Vector2.zero);
        }
        him.bare = false;
        Weapon(false);
        Play(20);
        foreach (var (w, h, dpi) in new[] { (2400, 1080, 420f), (1600, 720, 280f), (2560, 1600, 300f) })
            for (int i = 0; i < Hud.Verbs.Length; i++) Need(who.hud.Middle(i, w, h, dpi) == Hud.Verbs[i], $"on a screen of {w} by {h} a finger on {Hud.Verbs[i]} finds {who.hud.Middle(i, w, h, dpi)}");
        // the menu: shut only its round button is there, open the wardrobe lies in it
        foreach (var (w, h, dpi) in new[] { (2400, 1080, 420f), (1600, 720, 280f), (2560, 1600, 300f) })
        {
            who.hud.Menu = false;
            Need(who.hud.InMenu(0, w, h, dpi) == "menu" && who.hud.InMenu(2, w, h, dpi) != "closet" && who.hud.InMenu(1, w, h, dpi) != "account", $"on a screen of {w} by {h} the shut menu is not shut");
            who.hud.Menu = true;
            Need(who.hud.InMenu(0, w, h, dpi) == "menu" && who.hud.InMenu(2, w, h, dpi) == "closet", $"on a screen of {w} by {h} the wardrobe is not in the menu: {who.hud.InMenu(2, w, h, dpi)}");
        }
        Screen("30-menu", new string[0], null, Vector2.zero);
        who.hud.Menu = false;
        Screen("30-keys-rest", new string[0], null, Vector2.zero);
        Screen("30-keys-held", new[] { "cross", "triangle", "square", "circle", "weapon" }, null, Vector2.zero);
        Weapon(true);
        int mag = him.sim.mag;
        him.sim.mag = 0;
        Screen("30-keys-empty", new string[0], null, Vector2.zero);
        him.sim.mag = mag;
        Weapon(false);
        SignIn();
    }

    // stands in for Privy: nobody signed in from last time; the first try fails, the second one works
    class Pretend : Account.ILogin
    {
        int tries;
        public System.Threading.Tasks.Task<Account.Who> Back() => System.Threading.Tasks.Task.FromResult<Account.Who>(null);
        public System.Threading.Tasks.Task<Account.Who> In() => System.Threading.Tasks.Task.FromResult(++tries == 1 ? throw new System.Exception("POST wallets: 400 HTTP/1.1 400 Bad Request") : new Account.Who { id = "did:privy:check", solana = "So1anaSo1anaSo1anaSo1anaSo1anaSo1anaSo1ana1", starknet = "0x0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcde" });
        public void Out() { }
        public System.Threading.Tasks.Task<string> Token() => System.Threading.Tasks.Task.FromResult("his token");
    }

    static void SignIn()
    {
        var a = who.GetComponent<Account>();
        var before = Account.Make;
        who.hud.Menu = true;
        Account.Make = () => new Pretend();
        a.Begin();
        Need(a.At == Account.Step.Out, "no sign-in button for a new player: " + a.At);
        Screen("31-account-out", new string[0], null, Vector2.zero);
        a.Tap();
        Need(a.At == Account.Step.Failed, "a failed sign-in says " + a.At);
        Screen("31-account-failed", new string[0], null, Vector2.zero);
        a.Tap();
        Need(a.At == Account.Step.In && a.Me != null, "signing in says " + a.At);
        Screen("31-account-in", new string[0], null, Vector2.zero);
        // the newest build's number as GitHub tells it, both ways the game asks
        for (int k = 0; k < 2; k++)
        {
            using var r = Updater.Ask(k);
            var go = r.SendWebRequest();
            for (int t = 0; t < 200 && !go.isDone; t++) System.Threading.Thread.Sleep(100);
            Debug.Log($"AXE newest build, asked way {k}: {Updater.Told(r)} ({r.responseCode} {r.error})");
            if (k == 1 || r.responseCode > 0) Need(Updater.Told(r) >= 28, "the game would not hear of a new build");
        }
        // the coins: numbers as the two chains write them, and one that does not answer
        Need(Purse.ReadAxe("{\"result\":{\"value\":[{\"tokenAmount\":{\"amount\":\"1234567890000\",\"uiAmount\":1234567.89}},{\"tokenAmount\":{\"amount\":\"1000000\"}}]}}") == 1234568.89, "AXE is counted wrong");
        Need(Purse.ReadAxe("{\"result\":{\"value\":[]}}") == 0, "no AXE is not nothing");
        Need(Purse.Say(Purse.ReadSchizodio("{\"result\":[\"0x1bc16d674ec80000\",\"0x0\"]}")) == "2", "SCHIZODIO is counted wrong");
        Need(Purse.Say(1234568.89) == "1,234,568" && Purse.Say(12.349) == "12.34" && Purse.Say(0) == "0", "the numbers are written wrong");
        bool told = false;
        try { Purse.ReadSchizodio("{\"error\":1}"); } catch (Exception) { told = true; }
        Need(told, "no answer looks like an empty wallet");
        var (axe, schizodio) = (Account.AxeOf, Account.SchizodioOf);
        Account.AxeOf = _ => System.Threading.Tasks.Task.FromResult(1234568.89);
        Account.SchizodioOf = _ => System.Threading.Tasks.Task.FromException<double>(new Exception("nobody answers"));
        Need(who.hud.InMenu(1, 2400, 1080, 420) == "account", "the wallets are not in the menu");
        a.Tap();
        Need(a.Open && a.Axe == "1,234,568" && a.Schizodio == "?", $"the wallets say {a.Axe} and {a.Schizodio}");
        Screen("31-account-wallets", new string[0], null, Vector2.zero);
        a.Tap();
        Need(!a.Open && a.At == Account.Step.In, "the wallets do not close");
        a.Tap();
        a.Leave();
        Need(a.At == Account.Step.In, "one tap signs him out");
        a.Leave();
        Need(a.At == Account.Step.Out && a.Me == null && !a.Open, "two taps do not sign him out: " + a.At);
        (Account.AxeOf, Account.SchizodioOf) = (axe, schizodio);
        Account.Make = before;
        who.hud.Menu = false;
    }

    static void Weapon(bool gun)
    {
        him.Take(gun ? 0 : -1);
        him.axe.GetComponent<Renderer>().enabled = !gun;
    }

    static void Look()
    {
        shots = Environment.GetEnvironmentVariable("SHOTS") ?? "shots";
        Directory.CreateDirectory(shots);
        Film.Shadows();
        QualitySettings.lodBias = 1.6f;
        eye = Camera.main;
        him = UnityEngine.Object.FindFirstObjectByType<Body>();
        alive = UnityEngine.Object.FindFirstObjectByType<Alive>();
        who = him.GetComponent<Player>();
        him.Setup();
        Debug.Log("AXE right hand: " + him.arms.Hands.Map(1));
        Weapon(false);

        Stand(0, 0, 0);
        Play(40);
        // the parts do not need each other, so that one can be looked at while it is being made ("look guns desk" in ci/stage). An app is only
        // released after the checks of all of them. A picture takes the cloud machine over a second and there are hundreds, so on the way to an app
        // only a few are taken; "look all" takes every one, and follows each release.
        string stage = File.ReadAllText("../ci/stage").Trim();
        bool app = stage.Split(' ')[0] == "app";
        var parts = stage == "look all" ? new string[0] : stage.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
        if (parts.Contains("time")) { Slow(); return; }
        foreach (string p in parts) if (!Parts.ContainsKey(p)) throw new Exception("no part is called " + p);
        var calm = Physics.simulationMode;
        Debug.Log($"AXE parts: {Parts.Count} in all");
        string share = Environment.GetEnvironmentVariable("SHARE") ?? "";
        foreach (var part in Parts)
        {
            if (share != "" && share != ShareOf(part.Key)) continue;
            // an app always has all the checks; the parts named after it also get all their pictures
            if (!app && parts.Length > 0 && !parts.Contains(part.Key)) continue;
            few = app && !parts.Contains(part.Key);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            // the parked car stands in the lane that the tiger and he run along: it is there only where it is wanted
            who.car = who.cars.Length > 0 ? who.cars[0] : who.car;
            foreach (var c in who.cars.Skip(1)) c.gameObject.SetActive(part.Key is "first" or "van");
            if (who.car) who.car.gameObject.SetActive(part.Key is "first" or "fine" or "button" or "car" or "sit" or "road" or "boot" or "mway");
            // one that breaks off does not keep the others from being looked at; there is no app then either
            try { part.Value(); } catch (Exception e) { Debug.LogException(e); Need(false, $"part {part.Key} broke off: {e.Message}"); Physics.simulationMode = calm; Player.Main = null; }
            int held = Held();
            UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate();
            Debug.Log($"AXE part {part.Key} took {clock.Elapsed.TotalSeconds:0} s, {held} MB held, {Held()} after tidying");
        }
        foreach (var c in who.cars) c.gameObject.SetActive(true);
        Need(worstDrift < 40 && worstLean < 30, "the jetpack moves about on his back");
        Debug.Log("AXE " + heaviest);
        Debug.Log($"AXE checked {needs} times, {Directory.GetFiles(shots).Length} pictures");
    }

    // which of the cloud's eight machines looks at a part: about as long for each, and the last has whatever is not named here
    static string ShareOf(string part) => part switch
    {
        "speed" => "1", "shop" or "eggs" => "2", "king" or "tiger" or "mway" => "3", "street" or "shopsa" => "4", "shopsb" or "shopsc" => "5",
        "shopsd" or "ware" or "car" or "rush" => "6", "two" or "dippin" or "hills" or "desk" or "coins" or "road" => "7", _ => "8",
    };

    static readonly Dictionary<string, Action> Parts = new Dictionary<string, Action>
    {
        ["online"] = Lines, ["haul"] = Hauled, ["van"] = Vanned, ["yard"] = Yarded, ["two"] = Corner_, ["dippin"] = Dipped, ["king"] = Kinged, ["street"] = Streeted, ["shopsa"] = () => Shopped(0, 3), ["shopsb"] = () => Shopped(3, 6), ["shopsc"] = () => Shopped(6, 9), ["shopsd"] = () => Shopped(9, 11), ["level"] = Level, ["first"] = First, ["fine"] = Finer, ["button"] = Button, ["hills"] = Hills, ["feet"] = Soles, ["swings"] = Swings, ["marker"] = Marked, ["guns"] = Guns, ["air"] = Air, ["falls"] = Falls,
        ["plants"] = Plants, ["shop"] = Dispensary, ["desk"] = Desk, ["ware"] = Stored, ["store"] = Dressed, ["fort"] = Walls, ["heights"] = Heights, ["brush"] = Brushed, ["wear"] = Worn, ["tiger"] = Tigers, ["shove"] = Shoved, ["view"] = Views, ["road"] = Ways, ["coins"] = Found, ["eggs"] = Hunted, ["rush"] = Rushes, ["car"] = Drives, ["speed"] = Swift, ["sit"] = Sits, ["boot"] = Booted, ["mway"] = Highway, ["splat"] = Splats, ["boom"] = Thrown, ["glass"] = Panes, ["chop"] = Chopped,
    };

    static void First()
    {
        Transform t = him.transform;
        Worn("standing");
        Debug.Log("AXE hand at first: " + him.arms.Where);
        Shot("01-play", 0, 1.6f, -3.4f, 1.05f, 52, 1280, 592);
        Shot("02-front", .9f, 1.1f, 2.4f, .8f);
        Vector3 fist = him.arms.RightHand.position;
        Close("03-axe-a", fist, .7f, .1f, .35f);
        Close("04-axe-b", fist, .1f, .25f, .75f);
        Close("05-axe-c", fist, -.35f, -.5f, .35f);
        Shot("06-treetops", t.position + new Vector3(0, .5f, -3.2f), t.position + new Vector3(0, 5, 6), 60, 1280, 592);
        Shot("07-tops-close", t.position + new Vector3(0, 9, -2), t.position + new Vector3(4, 10.5f, 14), 45, 1280, 592);
        Shot("08-above", t.position + new Vector3(0, 16.5f, -6), t.position + new Vector3(0, 12, 20), 52, 1280, 592);
        Shot("09-floor", t.position + new Vector3(0, .9f, -1), t.position + new Vector3(1.2f, 0, 2.2f), 52, 1280, 592);
    }

    // feet: every sole's gap to the real ground, standing about on slopes and in all moves
    static void Soles()
    {
        Transform t = him.transform;
        Weapon(false);
        foreach (string clip in new[] { "stand", "walk", "jog", "sprint" })
        {
            float worst = 0, sum = 0, deep = 0, slide = 0;
            int n = 0, face = 0;
            float lift = 0;
            for (int s = 0; s < 6; s++)
            {
                Stand(-9 + s * 3.4f, s * 2.7f - 7, s * 67);
                float stick = clip == "stand" ? 0 : clip == "walk" ? .56f : 1;
                Play(40, stick, clip == "sprint");
                var was = new Vector3?[2];
                var trees = UnityEngine.Object.FindObjectsByType<ChopTree>(FindObjectsSortMode.None);
                for (int k = 0; k < 60; k++)
                {
                    Play(1, stick, clip == "sprint");
                    if (k % 2 == 0) face = Mathf.Max(face, InFace());
                    // running flat into a tree, his shoe tips touch its roots: that says nothing about the ground
                    bool trunk = trees.Any(x => Vector3.ProjectOnPlane(x.transform.position - him.transform.position, Vector3.up).magnitude < x.thick + .75f);
                    for (int i = 0; i < 2; i++)
                    {
                        // against a trunk or a rock he is pushed aside, feet and all
                        if (!him.moves.Planted(i) || shoved || trunk) { was[i] = null; continue; }
                        // a foot that stands: how far it is off the real ground, and whether it slides
                        float g = him.feet.SoleGap(i) * 1000;
                        Vector3 ball = him.arms == null ? Vector3.zero : Ik.Find(him.model, i == 0 ? "toes.L" : "toes.R").position;
                        if (was[i] is Vector3 w) slide = Mathf.Max(slide, new Vector2(ball.x - w.x, ball.z - w.z).magnitude * 1000);
                        was[i] = ball;
                        if (g > 900) continue;
                        if (g < -60) Debug.Log($"AXE foot {g:0} mm deep at {him.transform.position}, in {(Physics.Raycast(ball + Vector3.up * .5f, Vector3.down, out var what, 2, Feet.World) ? what.collider.name + ' ' + what.point.y : "")}, ground {H(ball.x, ball.z):0.00}");
                        worst = Mathf.Max(worst, g); deep = Mathf.Min(deep, g); sum += Mathf.Abs(g); n++;
                        if (clip == "stand") lift = Mathf.Max(lift, him.feet.SoleLift(i) * 1000);
                    }
                }
            }
            Debug.Log($"AXE feet {clip}: a standing foot is {sum / Mathf.Max(1, n):0.0} mm from the ground on average, highest {worst:0.0}, deepest {deep:0.0}, slides {slide:0.0} mm in a step at most{(clip == "stand" ? $", heel or ball at most {lift:0.0} up" : "")}; {face} points of the axe in him");
            Need(face == 0, "the axe goes through him: " + clip);
            Need(n > 0 && sum / Mathf.Max(1, n) < 6, "feet off the ground: " + clip);
        }
        Stand(-5.6f, 1.3f, 67);
        Play(40);
        Close("10-feet", t.position + Vector3.up * .08f, .7f, .22f, .5f, 34);
        Stand(0, -6, 0);
        Play(60, .56f);
        Shot("11-walk", -2.4f, 1.1f, .5f, .8f);
        Play(50, 1);
        Shot("11-jog", 1.5f, 1, 1.9f, .8f);
        for (int k = 0; k < 5; k++) { Play(k == 0 ? 50 : 4, 1, true); Shot($"12-sprint-{k}", -2.2f, .9f, .4f, .75f, 40, 480, 444); }
        Shot("11-run", -2.4f, 1.1f, .5f, .8f);
        Shot("12-run-back", .5f, 1.4f, -2.2f, .9f);
        for (int k = 0; k < 6; k++) { Play(7, 1, true); Worn("sprinting"); }
        Close("12-pack-run", t.position + Vector3.up * .72f, .5f, .15f, -1.1f, 40);
        Screen("28-screen-axe", new[] { "cross" }, new Vector2(430, 760), new Vector2(.5f, .7f));
    }

    // the swing, both ways, at its four key places
    static void Swings()
    {
        Weapon(false);
        for (int c = 0; c < 2; c++)
        {
            if (c == 0) Stand(0, 0, 0); else Play(60);
            var s = him.swing;
            int step = 0, name = 0;
            float bend = 0;
            var stage = Swing.Stage.Rest;
            Play(1, swing: true);
            do
            {
                Play(1);
                bend = Mathf.Max(bend, him.arms.Hands.Bend(1));
                bool end = s.stage != stage;
                stage = s.stage;
                if (end && stage != Swing.Stage.Rest) Close($"13-{(s.chop ? "chop" : "sweep")}-fist{(int)stage}", him.arms.RightHand.position, .45f, .25f, .6f);
                if (end && stage != Swing.Stage.Rest && stage != Swing.Stage.Wind || stage == Swing.Stage.Strike && Mathf.Abs(s.t - .12f) < Tick * .6f) Shot($"13-{(s.chop ? "chop" : "sweep")}-{++name}", 1.5f, 1.3f, 1.9f, .8f, 40, 480, 444);
            } while (s.On && ++step < 200);
            Debug.Log($"AXE swing {(c == 0 ? "chop" : "sweep")} {step} ticks, wrist bent {bend:0} at most");
        }
    }

    static void Marked()
    {
        Transform t = him.transform;
        Weapon(true);
        Stand(0, 0, 0);
        him.look = Vector3.forward;
        him.sim.Draw();
        Play(90, each: i => him.sim.Tick(false, false, false, 0, out _));
        Shot("14-gun-low", .9f, 1.1f, 2.2f, .75f);
        Play(70, each: i => him.sim.Tick(false, true, false, 0, out _));
        Worn("aiming");
        Close("15-pack-aim", t.position + Vector3.up * .72f, .3f, .3f, -1.1f, 40);
        Screen("29-screen-gun", new[] { "aim", "square" }, null, Vector2.zero);
        Shot("15-gun-aim-front", .9f, 1.1f, 2.0f, .8f);
        Shot("16-gun-aim-side", 2, .9f, .3f, .8f);
        Close("17-gun-grip", him.arms.RightHand.position, .6f, .1f, .35f);
        Close("18-gun-fore", him.arms.Hands.Hand(0).position, -.6f, .05f, .5f);
        Shot("19-gun-camera", t.position + new Vector3(.42f, 1.15f, -1.75f), t.position + new Vector3(.42f, 1.15f, 10), 39, 1280, 592);
        Play(60, .56f, each: i => him.sim.Tick(true, true, false, 1.2f, out _));
        Shot("20-gun-walk", -1.6f, 1.1f, 1.6f, .8f);
        him.sim.mag = 0;
        Play(40, each: i => him.sim.Tick(false, false, i == 0, 0, out _));
        Shot("21-reload", -.9f, 1.2f, 1.7f, .85f);

        // paint, on a trunk, a rock and the ground
        var paint = him.GetComponent<Paint>();
        var tree = UnityEngine.Object.FindObjectsByType<ChopTree>(FindObjectsSortMode.None).OrderBy(x => x.transform.position.sqrMagnitude).First().transform;
        UnityEngine.Random.InitState(5);
        Vector3 side = (t.position - tree.position).normalized, mid = tree.position + Vector3.up * 1.1f, cross = Vector3.Cross(side, Vector3.up);
        int hits = 0;
        for (int i = 0; i < 16; i++)
        {
            Vector3 from = mid + side * 3 + cross * (i < 9 ? 0 : 1.6f), to = mid + cross * UnityEngine.Random.Range(-.22f, .22f) + Vector3.up * UnityEngine.Random.Range(-.5f, .45f);
            if (Physics.Raycast(from, to - from, out var h, 9, Feet.World)) { paint.Hit(h, (to - from).normalized); hits++; }
        }
        for (int i = 0; i < 5; i++)
        {
            Vector3 from = mid + side * 2.5f, to = tree.position + side * UnityEngine.Random.Range(.5f, 1.2f) + cross * UnityEngine.Random.Range(-.6f, .6f);
            if (Physics.Raycast(from, to - from, out var h, 9, Feet.World)) { paint.Hit(h, (to - from).normalized); hits++; }
        }
        Debug.Log("AXE paint landed " + hits + " of 21");
        Need(hits > 17, "paint does not land");
        Shot("22-paint", mid + side * 1.5f + Vector3.up * .15f, mid - Vector3.up * .15f, 50);
    }

    // jump and jetpack
    static void Air()
    {
        Transform t = him.transform;
        Weapon(false);
        Stand(0, 0, 0);
        Play(50, 1, true);
        Play(6, 1, true, true);
        for (int k = 0; k < 5; k++) { Play(7, 1, true, true); Shot($"23-leap-{k}", 2.2f, .9f, .6f, .75f, 45, 480, 444); }
        Play(60, 1);
        Stand(0, 0, 0);
        Play(20);
        float ground = t.position.y;
        Play(4, 0, false, true);
        Play(10);
        Play(70, 1, false, true, each: i => Loose(1, him.flight.across + Vector3.up * him.flight.up));
        Worn("flying");
        Debug.Log($"AXE jetpack: {t.position.y - ground:0.0} m up after {70 * Tick:0.0} s, burning {him.flight.thrust}");
        Need(t.position.y - ground > 1.5f, "the jetpack does not lift him");
        Shot("24-fly", 1.9f, .6f, -1.3f, .75f);
        Close("25-pack", t.position + Vector3.up * .7f, .25f, .25f, -1.4f, 40);
        Shot("25-fly-back", .3f, 1, -2.1f, .4f, 45);
        Close("25-fire", t.position + Vector3.up * .3f, .9f, .1f, -.5f, 40);
        Shot("25-fly-front", -1.2f, .3f, 1.9f, .5f, 45);
        Stand(0, 0, 0);
        him.jet.smoke.Clear(); him.jet.sparks.Clear();
        Play(24, 0, false, true, each: i => Loose(1, Vector3.up * him.flight.up));
        Shot("25-lift", 1.8f, .8f, -1.9f, .4f, 45);
        him.jet.Burn(false, Vector3.zero, 9);
        him.jet.smoke.Clear(); him.jet.sparks.Clear();

        // the bomb: wound back, let go, stuck, burst
        Stand(0, 0, 0);
        Play(30);
        bool flew = false;
        for (int i = 0; i < 90; i++)
        {
            Play(1, throws: i < 24);
            who.bombs.Hold(him.moves.ThrowStage == 1 || him.moves.ThrowStage == 2);
            if (i == 22) { Close("30-bomb-hand", him.arms.Palm, .75f, .25f, -.1f, 34); Shot("30-bomb-wind", 1.7f, 1, 1.6f, .8f, 40, 480, 444); }
            if (him.moves.LetGo) { flew = true; who.bombs.Throw(t.position + new Vector3(.4f, .1f, 4)); Shot("30-bomb-go", 1.7f, 1, 1.6f, .8f, 40, 480, 444); }
        }
        Need(flew, "the bomb is not thrown");
        who.bombs.Tick(0);
        Loose(10, Vector3.zero);
        who.bombs.Burst(t.position + new Vector3(.4f, .2f, 4));
        Loose(5, Vector3.zero);
        Shot("31-burst", t.position + new Vector3(1.4f, 1.3f, -1.6f), t.position + new Vector3(.4f, .5f, 4), 45);
        Loose(200, Vector3.zero);
        him.jet.smoke.Clear();
    }

    // the ragdoll: knocked down four ways, lies, gets up when asked
    static void Falls()
    {
        Transform t = him.transform;
        Weapon(false);
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        for (int k = 0; k < 4; k++)
        {
            Stand(k * 1.1f - 1.5f, .4f, k * 90);
            Play(5);
            Vector3 push = new[] { new Vector3(0, .5f, 3.5f), new Vector3(0, 1, -5), new Vector3(4, 0, 0), new Vector3(1.2f, 0, 1.2f) }[k];
            him.Fall(k == 1 ? t.forward * 3.4f : Vector3.zero, t.rotation * push);
            int n = 0;
            float fastest = 0, low = 9;
            string path = "";
            var phase = (DollActs.Phase)(-1);
            bool done = false;
            for (; n < 900 && !done; n++)
            {
                done = him.Step(n > 150);
                Physics.Simulate(Tick);
                if (done) break;
                if (him.Phase != phase) { phase = him.Phase; path += $" {phase}@{n}"; }
                foreach (var part in him.doll.parts.Values) { fastest = Mathf.Max(fastest, part.body.linearVelocity.magnitude); low = Mathf.Min(low, part.body.worldCenterOfMass.y - H(part.body.position.x, part.body.position.z)); }
                if (k < 2 && (n == 12 || n == 30 || n == 110 || n == 215 || n == 260)) { Play(1); Shot($"26-fall{k}-{n:000}", him.doll.Pelvis.position + new Vector3(1.5f, .7f, 1.3f), him.doll.Pelvis.position, 45, 480, 444); }
            }
            Vector3 hip = done ? him.doll.Pelvis.position : Vector3.zero;
            Debug.Log($"AXE ragdoll {k}: {(done ? "stood up" : "STILL DOWN")} after {n} ticks,{path}; fastest part {fastest:0.0} m/s, lowest part {low:0.00} m, hips {hip.y - H(hip.x, hip.z):0.00} m up when done");
            Need(done, "the ragdoll does not get up");
            if (!done) { him.Step(true); }
            him.Stand(out var at, out float yaw);
            face = yaw;
            him.moves.Place(at, yaw);
            Play(30);
            if (k == 0) Shot("27-stood", .9f, 1.1f, 2.4f, .8f, 40, 480, 444);
        }
        Physics.simulationMode = mode;
    }
}
