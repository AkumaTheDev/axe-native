using UnityEngine;

// Shots between players. Whether somebody is hit is found on the phone of the one who shoots, on what he sees: he never has to aim ahead of the
// line. How much is left of a player only his own phone says: it takes what it is told, within bounds, and tells the others.
public partial class Online
{
    public const int Shoots = 7, Hurts = 8, Falls = 9;
    readonly Wire said = new Wire(64);
    // what is sent, for checks
    [System.NonSerialized] public System.Action<Wire> also;

    // a player who can be hit: his trunk, his head and his legs, as they are drawn in this picture
    public Other Met(Vector3 from, Vector3 way, float far, float thick, out Vector3 at, out bool skull)
    {
        Other best = null; at = from + way * far; skull = false;
        foreach (var o in others.Values)
        {
            if (!o.g || !o.g.Shown || (o.Now.has & Told.Has.Down) != 0) continue;
            Vector3 hips = o.g.Bone(0).position, head = o.g.Head;
            if (Vector3.Cross(hips - from, way).sqrMagnitude > 2.2f * 2.2f) continue;
            void Try(Vector3 a, Vector3 b, float r, bool top, ref Other best, ref Vector3 at, ref bool skull)
            {
                if (!Passes(from, way, far, a, b, r + thick, out float d)) return;
                far = d; best = o; at = from + way * d; skull = top;
            }
            Try(hips, o.g.Bone(3).position, .17f, false, ref best, ref at, ref skull);
            Try(head + Vector3.up * .06f, head + Vector3.up * .18f, .24f, true, ref best, ref at, ref skull);
            Try(o.g.Bone(6).position, o.g.Bone(8).position, .09f, false, ref best, ref at, ref skull);
            Try(o.g.Bone(10).position, o.g.Bone(12).position, .09f, false, ref best, ref at, ref skull);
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
    public void Strike(Other o, Vector3 at, Vector3 way, float harm, bool blood = true)
    {
        said.Clear(); said.Byte(2); said.Byte(Hurts); said.Short(o.id); said.Byte(Mathf.Clamp(Mathf.RoundToInt(harm), 1, 200)); said.Byte(blood ? 1 : 0);
        said.Near(at - o.g.Bone(0).position);
        for (int i = 0; i < 3; i++) said.Part(way[i], 1);
        Send();
        if (blood && Blood.Main) Blood.Main.Wound(at, way, Mathf.Clamp(harm / 40, .7f, 1.5f));
    }
    // by: whose work it was
    public void Fell(int by) { said.Clear(); said.Byte(2); said.Byte(Falls); said.Short(by); Send(); Tell(by, Me); }

    public string NameOf(int id) => id == Me ? "You" : others.TryGetValue(id, out var o) ? o.name : "Somebody";
    // the last thing that happened between players, for the screen
    public string News { get; private set; }
    public float NewsAt { get; private set; } = -99;
    void Tell(int by, int who) { News = by == who ? NameOf(who) + " fell" : $"{NameOf(by)} took down {(who == Me ? "you" : NameOf(who))}"; NewsAt = Time.unscaledTime; }

    void Fought(int who, int kind)
    {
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
            if (hurt == Me) { player.Hurt(who, player.body.Pose_.Hips + Vector3.ClampMagnitude(off, 1.2f), way, harm, blood); return; }
            if (blood && others.TryGetValue(hurt, out var h) && h.g && h.g.Shown && Blood.Main) Blood.Main.Wound(h.g.Bone(0).position + Vector3.ClampMagnitude(off, 1.2f), way, Mathf.Clamp(harm / 40, .7f, 1.5f));
        }
        else if (kind == Falls) { int by = wire.UShort(); if (!wire.Broken) Tell(by, who); }
    }
}
