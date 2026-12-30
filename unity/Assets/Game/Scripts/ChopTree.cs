using System.Collections.Generic;
using UnityEngine;

// A tree that is cut as a real one is: every blow opens the notch further, the wood that is left is its hinge, and when that is too thin the
// tree tips over it, towards the side it was cut from. From there on it is a heavy body like any other (Falling.cs).
public partial class ChopTree : MonoBehaviour
{
    public Transform top;
    // the height of the notch, and how thick the trunk is there (both as large as the tree stands)
    public float cut = .52f, thick = .25f;
    public Material wood;
    [System.NonSerialized] public long id;
    static readonly List<ChopTree> all = new List<ChopTree>();
    public static IReadOnlyList<ChopTree> All => all;
    public bool Stands => !falling;
    float wobble, sway;
    Vector3 wobbleAxis = Vector3.right;
    bool falling;
    readonly List<Notch> cuts = new List<Notch>();
    Collider[] low, high;
    public float Size => transform.localScale.y;
    // the height of the cut in the tree's own metres
    public float Low => cut / Size;
    // a thin one takes four or five good blows, a thick one eight
    public int Blows => Mathf.Clamp(Mathf.RoundToInt(2 + thick * 14), 4, 9);
    // how much of it is cut through; at three quarters the rest cannot carry it any more
    public float Through { get { float s = 0; foreach (var c in cuts) s += c.deep; return s / (2 * thick); } }
    const float Enough = .74f;

    void OnEnable() => Join();
    // (the editor's checks call it themselves)
    public void Join() { all.RemoveAll(t => !t); if (!all.Contains(this)) all.Add(this); }
    void OnDisable() { all.Remove(this); }
    void OnDestroy() { foreach (var c in cuts) c.End(); }

    public static ChopTree Nearest(Vector3 from, Vector3 facing, float range)
    {
        ChopTree best = null;
        float score = float.MaxValue;
        foreach (var t in all)
        {
            if (t.falling) continue;
            Vector3 d = t.transform.position - from;
            d.y = 0;
            if (d.magnitude > range || Vector3.Angle(facing, d) > 75) continue;
            float s = d.magnitude + Vector3.Angle(facing, d) * .01f;
            if (s < score) { score = s; best = t; }
        }
        return best;
    }

