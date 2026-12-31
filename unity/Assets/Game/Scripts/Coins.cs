using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// SCHIZODIO coins that lie about in the forest and are real: whoever runs into one, or rides, gets it into his own Starknet wallet. The game only
// says "I have picked up number 312"; the server (workers/axe-coins) knows which are still there and pays them out of the owner's reward
// wallet. He signs nothing, he only has to be signed in. While there is nothing to give away there are no coins.
public class Coins : MonoBehaviour
{
    public const string Server = "https://coins.schizod.io/";
    // the same list as the server's (workers/axe-coins/spots.py)
    public TextAsset where;
    public Material gold;
    public ParticleSystem glints;
    public Player player;
    public Account account;

    const float Radius = .24f, Thick = .022f, Over = .66f, Seen = 75, Reach = 1.05f, Flight = .32f;
    const int Most = 72;

    [Serializable] public class Told { public bool open; public int round, coins, left; public double value, paid, coming; public string taken, why, error; public int[] got, gone; public Eggs.Hunt hunt; }
    // the egg hunt that is on, or null (Eggs.cs)
    public Eggs.Hunt Hunting { get; private set; }
    // look again soon; and what an egg he found has brought him
    public void Again() => nextAsk = Mathf.Min(nextAsk, clock + 1);
    public void Got(string text) { Mine(JsonUtility.FromJson<Told>(text)); told = clock; why = null; nextAsk = Mathf.Min(nextAsk, clock + 6); }
    // (the path, what is sent or null, his token or null) to (the code, the answer); the checks put their own here
    public static Func<string, string, string, Task<(long, string)>> Ask = Send;

    Vector2[] at;
    float[] height;
    bool[] taken;
    public bool Open { get; private set; }
    public double Value { get; private set; }
    int round;

    class Shown { public Transform t; public int coin; public float gone; public bool felt; }
    readonly List<Shown> shown = new List<Shown>();
    readonly Stack<Transform> spare = new Stack<Transform>();
    readonly HashSet<int> up = new HashSet<int>();
    // picked up and not yet told, or told and not yet answered
    readonly List<int> waiting = new List<int>();
    float nextLook, nextAsk, nextTell, clock;
    bool asking, telling;
    int fails, turn;
    string mine;

    // ---- what the corner says
    double coming, paid, before = -1;
    float told = -99, turnedAway = -99;
    public string Number => "+" + Purse.Say(Math.Max(0, coming + waiting.Count * Value + Math.Max(0, paid - Math.Max(0, before))));
    public string Under => turnedAway > clock - 3 ? "Sign in to keep coins" : why != null ? why : coming > 0 || waiting.Count > 0 ? "On the way to your wallet" : "In your wallet";
    public bool Says => turnedAway > clock - 3 || told > clock - 7 || waiting.Count > 0 || coming > 0;
    public bool Counts => turnedAway <= clock - 3;
    string why;

    void Awake() => Ready();
    public void Ready()
    {
        if (at != null) return;
        string[] lines = where.text.Split('\n');
        at = new Vector2[lines.Length];
        height = new float[lines.Length];
        taken = new bool[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            string[] p = lines[i].Split(' ');
            at[i] = new Vector2(float.Parse(p[0], CultureInfo.InvariantCulture), float.Parse(p[1], CultureInfo.InvariantCulture));
            height[i] = float.NaN;
        }
    }

    void Update()
    {
        var body = player.body;
        if (body.moves == null) return;
        Step(Time.deltaTime, body.transform.position, player.Rides);
        Beat();
    }
    // asks and tells the server when it is time to
    public void Beat()
    {
        if (!asking && clock > nextAsk) Look();
        if (!telling && waiting.Count > 0 && clock > nextTell) Tell();
    }
    public int Showing => shown.Count;
    public int Waiting => waiting.Count;
    public bool Has(int i) => taken[i];
    public Vector2 Spot(int i) => at[i];
    public Transform Of(int i) => shown.Find(s => s.coin == i)?.t;

