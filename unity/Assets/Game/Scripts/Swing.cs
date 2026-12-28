using UnityEngine;

// Swinging what a fist holds, from 00's things/biped/anim/swing.rs: an overhead chop, then a sideways sweep, each the other
// of the one before. Wind, strike, follow, recover; four key places for the hand and for the thing's head, in the body's own
// size and time, laid over whatever the legs are doing. Vectors here are the chest's: x forward, y left, z up.
public class Swing
{
    public enum Stage { Rest, Wind, Strike, Follow, Recover }
    const float Wind = .9f, Strike = .7f, Follow = .4f, Recover = 1;
    static readonly float[] Head = { 90, -120, 80, 115 }, Hand = { 170, -20, 130, 160 }, Far = { .9f, .75f, .95f, .9f }, Out = { .15f, .3f, -.2f, -.25f };
    static readonly float[] SweepLow = { .6f, .15f, .35f, .5f };
    // his head is far bigger than 00's: the chop comes over the shoulder leaning this far out, clear of it
    public const float ChopLean = 52;

    public Stage stage;
    public bool chop;
    public float t;
    readonly float beat;
    // the blade bit: it stays in the wood a moment, then comes back
    public bool bit;

    public Swing(float beat) { this.beat = beat; }
    public bool On => stage != Stage.Rest;
    public bool Busy => stage != Stage.Rest && stage != Stage.Recover;

    // follows 00's clock; true when the blade arrives
    public bool Read(Moves m, out bool began)
    {
        var was = stage;
        stage = (Stage)m.SwingStage; t = m.SwingTime; chop = m.Chop;
        began = stage == Stage.Wind && was != Stage.Wind;
        if (began) bit = false;
        return stage == Stage.Follow && was != Stage.Follow;
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
    static float Pick(float[] x, float at) { int i = Mathf.Min((int)at, 2); return x[i] + (x[i + 1] - x[i]) * (at - i); }

    public void Now(out float at, out float weight)
    {
        at = weight = 0;
        if (stage == Stage.Wind) { float u = t / (Wind * beat); at = Ease(u); weight = Ease(Mathf.Min(1, u / .5f)); }
        else if (stage == Stage.Strike) { float u = t / (Strike * beat); at = 1 + u * u; weight = 1; }
        else if (stage == Stage.Follow) { float k = Mathf.Clamp01(t / (Follow * beat)); at = bit ? 2 : 3 - (1 - k) * (1 - k); weight = 1; }
        else if (stage == Stage.Recover) { at = bit ? 2 : 3; weight = 1 - Ease(t / (Recover * beat)); }
    }

    // the right hand from its shoulder, which way the handle points and the edge leads, and the elbow; down: how far (degrees)
    // the whole cut is tipped to meet something low, like the notch in a trunk
    public static void Place(float at, bool chop, float arm, float down, out Vector3 hand, out Vector3 handle, out Vector3 edge, out Vector3 elbow)
    {
        float h = Pick(Head, at) * Mathf.Deg2Rad, a = Pick(Hand, at) * Mathf.Deg2Rad, r = Pick(Far, at) * arm, k = Mathf.Clamp01(at - 1);
        handle = new Vector3(Mathf.Sin(h), 0, Mathf.Cos(h));
        edge = new Vector3(Mathf.Cos(h), 0, -Mathf.Sin(h));
        elbow = Vector3.Lerp(new Vector3(.6f, 1, .6f), new Vector3(-.3f, .7f, -1), k);
        elbow.y = -elbow.y;
        if (chop)
        {
            hand = new Vector3(r * Mathf.Sin(a), -Pick(Out, at) * arm, r * Mathf.Cos(a));
            float lean = ChopLean * Mathf.Deg2Rad * Ease(Mathf.Min(1, at * 1.5f)) * (1 - .35f * k), c = Mathf.Cos(lean), s = Mathf.Sin(lean);
            Vector3 Roll(Vector3 v) => new Vector3(v.x, v.y * c - v.z * s, v.z * c + v.y * s);
            hand = Roll(hand); handle = Roll(handle); edge = Roll(edge);
        }
        else
        {
            // the chop's arc laid on its side, at chest height
            Vector3 Side(Vector3 v) => new Vector3(v.x, -v.z, v.y);
            hand = Side(new Vector3(r * Mathf.Sin(a), 0, r * Mathf.Cos(a)));
            hand.z -= Pick(SweepLow, at) * arm;
            handle = Side(handle); edge = Side(edge); elbow = Side(elbow);
        }
        float d = down * Mathf.Deg2Rad * k, dc = Mathf.Cos(d), ds = Mathf.Sin(d);
        Vector3 Dip(Vector3 v) => new Vector3(v.x * dc + v.z * ds, v.y, v.z * dc - v.x * ds);
        hand = Dip(hand); handle = Dip(handle); edge = Dip(edge);
    }
}
