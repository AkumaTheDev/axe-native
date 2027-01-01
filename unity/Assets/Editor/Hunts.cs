using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The egg hunt, with the server played here: every place an egg may be laid at (eggs.txt, which is not in the app) can be reached and is dry
// land beside a tree; it gets warmer towards one; he sees only those right near; whoever is first has it.
public static partial class Build
{
    static void Hunted()
    {
        Weapon(false);
        var c = UnityEngine.Object.FindFirstObjectByType<Coins>();
        var e = c.GetComponent<Eggs>();
        var a = who.GetComponent<Account>();
        var (make, ask, axe, schizodio) = (Account.Make, Coins.Ask, Account.AxeOf, Account.SchizodioOf);
        Account.AxeOf = _ => Task.FromResult(0.0);
        Account.SchizodioOf = _ => Task.FromResult(0.0);
        Account.Make = () => new Pretend();
        c.Ready();

        // ---- the places
        var nests = System.IO.File.ReadAllLines("Assets/Editor/eggs.txt").Select(l => l.Split(' ')).Select(l => new Vector2(float.Parse(l[0], CultureInfo.InvariantCulture), float.Parse(l[1], CultureInfo.InvariantCulture))).ToArray();
        var near = new List<Land.Spot>();
        var wrong = new List<string>();
        int treed = 0;
        // (the motorway came later than this list: those on it are laid no more once the server has the new one)
        int old = nests.Length;
        // (and those its cutting has made steep: where the ground is another than it was without it)
        float Steep(Vector2 p) => new Vector2(H(p.x + .5f, p.y) - H(p.x - .5f, p.y), H(p.x, p.y + .5f) - H(p.x, p.y - .5f)).magnitude;
        bool Dug(Vector2 p) => Steep(p) > .8f && Mathf.Abs(Land.Bare(p.x, p.y) - Land.Bare(p.x, p.y, true)) > .2f;
        foreach (var p in nests) if (Motorway.Off(p.x, p.y) > 2.5f && Dug(p)) Debug.Log($"AXE nests: {N_(p.x)},{N_(p.y)} lies on the motorway's bank now");
        nests = nests.Where(p => Motorway.Off(p.x, p.y) > 2.5f && !Dug(p)).ToArray();
        Debug.Log($"AXE nests: {old - nests.Length} of {old} lie on the motorway now");
        foreach (var p in nests)
        {
            string why = null;
            int x = Mathf.FloorToInt(p.x / Land.TreeCell), z = Mathf.FloorToInt(p.y / Land.TreeCell);
            float tree = 99;
            for (int q = 0; q < 9; q++) { var t = Land.TreeAt(x + q % 3 - 1, z + q / 3 - 1); if (t.here) tree = Mathf.Min(tree, (t.at - p).magnitude); }
            if (tree < 1.1f) why = "in a tree"; else if (tree < 1.6f) treed++;
            if (Roads.Edge(p.x, p.y) < 1) why = "on a road";
            Land.Near(p.x, p.y, 1.5f, near);
            if (near.Count > 0) why = "in a building";
            if (Steep(p) > .8f) why = "too steep";
            if (why != null) wrong.Add($"{N_(p.x)},{N_(p.y)} {why}");
        }
        Debug.Log($"AXE nests: {nests.Length}, {treed} at the foot of a tree, {wrong.Count} wrong: {string.Join("; ", wrong.Take(60))}");
        Need(wrong.Count == 0, $"{wrong.Count} places for eggs are no good: {string.Join("; ", wrong.Take(12))}");
        Need(nests.Length >= 1500 && treed > nests.Length / 3, $"{nests.Length} places for eggs, {treed} of them at a tree");
        // every fiftieth is walked to: nothing solid stands on it, and he can touch it from the ground
        int walked = 0;
        var blocked = new List<string>();
        for (int i = 0; i < nests.Length; i += 50)
        {
            var p = nests[i];
            bool reached = false;
            for (int k = 0; k < 6 && !reached; k++)
            {
                Vector3 way = Quaternion.Euler(0, k * 60, 0) * Vector3.forward, from = new Vector3(p.x, 0, p.y) - way * 1.9f;
                if (k == 0) Stand(from.x, from.z, 0);
                from.y = H(from.x, from.z);
                if (Physics.CheckCapsule(from + Vector3.up * .5f, from + Vector3.up * 1.2f, .25f, Feet.World, QueryTriggerInteraction.Ignore)) continue;
                Stand(from.x, from.z, k * 60);
                for (int n = 0; n < 200 && !reached; n++) { Play(1, 1); Vector3 m = him.moves.At; reached = new Vector2(m.x - p.x, m.z - p.y).magnitude < .9f && Mathf.Abs(m.y - H(p.x, p.y)) < .9f; }
            }
            walked++;
            if (!reached) blocked.Add($"{N_(p.x)},{N_(p.y)}");
        }
        Debug.Log($"AXE nests: walked to {walked}, not reached {blocked.Count}: {string.Join("; ", blocked)}");
        Need(blocked.Count == 0, "he cannot get to the eggs at " + string.Join("; ", blocked));

        // ---- the shape: closed, and facing outwards
        var mesh = Eggs.Lay();
        var (v, n_, tri) = (mesh.vertices, mesh.normals, mesh.triangles);
        int inside = 0;
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector3 f = Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]);
            if (f.sqrMagnitude > 1e-14f && Vector3.Dot(f, n_[tri[i]] + n_[tri[i + 1]] + n_[tri[i + 2]]) < 0 || Vector3.Dot(n_[tri[i]], v[tri[i]]) < 0) inside++;
        }
        Need(inside == 0, $"{inside} of the egg's {tri.Length / 3} triangles face inwards");
        UnityEngine.Object.DestroyImmediate(mesh);

        // ---- the hunt: a server with three eggs
        var lie = new[] { nests[0], nests[1], nests[2] };
        var found = new HashSet<int>();
        bool open = false;
        string refuse = null;
        int looks_ = 0, grabs = 0, mine = 0, each = 3;
        double coming = 0;
        string Hunt() => open && found.Count < 3 ? $"\"hunt\":{{\"id\":7,\"eggs\":3,\"left\":{3 - found.Count},\"value\":100,\"ends\":7200}}" : "\"x\":0";
        string All() => $"\"on\":true,\"id\":7,\"eggs\":3,\"left\":{3 - found.Count},\"value\":100,\"ends\":7200,\"mine\":{mine},\"each\":{each},\"paid\":0,\"coming\":{coming}";
        Coins.Ask = (path, body, token) =>
        {
            if (path == "") return Task.FromResult((200L, $"{{\"open\":false,\"paid\":0,\"coming\":{coming},{Hunt()}}}"));
            Need(token == "his token", "the hunt is not told who he is");
            if (!open) return Task.FromResult((200L, "{\"on\":false}"));
            if (path == "hunt")
            {
                looks_++;
                float Of(string k) { int i = body.IndexOf("\"" + k + "\":") + 4, j = body.IndexOfAny(new[] { ',', '}' }, i); return float.Parse(body.Substring(i, j - i), CultureInfo.InvariantCulture); }
                var at = new Vector2(Of("x"), Of("z"));
                var left = Enumerable.Range(0, 3).Where(i => !found.Contains(i)).ToArray();
                if (left.Length == 0) return Task.FromResult((200L, "{\"on\":false}"));
                float least = left.Min(i => (lie[i] - at).magnitude);
                int warm = 1 + new[] { 220, 120, 60, 30 }.Count(w => least < w);
                return Task.FromResult((200L, $"{{{All()},\"warm\":{warm},\"near\":[{string.Join(",", left.Where(i => (lie[i] - at).magnitude < 30).Select(i => $"{{\"i\":{i},\"x\":{N_(lie[i].x)},\"z\":{N_(lie[i].y)}}}"))}]}}"));
            }
            grabs++;
            Need(path == "egg" && body.Contains("\"hunt\":7") && body.Contains("\"address\":\"0x"), "a wrong word of an egg: " + path + " " + body);
            int egg = int.Parse(body.Substring(body.LastIndexOf(':') + 1).TrimEnd('}'));
            if (refuse != null) return Task.FromResult((200L, $"{{{All()},\"got\":false,\"why\":\"{refuse}\"}}"));
            found.Add(egg); mine++; coming += 100;
            return Task.FromResult((200L, $"{{{All()},\"got\":true}}"));
        };
        void Wait(float seconds, Vector3 at) { for (float t = 0; t < seconds; t += .05f) { c.Step(.05f, at, false); c.Beat(); e.Step(.05f, at, false); } }
        Vector3 By(int i, float off) => new Vector3(lie[i].x + off, H(lie[i].x + off, lie[i].y), lie[i].y);

        a.Begin();
        Vector3 far = new Vector3(lie[0].x + 900, 0, lie[0].y);
        Wait(32, far);
        Need(!e.On && !e.Says && e.Showing == 0, "it speaks of an egg hunt though there is none");
        open = true;
        Wait(32, far);
        Need(e.On && looks_ == 0, "a stranger searches along");
        // he is told of it for a while, and what he has to do
        open = false; Wait(32, far); open = true; for (int i = 0; i < 800 && !e.On; i++) Wait(.05f, far);
        Need(e.Says && e.Under.StartsWith("Sign in"), "a stranger is not told of the hunt: " + e.Under);
        Picture("36-hunt-stranger", 0, 6);
        Wait(14, far);
        Need(!e.Says, "a stranger is told of the hunt for ever");
        a.Tap(); a.Tap();
        Need(a.At == Account.Step.In, "he is not signed in: " + a.At);
        Wait(6, far);
        Need(e.Says && e.Warm == 1 && e.Big == "Cold" && e.Showing == 0, $"far off it says {e.Big}, {e.Showing} eggs to be seen");
        int before = e.Warm;
        float d0 = lie.Min(p => (p - lie[0] - new Vector2(18, 0)).magnitude);
        Wait(6, By(0, 18));
        Need(e.Warm == 5 && e.Warm > before && e.Of(0), $"beside an egg it says {e.Big}, {e.Showing} to be seen, {d0:0} m off");
        Picture("36-hunt-near", 0, 4);
        Picture("36-hunt-egg", 0, 2.2f);
        {
            Vector3 p = e.Of(0).position;
            for (int k = 0; k < 3; k++) Shot("36-egg-" + k, p + Quaternion.Euler(0, k * 120 + 20, 0) * Vector3.forward * 1.25f + Vector3.up * .35f, p, 40, 960, 592);
            Need(Mathf.Abs(p.y - H(p.x, p.z) - .21f) < .5f, $"the egg stands {p.y - H(p.x, p.z):0.00} m over the ground");
        }
        // asked too soon, it stays where it is and is asked for again
        refuse = "too_fast";
        Wait(.5f, By(0, .3f));
        Need(grabs == 1 && e.Of(0) && e.Mine == 0, $"refused, he has {e.Mine} eggs, asked {grabs} times");
        refuse = null;
        Wait(2, By(0, .3f));
        Need(e.Mine == 1 && !e.Of(0) && grabs == 2 && c.Says, $"he has run into an egg and has {e.Mine}, asked {grabs} times");
        Need(e.Title == "Egg found" && e.Big == "+100", $"found, it says {e.Title} {e.Big}");
        Picture("36-hunt-found", 0, 3);
        // somebody else was faster
        Wait(8, By(1, 12));
        Need(e.Of(1), "the second egg is not to be seen");
        refuse = "gone";
        Wait(.5f, By(1, 0));
        Need(!e.Of(1) && e.Mine == 1 && e.Under == "Somebody was faster", $"an egg somebody else has: {e.Mine}, {e.Under}");
        refuse = null; found.Add(1);
        Wait(8, far);
        Need(e.Showing == 0, "eggs far away are still there");
        Wait(8, By(2, .2f));
        Need(found.Contains(2) && coming == 200, $"he does not get the last egg, has {coming}");
        Wait(35, far);
        Need(!e.On && !e.Says && e.Showing == 0, "the hunt does not end with the last egg");
        Debug.Log($"AXE eggs: looked {looks_} times, asked for one {grabs} times, {tri.Length / 3} triangles");

        a.Leave(); a.Leave();
        (Account.AxeOf, Account.SchizodioOf, Account.Make, Coins.Ask) = (axe, schizodio, make, ask);
        Wait(1, far);

        void Picture(string name, int i, float off)
        {
            Vector3 p = new Vector3(lie[i].x, 0, lie[i].y);
            float yaw = 0;
            // from where nothing stands in between
            for (int k = 0; k < 12; k++)
            {
                yaw = k * 30;
                if (k == 0) Stand(p.x + 2, p.z, 0);
                Vector3 s = p - Quaternion.Euler(0, yaw + 14, 0) * Vector3.forward * off, b = s - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 3.4f, q = p;
                b.y = H(s.x, s.z) + 1.6f; q.y = H(q.x, q.z) + .35f;
                if (!Physics.SphereCast(b, .12f, q - b, out _, (q - b).magnitude - .2f, Feet.World, QueryTriggerInteraction.Ignore)) break;
            }
            Vector3 at = p - Quaternion.Euler(0, yaw + 14, 0) * Vector3.forward * off;
            Stand(at.x, at.z, yaw);
            Play(10);
            Always.Add(name);
            Screen(name, new string[0], null, Vector2.zero);
        }
    }
    static string N_(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
}
