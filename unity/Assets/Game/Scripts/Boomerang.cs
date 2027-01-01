using System.Collections.Generic;
using UnityEngine;

// Axe's particle axe (its src/main.js): held down, the square charges it, let go, it flies where he looks, turning end over end, skips off the
// ground like a stone, and comes back to his hand from as far as it was charged for, or from what it has struck.
public class Boomerang : MonoBehaviour
{
    // Axe's own numbers
    public const float Speed = 18, Back = 22, Range = 14, Charge = 2, Most = 3, Spin = 20, Drop = 5, Height = .42f, Caught = .5f;
    public const float Gone = .62f;
    const float Launch = .3f, Round = .16f;
    public Player player;
    public Material dots;
    public Transform held, flying;
    public enum Phase { Rest, Draws, Throws, Out, Home }
    public Phase phase { get; private set; }
    public float Charged => phase == Phase.Draws ? charge / Charge : 0;
    public bool Full => phase == Phase.Draws && charge >= Charge;
    public bool Away => phase == Phase.Out || phase == Phase.Home;
    public bool Busy => phase != Phase.Rest;
    // for checks
    public int Hits { get; private set; }
    public int Bounces => skips;
    public float Farthest { get; private set; }
    // the arm: how far the throw has come, 0 drawn back to 1 through, and how much of it shows; and the hand held out to catch
    public float Swung { get; private set; }
    public float Shows { get; private set; }
    public float Reaches { get; private set; }
    float charge, since, range, timeout, angle;
    int skips;
    Vector3 vel, from, was;
    readonly HashSet<Object> struck = new HashSet<Object>();
    static Mesh mesh;

