using System.Collections.Generic;
using UnityEngine;

// The buttons of the traffic lights. By the shop the cars have green until somebody asks; then WAIT lights up, and after a few seconds the lights
// go to red and the green man comes. At a crossroads the two roads take turns, and who asks gets his own turn when the green of the road that has
// it is over; the next two greens are shorter for it, so that the turns are where they were again and nobody has to be told of them later.
public partial class Tarmac
{
    // one crossing, or all four ways over a crossroads
    public class Spot
    {
        public bool shop; public int a, b;
        // when the last green man came or comes, and the one before him; when it was last asked
        public double man = Never, before = Never, asked = Never;
        public GameObject on;
        public readonly Material[] with = new Material[2];
        public readonly int[] burns = { -1, -1 };
        public double beep;

        // has somebody asked and waits still; would a push do something now
        public bool Waits(double now) => now >= asked && now < man;
        public bool Takes(double now) => !Waits(now) && !(now >= man && now < man + Man);
        // the green man this push brings
        public double Ask(double now)
        {
            if (!shop) { double t = System.Math.Ceiling((now + 1) / Half) * Half; return now < man + 2 * Half ? System.Math.Max(t, man + 2 * Half) : t; }
            return System.Math.Max(now + Answer, man + Man + Over_ + Both + Least) + Amber + Clear;
        }
        public void Set(double now, double at) { if (at <= man) return; before = man; man = at; asked = now; }
        public Burns Now(double now, bool east)
        {
            // (while the new one waits the old one may not be over)
            double m = now < man - (shop ? Amber + Clear : 0) && before > Never ? before : man;
            var b = shop ? Shop_(now - m) : Turns(now, m, east);
            b.wait = Waits(now);
            return b;
        }
    }
    const double Never = -1e9;
    public struct Burns { public bool red, amber, green, man, wait; }

    // ---- seconds. From the push to amber, and the shortest green between two who ask; amber, all red, green man, red until he is over, red and amber
    public const float Answer = 3.5f, Least = 8, Amber = 3, Clear = 1.5f, Man = 7, Over_ = 6.5f, Both = 2;
    // t: since the green man came
    static Burns Shop_(double t)
    {
        t += Amber + Clear;
        if (t < 0) return new Burns { green = true };
        if (t < Amber) return new Burns { amber = true };
        if ((t -= Amber + Clear) < 0) return new Burns { red = true };
        if (t < Man) return new Burns { red = true, man = true };
        if ((t -= Man) < Over_) return new Burns { red = true };
        return t < Over_ + Both ? new Burns { red = true, amber = true } : new Burns { green = true };
    }
    // at a crossroads: half a turn is one road's; all who walk have theirs between two halves
    public const float AllRed = 2, Half = 25, Walkers = 14;
    static Burns Turns(double now, double man, bool east)
    {
        double k = System.Math.Floor(now / Half), t = now - k * Half, part = Half;
        if (now >= man && now < man + 2 * Half)
        {
            if ((t = now - man) < Walkers) return new Burns { red = true, man = t < Man };
            k = System.Math.Round(man / Half); t -= Walkers; part = Half - Walkers / 2;
            if (t >= part) { t -= part; k++; }
        }
        if ((((long)k & 1) != 0) != east || t >= part - AllRed) return new Burns { red = true };
        return t < Both ? new Burns { red = true, amber = true } : t < part - AllRed - Amber ? new Burns { green = true } : new Burns { amber = true };
    }

