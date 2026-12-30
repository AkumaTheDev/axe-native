using System.Collections.Generic;
using UnityEngine;

// What stands on the shop's tables: trays, jars, boxes and weed. Until something touches it all of it is drawn as a few large meshes;
// a tray that is shot, struck, blown up or walked into turns, with what is on it, into things of their own that fall and roll.
public class Loose : MonoBehaviour
{
    public const int Layer = 8, Mask = 1 << Layer;
    [System.Serializable] public class Piece { public Thing thing; public int tray; public int[] sheet, start, count; public Vector2 foot; public float under; }
    public Piece[] all;
    // the large meshes; the last one is the soft shadows under the things
    public MeshFilter[] sheets;
    public Material shade;

    class Shadow { public Piece p; public Transform t; public Renderer r; public bool lies; }
    readonly List<Shadow> shadows = new List<Shadow>();
    int[][] left;
    bool[] changed;
    static readonly Collider[] near = new Collider[64];
    MaterialPropertyBlock tint;
    public int Moved => shadows.Count;

    static Thing Of(Collider c) => c && c.gameObject.layer == Layer ? c.GetComponent<Thing>() : null;

    // a tray and everything on it
    public void Wake(int tray)
    {
        if (left == null)
        {
            left = new int[sheets.Length][];
            changed = new bool[sheets.Length];
            for (int i = 0; i < sheets.Length; i++) { sheets[i].sharedMesh = Instantiate(sheets[i].sharedMesh); left[i] = sheets[i].sharedMesh.triangles; }
        }
        foreach (var p in all)
        {
            if (p.tray != tray || !p.thing.body.isKinematic) continue;
            for (int k = 0; k < p.sheet.Length; k++)
            {
                System.Array.Clear(left[p.sheet[k]], p.start[k], p.count[k]);
                changed[p.sheet[k]] = true;
            }
            p.thing.GetComponent<Renderer>().enabled = true;
            p.thing.body.isKinematic = false;
            p.thing.body.maxDepenetrationVelocity = 1.5f;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Shade";
            q.layer = 2;
            if (Application.isPlaying) Destroy(q.GetComponent<Collider>()); else DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = shade;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var s = new Shadow { p = p, t = q.transform, r = r };
            shadows.Add(s);
            Lay(s);
        }
    }

    // its shadow lies on whatever is under it, wide and weak when it is high
    void Lay(Shadow s)
    {
        var t = s.p.thing.transform;
        var b = s.p.thing.GetComponent<Renderer>().bounds;
        bool hit = Physics.Raycast(b.center, Vector3.down, out var h, 1.2f, Feet.World, QueryTriggerInteraction.Ignore);
        // things in a tray throw it on the tray
        if (s.p.under > 0 && Physics.Raycast(b.center, Vector3.down, out var on, hit ? h.distance : 1.2f, Mask, QueryTriggerInteraction.Ignore) && Of(on.collider) != s.p.thing) { h = on; hit = true; }
        float high = hit ? Mathf.Max(0, b.min.y - h.point.y) : 9, dark = .55f * Mathf.Clamp01(1 - high / .35f);
        s.r.enabled = dark > .02f;
        if (!s.r.enabled) return;
        Vector3 ahead = Vector3.ProjectOnPlane(t.forward, h.normal), size = b.size;
        bool upright = Mathf.Abs(t.up.y) > .8f;
        if (ahead.sqrMagnitude < .01f || !upright) ahead = Vector3.ProjectOnPlane(Vector3.forward, h.normal);
        s.t.SetPositionAndRotation(new Vector3(b.center.x, h.point.y, b.center.z) + h.normal * .0015f, Quaternion.LookRotation(-h.normal, ahead));
        float more = 1.35f + high * 1.5f;
        s.t.localScale = upright ? new Vector3(s.p.foot.x * more, s.p.foot.y * more, 1) : new Vector3(size.x * more, size.z * more, 1);
        tint ??= new MaterialPropertyBlock();
        tint.SetFloat("_Dark", dark);
        s.r.SetPropertyBlock(tint);
    }

    void Update()
    {
        var p = Player.Main;
        if (!p || (p.transform.position - transform.position).sqrMagnitude > 24 * 24) return;
        // walking or jumping into them moves them too, and so does the box in his hands
        Vector3 at = p.transform.position;
        Touch(Physics.OverlapCapsuleNonAlloc(at + Vector3.up * .3f, at + Vector3.up * 1.15f, .27f, near, Mask));
        if (p.boxes && p.boxes.Held != null) Touch(Physics.OverlapBoxNonAlloc(p.boxes.Held.t.position, Vector3.one * Delivery.Half, near, p.boxes.Held.t.rotation, Mask));
    }
    static void Touch(int n)
    {
        for (int i = 0; i < n; i++) { var t = Of(near[i]); if (t && t.body.isKinematic) t.of.Wake(t.tray); }
    }

