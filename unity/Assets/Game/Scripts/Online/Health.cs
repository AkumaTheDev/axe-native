using UnityEngine;

// What is left of the player on this phone: a hundred, less with every hit by others, and after a quiet while it comes back. He takes a hit as the
// people of the shop do (Person.cs): one round makes him reel, more, or a leg shot away, bring him down, and while he lies each round throws the limb
// it goes into. At nothing he lies there dead; when he has got up he is whole again, and for three seconds nobody can hurt him.
public partial class Player
{
    public const float Whole = 100, Quiet = 6, Mends = 14, Spared = 3, Topples = 33, Throws = 2;
    public float Health { get; private set; } = Whole;
    float spared, rested, shaken;
    int legs;

    // blast: how it throws him, when it was no round or blade
    public void Hurt(int by, Vector3 at, Vector3 way, float harm, bool blood = true, int limb = 0, Vector3? blast = null)
    {
        if (spared > 0) return;
        way = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward;
        // (nobody may do more than one whole player's worth at once, whatever his phone says)
        harm = Mathf.Clamp(harm, 0, Whole);
        bool lived = Health > 0, paint = !blood && harm < 8;
        Health = Mathf.Max(0, Health - harm);
        bool dies = lived && Health <= 0;
        rested = 0;
        if (blood && Blood.Main) Blood.Main.Wound(at, way, Mathf.Clamp(harm / 40, .7f, 1.5f));
        if (lived) cam.Shake(Mathf.Min(.07f, .015f + harm * .001f));
        Sfx.Hit(Sfx.Surface.Dust, at);
        if (!body.Down)
        {
            if (!paint) shaken += harm;
            bool falls = shaken >= Topples || !paint && Online.Leg(limb) && ++legs > 1;
            // (strapped in he only falls out of the car when it is over, and nobody is thrown down again as soon as he stands)
            if (!dies && (!falls || cooldown > 0 || body.car)) { body.Reel(at, way, limb, paint ? .35f : 1); return; }
            cooldown = 0;
            Knock(blast ?? way * Throws);
        }
        if (!blast.HasValue) body.Struck(limb, at, way);
        if (!dies) return;
        body.Dies(limb == Online.Skull);
        if (Online.Main) Online.Main.Fell(by);
    }

    public void Mend(float dt)
    {
        spared = Mathf.Max(0, spared - dt);
        shaken = Mathf.MoveTowards(shaken, 0, 16 * dt);
        rested += dt;
        if (body.Down || Health <= 0 || rested <= Quiet) return;
        Health = Mathf.Min(Whole, Health + Mends * dt);
        legs = 0;
    }
    // on his feet again
    public void Up_() { shaken = 0; legs = 0; if (Health <= 0) { Health = Whole; spared = Spared; } }
}
