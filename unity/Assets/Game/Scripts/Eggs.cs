using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The egg hunt. While one is on, the corner says how warm it is where he is, and right near an egg he sees it, at the foot of some tree. Where
// they lie only the server knows (workers/axe-coins): it is told where he is and shows him what is close by. Whoever runs into an egg first has
// it, and what it is worth goes into his own wallet like the coins, without signing.
public class Eggs : MonoBehaviour
{
    public Coins coins;
    public Material shell;
    public ParticleSystem glints;

    [Serializable] public class Nest { public int i; public float x, z; }
    [Serializable] public class Hunt { public int id, eggs, left, ends; public double value; }
    [Serializable] class Seen { public bool on, got; public int id, eggs, left, ends, mine, each, warm; public double value; public string why, error; public Nest[] near; }

    // half as wide, half as high, how much slimmer above (blender/egg.py paints it for this shape)
    const float A = .165f, B = .23f, Slim = .17f;
    const float Reach = .95f, Flight = .45f;
    static readonly string[] Heat = { "", "Cold", "Cool", "Warm", "Hot", "Very close" };

    class Shown { public Transform t; public Nest nest; public float gone, again; public bool asking, felt; public int tries; public Quaternion lean; }
    readonly List<Shown> shown = new List<Shown>();
    readonly HashSet<int> had = new HashSet<int>();
    float clock, nextAsk, offered = -99, told = -99, heard;
    bool asking;
    int id;
    string note;

    public bool On => id > 0;
    public int Mine { get; private set; }
    public int Left { get; private set; }
    public int Many { get; private set; }
    public int Warm { get; private set; }
    public double Value { get; private set; }
    int each, ends;
    public int Showing => shown.Count;
    public Transform Of(int i) => shown.Find(s => s.nest.i == i && s.gone == 0)?.t;
    bool In => coins.account.At == Account.Step.In && coins.account.Me?.starknet != null;
    bool Enough => each > 0 && Mine >= each;

    // ---- what the corner says
    public bool Says => On && (In || clock < offered + 12);
    public string Title => told > clock - 3.5f ? "Egg found" : "Egg hunt";
    public string Big => told > clock - 3.5f ? "+" + Purse.Say(Value) : !In ? Many + " eggs" : Enough ? Mine + " found" : Warm > 0 ? Heat[Warm] : "...";
    public string Under => !In ? "Sign in to hunt, " + Purse.Say(Value) + " each" : note != null && heard > clock - 4 ? note : Enough ? "All you can get this time" : $"{Left} left, {Mine} yours, {Clock(Mathf.Max(0, ends - (int)(clock - heard)))}";
    public float Share => In && !Enough && told <= clock - 3.5f ? Warm / 5f : 0;
    static string Clock(int s) => s >= 172800 ? s / 86400 + " days" : s >= 3600 ? s / 3600 + " h " + s % 3600 / 60 + " min" : s >= 60 ? s / 60 + " min" : s + " s";

    void Update()
    {
        var body = coins.player.body;
        if (body.moves == null) return;
        Step(Time.deltaTime, body.transform.position, coins.player.Rides);
    }

