using System.Collections.Generic;
using UnityEngine;

// The guns' sounds, made here the way 00 makes them (apps/web/src/gunsfx.ts, and the thuds of fx/shots.ts): a crack, a body and a
// falling thump, with the browser's own filters worked out sample by sample. None are files.
public static class Sfx
{
    const int Rate = 44100;
    // 00's settings as they come: the whole at .8
    const float Master = .8f;

    class Gun
    {
        public float volume, near, crack, thump, body;
        public float[] reload;
        public AudioClip[] fire;
        public AudioClip load;
    }
    static readonly Gun[] guns =
    {
        new Gun { volume = .5f, near = 10, crack = .04f, thump = 260, body = .07f, reload = new[] { 0, .12f, .24f, .36f, .48f } },
        new Gun { volume = .85f, near = 20, crack = .09f, thump = 110, body = .16f, reload = new[] { 0, .32f, .55f } },
        new Gun { volume = 1, near = 30, crack = .12f, thump = 55, body = .7f, reload = new[] { .7f, .95f, 1.3f } },
    };
    static readonly Gun fist = new Gun { volume = .9f, near = 8, crack = .025f, thump = 75, body = .11f };
    static AudioClip[] boom, thuds;
    static AudioSource[] speakers;
    static int next;
    static float[] noise;

