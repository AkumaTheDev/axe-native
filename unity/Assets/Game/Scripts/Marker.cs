using System.Collections.Generic;
using UnityEngine;

// The gun he has out, in play: the crosshair's ray decides where a shot goes and it leaves from the barrel (00's games/sandbox/guns.rs).
// A paintball flies there at 55 m/s and bursts (apps/client/src/paint.rs); a round is there at once; a rocket flies and blows up (Shots.cs).
public class Marker : MonoBehaviour
{
    public Body body;
    public FollowCam cam;
    public Paint paint;
    public Shots shots;
    public ParticleSystem balls;
    const float Speed = 55, BallSize = .036f, BurstReset = .35f;
    struct Flight { public float due, gone; public Vector3 from; public RaycastHit hit; public bool lands, theirs; public Vector3 dir; }
    readonly List<Flight> flights = new List<Flight>();
    float spare, lastShot = -9;
    int burst;
    bool pressed;
    // a shot has just struck something: the crosshair shows it
    public bool Landed { get; private set; }
    bool struck;

    public void Run(bool fire, bool aim, bool reload, float speed, float dt = -1)
    {
        var g = body.sim;
        spare = Mathf.Min(spare + (dt < 0 ? Time.deltaTime : dt), .1f);
        pressed |= reload;
        for (; spare >= 1f / 60; spare -= 1f / 60)
        {
            int was = g.reload;
            bool shot = g.Tick(fire, aim, pressed, speed, out float cone);
            pressed = false;
            if (shot) Shoot(cone);
            if (was == 0 && g.reload > 0) Sfx.Load(body.which);
        }
        g.part = spare * 60;
    }

    void Shoot(float cone)
    {
        var g = body.sim;
        Vector3 from = cam.Pivot, way = GunSim.InCone(cam.Look, cone), muzzle = body.arms.Muzzle;
        float range = g.spec.range;
        bool lands = Glass.Ray(from, way, range, out var hit);
        var kind = g.spec.kind;
        // a ball goes by the skin itself, and is only stopped by it when it gets there
        if (kind == GunSpec.Kind.Paint) Past(from, way, range, ref lands, ref hit);
        Vector3 to = lands ? hit.point : from + way * range;
        if (kind == GunSpec.Kind.Paint && Flesh.Ray(from, way, Vector3.Distance(from, to), out var meant)) to = meant.at + way * .05f;
        // (a ball or a rocket is stopped by a pane, a round goes through it)
        if (kind != GunSpec.Kind.Bullet) foreach (var m in Glass.Panes(from, way, Vector3.Distance(from, to))) { to = m.at + way * .02f; break; }
        Vector3 path = to - muzzle;
        // something between the barrel and the crosshair's target takes the shot instead
        if (kind == GunSpec.Kind.Paint)
        {
            lands = Glass.Ray(muzzle, path.normalized, range, out hit);
            Past(muzzle, path.normalized, range, ref lands, ref hit);
            to = lands ? hit.point : muzzle + path.normalized * range;
            path = to - muzzle;
        }
        else
        {
            if (Glass.Ray(muzzle, path.normalized, path.magnitude - .05f, out var block)) { hit = block; lands = true; to = hit.point; path = to - muzzle; }
            Person.Ray(muzzle, path.normalized, path.magnitude, ref lands, ref hit);
            if (lands && hit.collider) { to = hit.point; path = to - muzzle; }
        }
        bool pane = false;
        if (kind == GunSpec.Kind.Rocket)
            foreach (var m in Glass.Panes(muzzle, path.normalized, path.magnitude + .03f)) { to = m.at; path = to - muzzle; pane = true; break; }
        Vector3 dir = path.normalized;
        // another player in its way is what it meets
        Online.Other met = null; Vector3 there = to; int limb = 0;
        if (Online.Main && kind != GunSpec.Kind.Paint)
        {
            // (where the crosshair is on him, the shot from the barrel goes there too)
            if (Online.Main.Met(from, way, Vector3.Distance(from, to) + .3f, 0, out var seen, out _) != null) dir = (seen + way * .05f - muzzle).normalized;
            met = Online.Main.Met(muzzle, dir, path.magnitude + .3f, .02f, out there, out limb);
            if (met != null && Glass.Ray(muzzle, dir, Vector3.Distance(muzzle, there) - .05f, out _)) met = null;
            if (met != null) { to = there; path = to - muzzle; lands = kind == GunSpec.Kind.Rocket; hit = new RaycastHit { point = to, normal = -dir }; pane = false; }
            else dir = path.normalized;
        }
        if (Online.Main) Online.Main.Shot(body.which, muzzle, to, lands);
        Sfx.Shot(body.which);
        switch (g.spec.kind)
        {
            case GunSpec.Kind.Paint:
                float time = path.magnitude / Speed;
                balls.Emit(new ParticleSystem.EmitParams { position = muzzle, velocity = dir * Speed, startLifetime = Mathf.Max(.016f, time), startSize = BallSize }, 1);
                flights.Add(new Flight { due = path.magnitude, from = muzzle, hit = hit, lands = lands, dir = dir });
                break;
            case GunSpec.Kind.Bullet:
                Glass.Round(muzzle, dir, path.magnitude);
                shots.Round(muzzle, to, lands, hit);
                shots.Shell(body.arms.Port, body.arms.Side, body.arms.Ahead, body.flight.across);
                struck |= lands || met != null;
                // as with everybody else: eighteen a round, less from 35 m on, more to the head
                if (met != null) Online.Main.Strike(met, there, dir, 18 * Mathf.Lerp(1, .65f, (path.magnitude - 35) / 85) * Online.Worth(limb), true, limb);
                break;
            default:
                shots.Launch(muzzle, to, lands && !pane, hit, body.arms.Tail);
                break;
        }
        // a pause starts the burst's pattern over
        if (Time.time - lastShot > BurstReset) burst = 0;
        lastShot = Time.time;
        var shove = g.spec.shove[Mathf.Min(burst++, g.spec.shove.Length - 1)];
        cam.Kick(shove.x, g.spec.shove.Length > 1 ? shove.y : Random.Range(-shove.y, shove.y));
    }