    // one picture further: which coins are near, how they turn, and whether he has one
    public void Step(float dt, Vector3 him, bool rides)
    {
        clock += dt;
        if (clock > nextLook) { nextLook = clock + .3f; Gather(him); }
        // on the tiger it is the tiger, too, that picks them up
        Vector3 middle = him + Vector3.up * (rides ? .8f : .5f);
        float reach = Reach + (rides ? .7f : 0);
        for (int k = shown.Count - 1; k >= 0; k--)
        {
            var s = shown[k];
            int i = s.coin;
            if (s.gone > 0)
            {
                // it flies to him and is his
                s.gone += dt / Flight;
                if (s.gone >= 1) { Away(k); continue; }
                float u = s.gone * s.gone;
                s.t.position = Vector3.Lerp(s.t.position, middle + Vector3.up * .25f, u);
                s.t.localScale = Vector3.one * (1 - u * .8f);
                s.t.Rotate(0, dt * 1100, 0, Space.World);
                continue;
            }
            Vector3 p = new Vector3(at[i].x, height[i], at[i].y);
            float far = (p - him).sqrMagnitude;
            // the rocks are felt only near him: there it floats over the rock
            if (!s.felt && far < 18 * 18)
            {
                s.felt = true;
                if (Physics.Raycast(p + Vector3.up * 2.5f, Vector3.down, out var hit, 4, Feet.World, QueryTriggerInteraction.Ignore)) height[i] = p.y = hit.point.y;
            }
            float beat = clock * 2.1f + i * 1.7f;
            p.y += Over + Mathf.Sin(beat) * .055f;
            s.t.SetPositionAndRotation(p, Quaternion.Euler(0, clock * 120 + i * 47, 0));
            Vector3 d = p - middle;
            if (new Vector2(d.x, d.z).sqrMagnitude > reach * reach || Mathf.Abs(d.y) > 1.1f) continue;
            if (account.At != Account.Step.In || account.Me?.starknet == null) { if (account.At != Account.Step.Busy) turnedAway = clock; continue; }
            Take(s);
        }
    }

    void Take(Shown s)
    {
        s.gone = .001f;
        taken[s.coin] = true;
        if (waiting.Count == 0) nextTell = clock + .8f;
        waiting.Add(s.coin);
        told = clock;
        why = null;
        if (glints) { glints.transform.position = s.t.position; glints.Emit(16); }
    }

    void Gather(Vector3 him)
    {
        var here = new Vector2(him.x, him.z);
        for (int k = shown.Count - 1; k >= 0; k--)
            if (shown[k].gone == 0 && (!Open || taken[shown[k].coin] || (at[shown[k].coin] - here).sqrMagnitude > (Seen + 5) * (Seen + 5))) Away(k);
        if (!Open) return;
        for (int i = 0; i < at.Length && shown.Count < Most; i++)
        {
            if (taken[i] || up.Contains(i) || (at[i] - here).sqrMagnitude > Seen * Seen) continue;
            if (float.IsNaN(height[i])) height[i] = Land.H(at[i].x, at[i].y);
            var t = spare.Count > 0 ? spare.Pop() : New();
            t.gameObject.SetActive(true);
            t.localScale = Vector3.one;
            t.position = new Vector3(at[i].x, height[i] + Over, at[i].y);
            up.Add(i);
            shown.Add(new Shown { t = t, coin = i });
        }
    }
    void Away(int k)
    {
        var s = shown[k];
        up.Remove(s.coin);
        s.t.gameObject.SetActive(false);
        spare.Push(s.t);
        shown.RemoveAt(k);
    }

    // ---- the server
    async void Look()
    {
        asking = true;
        try
        {
            string token = account.At == Account.Step.In ? await account.Token() : null;
            var (code, text) = await Ask("", null, token);
            if (!this) return;
            if (code == 200) Hear(JsonUtility.FromJson<Told>(text));
        }
        catch (Exception e) { Debug.LogWarning("AXE coins: " + e.Message); }
        asking = false;
        nextAsk = clock + (coming > 0 ? 6 : 30);
    }

    public void Hear(Told now)
    {
        Ready();
        Mine(now);
        Hunting = now.hunt != null && now.hunt.id > 0 ? now.hunt : null;
        Open = now.open;
        if (!Open) return;
        if (now.round != round) { round = now.round; waiting.Clear(); }
        Value = now.value;
        byte[] bits = Convert.FromBase64String(now.taken ?? "");
        for (int i = 0; i < taken.Length; i++) taken[i] = i >= now.coins || (i >> 3) < bits.Length && (bits[i >> 3] & 1 << (i & 7)) != 0 || waiting.Contains(i) || told > clock - 5 && taken[i];
    }

    // what has been paid to him and what is still on its way
    void Mine(Told now)
    {
        if (account.At != Account.Step.In) { before = -1; mine = null; coming = paid = 0; return; }
        if (mine != account.Me.id) { mine = account.Me.id; before = -1; }
        if (before < 0) before = now.paid;
        if (now.paid > paid && paid > 0 || coming > 0 && now.coming < coming) { told = clock; account.Fresh(); }
        // a while after the last one the count begins anew
        if (told < clock - 7 && now.coming == 0 && waiting.Count == 0) before = now.paid;
        paid = now.paid; coming = now.coming;
    }

