using UnityEngine;

// 00's magazine and trigger (things/gun/sim.rs), one 60th of a second at a time.
public class GunSim
{
    public const int HoldTicks = 45;
    const float ReloadEase = 8;
    public readonly GunSpec spec;
    public int mag, reload, reloadLen, cooldown, draw, sinceShot = 1 << 20, shots;
    public float recoil, aimW, hipW;
    // how far (ticks) it is past the last one, for drawing in between
    public float part;
    bool held;

    public GunSim(GunSpec spec) { this.spec = spec; mag = spec.mag; }

    static float Snap(float x) => x < 1e-4f ? 0 : x > 1 - 1e-4f ? 1 : x;
    public void Draw() { draw = spec.draw; recoil = aimW = hipW = 0; cooldown = 0; held = true; }

    public float Spread(float speed)
    {
        float bloom = speed > .5f ? speed * spec.move : 0;
        bool aimed = aimW > .5f;
        return (aimed ? spec.aim : spec.hip) + bloom * (aimed ? spec.aimed : 1) + recoil * spec.climb;
    }

    public float ReloadShare => reload == 0 ? 0 : 1 - reload / (float)reloadLen;
    public float ReloadWeight => reload == 0 || reloadLen == 0 ? 0 : Ik.Smooth(Mathf.Min((reloadLen - reload) / ReloadEase, reload / ReloadEase, 1));
    void StartReload() { reloadLen = mag == 0 ? spec.empty : spec.reload; reload = reloadLen; }

    // true when a shot leaves this tick; cone is how wide it may stray
    public bool Tick(bool fire, bool aim, bool wantReload, float speed, out float cone)
    {
        cone = 0;
        if (wantReload && draw == 0 && reload == 0 && mag < spec.mag) StartReload();
        recoil = Snap(recoil * spec.decay);
        aimW = Snap(aimW + ((aim ? 1 : 0) - aimW) * spec.aimEase);
        bool pointing = !aim && (fire || sinceShot < HoldTicks);
        hipW = Snap(hipW + ((pointing ? 1 : 0) - hipW) * spec.hipEase);
        if (draw > 0) draw--;
        sinceShot++;
        if (cooldown > 0) cooldown--;
        if (reload > 0 && --reload == 0) mag = spec.mag;
        // what is not automatic fires once a press
        bool pull = fire && (spec.auto || !held);
        held = fire;
        if (!pull || cooldown > 0 || reload > 0 || draw > 0) return false;
        if (mag == 0) { StartReload(); return false; }
        cooldown = spec.cooldown;
        recoil = Mathf.Min(recoil + spec.kick, spec.kickMax);
        mag--;
        sinceShot = 0;
        shots++;
        cone = Spread(speed);
        if (mag == 0) StartReload();
        return true;
    }

    // evenly inside a cone of that half angle
    public static Vector3 InCone(Vector3 dir, float cone)
    {
        float a = Random.value * Mathf.PI * 2, r = cone * Mathf.Sqrt(Random.value);
        Vector3 u = Vector3.Cross(dir, Mathf.Abs(dir.y) < .9f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(dir, u);
        return (dir + u * (Mathf.Cos(a) * r) + v * (Mathf.Sin(a) * r)).normalized;
    }
}
