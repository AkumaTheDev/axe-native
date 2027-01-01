using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What he wears. Every piece hangs on his own bones (blender/wardrobe.py). As long as nothing is changed his first model is drawn, untouched;
// otherwise his body, or that of another skin, is drawn without the parts the clothes cover, so nothing pokes through them.
public class Wardrobe : MonoBehaviour
{
    public enum Slot { Skin, Hair, Hat, Eyes, Brows, Mouth, Glasses, Candle, Top, Legs }
    public const int Slots = 10;
    [Serializable] public class Piece
    {
        public Slot slot;
        // key "" is his own; "none" is nothing at all
        public string key, says;
        public SkinnedMeshRenderer on;
        // the artwork on it, fetched from Resources/wear when it is worn
        public string pic;
        public Material look;
        // which zones of a body it covers
        public int[] covers;
    }
    public Piece[] pieces;
    // his first model, his first hair, his own body in parts, and the brows other skins need
    public SkinnedMeshRenderer first, hair, own, brows;
    // his own eyes and mouth, and his skin without the eyebrows painted on it
    public Renderer eyes, mouth;
    public Material skin, bare;
    public Alive alive;
    readonly Material[] made = new Material[Slots];
    // somebody else's: what he wears comes over the line, nothing is kept here
    public bool guest;

    // the zones of every body, then his own clothes (blender/wardrobe.py)
    public const int Trunk = 1, UpperSleeve = 2, LowerSleeve = 3, Thigh = 5, Knee = 6, Shin = 7, Foot = 8, Shirt = 9, Shorts = 10, Shoes = 11, Hat = 12;
    // his own body has nothing under the shirt, so that zone is missing among its meshes
    public static readonly int[] OwnZones = { 0, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 }, BodyZones = { 0, 1, 2, 3, 4, 5, 6, 7, 8 };

    readonly Piece[] worn = new Piece[Slots];
    readonly Dictionary<SkinnedMeshRenderer, Mesh> whole = new Dictionary<SkinnedMeshRenderer, Mesh>();
    public bool Open { get; private set; }
    public void Tap() => Open = !Open;
    public void Close() => Open = false;

    void Start()
    {
        if (guest) return;
        for (int i = 0; i < Slots; i++) worn[i] = Named((Slot)i, PlayerPrefs.GetString("wear." + (Slot)i, First((Slot)i).key)) ?? First((Slot)i);
        Dress();
    }

    // all he has on in one word, and the same put on again
    public string Says { get { var k = new string[Slots]; for (int i = 0; i < Slots; i++) k[i] = Worn((Slot)i).key; return string.Join(",", k); } }
    public void Wear(string says)
    {
        var k = (says ?? "").Split(',');
        for (int i = 0; i < Slots; i++) worn[i] = (i < k.Length ? Named((Slot)i, k[i]) : null) ?? First((Slot)i);
        Dress();
    }

    Piece First(Slot s) => pieces.First(p => p.slot == s);
    Piece Named(Slot s, string key) => pieces.FirstOrDefault(p => p.slot == s && p.key == key);
    public Piece Worn(Slot s) => worn[(int)s] ?? (worn[(int)s] = First(s));

    public bool Put(Slot s, string key)
    {
        var p = Named(s, key);
        if (p == null) return false;
        worn[(int)s] = p;
        PlayerPrefs.SetString("wear." + s, key);
        // as in Axe: another hair takes the cap off, and a cap brings his own hair back, so nothing comes through
        if (s == Slot.Hair && key != "" && key != "none") Swap(Slot.Hat, "none");
        if (s == Slot.Hat && key != "none" && Worn(Slot.Hair).key != "none") Swap(Slot.Hair, "");
        Dress();
        return true;
    }

    void Swap(Slot s, string key) { worn[(int)s] = Named(s, key); PlayerPrefs.SetString("wear." + s, key); }

    // the next one in the row, round and round
    public void Turn(Slot s, int by)
    {
        var row = pieces.Where(p => p.slot == s).ToArray();
        int i = Array.IndexOf(row, Worn(s)) + by;
        Put(s, row[(i % row.Length + row.Length) % row.Length].key);
    }

    void Dress()
    {
        // whatever was never chosen is his own
        for (int i = 0; i < Slots; i++) Worn((Slot)i);
        bool mine = Worn(Slot.Skin).key == "", plain = mine && Worn(Slot.Brows).key == "" && Worn(Slot.Top).key == "" && Worn(Slot.Legs).key == "" && Worn(Slot.Hat).key == "";
        foreach (var p in pieces) if (p.on) p.on.enabled = false;
        first.enabled = plain;
        hair.enabled = Worn(Slot.Hair).key == "";
        own.enabled = !plain;
        // painted on his own skin; every other skin gets them as a piece, so none is ever without
        brows.enabled = !mine && Worn(Slot.Brows).key == "";
        eyes.enabled = Worn(Slot.Eyes).key == "";
        mouth.enabled = Worn(Slot.Mouth).key == "";
        own.sharedMaterial = Worn(Slot.Brows).key == "" ? skin : bare;
        var covered = new HashSet<int> { Foot };
        foreach (var p in worn) if (p.covers != null) covered.UnionWith(p.covers);
        if (!plain)
        {
            var show = new HashSet<int> { Shoes };
            if (mine) foreach (int z in BodyZones) if (!covered.Contains(z)) show.Add(z);
            // his own legs end in his shoes: that last piece belongs to the shin
            if (mine && !covered.Contains(Shin)) show.Add(Foot);
            if (Worn(Slot.Top).key == "") show.Add(Shirt);
            if (Worn(Slot.Legs).key == "") show.Add(Shorts);
            if (Worn(Slot.Hat).key == "") show.Add(Hat);
            Cut(own, OwnZones, show);
        }
        foreach (var p in worn)
        {
            var r = p.on;
            if (!r) continue;
            r.enabled = true;
            r.sharedMaterial = p.pic == "" || p.pic == null ? p.look : Look(p);
            if (p.slot == Slot.Skin) Cut(r, BodyZones, new HashSet<int>(BodyZones.Where(z => !covered.Contains(z))));
        }
    }

    Material Look(Piece p)
    {
        int i = (int)p.slot;
        if (made[i] && made[i].name == p.pic) return made[i];
        if (made[i]) { if (Application.isPlaying) Destroy(made[i]); else DestroyImmediate(made[i]); }
        var t = Resources.Load<Texture2D>("wear/" + p.pic);
        t.wrapMode = TextureWrapMode.Clamp;
        made[i] = new Material(p.look) { name = p.pic, mainTexture = t };
        if (p.slot == Slot.Eyes) alive.Other(made[i], t, Resources.Load<Texture2D>("wear/eyes_shut"));
        return made[i];
    }

    // draws only these zones of a body
    void Cut(SkinnedMeshRenderer r, int[] zones, HashSet<int> show)
    {
        if (!whole.TryGetValue(r, out var all)) whole[r] = all = r.sharedMesh;
        else if (r.sharedMesh != all) { if (Application.isPlaying) Destroy(r.sharedMesh); else DestroyImmediate(r.sharedMesh); }
        var m = Instantiate(all);
        var t = new List<int>();
        for (int i = 0; i < zones.Length; i++) if (show.Contains(zones[i])) t.AddRange(all.GetTriangles(i));
        m.subMeshCount = 1;
        m.SetTriangles(t, 0);
        r.sharedMesh = m;
    }
}
