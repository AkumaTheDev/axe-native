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
    struct Flight { public float due; public RaycastHit hit; public bool lands; public Vector3 dir; }
    readonly List<Flight> flights = new List<Flight>();
    float spare, lastShot = -9;
    int burst;
    bool pressed;
    static readonly int World = ~(1 << 2);
    // a shot has just struck something: the crosshair shows it
    public bool Landed { get; private set; }
    bool struck;

    public void Run(bool fire, bool aim, bool reload, float speed)
    {
        var g = body.sim;
        spare = Mathf.Min(spare + Time.deltaTime, .1f);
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
        bool lands = Physics.Raycast(from, way, out var hit, g.spec.range, World, QueryTriggerInteraction.Ignore);
        Vector3 to = lands ? hit.point : from + way * g.spec.range, path = to - muzzle;
        // something between the barrel and the crosshair's target takes the shot instead
        if (Physics.Raycast(muzzle, path.normalized, out var block, path.magnitude - .05f, World, QueryTriggerInteraction.Ignore)) { hit = block; lands = true; to = hit.point; path = to - muzzle; }
        Person.Ray(muzzle, path.normalized, path.magnitude, ref lands, ref hit);
        if (lands) { to = hit.point; path = to - muzzle; }
        Vector3 dir = path.normalized;
        Sfx.Shot(body.which);
        switch (g.spec.kind)
        {
            case GunSpec.Kind.Paint:
                float time = path.magnitude / Speed;
                balls.Emit(new ParticleSystem.EmitParams { position = muzzle, velocity = dir * Speed, startLifetime = Mathf.Max(.016f, time), startSize = BallSize }, 1);
                flights.Add(new Flight { due = Time.time + time, hit = hit, lands = lands, dir = dir });
                break;
            case GunSpec.Kind.Bullet:
                shots.Round(muzzle, to, lands, hit);
                shots.Shell(body.arms.Port, body.arms.Side, body.arms.Ahead, body.flight.across);
                struck |= lands;
                break;
            default:
                shots.Launch(muzzle, to, lands, hit, body.arms.Tail);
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
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            var f = flights[i];
            if (Time.time < f.due) continue;
            flights.RemoveAt(i);
            if (!f.lands || !f.hit.collider || !f.hit.collider.enabled) continue;
            var who = Person.Of(f.hit.collider);
            if (who) { who.Flinch(f.dir); Landed = true; continue; }
            Loose.Shot(f.hit.collider, f.hit.point, f.dir);
            paint.Hit(f.hit, f.dir);
            Landed = true;
        }
    }
}
