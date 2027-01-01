using System.Collections.Generic;
using UnityEngine;

// The van run: boxes from the warehouse are loaded into the Zabubus van and driven to the second shop, and whoever drives them there is paid. Until
// then they belong to whoever has the van: the others see what is in it (Online/Cargo.cs), and who takes its wheel has the boxes too.
public partial class Delivery
{
    // how near the van has to stop, and how long each box takes to be taken out
    public const float BayNear = 7, Unloads = .3f;
    public static bool Hauls(Car c) => c && c.sheet.twin && c.sheet.walkIn;
    // what a load is worth: the more there is in it the more each box brings, and the more there is to lose
    public static int Worth(int n) => n * (100 + 5 * Mathf.Max(0, n - 1));

    // where it is brought: on the road before the second shop, in the lane on its side
    static Vector3? bay;
    public static Vector3 Bay
    {
        get
        {
            if (bay.HasValue) return bay.Value;
            float x = Land.TwoAt.x + 6, s = Roads.Slope(true, 2, x), n = 1 / Mathf.Sqrt(1 + s * s);
            Vector2 p = Roads.At(true, 2, x) + new Vector2(-s, 1) * (n * 1.9f);
            bay = new Vector3(p.x, Land.H(p.x, p.y), p.y);
            return bay.Value;
        }
    }
    // and where it is loaded: behind the van's place at the warehouse
    public static Vector3 Dock => new Vector3(Land.Yards.x - 1.5f, Land.WareHeight + 1, Land.Yards.y + 14);

    public int Load(Car c) { int n = 0; foreach (var b in all) if (b.home == c && !b.comes) n++; return n; }
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // as many boxes in it as that, all in their places (it was exchanged for another one's)
    public void Fill(Car c, int n)
    {
        for (int i = all.Count - 1; i >= 0; i--) if (all[i].home == c) { Away_(all[i]); all.RemoveAt(i); }
        for (int k = 0; k < Mathf.Min(n, Berths_(c)); k++)
        {
            var o = Instantiate(carton, c.frame.TransformPoint(Berth(c, k)), c.frame.rotation, player.world.transform);
            o.name = "Box";
            o.SetActive(true);
            var b = new Crate { t = o.transform, body = o.GetComponent<Rigidbody>(), box = o.GetComponent<BoxCollider>(), home = c, berth = k, flies = 1, moved = true };
            b.body.interpolation = RigidbodyInterpolation.None;
            b.body.isKinematic = true;
            b.body.detectCollisions = false;
            b.t.SetParent(c.frame, true);
            all.Add(b);
        }
    }
    static void Away_(Crate c) { if (!c.t) return; if (Application.isPlaying) Destroy(c.t.gameObject); else DestroyImmediate(c.t.gameObject); }

    // the boxes in somebody else's van, only to be seen
    public void Stow(Car c, int n)
    {
        n = Mathf.Min(n, Berths_(c));
        while (c.stowed.Count > n) { var o = c.stowed[c.stowed.Count - 1]; c.stowed.RemoveAt(c.stowed.Count - 1); if (o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); } }
        while (c.stowed.Count < n)
        {
            var o = Instantiate(carton, c.frame.TransformPoint(Berth(c, c.stowed.Count)), c.frame.rotation, c.transform.parent);
            o.name = "Load";
            var body = o.GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.None;
            body.isKinematic = true;
            body.detectCollisions = false;
            o.GetComponent<BoxCollider>().enabled = false;
            o.SetActive(true);
            o.transform.SetParent(c.frame, true);
            c.stowed.Add(o);
        }
    }

    // ---- each frame: he stands before the shop with it, and one box after the other is paid
    int each, earned;
    float unloads;
    Transform bayLight;
    void Haul(float dt)
    {
        var van = player.car;
        int n = Hauls(van) && van.Driven ? Load(van) : 0;
        if (n > 0 && !bayLight) bayLight = Ring(Bay, BayNear - 2.5f);
        if (bayLight && bayLight.gameObject.activeSelf != n > 0) bayLight.gameObject.SetActive(n > 0);
        if (n == 0 || Mathf.Abs(van.Speed) > .5f || Flat(van.At, Bay) > BayNear) { each = 0; return; }
        if (each == 0) { each = Worth(n) / n; earned = 0; unloads = Unloads; }
        if ((unloads -= dt) > 0) return;
        unloads = Unloads;
        var c = Last(van);
        if (c == null) return;
        van.Sound(Car.Heard.Bump, c.t.position);
        Away_(c);
        all.Remove(c);
        Cash += each;
        Paid = earned += each;
        Since = 0;
        if (Application.isPlaying) { PlayerPrefs.SetInt("cash", Cash); if (n == 1) PlayerPrefs.Save(); }
    }

    // what the corner says of it, and the place to go; false when it is not what he is doing
    public bool Hauling(out string title, out string number, out string under, out Vector3 at)
    {
        title = number = under = null; at = Vector3.zero;
        if (Held != null)
        {
            // a box in his hands and his van beside the warehouse
            Car near = null;
            foreach (var c in player.cars) if (Hauls(c) && c.gameObject.activeSelf && !c.Driven && Flat(c.At, player.transform.position) < 40 && Flat(c.At, Dock) < 70) near = c;
            if (!near) return false;
            at = near.frame.TransformPoint(new Vector3(0, 1.4f, near.sheet.lip));
            title = "Load the van"; number = Mathf.RoundToInt(Flat(at, player.transform.position)) + " m"; under = Load(near) + " in it";
            return true;
        }
        var van = player.car;
        if (!Hauls(van) || !van.Driven) return false;
        int n = Load(van);
        at = (n > 0 ? Bay : Dock) + Vector3.up * 1.5f;
        float far = Flat(at, van.At);
        title = n > 0 ? "Van run" : "Load at the warehouse";
        number = far < BayNear && n > 0 ? "Stop here" : Mathf.RoundToInt(far) + " m";
        under = n > 0 ? "$ " + Worth(n) + " / " + n + (n == 1 ? " box" : " boxes") : "Van run";
        return true;
    }
}

public partial class Car
{
    // the boxes seen in it when it is somebody else's
    [System.NonSerialized] public readonly List<GameObject> stowed = new List<GameObject>();
}
