using System.Collections.Generic;
using UnityEngine;

// 00's sticky bomb (games/sandbox/sticky.rs): thrown overhand at what the look is on, it flies its arc, sticks to the first
// thing it meets and rides it, pulses faster and faster, and bursts a second and a half later.
public class Bombs : MonoBehaviour
{
    public const float Far = 25, Size = .042f;
    const float Speed = 16, Lift = 2.5f, Gravity = 9.81f, Fuse = 1.5f, MaxFlight = 5, Rest = .75f, Reach = 3.4f, Shove = 8, Dim = .55f, Bright = 1.6f;
    const int Most = 3;
    public Player player;
    public Material plasma;
    public Mesh ball;
    public ParticleSystem sparks;
    class Bomb { public Transform t; public Renderer r; public Light light; public Vector3 vel, local; public Transform on; public bool stuck, theirs; public int by; public float age, left, clear; }
    class Wave { public Transform t; public Renderer r; public Light light; public float age; }
    readonly List<Bomb> alive = new List<Bomb>();
    readonly List<Wave> waves = new List<Wave>();
    Bomb held;
    float rest;
    MaterialPropertyBlock block;

    public bool Ready => player.body.moves.ThrowStage != 0 || rest <= 0 && Own < Most;
    int Own { get { int n = 0; foreach (var b in alive) if (!b.theirs) n++; return n; } }
    // the last one thrown, for checks
    public int Flying => alive.Count;
    public Vector3 Last => alive[alive.Count - 1].t.position;

