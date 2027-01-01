using UnityEngine;

// Shots between players. Whether somebody is hit is found on the phone of the one who shoots, on what he sees: he never has to aim ahead of the
// line. How much is left of a player only his own phone says: it takes what it is told, within bounds, and tells the others.
public partial class Online
{
    public const int Shoots = 7, Hurts = 8, Falls = 9, Pushes = 10;
    readonly Wire said = new Wire(64);
    // what is sent, for checks
    [System.NonSerialized] public System.Action<Wire> also;

    // the parts of him that are hit, each on its own: the names his doll has them by (Doll.cs)
    public static readonly string[] Limbs = { "torso", "head", "thighL", "shinL", "thighR", "shinR", "armL", "foreArmL", "armR", "foreArmR" };
    public const int Skull = 1;
    public static bool Leg(int limb) => limb >= 2 && limb < 6;
    // as 00 has it: the head is the worst place, an arm or a leg the least
    public static float Worth(int limb) => limb == Skull ? 2.4f : limb >= 2 ? .7f : 1;

    // a player who can be hit, standing or lying: every part of him as it is drawn in this picture
    public Other Met(Vector3 from, Vector3 way, float far, float thick, out Vector3 at, out int limb)
    {
        Other best = null; at = from + way * far; limb = 0;
        foreach (var o in others.Values)
        {
            if (!o.g || !o.g.Shown) continue;
            Vector3 hips = o.g.Bone(0).position, head = o.g.Head;
            if (Vector3.Cross(hips - from, way).sqrMagnitude > 2.2f * 2.2f) continue;
            void Try(Vector3 a, Vector3 b, float r, int part, ref Other best, ref Vector3 at, ref int limb)
            {
                if (!Passes(from, way, far, a, b, r + thick, out float d)) return;
                far = d; best = o; at = from + way * d; limb = part;
            }
            Vector3 top = o.g.Bone(5).up;
            Try(hips, o.g.Bone(3).position, .17f, 0, ref best, ref at, ref limb);
            Try(head + top * .06f, head + top * .18f, .24f, Skull, ref best, ref at, ref limb);
            for (int s = 0; s < 2; s++)
            {
                Vector3 hip = o.g.Bone(6 + s * 4).position, knee = o.g.Bone(7 + s * 4).position, foot = o.g.Bone(8 + s * 4).position;
                Try(hip, knee, .09f, 2 + s * 2, ref best, ref at, ref limb);
                Try(knee, foot, .08f, 3 + s * 2, ref best, ref at, ref limb);
                Vector3 arm = o.g.Bone(14 + s * 3).position, elbow = o.g.Bone(15 + s * 3).position, hand = o.g.Bone(16 + s * 3).position;
                Try(arm, elbow, .055f, 6 + s * 2, ref best, ref at, ref limb);
                Try(elbow, hand, .05f, 7 + s * 2, ref best, ref at, ref limb);
            }
        }
        return best;
    }

    // does a line come within r of a limb from a to b; d: how far along it goes in
    public static bool Passes(Vector3 from, Vector3 way, float far, Vector3 a, Vector3 b, float r, out float d)
    {
        Vector3 limb = b - a, off = from - a;
        float l = limb.sqrMagnitude, across = Vector3.Dot(way, limb), along = Vector3.Dot(off, limb), ahead = Vector3.Dot(way, off), low = l - across * across;
        // the place on the limb that the line passes nearest, and the place on the line nearest to that
        float u = low > 1e-6f ? Mathf.Clamp01((along - across * ahead) / low) : Mathf.Clamp01(along / Mathf.Max(l, 1e-6f));
        d = Mathf.Clamp(Vector3.Dot(a + limb * u - from, way), 0, far);
        if (l > 1e-6f) { u = Mathf.Clamp01(Vector3.Dot(from + way * d - a, limb) / l); d = Mathf.Clamp(Vector3.Dot(a + limb * u - from, way), 0, far); }
        float miss = (from + way * d - a - limb * u).sqrMagnitude;
        if (miss > r * r) return false;
        d = Mathf.Max(0, d - Mathf.Sqrt(r * r - miss));
        return true;
    }

    void Send() { also?.Invoke(said); Event(said); }

