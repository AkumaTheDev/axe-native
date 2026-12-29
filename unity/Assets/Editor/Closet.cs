using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Hangs the wardrobe (Models/closet.fbx, blender/wardrobe.py) on the hero's own bones, and tries everything on.
public static partial class Build
{
    static void Closet(GameObject p, Transform hero, Body body)
    {
        var w = p.GetComponent<Wardrobe>();
        w.first = body.skin;
        w.hair = hero.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.sharedMaterial == Mat("hair"));
        var bones = hero.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
        var bind = new Dictionary<string, Matrix4x4>();
        for (int i = 0; i < w.first.bones.Length; i++) bind[w.first.bones[i].name] = w.first.sharedMesh.bindposes[i];
        var rack = UnityEngine.Object.Instantiate(Load<GameObject>("Models/closet.fbx"));
        var hung = new Dictionary<string, SkinnedMeshRenderer>();
        float off = 0;
        foreach (var s in rack.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            string key = s.name.Substring(s.name.IndexOf("__") + 2);
            // both must rest alike, or a piece would sit wrong in every pose
            for (int i = 0; i < s.bones.Length; i++)
                if (bind.TryGetValue(s.bones[i].name, out var b)) for (int k = 0; k < 16; k++) off = Mathf.Max(off, Mathf.Abs(b[k] - s.sharedMesh.bindposes[i][k]) / (k < 12 ? Mathf.Max(1, b.lossyScale.x) : Mathf.Max(1, b.lossyScale.x)));
            s.bones = s.bones.Select(b => bones[b.name]).ToArray();
            s.rootBone = w.first.rootBone;
            s.transform.SetParent(w.first.transform.parent, false);
            s.transform.localPosition = w.first.transform.localPosition;
            s.transform.localRotation = w.first.transform.localRotation;
            s.transform.localScale = w.first.transform.localScale;
            s.updateWhenOffscreen = true;
            s.quality = SkinQuality.Bone4;
            s.sharedMaterials = new[] { Mat("wear_sheet") };
            s.enabled = false;
            hung[key] = s;
        }
        UnityEngine.Object.DestroyImmediate(rack);
        Debug.Log($"AXE wardrobe: {string.Join(", ", hung.Select(h => $"{h.Key} {h.Value.sharedMesh.vertexCount} in {h.Value.sharedMesh.subMeshCount}"))}; rests within {off:0.00000}");
        if (off > .002f) throw new Exception("the wardrobe rests differently from him: " + off);
        w.own = hung["own"];
        w.own.sharedMaterials = new[] { Mat("body") };
        w.brows = hung["brows"];
        string Counts(SkinnedMeshRenderer r) => string.Join(" ", Enumerable.Range(0, r.sharedMesh.subMeshCount).Select(i => r.sharedMesh.GetIndexCount(i) / 3));
        // as many triangles in each part as blender/wardrobe.py says
        if (Counts(w.own) != "1106 17 72 644 8 74 48 64 666 484 328 580") throw new Exception("his own body has other parts than expected: " + Counts(w.own));
        foreach (var h in hung.Where(h => h.Key.StartsWith("body"))) if (Counts(h.Value) != "1134 410 122 136 644 314 74 80 280") throw new Exception(h.Key + " has other zones than expected: " + Counts(h.Value));

