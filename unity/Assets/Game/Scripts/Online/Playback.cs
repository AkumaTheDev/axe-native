using System;
using UnityEngine;

// Plays somebody else's moments back evenly, however unevenly they come in. His clock is worked out from the fastest messages; he is shown as
// little behind as the line allows: a steady line about 60 ms, a rough one more, and never in jumps.
public class Playback
{
    public const float Jump = 6, Most = .4f, Ahead = .25f;
    const int Keep = 32;
    readonly Told[] had = new Told[Keep];
    int first, count;
    // what is to be added to his clock to get ours (s), from the messages that took the least time
    double offset = double.NaN;
    float rough = .02f, delay = .1f;
    double last = double.NaN;
    public float Delay => delay;
    public float Rough => rough;
    public int Count => count;
    // how far apart his last two moments were (s)
    public float Gap => count < 2 ? .05f : Mathf.Clamp((N(count - 1).at - N(count - 2).at) / 1000f, .05f, .3f);
    Told N(int i) => had[(first + i) % Keep];
    public Told Newest => count > 0 ? N(count - 1) : null;
    static double Sec(uint ms) => ms / 1000.0;

    // a slot to read the next one into; it only counts once Took is called
    public Told Next() { int i = (first + count) % Keep; if (count == Keep) { first = (first + 1) % Keep; count--; } return had[i] ??= new Told(); }
    public void Took(double now)
    {
        var t = had[(first + count) % Keep];
        if (count > 0)
        {
            var b = N(count - 1);
            if ((int)(t.at - b.at) <= 0) return;
            // he was away, or was put somewhere else: from here on afresh
            if ((int)(t.at - b.at) > 6000 || (t.place - b.place).sqrMagnitude > Jump * Jump * Mathf.Max(1, (t.at - b.at) / 50f * .5f)) { had[first] = t; had[(first + count) % Keep] = b; count = 0; }
        }
        count++;
        double off = now - Sec(t.at);
        if (double.IsNaN(offset) || Math.Abs(off - offset) > 3) { offset = off; rough = .02f; last = double.NaN; }
        float late = (float)(off - offset);
        // quicker than any before it: that is the truer one; the clocks of two phones also drift, so it is let go of slowly
        if (late < 0) offset = off; else offset += late * .002;
        late = Mathf.Max(0, late);
        rough = late > rough ? Mathf.Lerp(rough, late, .35f) : Mathf.Lerp(rough, late, .01f);
    }

    // where he is now, for our picture. False: there is nothing to show yet
    public bool Show(double now, float dt, float gap, Told into)
    {
        if (count == 0) return false;
        // most of one message's time in hand and what the line shakes by (the last of it he is carried on at his own speed, for a few hundredths
        // of a second nobody sees that); sooner more than less
        float want = Mathf.Clamp(gap * .7f + rough * 1.25f + .006f, .035f, Most);
        delay = Mathf.MoveTowards(delay, want, dt * (want > delay ? .12f : .04f));
        double t = now - offset - delay;
        // time never runs back for him
        if (!double.IsNaN(last) && t < last && last - t < 1) t = last;
        last = t;
        while (count > 2 && Sec(N(1).at) <= t) { first = (first + 1) % Keep; count--; }
        var a = N(0);
        if (count == 1 || t <= Sec(a.at)) { into.Onward(a, count == 1 ? Mathf.Clamp((float)(t - Sec(a.at)), 0, Ahead) : 0); return true; }
        var b = N(1);
        double from = Sec(a.at), to = Sec(b.at);
        if (t >= to) { into.Onward(b, Mathf.Clamp((float)(t - to), 0, Ahead)); return true; }
        into.Between(a, b, (float)((t - from) / (to - from)), (float)(to - from));
        return true;
    }
}