    void Update()
    {
        Landed = struck;
        struck = false;
        Fly(Time.deltaTime);
    }

    // people's rough shapes do not stop a ball
    static void Past(Vector3 from, Vector3 way, float range, ref bool lands, ref RaycastHit hit)
    {
        float gone = 0;
        for (int i = 0; i < 5 && lands && Person.Of(hit.collider); i++)
        {
            gone += hit.distance + .02f;
            lands = gone < range && Glass.Ray(from + way * gone, way, range - gone, out hit);
        }
    }

    // each ball a bit further: it bursts on the first thing it really touches, whoever has walked into its way meanwhile
    public void Fly(float dt)
    {
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            var f = flights[i];
            float step = Mathf.Min(Speed * dt, f.due - f.gone);
            Vector3 at = f.from + f.dir * f.gone;
            f.gone += step;
            flights[i] = f;
            // paint on another player
            if (!f.theirs && Online.Main && Online.Main.Met(at, f.dir, step, .03f, out var there, out int limb) is Online.Other o)
            {
                Online.Main.Strike(o, there, f.dir, 5, false, limb);
                flights.RemoveAt(i);
                Landed = true;
                Pop(there);
                continue;
            }
            bool skin = Flesh.Ray(at, f.dir, step, out var on);
            var panes = Glass.Panes(at, f.dir, skin ? on.far : step);
            if (panes.Count > 0)
            {
                var m = panes[0];
                paint.Pane(m.of.Own(m.pane), m.of.Size(m.pane), m.at, m.normal, f.dir);
                Sfx.Hit(Sfx.Surface.Glass, m.at);
            }
            else if (skin)
            {
                paint.Skin(on, f.dir);
                if (on.who) on.who.Flinch(f.dir);
            }
            else
            {
                if (f.gone < f.due - 1e-4f) continue;
                flights.RemoveAt(i);
                if (!f.lands || !f.hit.collider || !f.hit.collider.enabled) continue;
                Loose.Shot(f.hit.collider, f.hit.point, f.dir);
                paint.Hit(f.hit, f.dir);
                Landed = true;
                continue;
            }
            // it is gone from the air too
            flights.RemoveAt(i);
            Landed = true;
            Pop(f.from + f.dir * f.gone);
        }
    }
    static ParticleSystem.Particle[] air = new ParticleSystem.Particle[64];
    void Pop(Vector3 near)
    {
        int n = balls.GetParticles(air), best = -1;
        float least = 4;
        for (int i = 0; i < n; i++) { float d = (air[i].position - near).sqrMagnitude; if (d < least) { least = d; best = i; } }
        if (best < 0) return;
        air[best].remainingLifetime = 0;
        balls.SetParticles(air, n);
    }
    public void Clear() => Landed = false;
    // another player's shot, as it is seen and heard here
    public void Seen(int gun, Vector3 from, Vector3 to, bool ends, int by)
    {
        Vector3 path = to - from, dir = path.normalized;
        var kind = GunSpec.All[gun].kind;
        Sfx.Shot(gun, from);
        bool lands = Glass.Ray(to - dir * .3f, dir, .6f, out var hit) && !Person.Of(hit.collider);
        if (kind == GunSpec.Kind.Paint)
        {
            balls.Emit(new ParticleSystem.EmitParams { position = from, velocity = dir * Speed, startLifetime = Mathf.Max(.016f, path.magnitude / Speed), startSize = BallSize }, 1);
            flights.Add(new Flight { due = path.magnitude, from = from, hit = hit, lands = lands, dir = dir, theirs = true });
        }
        else if (kind == GunSpec.Kind.Bullet) shots.Round(from, to, lands, hit);
        else { if (!lands) hit = new RaycastHit { point = to, normal = -dir }; shots.Launch(from, to, ends, hit, from - dir * .9f, by); }
    }
    // for checks: one ball from here that way
    public void Test(Vector3 from, Vector3 way, float range)
    {
        bool lands = Glass.Ray(from, way, range, out var hit);
        Past(from, way, range, ref lands, ref hit);
        flights.Add(new Flight { due = lands ? Vector3.Distance(from, hit.point) : range, from = from, hit = hit, lands = lands, dir = way });
    }
}
