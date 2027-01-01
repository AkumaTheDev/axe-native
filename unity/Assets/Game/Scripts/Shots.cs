using System.Collections.Generic;
using UnityEngine;

// What the rifle and the bazooka do to the world, by 00's numbers (apps/web/src/fx: shots.ts, impacts.ts, rocket.ts): the flash and its
// light, the tracer, smoke off the barrel, dust or chips and a hole where a round lands, brass out of the port; the rocket with its
// trail, and its burst: fire, sparks, smoke, light, a scorch, and what it throws about.
public class Shots : MonoBehaviour
{
    public Player player;
    public Material flash, tracer, hole, scorch, crack, brass, gun;
    public Mesh warhead;
    public ParticleSystem fire, smoke, dust, chips, grit, embers;
    const float TracerLife = .09f, FlashLife = .05f, HoleSize = .055f, HoleLife = 45, HoleFade = 10, Speed = 55, Reach = 6, Throw = 9, TrailEvery = .012f;
    const int Holes = 128, Shells = 40;

    class Line { public LineRenderer r; public float t; }
    class Mark { public Transform t; public Renderer r; public float age, size; public Transform on; public Vector3 at; public Quaternion turn; }
    class Case { public Transform t; public Vector3 vel, axis; public float spin, floor, age; public bool lies; }
    class Rocket { public Transform t; public Light light; public Vector3 from, to, dir, normal; public float time, age, laid; public bool lands; public Transform on; public int by; }
    readonly List<Line> lines = new List<Line>();
    readonly List<Mark> marks = new List<Mark>();
    readonly List<Case> cases = new List<Case>();
    readonly List<Rocket> rockets = new List<Rocket>();
    Transform star;
    Light lamp;
    float flashT = 9, flashSize, lampPeak, lampFade;
    int nextMark, nextCase;
    static Mesh quad, rod;
    static readonly Collider[] near = new Collider[64];

    static Mesh Quad()
    {
        if (quad) return quad;
        quad = new Mesh { name = "quad", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
        quad.RecalculateNormals();
        quad.RecalculateBounds();
        return quad;
    }
    Transform Thing(string name, Mesh m, Material mat, bool shadow = false)
    {
        var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
        o.GetComponent<MeshFilter>().sharedMesh = m;
        var r = o.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        return o.transform;
    }
    static void Puff(ParticleSystem p, Vector3 at, Vector3 vel, float size, float life, Color c) =>
        p.Emit(new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size, startLifetime = life, startColor = c, rotation = Random.value * 360 }, 1);