    void LateUpdate() => Show();
    public void Show()
    {
        if (left == null) return;
        for (int i = 0; i < sheets.Length; i++) if (changed[i]) { sheets[i].sharedMesh.SetTriangles(left[i], 0, false); changed[i] = false; }
        foreach (var s in shadows)
        {
            var b = s.p.thing.body;
            if (b.IsSleeping()) { if (s.lies) continue; s.lies = true; }
            else s.lies = false;
            // nothing falls for ever
            if (b.position.y < transform.position.y - 3) { b.gameObject.SetActive(false); s.r.enabled = false; s.lies = true; continue; }
            Lay(s);
        }
    }

    // ---- what hits them
    static void Push(Thing t, Vector3 at, Vector3 speed)
    {
        if (t.body.isKinematic) t.of.Wake(t.tray);
        t.body.AddForceAtPosition(speed * t.body.mass, Vector3.Lerp(t.body.worldCenterOfMass, at, .5f), ForceMode.Impulse);
    }

    // a paintball: the lighter the thing, the further it goes
    public static bool Shot(Collider c, Vector3 at, Vector3 way, float power = 1)
    {
        var t = Of(c);
        if (!t) return false;
        Push(t, at, (way + Vector3.up * .3f) * Mathf.Min(.5f * power / t.body.mass, 5 * Mathf.Sqrt(power)));
        return true;
    }

    // something for the axe in front of him: how far up or down the cut has to be tipped (degrees)
    public static bool Aim(Vector3 feet, Vector3 ahead, float blade, out float down)
    {
        down = 0;
        int n = Physics.OverlapCapsuleNonAlloc(feet + ahead * .8f + Vector3.up * .25f, feet + ahead * .8f + Vector3.up * 1.15f, .42f, near, Mask);
        float best = 9;
        for (int i = 0; i < n; i++)
        {
            Vector3 to = near[i].bounds.center - feet;
            float up = to.y;
            to.y = 0;
            float off = Vector3.Angle(ahead, to) / 60 + Mathf.Abs(to.magnitude - .85f);
            if (off > best) continue;
            best = off;
            down = Mathf.Clamp(Mathf.Atan2(blade - up, .85f) * Mathf.Rad2Deg, -14, 26);
        }
        return n > 0;
    }

    // the axe's head on its way: whatever it passes flies along with it, once a swing
    static readonly HashSet<Thing> cut = new HashSet<Thing>();
    static Vector3 was;
    static bool swung;
    public static void Cut(Swing s, Vector3 head, Vector3 ahead, float dt)
    {
        bool now = s.stage == Swing.Stage.Strike || s.stage == Swing.Stage.Follow && !s.bit;
        if (!now) { swung = false; cut.Clear(); return; }
        if (swung && dt > 0)
        {
            Vector3 v = Vector3.ClampMagnitude((head - was) / dt, 6);
            if (v.magnitude > .8f)
            {
                int n = Physics.OverlapCapsuleNonAlloc(was, head, .18f, near, Mask);
                for (int i = 0; i < n; i++)
                {
                    var t = Of(near[i]);
                    if (!t || !cut.Add(t)) continue;
                    // a cut from above throws them forward; heavy ones go less far
                    Vector3 go = new Vector3(v.x, 0, v.z) * .6f + ahead * 1.5f + Vector3.up * (1.2f + v.magnitude * .12f);
                    Push(t, head, go * Mathf.Lerp(1, .6f, t.body.mass / .4f));
                }
            }
        }
        was = head;
        swung = true;
    }

    // a bare fist on its way from one place to another; true when it met something
    public static bool Punch(Vector3 from, Vector3 to, Vector3 speed)
    {
        int n = Physics.OverlapCapsuleNonAlloc(from, to, .08f, near, Mask);
        bool any = false;
        for (int i = 0; i < n; i++)
        {
            var t = Of(near[i]);
            if (!t) continue;
            any = true;
            Push(t, to, (new Vector3(speed.x, Mathf.Max(0, speed.y) * .6f, speed.z) + Vector3.up * .9f) * Mathf.Lerp(1, .5f, t.body.mass / .4f));
        }
        return any;
    }

    // something heavy sweeps through here
    public static void Crush(Vector3 from, Vector3 to, float round, Vector3 speed)
    {
        int n = Physics.OverlapCapsuleNonAlloc(from, to, round, near, Mask);
        for (int i = 0; i < n; i++)
        {
            var t = Of(near[i]);
            if (!t || t.body.linearVelocity.sqrMagnitude > speed.sqrMagnitude * .3f) continue;
            Push(t, t.body.worldCenterOfMass, Vector3.ClampMagnitude(speed * .6f + Vector3.up, 6));
        }
    }

    public static void Blast(Vector3 at, float reach)
    {
        // all of the trays first, so that what stands behind is there to be hit
        var hit = Physics.OverlapSphere(at, reach, Mask);
        foreach (var c in hit) { var t = Of(c); if (t && t.body.isKinematic) t.of.Wake(t.tray); }
        cut.Clear();
        foreach (var c in hit)
        {
            var t = Of(c);
            if (!t || !cut.Add(t)) continue;
            Vector3 to = t.body.worldCenterOfMass - at;
            float d = to.magnitude;
            Push(t, t.body.worldCenterOfMass + Random.insideUnitSphere * .04f, (to / Mathf.Max(.1f, d) + Vector3.up * .5f) * (7 * Mathf.Clamp01(1 - d / reach)));
        }
        cut.Clear();
    }
}
