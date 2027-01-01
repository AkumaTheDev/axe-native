using UnityEngine;

// The names of the others over their heads, as long as nothing stands between, and in the open menu how many are here.
public partial class Hud
{
    // what is left of him, only once somebody has hurt him, low in the middle; and who took whom down, for a few seconds at the top
    void Left(Frame f, Online on, float k)
    {
        float left = player.Health / Player.Whole, news = Time.unscaledTime - on.NewsAt;
        bool any = false;
        if (left < 1 && !player.Down)
        {
            m.Pane(f.w / 2 * f.css, (f.h - f.bottom - 24 * f.ui) * f.css, 1, 1, k);
            const float Half = 78;
            m.Line(-Half, 0, Half, 0, 6, new Color(0, 0, 0, .45f));
            if (left > .01f) m.Line(-Half, 0, -Half + 2 * Half * left, 0, 4, left > .35f ? Marks.Ink : new Color(1, .30f, .26f));
            any = true;
        }
        if (on.News != null && news < 4)
        {
            m.Pane(f.w / 2 * f.css, (f.top + 66 * f.ui) * f.css, 1, 1, k);
            m.Label(on.News, 0, 0, Marks.Ink, 0);
            any = true;
        }
        if (any) m.Flat();
    }

    void Names(Frame f)
    {
        var on = Online.Main;
        if (!on) return;
        float k = f.ui * f.css;
        if (!Menu) Left(f, on, k);
        if (Menu)
        {
            var b = Burger(f);
            m.Pane((b.x + BurgerR + 14) * f.css, b.y * f.css, 1, 1, k);
            m.Label(on.Says, 0, 2, Marks.Ink);
            m.Flat();
            return;
        }
        var lens = player.cam.GetComponent<Camera>();
        Vector3 eye = lens.transform.position;
        bool any = false;
        foreach (var o in on.others.Values)
        {
            if (!o.g || !o.g.Shown) continue;
            Vector3 at = o.g.Head + Vector3.up * .42f;
            float far = Vector3.Distance(at, eye);
            if (far > 70) continue;
            if (Time.time > o.g.asked) { o.g.asked = Time.time + .25f; o.g.clear = !Physics.Linecast(eye, o.g.Head, Feet.World & ~(1 << Car.Layer), QueryTriggerInteraction.Ignore); }
            Vector3 v = lens.WorldToViewportPoint(at);
            if (!o.g.clear || v.z <= 0) continue;
            m.Pane(v.x * f.w * f.css, (1 - v.y) * f.h * f.css, 1, 1, k * Mathf.Lerp(1, .7f, far / 70));
            m.Label(o.name, 0, 0, Marks.Ink, 0);
            any = true;
        }
        if (any) m.Flat();
    }
}