    // ---- the barrel
    void Flash(Vector3 at, Vector3 way, float size, float light, float range)
    {
        if (!star)
        {
            // three flat stars through one another, seen from any side
            star = new GameObject("Flash").transform;
            for (int i = 0; i < 3; i++)
            {
                var q = Thing("star", Quad(), flash);
                q.SetParent(star, false);
                q.localRotation = i == 0 ? Quaternion.identity : Quaternion.Euler(0, 90, 0) * Quaternion.Euler(i == 1 ? 0 : 90, 0, 0);
                q.localScale = i == 0 ? Vector3.one * .26f : new Vector3(.46f, .20f, 1);
                q.localPosition = i == 0 ? Vector3.zero : Vector3.forward * .14f;
            }
            lamp = new GameObject("Flash light", typeof(Light)).GetComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1, .85f, .57f);
        }
        star.SetPositionAndRotation(at, Quaternion.LookRotation(way) * Quaternion.Euler(0, 0, Random.value * 360));
        star.gameObject.SetActive(true);
        flashSize = size * Random.Range(.8f, 1.2f);
        star.localScale = Vector3.one * flashSize;
        flashT = 0;
        Light(at, light, range, 1 / FlashLife);
    }
    void Light(Vector3 at, float peak, float range, float fade)
    {
        lamp.transform.position = at;
        lamp.range = range;
        lamp.intensity = lampPeak = peak;
        lampFade = fade;
        lamp.enabled = true;
    }

    // a rifle's round, from the barrel to where it stops
    public void Round(Vector3 from, Vector3 to, bool lands, RaycastHit hit)
    {
        Vector3 way = (to - from).normalized;
        Flash(from, way, .9f, 2.2f, 6);
        for (int i = 0; i < 2; i++) Puff(smoke, from, new Vector3(Random.Range(-.12f, .12f), .35f * Random.Range(.7f, 1.3f), Random.Range(-.12f, .12f)) + way * .5f, .05f, .9f, new Color(.62f, .64f, .66f, .35f));
        Line l = null;
        foreach (var x in lines) if (x.t >= TracerLife) { l = x; break; }
        if (l == null)
        {
            l = new Line { r = new GameObject("Tracer", typeof(LineRenderer)) { layer = 2 }.GetComponent<LineRenderer>() };
            l.r.sharedMaterial = tracer;
            l.r.positionCount = 2;
            l.r.widthMultiplier = .022f;
            l.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lines.Add(l);
        }
        l.t = 0;
        l.r.enabled = true;
        l.r.SetPosition(0, from + way * .25f);
        l.r.SetPosition(1, to);
        Glow(l);
        if (!lands || !hit.collider) return;
        var who = Person.Of(hit.collider);
        if (who)
        {
            // 00's rifle: 18 a round, from 35 m on less, to 65 % at 120 m
            who.Wound(hit.collider, hit.point, way, 18 * Mathf.Lerp(1, .65f, (Vector3.Distance(from, to) - 35) / 85));
            Sfx.Hit(Sfx.Surface.Dust, hit.point);
            return;
        }
        bool loose = Loose.Shot(hit.collider, hit.point, way, 2.2f);
        var kind = loose ? Sfx.Surface.Wood : What(hit.collider);
        Impact(hit.point, -way, hit.normal, kind);
        var b = hit.rigidbody;
        if (b && !loose && !b.isKinematic) b.AddForceAtPosition(way * 7, hit.point, ForceMode.Impulse);
        if (!b && !loose) Scar(hit, kind == Sfx.Surface.Glass ? crack : hole, kind == Sfx.Surface.Glass ? HoleSize * 4 : HoleSize * (kind == Sfx.Surface.Dust ? 1.5f : 1), HoleLife);
    }
    static void Glow(Line l) { var c = new Color(1, .91f, .69f, .9f * (1 - l.t / TracerLife)); l.r.startColor = new Color(c.r, c.g, c.b, c.a * .35f); l.r.endColor = c; }

    public static Sfx.Surface What(Collider c)
    {
        if (c.GetComponentInParent<ChopTree>()) return Sfx.Surface.Wood;
        string n = c.name.ToLower();
        if (n.Contains("pane") || n.Contains("glass")) return Sfx.Surface.Glass;
        if (n.Contains("ground")) return Sfx.Surface.Dust;
        if (n.Contains("ladder") || n.Contains("pier") || n.Contains("plank") || n.Contains("lookout") || c.attachedRigidbody) return Sfx.Surface.Wood;
        return Sfx.Surface.Stone;
    }

    public void Impact(Vector3 at, Vector3 back, Vector3 normal, Sfx.Surface kind)
    {
        Sfx.Hit(kind, at);
        Vector3 out_ = (back * .5f + normal * .8f).normalized;
        Vector3 Way(float spread) => (out_ * .8f + new Vector3(Random.value - .5f, Random.value - .2f, Random.value - .5f)) * spread;
        at += normal * .02f;
        if (kind == Sfx.Surface.Dust)
        {
            for (int i = 0; i < 7; i++) Puff(dust, at, Way(1.1f), .13f, .7f * Random.Range(.8f, 1.3f), new Color(.46f, .40f, .31f, .75f));
            for (int i = 0; i < 6; i++) Bit(grit, at, Way(2.6f), .02f, new Color(.22f, .17f, .11f));
        }
        else if (kind == Sfx.Surface.Stone)
        {
            for (int i = 0; i < 6; i++) Puff(dust, at, Way(1.3f), .09f, .5f * Random.Range(.8f, 1.3f), new Color(.72f, .70f, .67f, .7f));
            for (int i = 0; i < 6; i++) Bit(grit, at, Way(2.8f), .016f, new Color(.62f, .60f, .57f));
        }
        else if (kind == Sfx.Surface.Wood)
        {
            for (int i = 0; i < 9; i++) Bit(chips, at, Way(2.2f), .028f, Color.white);
            for (int i = 0; i < 3; i++) Puff(dust, at, Way(.9f), .08f, .45f, new Color(.55f, .45f, .33f, .5f));
        }
        else for (int i = 0; i < 10; i++) embers.Emit(new ParticleSystem.EmitParams { position = at, velocity = Way(3), startSize = .012f, startLifetime = Random.Range(.1f, .3f), startColor = new Color(.85f, .95f, 1) }, 1);
    }
    static void Bit(ParticleSystem p, Vector3 at, Vector3 vel, float size, Color c) =>
        p.Emit(new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size * Random.Range(.5f, 1.3f), startLifetime = Random.Range(.4f, .9f), startColor = c, rotation3D = Random.insideUnitSphere * 360 }, 1);

    public void Dust(Vector3 at, Vector3 vel, float size, float life) => Puff(dust, at, vel, size, life, new Color(.46f, .40f, .31f, .55f));

    // a hole, a crack or a scorch, lying on what it struck and going with it when that moves
    void Scar(RaycastHit hit, Material mat, float size, float life)
    {
        Mark m;
        if (marks.Count < Holes) { m = new Mark { t = Thing("Hole", Quad(), mat) }; m.r = m.t.GetComponent<Renderer>(); marks.Add(m); }
        else m = marks[nextMark];
        nextMark = (nextMark + 1) % Holes;
        m.r.sharedMaterial = mat;
        m.r.enabled = true;
        m.size = size * Random.Range(.85f, 1.15f);
        m.age = HoleLife - life;
        m.on = hit.collider.transform;
        m.at = m.on.InverseTransformPoint(hit.point + hit.normal * .006f);
        m.turn = Quaternion.Inverse(m.on.rotation) * Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0, 0, Random.value * 360);
        Lay(m);
    }
    static void Lay(Mark m)
    {
        m.t.SetPositionAndRotation(m.on.TransformPoint(m.at), m.on.rotation * m.turn);
        m.t.localScale = Vector3.one * (m.size * Mathf.Clamp01((HoleLife - m.age) / HoleFade * 3));
    }

    // the brass: thrown out to the right, it bounces and lies a while
    public void Shell(Vector3 at, Vector3 side, Vector3 ahead, Vector3 with)
    {
        Case c;
        if (cases.Count < Shells)
        {
            if (!rod) rod = Rod();
            c = new Case { t = Thing("Shell", rod, brass, true) };
            c.t.localScale = Vector3.one * 1.25f;
            cases.Add(c);
        }
        else c = cases[nextCase];
        nextCase = (nextCase + 1) % Shells;
        c.t.gameObject.SetActive(true);
        c.t.SetPositionAndRotation(at, Quaternion.LookRotation(ahead));
        c.vel = with + side * 1.9f + Vector3.up * 1.7f - ahead * .3f + new Vector3(Random.value - .5f, Random.value - .5f, Random.value - .5f) * .7f;
        c.axis = Random.onUnitSphere;
        c.spin = Random.Range(14, 32f) * Mathf.Rad2Deg;
        c.floor = Physics.Raycast(at + c.vel * .25f + Vector3.up * .2f, Vector3.down, out var h, 6, Feet.World, QueryTriggerInteraction.Ignore) ? h.point.y : at.y - 1;
        c.age = 0;
        c.lies = false;
    }
    // a small case with its neck and rim, along z
    static Mesh Rod()
    {
        float[] z = { -.011f, -.0095f, -.0092f, -.0085f, .004f, .0062f, .011f }, r = { .0046f, .0046f, .0038f, .0045f, .0043f, .003f, .003f };
        const int n = 10;
        var v = new List<Vector3>();
        var f = new List<int>();
        for (int k = 0; k < z.Length; k++) for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v.Add(new Vector3(Mathf.Cos(a) * r[k], Mathf.Sin(a) * r[k], z[k])); }
        for (int k = 0; k + 1 < z.Length; k++) for (int i = 0; i < n; i++) { int a = k * n + i, b = k * n + (i + 1) % n; f.AddRange(new[] { a, b, a + n, b, b + n, a + n }); }
        for (int i = 1; i + 1 < n; i++) { f.AddRange(new[] { 0, i + 1, i }); int e = (z.Length - 1) * n; f.AddRange(new[] { e, e + i, e + i + 1 }); }
        var m = new Mesh { name = "shell" };
        m.SetVertices(v);
        m.SetTriangles(f, 0);
        m.RecalculateNormals();
        return m;
    }

    // ---- the bazooka
    // by: the other player who fired it, 0 for him here
    public void Launch(Vector3 from, Vector3 to, bool lands, RaycastHit hit, Vector3 tail, int by = 0)
    {
        Vector3 dir = (to - from).normalized;
        Flash(from, dir, 1.6f, 4, 9);
        for (int i = 0; i < 4; i++) Puff(fire, from, Random.insideUnitSphere * .6f + dir, .16f, .14f, Color.white);
        for (int i = 0; i < 5; i++) Puff(smoke, from, Random.insideUnitSphere * 1.2f, .3f, 1.2f, new Color(.79f, .78f, .75f, .5f));
        // and out behind him
        for (int i = 0; i < 6; i++) Puff(fire, tail, -dir * Random.Range(2, 6f) + Random.insideUnitSphere * .5f, .14f, .16f, Color.white);
        for (int i = 0; i < 14; i++) Puff(smoke, tail - dir * .1f, -dir * Random.Range(1.5f, 7) + Random.insideUnitSphere * .9f, .28f, Random.Range(.7f, 1.5f), new Color(.79f, .78f, .75f, .5f));
        Rocket r = null;
        foreach (var x in rockets) if (!x.t.gameObject.activeSelf) { r = x; break; }
        if (r == null)
        {
            r = new Rocket { t = Thing("Rocket", warhead, gun, true) };
            var l = new GameObject("Motor", typeof(Light)).GetComponent<Light>();
            l.transform.SetParent(r.t, false);
            l.transform.localPosition = Vector3.zero;
            l.type = LightType.Point; l.color = new Color(1, .7f, .35f); l.range = 7; l.intensity = 2.4f;
            r.light = l;
            rockets.Add(r);
        }
        r.from = from; r.to = to; r.dir = dir; r.lands = lands; r.normal = lands ? hit.normal : -dir;
        r.on = lands && hit.collider ? hit.collider.transform : null;
        r.time = Mathf.Max(.02f, Vector3.Distance(from, to) / Speed);
        r.by = by;
        r.age = r.laid = 0;
        r.t.localScale = Vector3.one * GunSpec.All[2].size;
        r.t.SetPositionAndRotation(from - dir * Middle, Quaternion.LookRotation(dir));
        r.t.gameObject.SetActive(true);
        if (player && by == 0) player.cam.Shake(.05f);
    }
    // the warhead's mesh is where it sits in the tube: this far ahead of the gun's middle
    static float Middle => .76f * GunSpec.All[2].size;

    public void Burst(Vector3 at, Vector3 normal, Transform on, int by = 0)
    {
        Vector3 Out(float speed) => (Random.insideUnitSphere + normal * .6f).normalized * speed;
        Vector3 mid = at + normal * .25f;
        for (int i = 0; i < 14; i++) Puff(fire, mid, Out(Reach * Random.Range(.6f, 1.8f)), Reach * Random.Range(.10f, .17f), .55f * Random.Range(.8f, 1.2f), Color.white);
        for (int i = 0; i < 34; i++) embers.Emit(new ParticleSystem.EmitParams { position = mid, velocity = Out(Random.Range(6, 16f)), startSize = Random.Range(.02f, .05f), startLifetime = Random.Range(.5f, 1.3f), startColor = new Color(1, .75f, .38f) }, 1);
        for (int i = 0; i < 14; i++)
        {
            float shade = i % 2 == 0 ? .17f : .28f;
            Puff(smoke, mid, Out(Reach * Random.Range(.3f, .8f)) + Vector3.up * 1.4f, Reach * .16f, 3.2f * Random.Range(.8f, 1.2f), new Color(shade, shade * .97f, shade * .93f, 1));
        }
        for (int i = 0; i < 26; i++) Bit(grit, mid, Out(Random.Range(3, 10f)), .05f, new Color(.20f, .16f, .11f));
        if (!lamp) Flash(mid, normal, 1, 1, 6);
        Light(mid + normal * .5f, 4.5f, 24, 3.2f);
        if (on && Physics.Raycast(at + normal * .4f, -normal, out var h, .8f, Feet.World, QueryTriggerInteraction.Ignore) && !h.rigidbody) Scar(h, scorch, 2.4f, HoleLife);
        Sfx.Boom(at);
        if (World.Main) World.Main.stir.Blast(at, Reach);
        Loose.Blast(at, Reach * .8f);
        Glass.Blast(at, Reach);
        Person.Blast(at, Reach, Throw);
        int n = Physics.OverlapSphereNonAlloc(at, Reach, near, Feet.World, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var b = near[i].attachedRigidbody;
            if (!b || b.isKinematic || !b.gameObject.activeInHierarchy) continue;
            Vector3 d = b.worldCenterOfMass - at;
            b.AddForce((d.normalized + Vector3.up * .5f) * (Throw * Mathf.Clamp01(1 - d.magnitude / Reach)), ForceMode.VelocityChange);
        }
        if (!player || !Application.isPlaying) return;
        ChopTree.Blast(at, 2.4f);
        Vector3 to = player.transform.position + Vector3.up * .7f - at;
        float away = to.magnitude, close = 1 - away / Reach;
        player.cam.Shake(.2f * Mathf.Clamp01(1.3f - away / 22));
        if (by != 0 && close > .1f) player.Hurt(by, player.transform.position + Vector3.up * .6f, to / Mathf.Max(away, .1f), 150 * close, true, 0, (to / Mathf.Max(away, .1f) + Vector3.up * .5f) * (Throw * close));
        // only one that goes off close by takes him off his feet
        if (close > .38f) player.Knock((to / Mathf.Max(away, .1f) + Vector3.up * .5f) * (Throw * close));
    }

    void LateUpdate() => Tick(Time.deltaTime);
    public void Tick(float dt)
    {
        foreach (var l in lines)
        {
            if (l.t >= TracerLife) continue;
            l.t += dt;
            if (l.t >= TracerLife) l.r.enabled = false; else Glow(l);
        }
        if (star && flashT < FlashLife)
        {
            flashT += dt;
            if (flashT >= FlashLife) star.gameObject.SetActive(false); else star.localScale = Vector3.one * (flashSize * (1 + flashT / FlashLife * .9f));
        }
        if (lamp && lamp.enabled)
        {
            lamp.intensity -= lampPeak * lampFade * dt;
            if (lamp.intensity <= 0) lamp.enabled = false;
        }
        foreach (var m in marks)
        {
            if (!m.r || !m.r.enabled) continue;
            m.age += dt;
            if (!m.on || !m.on.gameObject.activeInHierarchy || m.age >= HoleLife) m.r.enabled = false; else Lay(m);
        }
        foreach (var c in cases)
        {
            if (!c.t.gameObject.activeSelf) continue;
            c.age += dt;
            if (c.age > 3.85f) { c.t.gameObject.SetActive(false); continue; }
            if (c.age > 3.5f) c.t.localScale = Vector3.one * (1.25f * (3.85f - c.age) / .35f); else c.t.localScale = Vector3.one * 1.25f;
            if (c.lies) continue;
            c.vel += Vector3.down * (9.8f * dt);
            Vector3 p = c.t.position + c.vel * dt;
            c.t.rotation = Quaternion.AngleAxis(c.spin * dt, c.axis) * c.t.rotation;
            if (p.y < c.floor + .007f && c.vel.y < 0)
            {
                p.y = c.floor + .007f;
                if (-c.vel.y < .5f)
                {
                    // it lies on its side
                    c.lies = true;
                    Vector3 f = Vector3.ProjectOnPlane(c.t.forward, Vector3.up);
                    c.t.rotation = Quaternion.LookRotation(f.sqrMagnitude > .01f ? f : Vector3.forward);
                }
                else { c.vel = new Vector3(c.vel.x * .55f, -c.vel.y * .35f, c.vel.z * .55f); c.spin *= .5f; }
            }
            c.t.position = p;
        }
        foreach (var r in rockets)
        {
            if (!r.t.gameObject.activeSelf) continue;
            Vector3 was = Vector3.Lerp(r.from, r.to, r.age / r.time);
            r.age += dt;
            Vector3 now = Vector3.Lerp(r.from, r.to, r.age / r.time);
            r.t.SetPositionAndRotation(now - r.dir * Middle, Quaternion.LookRotation(r.dir) * Quaternion.Euler(0, 0, r.age * 700));
            // the smoke it leaves, evenly along its way
            r.laid += dt;
            int n = Mathf.Min((int)(r.laid / TrailEvery), 12);
            r.laid -= n * TrailEvery;
            for (int i = 1; i <= n; i++)
            {
                Vector3 at = Vector3.Lerp(was, now, i / (float)n) - r.dir * .3f;
                Puff(smoke, at, Random.insideUnitSphere * .25f + Vector3.up * .05f, .24f, 1.6f, new Color(.79f, .78f, .75f, .55f));
                if (i % 2 == 0) Puff(fire, at, -r.dir * 2, .10f, .09f, Color.white);
            }
            if (r.age < r.time) continue;
            r.t.gameObject.SetActive(false);
            Burst(r.to, r.normal, r.on, r.by);
        }
    }
    // for checks
    public int Flying { get { int n = 0; foreach (var r in rockets) if (r.t.gameObject.activeSelf) n++; return n; } }
    public int Marks { get { int n = 0; foreach (var m in marks) if (m.r.enabled) n++; return n; } }
}
