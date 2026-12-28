using UnityEngine;

// 00's magazine and trigger for the paintball marker (things/gun/sim.rs, paintball.ron), one 60th of a second at a time.
public class GunSim
{
    public const int Mag = 100, CooldownTicks = 8, ReloadTicks = 120, EmptyReloadTicks = 150, DrawTicks = 16, HoldTicks = 45;
    public const float Range = 70, Kick = .05f, KickMax = .4f, Decay = .85f, HipSpread = .03f, AimSpread = .008f, MoveBloom = .004f, AimedBloom = .35f, RecoilSpread = .004f, AimEase = .18f, HipEase = .22f;
    const float ReloadEase = 8;
    public int mag = Mag, reload, reloadLen, cooldown, draw, sinceShot = 1 << 20, shots;
    public float recoil, aimW, hipW;

    static float Snap(float x) => x < 1e-4f ? 0 : x > 1 - 1e-4f ? 1 : x;
    public void Draw() { draw = DrawTicks; recoil = aimW = hipW = 0; cooldown = 0; }

    public float Spread(float speed)
    {
        float bloom = speed > .5f ? speed * MoveBloom : 0;
        bool aimed = aimW > .5f;
        return (aimed ? AimSpread : HipSpread) + bloom * (aimed ? AimedBloom : 1) + recoil * RecoilSpread;
    }

    public float ReloadShare => reload == 0 ? 0 : 1 - reload / (float)reloadLen;
    public float ReloadWeight => reload == 0 || reloadLen == 0 ? 0 : Ik.Smooth(Mathf.Min((reloadLen - reload) / ReloadEase, reload / ReloadEase, 1));
    void StartReload() { reloadLen = mag == 0 ? EmptyReloadTicks : ReloadTicks; reload = reloadLen; }

    // true when a ball leaves this tick; cone is how wide it may stray
    public bool Tick(bool fire, bool aim, bool wantReload, float speed, out float cone)
    {
        cone = 0;
        if (wantReload && draw == 0 && reload == 0 && mag < Mag) StartReload();
        recoil = Snap(recoil * Decay);
        aimW = Snap(aimW + ((aim ? 1 : 0) - aimW) * AimEase);
        bool pointing = !aim && (fire || sinceShot < HoldTicks);
        hipW = Snap(hipW + ((pointing ? 1 : 0) - hipW) * HipEase);
        if (draw > 0) draw--;
        sinceShot++;
        if (cooldown > 0) cooldown--;
        if (reload > 0 && --reload == 0) mag = Mag;
        if (!fire || cooldown > 0 || reload > 0 || draw > 0) return false;
        if (mag == 0) { StartReload(); return false; }
        cooldown = CooldownTicks;
        recoil = Mathf.Min(recoil + Kick, KickMax);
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