    async void Tell()
    {
        telling = true;
        var said = waiting.GetRange(0, Mathf.Min(12, waiting.Count));
        int now = round;
        float wait = 1;
        try
        {
            string token = await account.Token();
            var (code, text) = await Ask("claim", "{\"address\":\"" + account.Me.starknet + "\",\"coins\":[" + string.Join(",", said) + "]}", token);
            if (!this) return;
            var a = code >= 200 && code < 500 && text != null && text.StartsWith("{") ? JsonUtility.FromJson<Told>(text) : null;
            if (code == 200 && now == round) { Answer(said, a); fails = 0; if (waiting.Count > 0) wait = a.why == "too_fast" ? 3 : .5f; }
            // told no: they are not his, and lie there again
            else if (code is 400 or 403 or 409) { Back(said, a?.error == "other_wallet" ? "This wallet cannot get coins" : "Not now"); }
            else wait = Mathf.Min(30, 2 << Mathf.Min(4, fails++));
        }
        catch (Exception e) { Debug.LogWarning("AXE coins: " + e.Message); wait = Mathf.Min(30, 2 << Mathf.Min(4, fails++)); }
        telling = false;
        nextTell = clock + wait;
        nextAsk = Mathf.Min(nextAsk, clock + 6);
    }

    public void Answer(List<int> said, Told a)
    {
        foreach (int i in said)
        {
            bool got = a.got != null && Array.IndexOf(a.got, i) >= 0, gone = a.gone != null && Array.IndexOf(a.gone, i) >= 0;
            // asked again a little later: the server thought he could not be there yet
            if (!got && !gone && a.why == "too_fast") continue;
            waiting.Remove(i);
            if (!got && !gone) taken[i] = false;
        }
        Mine(a);
        told = clock;
        why = a.why == "enough_today" ? "Enough for today, more tomorrow" : a.why == "empty" ? "That was the last one" : null;
    }
    void Back(List<int> said, string say)
    {
        foreach (int i in said) { waiting.Remove(i); taken[i] = false; }
        why = say;
        told = clock;
        nextAsk = 0;
    }

    static async Task<(long, string)> Send(string path, string body, string token)
    {
        using var r = new UnityWebRequest(Server + path, body == null ? "GET" : "POST") { downloadHandler = new DownloadHandlerBuffer(), timeout = 20 };
        if (body != null) r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)) { contentType = "application/json" };
        if (token != null) r.SetRequestHeader("Authorization", "Bearer " + token);
        var go = r.SendWebRequest();
        while (!go.isDone) await Task.Yield();
        return (r.responseCode, r.downloadHandler.text);
    }

    // ---- the coin itself: two faces with a raised rim, and a milled edge
    static Mesh coin;
    Transform New()
    {
        var o = new GameObject("Coin", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 2 };
        o.transform.SetParent(transform, false);
        o.GetComponent<MeshFilter>().sharedMesh = coin ??= Mint();
        o.GetComponent<MeshRenderer>().sharedMaterial = gold;
        return o.transform;
    }
    static Mesh Mint()
    {
        const int N = 40;
        // from the middle out: how far, how thick there, and which way it looks (0 out of the face, 1 out of the edge)
        var ring = new[] { (0f, .62f, 0f), (.93f, .62f, 0f), (.945f, .95f, .25f), (.985f, 1f, .15f), (1f, .86f, .8f) };
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var round = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
        void Row(float r, float z, float nr, float nz, bool edge)
        {
            for (int i = 0; i <= N; i++)
            {
                float a = i * 2 * Mathf.PI / N, x = Mathf.Sin(a), y = Mathf.Cos(a);
                v.Add(new Vector3(x * r * Radius, y * r * Radius, z * Thick));
                n.Add(new Vector3(x * nr, y * nr, nz).normalized);
                // the face reads the right way round from both sides
                uv.Add(new Vector2(.5f + (z > 0 ? -x : x) * r * .5f, .5f + y * r * .5f));
                round.Add(new Vector2((float)i / N, 0));
                c.Add(edge ? Color.red : Color.black);
            }
        }
        void Join(int a, int b, bool flip)
        {
            for (int i = 0; i < N; i++)
            {
                int p = a + i, q = b + i;
                t.AddRange(flip ? new[] { p, p + 1, q, p + 1, q + 1, q } : new[] { p, q, p + 1, p + 1, q, q + 1 });
            }
        }
        foreach (int s in new[] { 1, -1 })
            for (int k = 0; k < ring.Length; k++)
            {
                Row(ring[k].Item1, ring[k].Item2 * s, ring[k].Item3, (1 - ring[k].Item3) * s, false);
                if (k > 0) Join(v.Count - 2 * (N + 1), v.Count - N - 1, s > 0);
            }
        Row(1, .86f, 1, 0, true); Row(1, -.86f, 1, 0, true);
        Join(v.Count - 2 * (N + 1), v.Count - N - 1, true);
        var m = new Mesh { name = "coin" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, round); m.SetColors(c); m.SetTriangles(t, 0);
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }
}