    // ---- a browser's sound, drawn into samples
    enum Pass { Low, High, Band }
    // noise through a filter from 'at' on, dying away over 'len'
    static void Burst(float[] d, float at, float len, float gain, Pass type, float hz, float rate = 1)
    {
        if (noise == null) { noise = new float[Rate / 2]; for (int i = 0; i < noise.Length; i++) noise[i] = Random.value * 2 - 1; }
        float w = 2 * Mathf.PI * hz / Rate, cos = Mathf.Cos(w), sin = Mathf.Sin(w);
        // its Q is 1: decibels for low and high, plain for band
        float a = type == Pass.Band ? sin / 2 : sin / (2 * Mathf.Pow(10, 1 / 20f)), a0 = 1 + a, b0, b1, b2;
        if (type == Pass.Low) { b0 = b2 = (1 - cos) / 2; b1 = 1 - cos; } else if (type == Pass.High) { b0 = b2 = (1 + cos) / 2; b1 = -1 - cos; } else { b0 = a; b1 = 0; b2 = -a; }
        b0 /= a0; b1 /= a0; b2 /= a0;
        float a1 = -2 * cos / a0, a2 = (1 - a) / a0, x1 = 0, x2 = 0, y1 = 0, y2 = 0, from = Random.value * .2f * Rate, last = Mathf.Min(noise.Length - 2, from + (len + .05f) * Rate);
        int start = (int)(at * Rate);
        for (int i = 0; start + i < d.Length; i++)
        {
            float t = i / (float)Rate, p = from + i * rate;
            if (t > len) break;
            int k = (int)p;
            float x = p < last ? Mathf.Lerp(noise[k], noise[k + 1], p - k) : 0, y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            d[start + i] += y * gain * Mathf.Pow(.0001f / gain, t / len);
        }
    }
    // a sine that falls from one pitch to another
    static void Tone(float[] d, float from, float to, float glide, float gain, float len)
    {
        float phase = 0;
        for (int i = 0; i < d.Length && i < len * Rate; i++)
        {
            float t = i / (float)Rate;
            phase += from * Mathf.Pow(to / from, Mathf.Min(1, t / glide)) / Rate;
            phase -= (int)phase;
            d[i] += Mathf.Sin(phase * 6.2831853f) * gain * Mathf.Pow(.0001f / gain, t / len);
        }
    }
    static AudioClip Clip(string name, float[] d, float volume)
    {
        // a loud one runs into the ceiling, as it does in the browser
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i] * volume, -1, 1);
        var c = AudioClip.Create(name, d.Length, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }
    static float[] Room(float seconds) => new float[(int)(Rate * seconds)];

    static AudioClip Fire(Gun g, string name)
    {
        var d = Room(Mathf.Max(g.crack, g.body) + .03f);
        Burst(d, 0, g.crack, 1, Pass.High, 1800);
        Burst(d, 0, g.body, .7f, Pass.Low, 1400);
        Tone(d, g.thump * 2, g.thump * .5f, g.body, .9f, g.body);
        return Clip(name, d, g.volume * Master);
    }
    static AudioClip Reload(Gun g, string name)
    {
        var d = Room(g.reload[g.reload.Length - 1] + .06f);
        foreach (float at in g.reload) Burst(d, at, .035f, .9f, Pass.Band, 2400);
        return Clip(name, d, g.volume * Master);
    }
    static AudioClip Boom(float fall)
    {
        var d = Room(1.85f);
        Burst(d, 0, .18f, 1, Pass.Low, Mathf.Max(500, 6000 * fall));
        Burst(d, 0, 1.8f, .9f, Pass.Low, 380, .5f);
        Burst(d, .05f, 1.08f, .5f, Pass.Band, 900, .7f);
        Tone(d, 42 * 2.2f, 21, .9f, 1, 1.1f);
        return Clip("boom", d, Master);
    }

    // where a round lands: what it struck
    public enum Surface { Dust, Stone, Wood, Glass, Metal }
    static AudioClip Thud(Surface s)
    {
        float dur = s == Surface.Metal ? .16f : s == Surface.Glass ? .12f : s == Surface.Wood ? .1f : .14f, lp = 0;
        var d = Room(dur);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)Rate, w = Random.value * 2 - 1;
            float Sin(float hz) => Mathf.Sin(6.2831853f * hz * t);
            if (s == Surface.Glass) { d[i] = (Sin(3600) * .4f + Sin(5150) * .25f + lp * .45f) * Mathf.Exp(-t * 34); lp += (w - lp) * .65f; }
            else if (s == Surface.Metal) { d[i] = (Sin(2350) * .5f + Sin(3170) * .3f + lp * .2f) * Mathf.Exp(-t * 30); lp += (w - lp) * .5f; }
            else if (s == Surface.Wood) { lp += (w - lp) * .22f; d[i] = (lp * 1.8f + Sin(420) * .4f) * Mathf.Exp(-t * 48); }
            else { lp += (w - lp) * .3f; d[i] = lp * 1.6f * Mathf.Exp(-t * 26); }
        }
        return Clip("thud", d, (s == Surface.Glass || s == Surface.Metal ? .5f : .55f) * Master);
    }

    // glass: the snap as a crack runs, the crash of a pane coming down, one piece breaking on the floor
    static AudioClip Snap()
    {
        var d = Room(.42f);
        Burst(d, 0, .05f, .9f, Pass.High, 3200);
        Burst(d, .004f, .11f, .5f, Pass.Band, 5200);
        for (int i = 0; i < 7; i++) Ring(d, Random.Range(.01f, .22f), Random.Range(3200, 8800f), .16f, Random.Range(.03f, .10f));
        return Clip("snap", d, .8f * Master);
    }
    static AudioClip Crash(float long_, int rings, float low)
    {
        var d = Room(long_);
        Burst(d, 0, .16f, low, Pass.Band, 2600);
        Burst(d, 0, long_ * .7f, low * .6f, Pass.High, 5200);
        for (int i = 0; i < rings; i++) { float at = Random.value * Random.value * long_ * .8f; Ring(d, at, Random.Range(2300, 9500f), .22f * (1 - at / long_), Random.Range(.02f, .13f)); }
        return Clip("crash", d, .75f * Master);
    }
    // one small thing ringing from 'at' on
    static void Ring(float[] d, float at, float hz, float gain, float len)
    {
        int s = (int)(at * Rate);
        for (int i = 0; s + i < d.Length && i < len * 5 * Rate; i++) { float t = i / (float)Rate; d[s + i] += (Mathf.Sin(6.2831853f * hz * t) + .4f * Mathf.Sin(6.2831853f * hz * 1.53f * t)) * gain * Mathf.Exp(-t / len * 1.6f); }
    }
    // wood: the axe going in, fibres giving way one after another, a tree coming down
    static AudioClip Chop()
    {
        var d = Room(.34f);
        Tone(d, 210, 92, .05f, .9f, .16f);
        Burst(d, 0, .035f, .9f, Pass.Band, 2100);
        Burst(d, 0, .12f, .7f, Pass.Low, 700);
        for (int i = 0; i < 4; i++) Burst(d, .03f + Random.value * .12f, .02f, .3f, Pass.Band, Random.Range(1500, 4000f));
        return Clip("chop", d, .85f * Master);
    }
    static AudioClip Creak()
    {
        var d = Room(2.6f);
        // it gives in jerks that come quicker and louder
        for (float t = .02f, gap = .19f; t < 2.45f; t += gap * Random.Range(.5f, 1.4f), gap = Mathf.Max(.016f, gap * .93f))
        {
            float k = .10f + .45f * t / 2.5f;
            Burst(d, t, Random.Range(.012f, .04f), k, Pass.Band, Random.Range(500, 2600f));
            if (Random.value < .3f) Ring(d, t, Random.Range(240, 620f), k * .4f, .05f);
        }
        return Clip("creak", d, .8f * Master);
    }
    static AudioClip Break()
    {
        var d = Room(.8f);
        Burst(d, 0, .05f, 1, Pass.Band, 1500);
        Tone(d, 150, 60, .1f, .8f, .3f);
        for (int i = 0; i < 16; i++) Burst(d, Random.value * Random.value * .6f, Random.Range(.012f, .04f), Random.Range(.2f, .6f), Pass.Band, Random.Range(700, 3800f));
        return Clip("break", d, .9f * Master);
    }
    static AudioClip Fell()
    {
        var d = Room(1.9f);
        Tone(d, 74, 31, .3f, 1, .8f);
        Burst(d, 0, .5f, 1, Pass.Low, 300);
        Burst(d, 0, 1.5f, .5f, Pass.High, 2600, .8f);
        for (int i = 0; i < 26; i++) Burst(d, Random.value * Random.value * 1.4f, Random.Range(.01f, .035f), Random.Range(.1f, .4f), Pass.Band, Random.Range(900, 4500f));
        return Clip("fell", d, Master);
    }
    // a thing spinning through the air: once round is once louder
    static AudioClip Whirl()
    {
        var d = Room(.62f);
        for (int i = 0; i < 3; i++) Burst(d, i * .19f, .17f, .5f - i * .1f, Pass.Band, 620 - i * 60, .8f);
        return Clip("whirl", d, .7f * Master);
    }

    static AudioClip snap, crash, tinkle, chop, creak, breaks, fell, whirl;
    static float lastCrash = -9, lastTinkle = -9;
    public static void Crack(Vector3 at, float k) { Warm(); Play(snap, k * Fall(Away(at), 9), .1f); }
    public static void Shatter(Vector3 at, float k) { Warm(); if (Time.time - lastCrash < .05f && Application.isPlaying) return; lastCrash = Time.time; Play(crash, k * Fall(Away(at), 12), .1f); }
    public static void Tinkle(Vector3 at, float k) { Warm(); if (Time.time - lastTinkle < .03f && Application.isPlaying) return; lastTinkle = Time.time; Play(tinkle, k * Fall(Away(at), 7), .22f); }
    public static void Chopped(Vector3 at) { Warm(); Play(chop, Fall(Away(at), 7), .08f); }
    public static void Creaks(Vector3 at) { Warm(); Play(creak, Fall(Away(at), 12), .06f); }
    public static void Breaks(Vector3 at, float k = 1) { Warm(); Play(breaks, k * Fall(Away(at), 16), .1f); }
    public static void Falls(Vector3 at, float k = 1) { Warm(); Play(fell, k * Fall(Away(at), 18), .07f); }
    public static void Whirls() { Warm(); Play(whirl, .8f, .05f); }

    // the button of the traffic lights, and their quick beeps while the green man burns
    static AudioClip click, beep;
    static void Lights_()
    {
        if (click) return;
        var d = Room(.09f);
        Burst(d, 0, .018f, .7f, Pass.Band, 2600); Burst(d, .045f, .015f, .45f, Pass.Band, 1900);
        click = Clip("click", d, .7f * Master);
        d = Room(.12f);
        for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate, k = Mathf.Min(1, Mathf.Min(t, .11f - t) / .004f); if (k > 0) d[i] = Mathf.Sin(6.2831853f * 2900 * t) * k; }
        beep = Clip("beep", d, .22f * Master);
    }
    public static void Click(Vector3 at) { Warm(); Lights_(); Play(click, Fall(Away(at), 4), .03f); }
    public static void Beep(Vector3 at) { Warm(); Lights_(); float d = Away(at); if (d < 45) Play(beep, Fall(d, 5), 0); }

    public static void Warm()
    {
        if (speakers != null && speakers[0]) return;
        for (int g = 0; g < guns.Length; g++)
        {
            guns[g].fire = new AudioClip[3];
            for (int i = 0; i < 3; i++) guns[g].fire[i] = Fire(guns[g], "gun" + g);
            guns[g].load = Reload(guns[g], "reload" + g);
        }
        fist.fire = new[] { Fire(fist, "fist"), Fire(fist, "fist") };
        // near, further and far off: the highs are gone from a far one
        boom = new[] { Boom(1), Boom(.4f), Boom(.15f) };
        snap = Snap(); crash = Crash(1.1f, 46, .8f); tinkle = Crash(.45f, 12, .3f); chop = Chop(); creak = Creak(); breaks = Break(); fell = Fell(); whirl = Whirl();
        thuds = System.Array.ConvertAll((Surface[])System.Enum.GetValues(typeof(Surface)), Thud);
        var o = new GameObject("Sound");
        speakers = new AudioSource[16];
        for (int i = 0; i < speakers.Length; i++) { speakers[i] = o.AddComponent<AudioSource>(); speakers[i].playOnAwake = false; speakers[i].dopplerLevel = 0; }
    }

    // every one of them, to be checked (Guns.cs in the editor)
    public static IEnumerable<AudioClip> Every()
    {
        Warm();
        foreach (var g in guns) { foreach (var c in g.fire) yield return c; yield return g.load; }
        foreach (var c in fist.fire) yield return c;
        foreach (var c in boom) yield return c;
        foreach (var c in thuds) yield return c;
        foreach (var c in new[] { snap, crash, tinkle, chop, creak, breaks, fell, whirl }) yield return c;
    }

    static void Play(AudioClip c, float volume, float jitter, float after = 0)
    {
        if (!c || volume < .004f) return;
        // the first that is silent, or the one that has played longest
        AudioSource s = null;
        for (int i = 0; i < speakers.Length && !s; i++) { var x = speakers[(next + i) % speakers.Length]; if (!x.isPlaying) s = x; }
        if (!s) s = speakers[next];
        next = (System.Array.IndexOf(speakers, s) + 1) % speakers.Length;
        s.clip = c;
        s.volume = volume;
        s.pitch = 1 + (Random.value * 2 - 1) * jitter;
        if (after > .01f) s.PlayDelayed(after); else s.Play();
    }
    // the car: the catch of a door, a door shut, the starter, and a bump
    static AudioClip[] car;
    public static void Car(int what, Vector3 at, float loud = 1)
    {
        Warm();
        if (car == null)
        {
            AudioClip Made(string n, float len, System.Action<float[]> how) { var d = new float[(int)(len * Rate)]; how(d); float top = .01f; foreach (float x in d) top = Mathf.Max(top, Mathf.Abs(x)); for (int i = 0; i < d.Length; i++) d[i] *= .8f / top; var c = AudioClip.Create(n, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }
            car = new[]
            {
                Made("catch", .16f, d => { Burst(d, 0, .02f, .8f, Pass.Band, 2600); Burst(d, .045f, .05f, .6f, Pass.Band, 900); Tone(d, 210, 120, .05f, .3f, .08f); }),
                Made("shut", .45f, d => { Tone(d, 118, 46, .12f, 1, .32f); Burst(d, 0, .09f, .9f, Pass.Low, 420); Burst(d, .012f, .03f, .35f, Pass.Band, 1900); Burst(d, .05f, .16f, .18f, Pass.Band, 300); }),
                // the starter turns the engine over: a soft whirr that swells and dies down, six strokes in it, and no hard edge anywhere
                Made("starter", .95f, d =>
                {
                    float low = 0, turn = 0;
                    for (int i = 0; i < d.Length; i++)
                    {
                        float t = i / (float)Rate, env = Mathf.SmoothStep(0, 1, t / .16f) * Mathf.SmoothStep(0, 1, (.92f - t) / .34f), stroke = .62f + .38f * Mathf.Sin(2 * Mathf.PI * 10.5f * t);
                        turn += (168 + 26 * Mathf.Sin(2 * Mathf.PI * 10.5f * t + .7f) + 60 * t) / Rate;
                        low += (Random.value * 2 - 1 - low) * .07f;
                        float w = Mathf.Sin(2 * Mathf.PI * turn) * .5f + Mathf.Sin(4 * Mathf.PI * turn + .4f) * .22f + Mathf.Sin(6 * Mathf.PI * turn) * .1f;
                        d[i] = env * stroke * (w * .55f + low * 1.1f);
                    }
                }),
                Made("bump", .5f, d => { Tone(d, 96, 38, .1f, 1, .3f); Burst(d, 0, .16f, 1, Pass.Low, 700); Burst(d, .004f, .22f, .5f, Pass.Band, 1350); Burst(d, .06f, .3f, .22f, Pass.Band, 2700); }),
            };
        }
        Play(car[what], Fall(Away(at), 6) * loud, what == 2 ? 0 : .05f);
    }
    static float Away(Vector3 at) { var cam = Camera.main; return cam ? Vector3.Distance(cam.transform.position, at) : 0; }
    static float Fall(float d, float near) => d <= near ? 1 : near / d;

    // gun: its place in GunSpec.All
    public static void Shot(int gun) { Warm(); Play(guns[gun].fire[Random.Range(0, 3)], 1, .05f); }
    // somebody else's, from where he stands
    public static void Shot(int gun, Vector3 at) { Warm(); float d = Away(at); Play(guns[gun].fire[Random.Range(0, 3)], Fall(d, 9) * .9f, .05f, d / 343); }
    public static void Load(int gun) { Warm(); Play(guns[gun].load, 1, 0); }
    public static void Smack() { Warm(); Play(fist.fire[Random.Range(0, 2)], 1, .05f); }
    public static void Hit(Surface s, Vector3 at) { Warm(); Play(thuds[(int)s], Fall(Away(at), 5), .08f); }
    // seen first and heard after: sound takes its time
    public static void Boom(Vector3 at)
    {
        Warm();
        float d = Away(at), fall = Fall(d, 45);
        Play(boom[d < 40 ? 0 : d < 110 ? 1 : 2], fall, .03f, d / 343);
    }
}