    // four corners to every one of Axe's points
    public static Mesh Points()
    {
        if (mesh) return mesh;
        var raw = Resources.Load<TextAsset>("spark").bytes;
        var p = new float[raw.Length / 4];
        System.Buffer.BlockCopy(raw, 0, p, 0, raw.Length);
        int n = p.Length / 3;
        var v = new Vector3[n * 4]; var u = new Vector2[n * 4]; var f = new int[n * 6];
        for (int i = 0; i < n; i++)
            for (int k = 0; k < 6; k++)
            {
                if (k < 4) { v[i * 4 + k] = new Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]) * Height; u[i * 4 + k] = new Vector2(k & 1, k >> 1); }
                f[i * 6 + k] = i * 4 + (k == 0 ? 0 : k == 1 || k == 3 ? 2 : k == 2 || k == 5 ? 1 : 3);
            }
        mesh = new Mesh { name = "spark" };
        mesh.vertices = v; mesh.uv = u; mesh.triangles = f;
        mesh.RecalculateBounds();
        return mesh;
    }

    void Make()
    {
        if (held) return;
        Transform One(string name, Vector3 mid)
        {
            var o = new GameObject(name) { layer = 2 };
            var d = new GameObject("Dots", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            d.transform.SetParent(o.transform, false);
            d.transform.localPosition = -mid;
            d.GetComponent<MeshFilter>().sharedMesh = Points();
            d.GetComponent<MeshRenderer>().sharedMaterial = dots;
            o.SetActive(false);
            return o.transform;
        }
        held = One("Spark", Vector3.zero);
        // it turns round its own middle
        flying = One("Thrown", Points().bounds.center);
    }

    // in his hand or not
    public void Hold(bool on)
    {
        Make();
        if (!on) { phase = Phase.Rest; charge = 0; Shows = Reaches = 0; flying.gameObject.SetActive(false); }
        player.body.spark = on;
        player.body.arms.Take(held);
        held.gameObject.SetActive(on && !Away);
    }

    // want: the finger is on the square; may: his hands are free
    public void Tick(bool want, bool may, float dt)
    {
        if (dt <= 0) return;
        since += dt;
        switch (phase)
        {
            case Phase.Rest:
                Shows = Mathf.MoveTowards(Shows, 0, dt / .3f);
                Reaches = Mathf.MoveTowards(Reaches, 0, dt / .3f);
                if (!want || !may) break;
                phase = Phase.Draws; charge = 0; Swung = 0;
                break;
            case Phase.Draws:
                if (!may) { phase = Phase.Rest; charge = 0; break; }
                Shows = Mathf.MoveTowards(Shows, 1, dt / .16f);
                Reaches = Mathf.MoveTowards(Reaches, 0, dt / .15f);
                if (want) { charge = Mathf.Min(charge + dt, Charge); break; }
                phase = Phase.Throws; since = 0;
                range = Range * (1 + charge / Charge * (Most - 1));
                timeout = .8f * range / Range;
                break;
            case Phase.Throws:
                Shows = Mathf.MoveTowards(Shows, 1, dt / .12f);
                Swung = Through(since / Launch) * Gone;
                if (since >= Launch) Go(player.Aimed());
                break;
            default:
                // the arm goes on through, and comes back
                if (Swung < 1) Swung = Mathf.MoveTowards(Swung, 1, dt / .16f); else Shows = Mathf.MoveTowards(Shows, 0, dt / .28f);
                for (float left = dt; left > 1e-5f && Away; left -= 1f / 60) Fly(Mathf.Min(left, 1f / 60));
                float near = Vector3.Distance(flying.position, Hand);
                Reaches = Mathf.MoveTowards(Reaches, phase == Phase.Home && near < Back * .28f ? 1 : 0, dt / .2f);
                break;
        }
    }
    // slow to start and fastest as it leaves his hand
    static float Through(float t) => t < .35f ? 0 : Mathf.Pow((t - .35f) / .65f, 1.7f);

    Vector3 Hand => player.body.arms.SparkHand;

    void Go(Vector3 at)
    {
        from = player.body.arms.SparkMiddle;
        vel = (at - from).normalized * Speed;
        phase = Phase.Out;
        since = 0; angle = 0; skips = 0; Farthest = 0;
        struck.Clear();
        held.gameObject.SetActive(false);
        flying.gameObject.SetActive(true);
        flying.position = was = from;
        Sfx.Whirls();
        whirred = 0;
    }

    float whirred;
    void Fly(float dt)
    {
        was = flying.position;
        angle += Spin * dt;
        Vector3 at = was, way;
        if (phase == Phase.Out)
        {
            vel += Vector3.down * (Drop * dt);
            Vector3 step = vel * dt;
            if (Meets(step, true)) return;
            at = flying.position == was ? was + step : flying.position;
            float low = Land.H(at.x, at.z) + Round + .02f;
            if (at.y < low)
            {
                at.y = low;
                // off the slope as it lies there
                const float D = .3f;
                Vector3 up = new Vector3(Land.H(at.x - D, at.z) - Land.H(at.x + D, at.z), 2 * D, Land.H(at.x, at.z - D) - Land.H(at.x, at.z + D)).normalized;
                if (Vector3.Dot(vel, up) < 0) Skip(up);
            }
            flying.position = at;
            Farthest = Mathf.Max(Farthest, Vector3.Distance(at, from));
            if (Vector3.Distance(at, from) >= range || since > timeout || skips >= 6) Home();
            way = vel.normalized;
        }
        else
        {
            Vector3 to = Hand - was;
            if (to.magnitude < Caught) { Catch(); return; }
            way = to.normalized;
            Vector3 step = way * Mathf.Min(Back * dt, to.magnitude);
            if (since > .1f) Meets(step, false);
            at = was + step;
            float low = Land.H(at.x, at.z) + .05f;
            if (Hand.y > low - .3f) at.y = Mathf.Max(at.y, low);
            flying.position = at;
            if (since > timeout + range / Back + 8) { Catch(); return; }
        }
        // end over end, leaning a little, as from a right hand
        Vector3 flat = new Vector3(way.x, 0, way.z);
        if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
        Quaternion q = Quaternion.LookRotation(flat) * Quaternion.Euler(0, 0, -20);
        flying.rotation = q * Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.right) * Quaternion.Euler(0, 90, 0);
        // each half turn is heard
        whirred += dt;
        if (whirred > .3f) { whirred = 0; Sfx.Whirls(); }
    }

    void Skip(Vector3 off)
    {
        // off the ground as in Axe: a good half of the bounce is lost, hardly any of the speed along it
        Vector3 up = Vector3.Project(vel, off);
        vel = (vel - up) * .93f - up * .55f;
        skips++;
        Sfx.Hit(Sfx.Surface.Dust, flying.position);
        player.shots.Dust(flying.position - off * Round, off * 1.2f + vel * .06f, .22f, .5f);
    }

    static readonly RaycastHit[] met = new RaycastHit[16];
    // what lies in its way in this step; true when it turned back there
    bool Meets(Vector3 step, bool out_)
    {
        float far = step.magnitude;
        if (far < 1e-5f) return false;
        Vector3 way = step / far, speed = way * (out_ ? vel.magnitude : Back);
        Glass.Strike(was, was + step + way * Round, 1, speed);
        // another player
        if (Online.Main && Online.Main.Met(was - way * Round, way, far + 2 * Round, Round, out var there, out int limb) is Online.Other o && struck.Add(o.g))
        {
            Hits++;
            Online.Main.Strike(o, there, way, 45, true, limb);
            Strikes(there);
            if (out_) { flying.position = there - way * Round; Home(); return true; }
        }
        // people and the tiger by their own skin
        if (Flesh.Ray(was - way * Round, way, far + 2 * Round, out var f) && struck.Add(f.skin))
        {
            Hits++;
            if (f.who) f.who.Wound(null, f.at, way, 50, 1.2f);
            else if (Blood.Main) Blood.Main.Wound(f.at, way);
            Strikes(f.at);
            if (out_) { flying.position = f.at - way * Round; Home(); return true; }
        }
        int n = Physics.SphereCastNonAlloc(was - way * Round, Round * .6f, way, met, far + Round, Glass.Seen, QueryTriggerInteraction.Ignore);
        int best = -1;
        for (int i = 0; i < n; i++)
        {
            var c = met[i].collider;
            // (the open ground is seen to in Fly)
            if (met[i].distance <= 0 || Named.Ground(c) || Person.Of(c) || c.transform.IsChildOf(player.transform)) continue;
            if (global::Loose.Shot(c, met[i].point, way, 6)) { if (struck.Add(c)) { Hits++; Strikes(met[i].point); } continue; }
            if (best < 0 || met[i].distance < met[best].distance) best = i;
        }
        if (best < 0) return false;
        var h = met[best];
        var tree = h.collider.GetComponentInParent<ChopTree>();
        if (tree && tree.Stands)
        {
            if (!struck.Add(tree)) return false;
            Hits++;
            tree.Hit(was);
            Strikes(h.point);
            if (out_) { flying.position = h.point + h.normal * Round; Home(); return true; }
            return false;
        }
        // on its way home nothing else holds it up, as in Axe
        if (!out_ || Vector3.Dot(vel, h.normal) > 0) return false;
        flying.position = h.point + h.normal * (Round + .01f);
        Skip(h.normal);
        return false;
    }
    void Strikes(Vector3 at)
    {
        Sfx.Hit(Sfx.Surface.Wood, at);
        player.cam.Shake(.03f);
    }
    void Home() { phase = Phase.Home; since = 0; }
    void Catch()
    {
        phase = Phase.Rest;
        flying.gameObject.SetActive(false);
        held.gameObject.SetActive(player.body.spark);
        player.cam.Shake(.012f);
        Sfx.Smack();
    }
}