    public void Step(float dt, Vector3 him, bool rides)
    {
        clock += dt;
        var now = coins.Hunting;
        if ((now?.id ?? 0) != id)
        {
            foreach (var s in shown) Drop(s);
            shown.Clear(); had.Clear();
            id = now?.id ?? 0; Mine = Warm = each = 0; note = null; told = -99;
            if (id > 0) { offered = clock; Left = now.left; Many = now.eggs; Value = now.value; ends = now.ends; heard = clock; nextAsk = clock; }
        }
        if (!On) return;
        if (!In) { Warm = 0; for (int k = shown.Count - 1; k >= 0; k--) { Drop(shown[k]); shown.RemoveAt(k); } return; }
        if (!asking && clock >= nextAsk) Look(him);
        Vector3 middle = him + Vector3.up * (rides ? .8f : .5f);
        float reach = Reach + (rides ? .8f : 0);
        for (int k = shown.Count - 1; k >= 0; k--)
        {
            var s = shown[k];
            if (s.gone > 0)
            {
                // it hops up, and into his bag
                s.gone += dt / Flight;
                if (s.gone >= 1) { Drop(s); shown.RemoveAt(k); continue; }
                float u = s.gone * s.gone;
                s.t.position = Vector3.Lerp(s.t.position, middle + Vector3.up * .3f, u) + Vector3.up * (dt * 2.2f * (1 - s.gone));
                s.t.localScale = Vector3.one * (1 - u * .85f);
                s.t.Rotate(0, dt * 900, 0, Space.World);
                continue;
            }
            Vector3 p = s.t.position;
            if (!s.felt && (p - him).sqrMagnitude < 18 * 18)
            {
                s.felt = true;
                if (Physics.Raycast(p + Vector3.up * 1.6f, Vector3.down, out var hit, 3, Feet.World, QueryTriggerInteraction.Ignore)) { p.y = hit.point.y + B * .93f; s.t.position = p; }
            }
            // now and then it rocks, as if somebody were in it
            float beat = (clock + s.nest.i * 1.37f) % 4.2f;
            s.t.rotation = s.lean * Quaternion.Euler(beat < .9f ? Mathf.Sin(beat * 21) * 7 * (1 - beat / .9f) : 0, 0, 0);
            Vector3 d = p - middle;
            if (s.asking || clock < s.again || Enough || new Vector2(d.x, d.z).sqrMagnitude > reach * reach || Mathf.Abs(d.y) > 1.2f) continue;
            Take(s);
        }
    }

    void Drop(Shown s) { if (s.t) { if (Application.isPlaying) Destroy(s.t.gameObject); else DestroyImmediate(s.t.gameObject); } }
    static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    async void Look(Vector3 him)
    {
        asking = true;
        float wait = 4;
        int mine = id;
        try
        {
            string token = await coins.account.Token();
            var (code, text) = await Coins.Ask("hunt", "{\"x\":" + N(him.x) + ",\"z\":" + N(him.z) + "}", token);
            if (!this) return;
            if (code == 200 && mine == id)
            {
                var a = JsonUtility.FromJson<Seen>(text);
                if (!a.on || a.id != id) coins.Again();
                else if (a.why == "too_fast") { Hear(a); wait = 1.5f; }
                else
                {
                    Hear(a);
                    Warm = a.warm;
                    Show(a.near ?? new Nest[0], him);
                    // the nearer, the more often
                    wait = Enough ? 20 : Warm >= 4 ? 2 : Warm == 3 ? 3 : 4.5f;
                }
            }
        }
        catch (Exception e) { Debug.LogWarning("AXE eggs: " + e.Message); wait = 8; }
        asking = false;
        nextAsk = clock + wait;
    }
    void Hear(Seen a) { Left = a.left; Many = a.eggs; Mine = a.mine; each = a.each; ends = a.ends; Value = a.value; if (heard < clock - 4) note = null; heard = clock; }