    // he has fired: the others see and hear it. ends: what the shot stops at
    public void Shot(int gun, Vector3 from, Vector3 to, bool ends)
    {
        said.Clear(); said.Byte(2); said.Byte(Shoots); said.Byte(gun); said.Byte(ends ? 1 : 0); said.Place(from); said.Place(to);
        Send();
    }

    // what he did to somebody: all who are near see the blood, the one himself takes it
    public void Strike(Other o, Vector3 at, Vector3 way, float harm, bool blood = true, int limb = 0)
    {
        said.Clear(); said.Byte(2); said.Byte(Hurts); said.Short(o.id); said.Byte(Mathf.Clamp(Mathf.RoundToInt(harm), 1, 200)); said.Byte(blood ? 1 : 0);
        said.Near(at - o.g.Bone(0).position);
        for (int i = 0; i < 3; i++) said.Part(way[i], 1);
        said.Byte(limb);
        Send();
        // he starts at once, before his own phone has answered
        o.g.Jolt(at, way, limb, harm);
        if (blood && Blood.Main) Blood.Main.Wound(at, way, Mathf.Clamp(harm / 40, .7f, 1.5f));
    }
    // by: whose work it was
    public void Fell(int by) { said.Clear(); said.Byte(2); said.Byte(Falls); said.Short(by); Send(); Tell(by, Me); }

    // he has pushed the button of some traffic lights: how long until the green man
    public void Pushed(bool shop, int a, int b, float wait)
    {
        said.Clear(); said.Byte(2); said.Byte(Pushes); said.Byte(shop ? 1 : 0); said.Short(a); said.Short(b); said.Short(Mathf.RoundToInt(wait * 100));
        Send();
    }

    public string NameOf(int id) => id == Me ? "You" : others.TryGetValue(id, out var o) ? o.name : "Somebody";
    // the last thing that happened between players, for the screen
    public string News { get; private set; }
    public float NewsAt { get; private set; } = -99;
    void Tell(int by, int who) { News = by == who ? NameOf(who) + " fell" : $"{NameOf(by)} took down {(who == Me ? "you" : NameOf(who))}"; NewsAt = Time.unscaledTime; }

    void Fought(int who, int kind)
    {
        if (kind == Pushes)
        {
            bool shop = wire.Byte() != 0; int a = wire.Short(), b = wire.Short(); float wait = wire.Short() / 100f;
            if (!wire.Broken && Tarmac.Main && wait > 0 && wait < 120) Tarmac.Main.Heard(shop, a, b, wait, Tarmac.Clock);
            return;
        }
        if (!others.TryGetValue(who, out var o)) return;
        if (kind == Shoots)
        {
            int gun = wire.Byte(); bool ends = wire.Byte() != 0;
            Vector3 from = wire.Place(), to = wire.Place();
            if (wire.Broken || gun >= GunSpec.All.Length || (from - player.transform.position).magnitude > 250 || (to - from).magnitude > 200) return;
            // from his gun as it is seen here
            if (o.g && o.g.Shown) { Vector3 hand = o.g.Bone(19).position, way = (to - hand).normalized; if ((hand - from).sqrMagnitude < 9) from = hand + way * .45f; }
            player.marker.Seen(gun, from, to, ends, who);
        }
        else if (kind == Hurts)
        {
            int hurt = wire.UShort(); float harm = wire.Byte(); bool blood = wire.Byte() != 0;
            Vector3 off = wire.Near(), way = new Vector3(wire.Part(1), wire.Part(1), wire.Part(1));
            if (wire.Broken) return;
            int limb = wire.n < wire.end ? wire.Byte() : 0;
            if (limb >= Limbs.Length) limb = 0;
            if (hurt == Me) { player.Hurt(who, player.body.Middle + Vector3.ClampMagnitude(off, 1.2f), way, harm, blood, limb); return; }
            if (blood && others.TryGetValue(hurt, out var h) && h.g && h.g.Shown && Blood.Main) Blood.Main.Wound(h.g.Bone(0).position + Vector3.ClampMagnitude(off, 1.2f), way, Mathf.Clamp(harm / 40, .7f, 1.5f));
        }
        else if (kind == Falls) { int by = wire.UShort(); if (wire.Broken) return; Tell(by, who); if (o.g) o.g.Dies(); }
    }
}