        var all = new List<Wardrobe.Piece>();
        void Add(Wardrobe.Slot slot, string key, string says, string mesh = null, string look = "wear_sheet", params int[] covers)
        {
            var on = mesh == null ? null : hung[mesh];
            all.Add(new Wardrobe.Piece { slot = slot, key = key, says = says, on = on, look = on ? Mat(look) : null, covers = covers, cap = slot == Wardrobe.Slot.Hair && on ? hung[mesh + "_cap"] : null, hodl = slot == Wardrobe.Slot.Hair && on ? hung[mesh + "_hodl"] : null });
        }
        const int T = Wardrobe.Trunk, U = Wardrobe.UpperSleeve, L = Wardrobe.LowerSleeve, H = Wardrobe.Thigh, K = Wardrobe.Knee, S = Wardrobe.Shin;
        Add(Wardrobe.Slot.Skin, "", "Original");
        foreach (var (key, says) in new[] { ("blue", "Schizo Blue"), ("panda", "Schizo Panda"), ("snowflake", "Snowflake"), ("stone", "Stone Cyborg"), ("wolf", "Boy Who Cried Wolf"), ("brother", "Brother"), ("gora", "Gora"), ("greeny", "Greeny"), ("lobster", "Lobster Pink"), ("urkle", "Purple Urkle") })
            Add(Wardrobe.Slot.Skin, key, says, hung.ContainsKey("body_" + key) ? "body_" + key : "body", "wear_skin_" + key);
        Add(Wardrobe.Slot.Hair, "", "Original");
        Add(Wardrobe.Slot.Hair, "short", "Short", "hair_short");
        Add(Wardrobe.Slot.Hair, "bob", "Curtain Bob", "hair_bob");
        Add(Wardrobe.Slot.Hair, "rainbow", "Rainbow Curtain Bob", "hair_rainbow");
        Add(Wardrobe.Slot.Hair, "none", "None");
        Add(Wardrobe.Slot.Hat, "", "Original");
        Add(Wardrobe.Slot.Hat, "hodl", "HODL Cap", "hat_hodl");
        Add(Wardrobe.Slot.Hat, "none", "None");
        Add(Wardrobe.Slot.Eyes, "none", "None");
        Add(Wardrobe.Slot.Eyes, "scanner", "Schizo Scanner", "eyes_scanner");
        Add(Wardrobe.Slot.Eyes, "blue", "Blue Glasses", "eyes_blue");
        Add(Wardrobe.Slot.Eyes, "pink", "Pink Glasses", "eyes_pink");
        Add(Wardrobe.Slot.Mouth, "none", "None");
        Add(Wardrobe.Slot.Mouth, "candle", "God Candle", "puff_candle");
        Add(Wardrobe.Slot.Top, "", "Original", null, null, T, U);
        Add(Wardrobe.Slot.Top, "puffer", "Blue Puffer", "top_puffer", "wear_sheet", T, U, L);
        Add(Wardrobe.Slot.Top, "track", "Yellow Tracksuit", "top_track", "wear_sheet", T, U, L);
        Add(Wardrobe.Slot.Top, "slm", "Schizo Lives Matter", "top_slm", "wear_sheet", T, U, L);
        Add(Wardrobe.Slot.Legs, "", "Original", null, null, H);
        Add(Wardrobe.Slot.Legs, "dark", "Dark Trousers", "legs_puffer", "wear_sheet", H, K, S);
        Add(Wardrobe.Slot.Legs, "track", "Yellow Tracksuit", "legs_track", "wear_sheet", H, K, S);
        Add(Wardrobe.Slot.Legs, "jeans", "Jeans", "legs_jeans", "wear_sheet", H, K);
        w.pieces = all.ToArray();
        p.GetComponent<Hud>().wardrobe = w;
    }

    // everything on, from both sides, standing and running; and that taking it off gives him back exactly as he was
    static void Worn()
    {
        var w = who.GetComponent<Wardrobe>();
        void Off() { foreach (Wardrobe.Slot s in Enum.GetValues(typeof(Wardrobe.Slot))) w.Put(s, w.pieces.First(p => p.slot == s).key); }
        void Both(string name)
        {
            Shot("34-" + name + "-front", .9f, 1.05f, 2.3f, .85f, 40, 480, 444);
            Shot("34-" + name + "-back", -.9f, 1.05f, -2.3f, .85f, 40, 480, 444);
        }
        Off();
        Stand(0, 0, 0);
        Play(30);
        him.axe.GetComponent<Renderer>().enabled = false;
        Need(w.first.enabled && !w.own.enabled && w.pieces.All(p => !p.on || !p.on.enabled), "with nothing changed he is not drawn as he was");
        Both("original");
        foreach (var p in w.pieces)
        {
            Off();
            Need(w.Put(p.slot, p.key) && w.Worn(p.slot) == p, "he cannot wear " + p.says);
            var seen = p.Shown(w.Worn(Wardrobe.Slot.Hat).key);
            if (p.on) Need(seen && seen.enabled && seen.sharedMaterial == p.look && seen.sharedMaterial.mainTexture, p.says + " is not seen on him");
            if (p.on) Both(p.slot.ToString().ToLower() + "-" + p.key);
        }
        // the arrows go round the whole row and come back
        Off();
        foreach (Wardrobe.Slot s in Enum.GetValues(typeof(Wardrobe.Slot)))
        {
            var start = w.Worn(s);
            int n = w.pieces.Count(p => p.slot == s);
            for (int i = 0; i < n; i++) w.Turn(s, 1);
            Need(w.Worn(s) == start, "the arrow does not come round in " + s);
            w.Turn(s, -1);
            Need(n < 2 || w.Worn(s) != start, "the other arrow does nothing in " + s);
        }
        void Set(string name, params (Wardrobe.Slot s, string key)[] what) { Off(); foreach (var (s, key) in what) Need(w.Put(s, key), "nothing is called " + key); Both(name); }
        Set("set-tracksuit", (Wardrobe.Slot.Top, "track"), (Wardrobe.Slot.Legs, "track"), (Wardrobe.Slot.Hat, "none"), (Wardrobe.Slot.Hair, "short"));
        Set("set-puffer", (Wardrobe.Slot.Skin, "panda"), (Wardrobe.Slot.Top, "puffer"), (Wardrobe.Slot.Legs, "dark"), (Wardrobe.Slot.Hat, "none"), (Wardrobe.Slot.Hair, "none"), (Wardrobe.Slot.Eyes, "scanner"));
        Set("set-hodl", (Wardrobe.Slot.Skin, "wolf"), (Wardrobe.Slot.Top, "slm"), (Wardrobe.Slot.Legs, "jeans"), (Wardrobe.Slot.Hat, "hodl"), (Wardrobe.Slot.Eyes, "blue"), (Wardrobe.Slot.Mouth, "candle"));
        foreach (string hair in new[] { "short", "bob", "rainbow" })
            foreach (string hat in new[] { "hodl", "none" }) Set("hair-" + hair + "-" + hat, (Wardrobe.Slot.Hair, hair), (Wardrobe.Slot.Hat, hat));
        // opening it brings the camera round to his face, and a finger on the picture takes over
        var view = eye.GetComponent<FollowCam>();
        view.Front();
        for (int i = 0; i < 200; i++) view.Round(.02f, false);
        Need(Mathf.Abs(Mathf.DeltaAngle(view.Yaw, him.transform.eulerAngles.y + 180)) < 1, "the camera does not come round to his face: " + view.Yaw);
        Set("set-hodl", (Wardrobe.Slot.Skin, "wolf"), (Wardrobe.Slot.Top, "slm"), (Wardrobe.Slot.Legs, "jeans"), (Wardrobe.Slot.Hat, "hodl"), (Wardrobe.Slot.Eyes, "blue"), (Wardrobe.Slot.Mouth, "candle"));
        // in a run, where a piece on the wrong bones would tear
        Play(24, 1, true);
        Both("set-hodl-run");
        Set("set-tracksuit-run", (Wardrobe.Slot.Top, "track"), (Wardrobe.Slot.Legs, "track"));
        // the panel
        if (!w.Open) w.Tap();
        Screen("34-panel", new string[0], null, Vector2.zero);
        w.Tap();
        Off();
        Need(w.first.enabled && !w.own.enabled, "he does not get his own clothes back");
        him.axe.GetComponent<Renderer>().enabled = true;
        Stand(0, 0, 0);
        Play(20);
    }
}
