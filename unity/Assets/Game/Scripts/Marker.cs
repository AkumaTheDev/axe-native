using System.Collections.Generic;
using UnityEngine;

// The paintball marker in play: the crosshair's ray decides where the ball goes, the ball flies there from the barrel at
// 55 m/s and bursts (00's games/sandbox/guns.rs and apps/client/src/paint.rs).
public class Marker : MonoBehaviour
{
    public Body body;
    public FollowCam cam;
    public Paint paint;
    public ParticleSystem balls;
    const float Speed = 55, BallSize = .036f;
    struct Flight { public float due; public RaycastHit hit; public bool lands; public Vector3 dir; }
    readonly List<Flight> flights = new List<Flight>();
    float spare, clicksAt = -1;
    int clicksLeft;
    bool pressed;
    static readonly int World = ~(1 << 2);
    public bool Landed { get; private set; }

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
            if (was == 0 && g.reload > 0) { clicksLeft = 5; clicksAt = Time.time; }
        }
        // the refill's rattle of balls into the pod
        if (clicksLeft > 0 && Time.time >= clicksAt) { Sfx.Click(); clicksLeft--; clicksAt += .12f + (clicksLeft == 0 ? 0 : .18f); }
    }

    void Shoot(float cone)
    {
        Vector3 from = cam.Pivot, way = GunSim.InCone(cam.Look, cone), muzzle = body.arms.Muzzle;
        bool lands = Physics.Raycast(from, way, out var hit, GunSim.Range, World, QueryTriggerInteraction.Ignore);
        Vector3 to = lands ? hit.point : from + way * GunSim.Range, path = to - muzzle;
        // something between the barrel and the crosshair's target takes the ball instead
        if (Physics.Raycast(muzzle, path.normalized, out var block, path.magnitude - .05f, World, QueryTriggerInteraction.Ignore)) { hit = block; lands = true; to = hit.point; path = to - muzzle; }
        float time = path.magnitude / Speed;
        balls.Emit(new ParticleSystem.EmitParams { position = muzzle, velocity = path.normalized * Speed, startLifetime = Mathf.Max(.016f, time), startSize = BallSize }, 1);
        flights.Add(new Flight { due = Time.time + time, hit = hit, lands = lands, dir = path.normalized });
        Sfx.Pop();
        cam.Kick(.004f, Random.Range(-.0015f, .0015f));
    }

    void Update()
    {
        Landed = false;
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            var f = flights[i];
            if (Time.time < f.due) continue;
            flights.RemoveAt(i);
            if (!f.lands || !f.hit.collider || !f.hit.collider.enabled) continue;
            Loose.Shot(f.hit.collider, f.hit.point, f.dir);
            paint.Hit(f.hit, f.dir);
            Sfx.Splat(f.hit.point);
            Landed = true;
        }
    }
}
