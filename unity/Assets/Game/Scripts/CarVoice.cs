using System;
using UnityEngine;

// What the engine sounds like at any revs and any gas: recordings of a V8 pulled up and let down through all its revs, cut into the single
// turns of its engine. The turn that was recorded nearest to the revs of this moment is played, bent the last little bit, and flows into the next.
[RequireComponent(typeof(AudioSource))]
public class CarVoice : MonoBehaviour
{
    public class Take { public int rate; public float[] x; public int[] at; public float[] hz; }
    public TextAsset file;
    public Take[] takes { get; private set; }
    public float[][] pops { get; private set; }
    int[] popRate;
    // set by the game, read by the sound's own thread
    volatile float revs, gas, loud, inside;
    volatile int popWant = -1;
    float popLoud;
    double phase;
    int rate = 48000;
    readonly int[] now = new int[6], then = new int[6];
    float gasNow, loudNow, low, popAt;
    int popIs = -1;
    uint dice = 7;

    void Awake() { rate = AudioSettings.outputSampleRate; }

    public void Read()
    {
        if (takes != null) return;
        var b = file.bytes;
        int p = 4, n = BitConverter.ToInt32(b, 4), k = BitConverter.ToInt32(b, 8);
        p = 12;
        int Int() { int v = BitConverter.ToInt32(b, p); p += 4; return v; }
        float[] Wave(int c) { var x = new float[c]; for (int i = 0; i < c; i++) x[i] = BitConverter.ToInt16(b, p + i * 2) / 32768f; p += c * 2 + (c % 2) * 2; return x; }
        var all = new Take[n];
        for (int i = 0; i < n; i++)
        {
            var t = all[i] = new Take { rate = Int() };
            int c = Int(), g = Int();
            t.at = new int[g]; t.hz = new float[g];
            for (int j = 0; j < g; j++) t.at[j] = Int();
            for (int j = 0; j < g; j++) { t.hz[j] = BitConverter.ToSingle(b, p); p += 4; }
            t.x = Wave(c);
        }
        pops = new float[k][]; popRate = new int[k];
        for (int i = 0; i < k; i++) { popRate[i] = Int(); int c = Int(); pops[i] = Wave(c); }
        takes = all;
    }

    // revs: turns a minute; gas 0..1; loud 0..1 by how far off one is; inside: 1 when heard from the driver's seat
    public void Say(float revs, float gas, float loud, float inside) { this.revs = revs; this.gas = gas; this.loud = loud; this.inside = inside; }
    public void Pop(int which, float loud) { popLoud = loud; popWant = which; }

    // the recorded turn nearest to these turns a second, and now and then one of its neighbours, so that a steady engine does not buzz
    int Pick(Take t, float hz)
    {
        bool up = t.hz[t.hz.Length - 1] > t.hz[0];
        int a = 0, b = t.hz.Length - 1;
        while (b - a > 1) { int m = (a + b) / 2; if (t.hz[m] < hz == up) a = m; else b = m; }
        dice = dice * 1664525 + 1013904223;
        int k = a + (int)(dice >> 16) % 9 - 4;
        return Mathf.Clamp(k, 0, t.hz.Length - 1);
    }
    static float At(Take t, double s) { int i = (int)s; if (i < 0 || i + 1 >= t.x.Length) return 0; float f = (float)(s - i); return t.x[i] + (t.x[i + 1] - t.x[i]) * f; }

    void OnAudioFilterRead(float[] d, int channels) => Fill(d, channels);
    public void Fill(float[] d, int channels)
    {
        var all = takes;
        if (all == null) return;
        int n = d.Length / channels;
        float r = revs, hz = Mathf.Max(r, 300) / 120, step = 1f / rate, wantLoud = r < 200 ? 0 : loud, wantGas = gas;
        // under the slowest recorded turns of the pulled engine it idles
        float idle = Mathf.Clamp01((1250 - r) / 350);
        if (popWant >= 0) { popIs = popWant; popWant = -1; popAt = 0; }
        for (int i = 0; i < n; i++)
        {
            gasNow += (wantGas - gasNow) * .0009f;
            loudNow += (wantLoud - loudNow) * .0006f;
            phase += hz * step;
            if (phase >= 1)
            {
                phase -= 1;
                for (int k = 0; k < 6; k++) { then[k] = now[k]; now[k] = Pick(all[k], hz); }
            }
            float ph = (float)phase, s = 0;
            // each turn is heard with the end of the one before still in it
            float into = ph < .5f ? ph * 2 : 1;
            into = into * into * (3 - 2 * into);
            for (int k = 0; k < 6; k++)
            {
                bool exhaust = k % 2 == 1;
                float w = k < 2 ? gasNow * (1 - idle) : k < 4 ? (1 - gasNow) * (1 - idle) * .8f : idle * 1.5f;
                w *= exhaust ? .75f : .45f;
                if (w < .004f) continue;
                var t = all[k];
                float a = At(t, t.at[now[k]] + ph * (t.rate / (double)t.hz[now[k]]));
                if (into < 1) a = a * into + At(t, t.at[then[k]] + (1 + ph) * (t.rate / (double)t.hz[then[k]])) * (1 - into);
                s += a * w;
            }
            if (popIs >= 0)
            {
                var x = pops[popIs];
                int q = (int)popAt;
                if (q + 1 < x.Length) { s += (x[q] + (x[q + 1] - x[q]) * (popAt - q)) * popLoud; popAt += popRate[popIs] * step; } else popIs = -1;
            }
            s *= loudNow;
            // from inside the high tones stay outside
            low += (s - low) * (inside > .5f ? .16f : .75f);
            s = low * (inside > .5f ? 1.15f : 1);
            // never harder than the loudspeaker takes
            s = s / (1 + Mathf.Abs(s) * .35f);
            for (int c = 0; c < channels; c++) d[i * channels + c] += s;
        }
    }
}
