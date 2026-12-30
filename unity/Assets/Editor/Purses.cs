using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The coins in the forest: he picks them up by running into them, the server is told once, what it refuses lies there again. The server is played here.
public static partial class Build
{
    static void Found()
    {
        Weapon(false);
        var c = UnityEngine.Object.FindFirstObjectByType<Coins>();
        var a = who.GetComponent<Account>();
        var (make, ask) = (Account.Make, Coins.Ask);
        var (axe, schizodio) = (Account.AxeOf, Account.SchizodioOf);
        Account.AxeOf = _ => Task.FromResult(0.0);
        Account.SchizodioOf = _ => Task.FromResult(0.0);
        Account.Make = () => new Pretend();

        // a server with coins of 100, of which number 5 is somebody else's already
        bool open = false, down = false;
        string why = null;
        double paid = 0, coming = 0;
        var gone = new HashSet<int> { 5 };
        var claims = new List<string>();
        string Bits() { var b = new byte[125]; foreach (int i in gone) b[i >> 3] |= (byte)(1 << (i & 7)); return Convert.ToBase64String(b); }
        Coins.Ask = (path, body, token) =>
        {
            if (down) return Task.FromResult((0L, ""));
            if (path == "") return Task.FromResult((200L, open ? $"{{\"open\":true,\"round\":1,\"coins\":1000,\"value\":100,\"left\":{1000 - gone.Count},\"taken\":\"{Bits()}\",\"paid\":{paid},\"coming\":{coming}}}" : "{\"open\":false}"));
            claims.Add(body);
            Need(token == "his token" && body.Contains("\"address\":\"0x"), "the server is not told who he is: " + body);
            var asked = body.Substring(body.LastIndexOf('[') + 1).TrimEnd(']', '}').Split(',').Select(int.Parse).ToArray();
            int[] got = why == null ? asked.Where(gone.Add).ToArray() : new int[0], late = why == null ? asked.Except(got).ToArray() : new int[0];
            coming += got.Length * 100;
            return Task.FromResult((200L, $"{{\"got\":[{string.Join(",", got)}],\"gone\":[{string.Join(",", late)}],\"paid\":{paid},\"coming\":{coming}{(why == null ? "" : $",\"why\":\"{why}\"")}}}"));
        };
        void Wait(float seconds, Vector3 at) { for (float t = 0; t < seconds; t += .05f) { c.Step(.05f, at, false); c.Beat(); } }
        Vector3 By(int i, float off) { Vector2 p = c.Spot(i); return new Vector3(p.x + off, H(p.x, p.y), p.y); }

        // the spots: none in a tree or a wall, none under the ground
        c.Ready();
        int bad = 0;
        for (int i = 0; i < 1000; i++)
        {
            Vector2 p = c.Spot(i);
            int x = Mathf.FloorToInt(p.x / Land.TreeCell), z = Mathf.FloorToInt(p.y / Land.TreeCell);
            for (int q = 0; q < 9; q++) { var t = Land.TreeAt(x + q % 3 - 1, z + q / 3 - 1); if (t.here && (t.at - p).magnitude < 1) { bad++; break; } }
        }
        Need(bad == 0, bad + " coins are in trees");

        a.Begin();
        Vector3 far = By(0, 6);
        Wait(1, far);
        Need(!c.Open && c.Showing == 0 && !c.Says, "coins lie about though there are none to give away");
        open = true;
        Wait(31, far);
        Need(c.Open && c.Showing > 10, $"no coins to be seen ({c.Showing})");
        Need(c.Of(5) == null, "a coin that is gone still lies there");

        // the coin's own shape: every side of it faces outwards
        var mesh = c.Of(0).GetComponent<MeshFilter>().sharedMesh;
        var (v, n, tri) = (mesh.vertices, mesh.normals, mesh.triangles);
        int inside = 0;
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector3 f = Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]);
            if (f.sqrMagnitude > 1e-14f && Vector3.Dot(f, n[tri[i]] + n[tri[i + 1]] + n[tri[i + 2]]) < 0) inside++;
        }
        Need(inside == 0, $"{inside} of the coin's {tri.Length / 3} triangles face inwards");

        // a stranger only learns that he has to sign in
        Wait(.2f, By(0, 0));
        Need(c.Says && !c.Counts && !c.Has(0) && claims.Count == 0, "a stranger picks up coins");
        Picture("35-coins-stranger", 0);
        a.Tap(); a.Tap();
        Need(a.At == Account.Step.In, "he is not signed in: " + a.At);
        Wait(4, far);

        // the pictures: a trail of them, one close, one edge on
        Picture("35-coins-trail", 0);
        // the row of them from beside it
        {
            Vector3 p = By(0, 0), q = By(5, 0), on = (q - p).normalized, side = Vector3.Cross(Vector3.up, on).normalized;
            Shot("35-coins-row", p - on * 1.2f + side * 1.5f + Vector3.up * 1.25f, Vector3.Lerp(p, q, .4f) + Vector3.up * .5f, 50, 1280, 592);
        }
        var one = c.Of(1);
        for (int k = 0; k < 3; k++)
        {
            Vector3 p = one.position;
            Shot("35-coin-" + k, p + Quaternion.Euler(0, new[] { 0, 48, 82 }[k], 0) * one.forward * 1.1f + Vector3.up * .12f, p, 40, 960, 592);
        }

        // he runs along: they are his at once, and the server hears of them together
        for (int i = 0; i < 4; i++) Wait(.15f, By(i, .3f));
        Need(Enumerable.Range(0, 4).All(c.Has) && c.Waiting == 4 && claims.Count == 0 && c.Number == "+400", $"running into four coins he has {c.Number}, {c.Waiting} waiting, told {claims.Count} times");
        Wait(1.5f, far);
        Need(claims.Count == 1 && c.Waiting == 0 && c.Number == "+400" && c.Under == "On the way to your wallet", $"told {claims.Count} times, {c.Number}, {c.Under}");
        Picture("35-coins-found", 0);
        paid = 400; coming = 0;
        Wait(8, far);
        Need(c.Says && c.Number == "+400" && c.Under == "In your wallet", $"paid, it says {c.Number}, {c.Under}");
        Wait(12, far);
        Need(!c.Says, "the count never goes away");
        // somebody else was faster; the server has had enough; nobody answers
        gone.Add(6);
        Wait(.2f, By(6, 0));
        Wait(1.5f, far);
        Need(c.Has(6) && c.Waiting == 0, "a coin somebody else has got stays his");
        why = "enough_today";
        Wait(.2f, By(4, 0));
        Wait(1.5f, far);
        Need(!c.Has(4) && c.Waiting == 0 && c.Under.StartsWith("Enough"), "a coin he may not have does not lie there again: " + c.Under);
        why = null; down = true;
        Wait(.2f, By(4, 0));
        Wait(6, far);
        Need(c.Has(4) && c.Waiting == 1, "without an answer the coin is lost");
        down = false;
        Wait(31, far);
        Need(c.Waiting == 0 && gone.Contains(4), "the coin is not told of again");
        open = false;
        Wait(40, far);
        Need(c.Showing == 0, "coins lie about after the last one");
        Debug.Log($"AXE coins: told {claims.Count} times, {tri.Length / 3} triangles each");

        // his NFTs in another wallet: without a server not a word of it; then a link, and what the server counts
        var h = who.hud.holder;
        void Pass(float seconds) { for (float t = 0; t < seconds; t += .1f) h.Step(.1f); }
        string sent = null, held = "{\"solana\":0,\"starknet\":0,\"wallets\":[]}";
        var go = Holder.Go;
        Holder.Go = u => sent = u;
        Coins.Ask = (path, body, token) => Task.FromResult((0L, ""));
        a.Tap();
        Pass(1);
        Need(a.Open && !h.Known, "the panel speaks of NFTs though nobody counts them");
        Coins.Ask = (path, body, token) => Task.FromResult(path == "nfts" ? (200L, held) : path == "nfts/start" && token == "his token" ? (200L, "{\"path\":\"/prove/abc\"}") : (404L, "{}"));
        Pass(61);
        Need(h.Known && !h.Any && h.Says == "PROVE MY NFTS", "no way to show his NFTs: " + h.Says);
        Always.Add("35-nfts-none"); Always.Add("35-nfts");
        Screen("35-nfts-none", new string[0], null, Vector2.zero);
        h.Tap();
        Need(sent == "https://coins.schizod.io/prove/abc", "the button opens " + sent);
        held = "{\"solana\":5,\"starknet\":33,\"wallets\":[{\"chain\":\"solana\",\"address\":\"a\",\"holds\":5},{\"chain\":\"starknet\",\"address\":\"b\",\"holds\":33}]}";
        Pass(5);
        Need(h.Any && h.Nfts == 38 && h.Says == "ADD ANOTHER WALLET", $"after signing it says {h.Nfts}, {h.Says}");
        Screen("35-nfts", new[] { "prove" }, null, Vector2.zero);
        Holder.Go = go;
        a.Tap();

        a.Leave(); a.Leave();
        Pass(.2f);
        Need(!h.Known && h.Nfts == 0, "signed out, his NFTs are still counted");
        (Account.AxeOf, Account.SchizodioOf) = (axe, schizodio);
        (Account.Make, Coins.Ask) = (make, ask);

        void Picture(string name, int i)
        {
            Vector3 p = By(i, 0), on = By(i + 3, 0) - p;
            Vector3 back = -new Vector3(on.x, 0, on.z).normalized;
            Stand(p.x + back.x * 1.6f, p.z + back.z * 1.6f, Quaternion.LookRotation(-back).eulerAngles.y);
            Play(10);
            Always.Add(name);
            Screen(name, new string[0], null, Vector2.zero);
        }
    }
}
