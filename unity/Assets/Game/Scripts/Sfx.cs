using UnityEngine;

// Every sound is made here, none are files. The marker's pop and refill are 00's (apps/web/src/gunsfx.ts, gun 2).
public static class Sfx
{
    const int Rate = 44100;
    // all sound is off until it is made properly
    public const bool On = false;
    static AudioClip pop, click, splat, chop, whoosh, crash, thud, step, roar;
    static AudioSource near;

    static AudioClip Make(string name, float length, System.Func<float, int, float> at)
    {
        var d = new float[(int)(Rate * length)];
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(at(i / (float)Rate, i), -1, 1);
        var c = AudioClip.Create(name, d.Length, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }
    static float Noise => Random.value * 2 - 1;
    // a small state-variable filter: low, band and high parts of a noise
    class Filter
    {
        readonly float f, q;
        public float Low, Band, High;
        public Filter(float hz, float q = 1) { f = 2 * Mathf.Sin(Mathf.PI * Mathf.Min(hz, Rate / 6f) / Rate); this.q = q; }
        public void In(float x) { Low += f * Band; High = x - Low - q * Band; Band += f * High; }
    }
    static float Fall(float t, float len) => t >= len ? 0 : Mathf.Pow(.0001f, t / len);

    static void Ready()
    {
        if (pop) return;
        var h = new Filter(1800); var l = new Filter(1400); var b = new Filter(2400, .7f);
        float phase = 0;
        pop = Make("pop", .12f, (t, i) =>
        {
            h.In(Noise); l.In(Noise);
            phase += 520 * Mathf.Pow(.25f, Mathf.Min(1, t / .07f)) / Rate;
            return .5f * (h.High * Fall(t, .04f) + l.Low * .7f * Fall(t, .07f) + Mathf.Sin(phase * 6.2832f) * .9f * Fall(t, .07f));
        });
        click = Make("click", .05f, (t, i) => { b.In(Noise); return b.Band * .55f * Fall(t, .035f); });
        var s = new Filter(900, .8f); var s2 = new Filter(320);
        splat = Make("splat", .16f, (t, i) => { s.In(Noise); s2.In(Noise); return s.Band * .8f * Fall(t, .07f) + s2.Low * 1.6f * Fall(t, .15f) * Mathf.Min(1, t * 200); });
        var c1 = new Filter(1500); var c2 = new Filter(420);
        chop = Make("chop", .3f, (t, i) => { c1.In(Noise); c2.In(Noise); return c1.Band * .55f * Fall(t, .05f) + c2.Low * 1.5f * Fall(t, .16f) + Mathf.Sin(t * 6.283f * (150 - 160 * t)) * .7f * Fall(t, .22f); });
        var w = new Filter(700, .6f);
        whoosh = Make("whoosh", .24f, (t, i) => { w.In(Noise); return w.Band * .5f * Mathf.Pow(Mathf.Sin(t / .24f * Mathf.PI), 2); });
        var k1 = new Filter(260); var k2 = new Filter(2200);
        crash = Make("crash", 1.6f, (t, i) => { k1.In(Noise); k2.In(Noise); return k1.Low * 2.4f * Fall(t, 1.5f) + k2.Band * .35f * Fall(t, .8f) * (.6f + .4f * Mathf.Sin(t * 90)) + Mathf.Sin(t * 6.283f * 48) * .8f * Fall(t, .7f); });
        var g1 = new Filter(300);
        thud = Make("thud", .3f, (t, i) => { g1.In(Noise); return g1.Low * 2.2f * Fall(t, .2f) + Mathf.Sin(t * 6.283f * 70) * .7f * Fall(t, .25f); });
        var f1 = new Filter(1100, .9f); var f2 = new Filter(240);
        step = Make("step", .14f, (t, i) => { f1.In(Noise); f2.In(Noise); return f1.Band * .22f * Fall(t, .11f) + f2.Low * .9f * Fall(t, .08f); });
        var r1 = new Filter(170); var r2 = new Filter(900, .8f);
        // the pack's roar, its end folded into its start so the loop has no seam
        const float L = 1.2f, X = .2f;
        var raw = new float[(int)(Rate * (L + X))];
        for (int i = 0; i < raw.Length; i++) { r1.In(Noise); r2.In(Noise); raw[i] = r1.Low * 1.9f + r2.Band * .28f; }
        int whole = (int)(Rate * L), fold = (int)(Rate * X);
        roar = Make("roar", L, (t, i) => { float k = i < fold ? i / (float)fold : 1; return raw[i] * Mathf.Sqrt(k) + (i < fold && whole + i < raw.Length ? raw[whole + i] * Mathf.Sqrt(1 - k) : 0); });
        near = new GameObject("Sound").AddComponent<AudioSource>();
    }

    static void Play(AudioClip c, float volume, float jitter = .05f)
    {
        if (!On) return;
        near.pitch = 1 + (Random.value * 2 - 1) * jitter;
        near.PlayOneShot(c, volume);
    }
    static float Far(Vector3 at, float reference) { var cam = Camera.main; float d = cam ? Vector3.Distance(cam.transform.position, at) : 0; return d <= reference ? 1 : reference / d; }

    public static void Pop() { Ready(); Play(pop, .9f); }
    public static void Click() { Ready(); Play(click, .9f); }
    public static void Splat(Vector3 at) { Ready(); Play(splat, .5f * Far(at, 4), .14f); }
    public static void Chop() { Ready(); Play(chop, 1, .07f); }
    public static void Whoosh() { Ready(); Play(whoosh, .5f); }
    public static void Crash(Vector3 at) { Ready(); Play(crash, Far(at, 10)); }
    public static void Thud(float v) { Ready(); Play(thud, v, .1f); }
    public static void Step(float v) { Ready(); Play(step, v, .15f); }
    public static AudioClip Roar() { Ready(); return roar; }
    public static void Warm() => Ready();
}