    // how thick the trunk is this far up
    public float Round(float up) => thick * Mathf.Clamp(1.06f - up / (12.5f * transform.localScale.y), .2f, 1.06f);
    // how far from its middle the wood is that a blade from here meets: the bark, or the bottom of the notch
    public float Face(Vector3 from)
    {
        var c = Cut(transform.InverseTransformDirection(Flat(from - transform.position)), 40);
        return c == null ? thick : Mathf.Max(c.tip * Size, -.12f);
    }
    static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }
    Notch Cut(Vector3 way, float within)
    {
        Notch best = null;
        foreach (var c in cuts) { float a = Vector3.Angle(c.way, way); if (a < within) { within = a; best = c; } }
        return best;
    }

    // it was cut before: only the stump is left
    public void Stump() { falling = true; top.gameObject.SetActive(false); enabled = false; }

    // a burst goes off here: every trunk this near loses a good part of its wood, and those with too little left come down
    public static int Blast(Vector3 at, float reach)
    {
        int felled = 0;
        foreach (var t in all.ToArray())
        {
            if (t.falling) continue;
            Vector3 d = t.transform.position - at;
            if (Mathf.Abs(d.y) > 4) continue;
            d.y = 0;
            if (d.magnitude < reach + t.thick && t.Hit(at, 2.5f)) felled++;
        }
        return felled;
    }

    // struck with a bare fist it only shakes
    public void Shiver(Vector3 from, float much = .45f)
    {
        if (falling) return;
        wobbleAxis = Vector3.Cross(Vector3.up, -Flat(from - transform.position));
        wobble = Mathf.Max(wobble, much);
    }

    // a blow from here; much: how many of the axe's it is worth. True when this one brings the tree down
    public bool Hit(Vector3 from, float much = 1)
    {
        if (falling) return false;
        Vector3 out_ = Flat(from - transform.position), way = transform.InverseTransformDirection(out_);
        low ??= Own(transform); high ??= Own(top);
        float round = thick / Size;
        var c = Cut(way, 50);
        if (c == null)
        {
            if (cuts.Count < 2) cuts.Add(c = new Notch(this, way, round, Low, wood)); else c = Cut(way, 181);
        }
        // he does not strike the very same way twice
        else c.way = Vector3.Slerp(c.way, way, .25f / cuts.Count);
        float bites = 2 * thick * Enough / Blows * much * 1.01f;
        c.deep += bites;
        c.tip = (thick - c.deep) / Size;
        top.localRotation = Quaternion.identity;
        top.localPosition = Vector3.zero;
        Physics.SyncTransforms();
        c.Shape(low, high, round);
        Tell();
        Chips(out_, c, much);
        wobbleAxis = Vector3.Cross(Vector3.up, -out_);
        wobble = 1;
        if (Through < Enough) return false;
        Topple(Vector3.zero);
        return true;
    }
    Collider[] Own(Transform of)
    {
        var l = new List<Collider>();
        foreach (var c in of.GetComponentsInChildren<MeshCollider>()) if (of == top || !c.transform.IsChildOf(top)) l.Add(c);
        return l.ToArray();
    }

    // the notches, for the bark and the wood
    void Tell()
    {
        var b = new MaterialPropertyBlock();
        for (int i = 0; i < cuts.Count; i++) { b.SetVector("_Notch" + i, cuts[i].A); b.SetVector("_NotchAt" + i, cuts[i].B); }
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            var m = r.sharedMaterial;
            if (r.name != "Notch" && r.name != "Fibres" && m && (m.shader.name == "Axe/Bark" || m == wood)) r.SetPropertyBlock(b);
        }
    }

    // out of the notch and to both sides; the big ones come loose when the low cut meets the high one
    int blow;
    void Chips(Vector3 out_, Notch c, float much)
    {
        Vector3 at = transform.position + Vector3.up * cut + transform.TransformDirection(c.way) * Mathf.Max(c.tip * Size, -thick * .5f), side = Vector3.Cross(Vector3.up, out_);
        Sfx.Chopped(at);
        var l = Litter.Main;
        if (!l) return;
        bool pair = ++blow % 2 == 0;
        Vector3 Way(float speed) => (out_ * Random.Range(.35f, 1) + side * Random.Range(-.9f, .9f) + Vector3.up * Random.Range(.1f, 1.1f)) * speed;
        Vector3 At() => at + side * Random.Range(-.6f, .6f) * thick + out_ * (thick * Random.Range(.1f, .7f));
        int n = Mathf.RoundToInt(12 * Mathf.Min(much, 2));
        for (int i = 0; i < n; i++) { float s = Random.Range(.012f, .05f); l.Throw(Litter.Kind.Chip, At(), Way(Random.Range(1.2f, 4.2f)), new Vector3(s, Random.Range(.003f, .009f), s * Random.Range(.35f, .8f))); }
        for (int i = 0; i < (pair ? 4 : 1); i++) { float s = Random.Range(.07f, .14f); l.Throw(Litter.Kind.Chip, At(), Way(Random.Range(1, 2.6f)), new Vector3(s, Random.Range(.012f, .026f), s * Random.Range(.45f, .8f))); }
        for (int i = 0; i < (c.deep < thick * .5f ? 6 : 2); i++) { float s = Random.Range(.02f, .07f); l.Throw(Litter.Kind.Bark, at + out_ * thick * .8f + side * Random.Range(-.8f, .8f) * thick, Way(Random.Range(1, 3)), new Vector3(s, Random.Range(.006f, .014f), s * .7f)); }
        // and what the crown lets go of
        Needles(Mathf.RoundToInt(7 * much), 0);
    }
    void Needles(int n, float from)
    {
        if (!Litter.Main) return;
        for (int i = 0; i < n; i++)
        {
            Vector2 q = Random.insideUnitCircle * 2.2f * Size;
            float s = Random.Range(.03f, .08f);
            Litter.Main.Throw(Litter.Kind.Leaf, top.TransformPoint(new Vector3(q.x, Random.Range(3.5f, 7), q.y)), Random.insideUnitSphere * .8f, new Vector3(s, .003f, s * .8f), from + Random.value * .5f);
        }
    }

    void Update()
    {
        if (falling || wobble <= 0) return;
        wobble = Mathf.Max(0, wobble - Time.deltaTime * 2.5f);
        // it bends over what is left of the wood
        Vector3 axis = transform.InverseTransformDirection(wobbleAxis);
        Quaternion q = Quaternion.AngleAxis(Mathf.Sin(wobble * 22) * wobble * .7f * (1 + Through), axis);
        Vector3 at = Vector3.up * Low;
        top.localRotation = q;
        top.localPosition = at - q * at;
    }
}