    void Show(Nest[] near, Vector3 him)
    {
        // what somebody else has found, or he has left far behind, is not there any more
        for (int k = shown.Count - 1; k >= 0; k--)
            if (shown[k].gone == 0 && !shown[k].asking && !Array.Exists(near, n => n.i == shown[k].nest.i)) { Drop(shown[k]); shown.RemoveAt(k); }
        foreach (var n in near)
        {
            if (had.Contains(n.i) || shown.Exists(s => s.nest.i == n.i)) continue;
            var o = new GameObject("Egg", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
            o.transform.SetParent(transform, false);
            o.GetComponent<MeshFilter>().sharedMesh = egg ? egg : egg = Lay();
            o.GetComponent<MeshRenderer>().sharedMaterial = shell;
            var d = new Land.Dice(n.i, id, 91);
            var lean = Quaternion.Euler(d.In(-9, 9), d.In(0, 360), d.In(-9, 9));
            o.transform.SetPositionAndRotation(new Vector3(n.x, Land.H(n.x, n.z) + B * .93f, n.z), lean);
            shown.Add(new Shown { t = o.transform, nest = n, lean = lean });
        }
    }

    async void Take(Shown s)
    {
        s.asking = true;
        int mine = id;
        try
        {
            string token = await coins.account.Token();
            var (code, text) = await Coins.Ask("egg", "{\"address\":\"" + coins.account.Me.starknet + "\",\"hunt\":" + id + ",\"egg\":" + s.nest.i + "}", token);
            if (!this || mine != id) return;
            var a = text != null && text.StartsWith("{") ? JsonUtility.FromJson<Seen>(text) : null;
            if (code == 200 && a != null)
            {
                Hear(a);
                if (a.got)
                {
                    had.Add(s.nest.i);
                    s.gone = .001f;
                    told = clock;
                    note = null;
                    if (glints) { glints.transform.position = s.t.position; glints.Emit(40); }
                    coins.Got(text);
                }
                else if (a.why == "gone") { had.Add(s.nest.i); Drop(s); shown.Remove(s); Say("Somebody was faster"); }
                else if (a.why == "empty") { s.again = clock + 20; Say("Not now"); }
                // the server has not heard yet that he is here
                else { s.again = clock + 1.2f; nextAsk = clock; }
            }
            else if (code == 403) { s.again = clock + 30; Say("This wallet cannot get eggs"); }
            else if (code == 409) { s.again = clock + 10; coins.Again(); }
            else s.again = clock + Mathf.Min(20, 1 << Mathf.Min(4, ++s.tries));
        }
        catch (Exception e) { Debug.LogWarning("AXE eggs: " + e.Message); s.again = clock + 4; }
        finally { s.asking = false; }
    }
    void Say(string what) { note = what; heard = clock; }

    // ---- the egg itself, turned on a lathe
    static Mesh egg;
    public static Mesh Lay()
    {
        const int Round = 36, Up = 26;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var side = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
        Vector2 At(float a) => new Vector2(A * Mathf.Sin(a) * (1 - Slim * Mathf.Cos(a)), B * Mathf.Cos(a));
        // how far up it is by the way over the shell
        const int Fine = 400;
        var way = new float[Fine + 1];
        for (int i = 1; i <= Fine; i++) way[i] = way[i - 1] + (At(Mathf.PI * (1 - (float)i / Fine)) - At(Mathf.PI * (1 - (float)(i - 1) / Fine))).magnitude;
        for (int j = 0; j <= Up; j++)
        {
            float a = Mathf.PI * (1 - (float)j / Up), e = .004f;
            Vector2 p = At(a), q = At(a - e) - At(a + e);
            // (outwards: beside the way up)
            Vector2 o = j == 0 ? Vector2.down : j == Up ? Vector2.up : new Vector2(q.y, -q.x).normalized;
            for (int i = 0; i <= Round; i++)
            {
                float u = (float)i / Round, w = u * 2 * Mathf.PI;
                Vector3 d = new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w));
                v.Add(d * Mathf.Max(0, p.x) + Vector3.up * p.y);
                n.Add((d * o.x + Vector3.up * o.y).normalized);
                uv.Add(new Vector2(u, way[Mathf.RoundToInt((float)j / Up * Fine)] / way[Fine]));
                side.Add(Vector2.zero);
                c.Add(Color.black);
            }
        }
        for (int j = 0; j < Up; j++)
            for (int i = 0; i < Round; i++)
            {
                int p = j * (Round + 1) + i, q = p + Round + 1;
                if (j > 0) t.AddRange(new[] { p, q, p + 1 });
                if (j < Up - 1) t.AddRange(new[] { p + 1, q, q + 1 });
            }
        var m = new Mesh { name = "egg" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, side); m.SetColors(c); m.SetTriangles(t, 0);
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }
}