    // ---- what burns on each
    static readonly int Cars_ = Shader.PropertyToID("_Cars"), Walk_ = Shader.PropertyToID("_Walk");
    readonly List<Spot> spots = new List<Spot>();
    public static double Clock => (System.DateTime.UtcNow - System.DateTime.UnixEpoch).TotalSeconds;
    void Update() => Light(Clock);
    public Spot SpotOf(bool shop, int a, int b)
    {
        foreach (var s in spots) if (s.shop == shop && s.a == a && s.b == b) return s;
        var n = new Spot { shop = shop, a = a, b = b };
        spots.Add(n);
        return n;
    }
    // its posts stand here again: the lamps of each of its two roads
    Spot Stands(bool shop, int a, int b, GameObject on)
    {
        var s = SpotOf(shop, a, b);
        s.on = on;
        for (int i = 0; i < 2; i++) { if (!s.with[i]) s.with[i] = new Material(signal) { name = "signals" }; s.burns[i] = -1; }
        return s;
    }
    public void Light(double now)
    {
        for (int i = spots.Count - 1; i >= 0; i--)
        {
            var s = spots[i];
            if (!s.on)
            {
                // out of sight; forgotten when its turn is over
                for (int k = 0; k < 2; k++) if (s.with[k]) { Gone(s.with[k]); s.with[k] = null; }
                if (now > s.man + 2 * Half) spots.RemoveAt(i);
                continue;
            }
            for (int k = 0; k < 2; k++)
            {
                var b = s.Now(now, k == 1);
                if (k == 0 && b.man && now >= s.beep) { s.beep = now + .22; if (Application.isPlaying) Sfx.Beep(Nearest(s)); }
                int is_ = (b.red ? 1 : 0) | (b.amber ? 2 : 0) | (b.green ? 4 : 0) | (b.man ? 8 : 0) | (b.wait ? 16 : 0);
                if (is_ == s.burns[k]) continue;
                s.burns[k] = is_;
                s.with[k].SetVector(Cars_, new Vector4(b.red ? 1 : 0, b.amber ? 1 : 0, b.green ? 1 : 0, 0));
                s.with[k].SetVector(Walk_, new Vector4(b.man ? 0 : 1, b.man ? 1 : 0, b.wait ? 1 : 0, 0));
            }
        }
    }

    // ---- the buttons: where each is, which way it looks, and which lights it belongs to
    public class Button { public Transform post; public Vector3 at, looks; public Spot of; }
    readonly List<Button> buttons = new List<Button>();
    // (on the face of the box: blender/signals.py)
    const float ButtonUp = 1.078f, ButtonOut = .135f;
    void Button_(Transform post, Spot of) => buttons.Add(new Button { post = post, of = of, looks = -post.forward, at = post.position + Vector3.up * ButtonUp - post.forward * ButtonOut });
    Vector3 Nearest(Spot s)
    {
        var cam = Camera.main;
        Vector3 from = cam ? cam.transform.position : Vector3.zero, best = from + Vector3.up * 999;
        foreach (var b in buttons) if (b.post && b.of == s && (b.at - from).sqrMagnitude < (best - from).sqrMagnitude) best = b.at;
        return best;
    }
    // the one he stands before
    public Button Before_(Vector3 at, float reach)
    {
        Button best = null;
        for (int i = buttons.Count - 1; i >= 0; i--)
        {
            var b = buttons[i];
            if (!b.post) { buttons.RemoveAt(i); continue; }
            Vector3 d = at - b.at;
            if (d.y < -2.2f || d.y > .5f) continue;
            d.y = 0;
            if (d.magnitude > reach || Vector3.Dot(d, b.looks) < .05f) continue;
            reach = d.magnitude; best = b;
        }
        return best;
    }

    // somebody pushes it: here, or on another phone (then it says how long it is until the green man)
    public void Push(Spot s, double now)
    {
        if (!s.Takes(now)) return;
        double man = s.Ask(now);
        s.Set(now, man);
        if (Online.Main) Online.Main.Pushed(s.shop, s.a, s.b, (float)(man - now));
    }
    public void Heard(bool shop, int a, int b, float wait, double now)
    {
        var s = SpotOf(shop, a, b);
        if (!s.Takes(now)) return;
        double man = now + wait;
        // (the turns of a crossroads change at the same moments everywhere)
        s.Set(now, shop ? man : System.Math.Round(man / Half) * Half);
    }
}