    Transform Ball(string name, out Renderer r, out Light l, float range)
    {
        var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(Light)) { layer = 2 };
        o.GetComponent<MeshFilter>().sharedMesh = ball;
        r = o.GetComponent<MeshRenderer>();
        r.sharedMaterial = plasma;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        l = o.GetComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(.35f, .7f, 1);
        l.range = range;
        o.transform.localScale = Vector3.one * (Size * 2);
        return o.transform;
    }
    void Glow(Renderer r, float glow, float shell)
    {
        block ??= new MaterialPropertyBlock();
        block.SetFloat("_Glow", glow);
        block.SetFloat("_Shell", shell);
        r.SetPropertyBlock(block);
    }

    // in his palm from the start of the wind until the hand opens
    public void Hold(bool on)
    {
        if (on && held == null) { held = new Bomb(); held.t = Ball("Bomb", out held.r, out held.light, 1.6f); }
        if (held == null) return;
        if (!on) { Kill(held.t); held = null; return; }
        held.t.position = player.Flings ? player.body.arms.Hands.Palm(player.place % 2) : player.body.arms.Palm;
        float w = .5f + .5f * Mathf.Sin(Time.time * 3 * 6.2832f), g = Dim + (Bright - Dim) * .5f * w + .25f;
        Glow(held.r, g, 0);
        held.light.intensity = g;
    }
    static void Kill(Transform t) { if (Application.isPlaying) Destroy(t.gameObject); else DestroyImmediate(t.gameObject); }

    // knocked down with one in his hand: it falls where he was
    public void Drop() { if (held != null) Let(Vector3.zero); }

    public void Throw(Vector3 aim)
    {
        Hold(true);
        Vector3 w = aim - held.t.position;
        float n = Mathf.Max(1e-3f, w.magnitude);
        Let(w / n * Speed + Vector3.up * (Lift * Mathf.Min(1, n / Far)));
    }
    // out of a car's window, way in the car's own directions. The others are told it from the car: each phone has that a little elsewhere
    public void Sling(Vector3 at, Vector3 way, Car from, int whose)
    {
        Hold(true);
        held.t.position = at;
        Vector3 own = way * Speed + Vector3.up * Lift;
        said.Clear(); said.Byte(2); said.Byte(Online.Slung); said.Short(whose); said.Near(from.frame.InverseTransformPoint(at));
        for (int i = 0; i < 3; i++) said.Part(own[i], 120);
        if (Online.Main) Online.Main.Event(said);
        held.clear = Inside;
        Let(from.frame.rotation * own + from.Going, false);
    }
    // somebody else's: it flies here as it does there
    const float Inside = .07f;
    public void Comes(Vector3 at, Vector3 vel, int by, bool car = false)
    {
        var b = new Bomb { vel = vel, theirs = true, by = by, clear = car ? Inside : 0 };
        b.t = Ball("Bomb", out b.r, out b.light, 1.6f);
        b.t.position = at;
        alive.Add(b);
    }
    readonly Wire said = new Wire(32);
    void Let(Vector3 vel, bool tell = true)
    {
        held.vel = vel;
        if (Online.Main && tell)
        {
            said.Clear(); said.Byte(2); said.Byte(Online.Bomb); said.Place(held.t.position);
            for (int i = 0; i < 3; i++) said.Part(vel[i], 120);
            Online.Main.Event(said);
        }
        alive.Add(held);
        held = null;
        rest = Rest;
    }

    void LateUpdate()
    {
        if (!player.Down) Hold(player.body.moves.ThrowStage is 1 or 2 || player.Flings);
        Tick(Time.deltaTime);
    }

    public void Tick(float dt)
    {
        rest -= dt;
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            var b = alive[i];
            b.age += dt;
            if (b.stuck)
            {
                if (b.on) b.t.position = b.on.TransformPoint(b.local);
                b.left -= dt;
            }
            else
            {
                Vector3 step = b.vel * dt - Vector3.up * (.5f * Gravity * dt * dt);
                float len = step.magnitude;
                // (out of a car: first it only has to get out)
                if ((b.clear -= dt) <= 0 && len > 1e-6f && Glass.Ray(b.t.position, step / len, len + Size, out var h))
                {
                    b.t.position += step / len * Mathf.Max(0, h.distance - Size);
                    b.stuck = true;
                    b.on = h.collider.transform;
                    b.local = b.on.InverseTransformPoint(b.t.position);
                    b.left = Fuse;
                }
                // thrown at a window it goes through it
                else { Glass.Strike(b.t.position, b.t.position + step, .8f, b.vel); b.t.position += step; b.vel += Vector3.down * (Gravity * dt); }
            }
            float gone = b.stuck ? 1 - b.left / Fuse : 0, hz = Mathf.Lerp(3, 14, gone), g = b.stuck ? Mathf.Lerp(Dim, Bright * (1 + gone), .5f + .5f * Mathf.Sin(b.age * hz * 6.2832f)) : 1.2f;
            Glow(b.r, g, 0);
            b.light.intensity = g * 1.4f;
            if (b.stuck ? b.left > 0 : b.age < MaxFlight) continue;
            alive.RemoveAt(i);
            Burst(b.t.position, b.by);
            Kill(b.t);
        }
        for (int i = waves.Count - 1; i >= 0; i--)
        {
            var w = waves[i];
            w.age += dt;
            float k = w.age / .42f;
            if (k >= 1) { Kill(w.t); waves.RemoveAt(i); continue; }
            w.t.localScale = Vector3.one * (2 * Reach * .8f * (1 - Mathf.Pow(1 - k, 3)));
            Glow(w.r, (1 - k) * (1 - k) * 2.2f, 1);
            w.light.intensity = 5 * (1 - k) * (1 - k);
        }
    }

    // by: the other player who threw it, 0 for him here
    public void Burst(Vector3 at, int by = 0)
    {
        var w = new Wave();
        w.t = Ball("Wave", out w.r, out w.light, 9);
        w.t.position = at;
        waves.Add(w);
        for (int i = 0; i < 90; i++)
        {
            Vector3 way = Random.onUnitSphere;
            way.y = Mathf.Abs(way.y) * 1.2f - .2f;
            sparks.Emit(new ParticleSystem.EmitParams { position = at + way * .08f, velocity = way * Random.Range(2, 11f), startSize = Random.Range(.008f, .026f), startLifetime = Random.Range(.2f, .8f), startColor = Color.Lerp(new Color(.25f, .55f, 1), new Color(.8f, .95f, 1), Random.value) }, 1);
        }
        var smoke = player.body.jet.smoke;
        for (int i = 0; i < 34; i++)
        {
            Vector3 way = Random.onUnitSphere;
            way.y = Mathf.Abs(way.y);
            smoke.Emit(new ParticleSystem.EmitParams { position = at + way * .2f, velocity = way * Random.Range(1, 4.5f), startSize = Random.Range(.25f, .55f), startLifetime = Random.Range(.7f, 1.7f), rotation = Random.value * 360, startColor = new Color(.5f, .52f, .56f, .55f) }, 1);
        }
        // a bomb is heard as 00's is: the bazooka's burst
        Sfx.Boom(at);
        if (World.Main) World.Main.stir.Blast(at, Reach);
        if (!Application.isPlaying) return;
        ChopTree.Blast(at, 1.5f);
        Loose.Blast(at, Reach);
        Glass.Blast(at, Reach);
        Person.Blast(at, Reach, Shove);
        Vector3 to = player.transform.position + Vector3.up * .7f - at;
        float d = to.magnitude, near = 1 - d / Reach;
        player.cam.Shake(.12f * Mathf.Clamp01(1.4f - d / 12));
        if (near > 0 && by != 0) player.Hurt(by, player.transform.position + Vector3.up * .6f, to / Mathf.Max(d, .1f), 130 * near, true, 0, (to / Mathf.Max(d, .1f) + Vector3.up * .5f) * (Shove * near));
        if (near > 0) player.Knock((to / Mathf.Max(d, .1f) + Vector3.up * .5f) * (Shove * near));
    }
}
