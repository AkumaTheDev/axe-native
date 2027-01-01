using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

// What single parts of the picture cost on a real phone, found out while somebody plays and without their seeing any of it: for a few
// pictures one of them is left out, then for a few it is there again, over and over, on foot, on the tiger and at the wheel apart. Only where
// Speed.cs writes at all; nothing leaves the phone.
[DefaultExecutionOrder(31)]
public class Weigh : MonoBehaviour
{
    public Player player;
    public Lens lens;
    public Action<string> write;
    const int Settle = 6, Reads = 20, Enough = 24;
    struct Took { public float chip, thread, frame; }
    class Sum { public Took less, whole; public int n; }
    readonly Dictionary<string, Sum> sums = new Dictionary<string, Sum>();
    (string name, Action<bool> set)[] all;
    readonly List<Renderer> shades = new List<Renderer>();
    Took before, now;
    int k = -1, step, told;
    float said;
    string how;
    bool out_, had;

    void Start()
    {
        all = new (string, Action<bool>)[]
        {
            ("blur of speed", x => Rush.Off = x),
            ("firm edges", x => Shader.SetGlobalFloat("_AxePlain", x ? 1 : 0)),
            ("frosted glass", x => Film.Still = x),
            ("shade of what he rides", x => { if (x) foreach (var r in Rush.Along) if (r && r.shadowCastingMode == ShadowCastingMode.On) { shades.Add(r); } foreach (var r in shades) if (r) r.shadowCastingMode = x ? ShadowCastingMode.Off : ShadowCastingMode.On; if (!x) shades.Clear(); }),
            ("nothing", _ => { }),
        };
        said = Time.unscaledTime;
    }

    void OnDisable() { if (out_ && k >= 0) all[k].set(false); out_ = false; }

    string How() => player.body.Carrier ? player.body.Carrier is Tiger ? "tiger" : "car" : "foot";

    void Update()
    {
        if (Time.unscaledTime < 12) return;
        // (another ride, or another fineness: these few do not count)
        if (how != How() + lens.At) { if (out_ && k >= 0) all[k].set(false); how = How() + lens.At; out_ = had = false; step = 0; now = default; return; }
        if (++step <= Settle) return;
        var t = lens.Last;
        now.chip += t.chip; now.thread += t.thread; now.frame += Time.unscaledDeltaTime * 1000;
        if (step < Settle + Reads) return;
        now.chip /= Reads; now.thread /= Reads; now.frame /= Reads;
        if (out_)
        {
            all[k].set(false);
            string key = how + " " + all[k].name;
            if (!sums.TryGetValue(key, out var s)) s = sums[key] = new Sum();
            if (had && Mathf.Max(now.frame, before.frame) < 80)
            {
                s.less.chip += before.chip - now.chip; s.less.thread += before.thread - now.thread; s.less.frame += before.frame - now.frame;
                s.whole.chip += before.chip; s.whole.thread += before.thread; s.whole.frame += before.frame; s.n++;
            }
            out_ = false;
        }
        else
        {
            before = now; had = true;
            for (int i = 0; i < all.Length; i++) { k = (k + 1) % all.Length; if (!sums.TryGetValue(how + " " + all[k].name, out var s) || s.n < Enough) { out_ = true; break; } }
            if (out_) all[k].set(true);
        }
        now = default; step = 0;
        if (Time.unscaledTime - said < 30) return;
        said = Time.unscaledTime;
        int n = sums.Values.Sum(s => s.n);
        if (n == told) return;
        told = n;
        var b = new StringBuilder("weighed (ms saved without it, of all):");
        foreach (var (key, s) in sums.OrderBy(x => x.Key)) if (s.n > 2) b.Append($" | {key} x{s.n}: chip {s.less.chip / s.n:0.0} of {s.whole.chip / s.n:0.0}, thread {s.less.thread / s.n:0.0} of {s.whole.thread / s.n:0.0}, picture {s.less.frame / s.n:0.0} of {s.whole.frame / s.n:0.0}");
        write(b.Append('\n').ToString());
    }
}
