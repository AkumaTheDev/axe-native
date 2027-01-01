using UnityEngine;

// What is left of the player on this phone: a hundred, less with every hit by others, and after a quiet while it comes back. At nothing he goes
// down; when he has got up he is whole again, and for three seconds nobody can hurt him.
public partial class Player
{
    public const float Whole = 100, Quiet = 6, Mends = 14, Spared = 3;
    public float Health { get; private set; } = Whole;
    float spared, rested;

    public void Hurt(int by, Vector3 at, Vector3 way, float harm, bool blood = true)
    {
        if (body.Down || spared > 0 || Health <= 0) return;
        // (nobody may do more than one whole player's worth at once, whatever his phone says)
        Health = Mathf.Max(0, Health - Mathf.Clamp(harm, 0, Whole));
        rested = 0;
        if (blood && Blood.Main) Blood.Main.Wound(at, way, Mathf.Clamp(harm / 40, .7f, 1.5f));
        cam.Shake(Mathf.Min(.07f, .015f + harm * .001f));
        Sfx.Hit(Sfx.Surface.Dust, at);
        if (Health > 0) return;
        if (Online.Main) Online.Main.Fell(by);
        cooldown = 0;
        Knock(way.normalized * Mathf.Clamp(harm * .07f, 2, 7) + Vector3.up * 1.6f);
    }

    public void Mend(float dt)
    {
        spared = Mathf.Max(0, spared - dt);
        rested += dt;
        if (!body.Down && Health > 0 && Health < Whole && rested > Quiet) Health = Mathf.Min(Whole, Health + Mends * dt);
    }
    // on his feet again
    public void Up_() { if (Health <= 0) { Health = Whole; spared = Spared; } }
}
