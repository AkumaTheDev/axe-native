using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The second half of the check: the endless forest, the dispensary, the fort and the lookout, and climbing all of it.
public static partial class Build
{
    static Land.Spot Find(Land.Place p, Vector2 near)
    {
        var l = new List<Land.Spot>();
        Land.Near(near.x, near.y, 120, l);
        return l.Where(s => s.place == p).OrderBy(s => (s.at - near).magnitude).First();
    }
    static Vector3 In(Land.Spot s, float x, float y, float z) => new Vector3(s.at.x, s.height, s.at.y) + Quaternion.Euler(0, s.turn, 0) * new Vector3(x, y, z);

    static int stages;
    static string road;
    // plays on, noting which of 00's stages he goes through
    static void Go(int steps, float stick, bool sprint, Func<int, bool> jump, Action<int> each = null)
    {
        stages = 0; road = "";
        int was = -1;
        for (int i = 0; i < steps; i++)
        {
            Play(1, stick, sprint, jump(i));
            int s = him.moves.Stage;
            stages |= 1 << s;
            Vector3 p = him.transform.position;
            if (s != was) { road += $" {s}@{i}({p.x:0.0},{p.y:0.0},{p.z:0.0})"; was = s; }
            each?.Invoke(i);
        }
    }
    static bool Did(int stage) => (stages >> stage & 1) != 0;

    // He runs at everything in and around the shop, from many places every way: nowhere may he pass through what can be seen.
    static void Shut(Vector3 door)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var seen = new List<GameObject>();
        foreach (var f in GameObject.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f => f.name.Contains("shop_") && f.GetComponentInParent<Site>() && !f.GetComponentInParent<Door>().leaf.Any(l => f.transform.IsChildOf(l))))
        {
            var g = new GameObject(f.name) { layer = 2 };
            g.transform.SetPositionAndRotation(f.transform.position, f.transform.rotation);
            g.transform.localScale = f.transform.lossyScale;
            g.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            seen.Add(g);
        }
        Physics.SyncTransforms();
        int runs = 0, through = 0;
        var where = new List<string>();
        for (int a = -13; a <= 7; a += 4)
            for (int b = -8; b <= 20; b += 4)
            {
                Vector3 from = door + new Vector3(-a - 3.4f, .05f, b + .7f);
                // only where he can stand: free all round him, with something near that he can run into
                if (Physics.CheckCapsule(from + Vector3.up * .5f, from + Vector3.up * 1.2f, .42f, Feet.World, QueryTriggerInteraction.Ignore)) continue;
                for (int k = 0; k < 8; k++)
                {
                    beat = Tick;
                    Stand(from, k * 45 + 11);
                    // every other time as on a phone that can hardly keep up
                    bool slow = k % 2 == 1;
                    if (slow) beat = 1f / 20;
                    runs++;
                    Vector3 last = him.transform.position;
                    for (int i = 0; i < (slow ? 24 : 65); i++)
                    {
                        Play(1, 1, true);
                        Vector3 now = him.transform.position, by = now - last;
                        by.y = 0;
                        // what is seen lies on a layer that he himself takes no notice of
                        Physics.queriesHitBackfaces = true;
                        var met = by.magnitude < .001f ? null : Physics.RaycastAll(last + Vector3.up * .7f, by.normalized, by.magnitude, 1 << 2).Where(h => seen.Contains(h.collider.gameObject)).ToArray();
                        Physics.queriesHitBackfaces = false;
                        if (met != null && met.Length > 0)
                        {
                            var h = met[0];
                            through++;
                            Vector3 q = h.point - door;
                            where.Add($"{h.collider.name}({q.x:0.0},{q.y:0.0},{q.z:0.0})");
                            break;
                        }
                        last = now;
                    }
                }
            }
        beat = Tick;
        foreach (var g in seen) UnityEngine.Object.DestroyImmediate(g);
        // and he jumps at every window, from both sides, off and on the beat, on a quick phone and a slow one
        int leaps = 0, broke = 0, high = 0;
        var which = new List<string>();
        foreach (var w in GameObject.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(c => c.name.StartsWith("pane") && (c.bounds.center - door).magnitude < 40))
        {
            Bounds b = w.bounds;
            bool alongX = b.size.x > b.size.z;
            Vector3 way = alongX ? Vector3.forward : Vector3.right, side = alongX ? Vector3.right : Vector3.forward;
            float wide = alongX ? b.size.x : b.size.z;
            foreach (int from in new[] { -1, 1 })
                foreach (float at in new[] { -.33f, .02f, .35f })
                    foreach (int when in new[] { 4, 13, 22 })
                        foreach (bool slow in new[] { false, true })
                        {
                            // (where something stands in the way, from a little nearer or farther)
                            Vector3 foot = default; bool room = false;
                            foreach (float back in new[] { 2.7f, 2.3f, 3.2f })
                            {
                                foot = b.center + side * (at * wide) + way * (from * back);
                                foot.y = door.y + .05f;
                                if (room = !Physics.CheckCapsule(foot + Vector3.up * .5f, foot + Vector3.up * 1.2f, .3f, Feet.World, QueryTriggerInteraction.Ignore)) break;
                            }
                            if (!room) continue;
                            beat = Tick;
                            Stand(foot, Quaternion.LookRotation(way * -from).eulerAngles.y);
                            if (slow) beat = 1f / 20;
                            leaps++;
                            float up = 0;
                            for (int i = 0; i < (slow ? 26 : 70); i++)
                            {
                                float t = i * beat * 60;
                                Play(1, 1, true, t >= when && t < when + 14);
                                Vector3 now = him.transform.position - b.center;
                                up = Mathf.Max(up, him.transform.position.y - foot.y);
                                if (Mathf.Abs(Vector3.Dot(now, side)) < wide / 2 && Vector3.Dot(now, way) * from < 0) { broke++; which.Add($"{w.name} from {from} at {at:0.00} when {when} slow {slow} stage {him.moves.Stage}"); break; }
                            }
                            if (up > .5f) high++;
                        }
        }
        beat = Tick;
        Debug.Log($"AXE jumped at the shop's glass {leaps} times, {high} of them high, through it {broke}: {string.Join(" / ", which.Take(12))}");
        Need(leaps > 100 && high > leaps / 3, "the shop's glass was not tried");
        Need(broke == 0, "he jumps through the shop's glass");
        Debug.Log($"AXE ran at the shop's walls {runs} times in {clock.Elapsed.TotalSeconds:0} s, through them {through}: {string.Join(" ", where.Distinct().Take(14))}");
        Need(runs > 60, "the shop's walls were not tried");
        Need(through == 0, "he walks through the shop's walls");
    }

    // The side door: it swings clear of everything, shuts tight, and he walks in and out through it.
    static void Aside(Door one, Vector3 door)
    {
        var leaf = one.leaf[0];
        var c = leaf.GetComponent<BoxCollider>();
        one.Set(0);
        Physics.SyncTransforms();
        Bounds shut = c.bounds;
        Vector3 mid = shut.center, way = shut.size.x < shut.size.z ? Vector3.right : Vector3.forward, along = shut.size.x < shut.size.z ? Vector3.forward : Vector3.right;
        var ground = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r => r.name.Contains("shell_t3")).bounds.center;
        if (Vector3.Dot(ground - mid, way) < 0) way = -way;
        foreach (float open in new[] { 0, .1f, .25f, .5f, .75f, .9f, 1 })
        {
            one.Set(open);
            Physics.SyncTransforms();
            foreach (var o in Physics.OverlapBox(leaf.TransformPoint(c.center), c.size / 2 - new Vector3(.012f, .012f, .012f), leaf.rotation, Feet.World, QueryTriggerInteraction.Ignore))
                if (o != c && o.name != "Ground" && !o.transform.IsChildOf(him.transform)) Need(false, $"the side door goes through {o.name} at {open:0.00}");
        }
        Vector3 At(float into, float off, float up) => new Vector3(mid.x, door.y + up, mid.z) + way * into + along * off;
        foreach (int from in new[] { -1, 1 })
        {
            one.Set(1);
            Stand(At(from * 2.2f, 0, .05f), Quaternion.LookRotation(way * -from).eulerAngles.y);
            Go(230, .56f, false, i => false);
            float got = Vector3.Dot(him.transform.position - mid, way) * -from;
            Debug.Log($"AXE through the side door {(from < 0 ? "in" : "out")}: {got:0.00} m past it, {him.transform.position.y - door.y:0.00} up");
            Need(got > 1, $"he cannot walk {(from < 0 ? "in" : "out")} through the side door");
        }
        foreach (int k in new[] { 0, 1 })
        {
            one.Set(k);
            Shot($"45-side-in-{k}", At(2.9f, .9f, 1.6f), At(0, 0, 1.15f), 60, 1280, 592);
            Shot($"45-side-near-{k}", At(1.3f, -1.3f, 1.4f), At(0, .4f, .9f), 60, 1280, 592);
            Shot($"45-side-out-{k}", At(-3.2f, 1.0f, 1.6f), At(0, 0, 1.15f), 60, 1280, 592);
        }
        one.Set(0);
        Physics.SyncTransforms();
    }

    static void Plants()
    {
        Transform t = him.transform;
        Weapon(false);
        Stand(0, 0, 0);
        Play(30);
        Debug.Log("AXE hand after the falls: " + him.arms.Where);
        Close("40-hand", him.arms.RightHand.position, .7f, .1f, .35f);
        him.jet.smoke.Clear(); him.jet.sparks.Clear();

        // cannabis in flower and the mushrooms
        Vector3 At3(float x, float z, float up) => new Vector3(x, H(x, z) + up, z);
        Stand(0, 0, 0);
        World.Main.SporesNow();
        for (int i = 0; i < 40; i++) World.Main.spores.Simulate(Tick * 3, false, false, false);
        Shot("40-weed", At3(-2.6f, 4.9f, 1.25f), At3(-5.2f, 7.5f, .6f), 50, 1280, 592);
        Shot("40-weed-close", At3(-4.2f, 6.0f, 1.25f), At3(-5.0f, 7.2f, .85f), 34, 960, 592);
        Shot("41-shrooms", At3(1.7f, 2.7f, .55f), At3(2.6f, 4.2f, .1f), 45, 1280, 592);
        Shot("41-shrooms-blue", At3(-1.8f, 2.2f, .5f), At3(-2.7f, 3.4f, .1f), 45, 1280, 592);
        Shot("41-shrooms-bell", At3(2.6f, 7.3f, .45f), At3(3.4f, 8.6f, .1f), 45, 1280, 592);
        Shot("42-way", At3(.4f, 5, 1.6f), At3(.4f, 14, 1.2f), 58, 1280, 592);
    }

    static void Dispensary()
    {
        Transform t = him.transform;
        Weapon(false);
        var shop = Find(Land.Place.Shop, Vector2.zero);
        Vector3 door = new Vector3(Land.Door.x, shop.height + .1f, Land.Door.y);
        Stand(door + new Vector3(.2f, 0, -4), 0);
        Play(30);
        Attend(40);
        Shot("43-shop", door + new Vector3(3.6f, 1.9f, -9), door + new Vector3(-1.5f, 1.5f, 0), 60, 1280, 592);
        Shot("43-shop-door", 0, 1.6f, -3.4f, 1.05f, 52, 1280, 592);
        // its doors swing clear of the posts, the walls and each other, and close without a gap between them
        var every = UnityEngine.Object.FindObjectsByType<Door>(FindObjectsSortMode.None);
        var doors = every.First(d => d.leaf.Length == 2);
        var aside = every.First(d => d.leaf.Length == 1);
        Need(every.All(d => d.leaf.All(l => l.GetComponent<BoxCollider>())), "a door is not solid");
        Aside(aside, door);
        Stand(door + new Vector3(.2f, 0, -4), 0);
        Play(30);
        foreach (float open in new[] { 0, .15f, .3f, .5f, .7f, .85f, 1 })
        {
            doors.Set(open);
            Physics.SyncTransforms();
            foreach (var l in doors.leaf)
            {
                var c = l.GetComponent<BoxCollider>();
                foreach (var o in Physics.OverlapBox(l.TransformPoint(c.center), c.size / 2 - new Vector3(.012f, .03f, .012f), l.rotation, Feet.World, QueryTriggerInteraction.Ignore))
                    if (o != c && o.name != "Ground" && !o.transform.IsChildOf(him.transform)) Need(false, $"a door goes through {o.name} at {open:0.00}");
            }
            if (open == .5f || open == 1) { Shot($"43-doors-{open * 10:0}", door + new Vector3(-1.9f, 2.2f, 4.2f), door + new Vector3(0, 1.1f, 0), 50, 1280, 592); }
        }
        doors.Set(0);
        Shot("43-doors-shut", door + new Vector3(-1.9f, 2.0f, 4.2f), door + new Vector3(0, 1.1f, 0), 50, 1280, 592);
        // the wall over the door, the ceiling and the counter from both sides
        Shot("43-over-door", door + new Vector3(-2.0f, 1.8f, 5.2f), door + new Vector3(0, 2.9f, 1), 55, 1280, 592);
        Shot("43-ceiling", door + new Vector3(-5.5f, 1.3f, 9), door + new Vector3(0, 3.7f, 3.5f), 70, 1280, 592);
        Vector3 desk = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r => r.name.Contains("shell_t3")).bounds.center;
        foreach (int k in new[] { 0, 1, 2, 3 }) Shot($"43-counter-{k}", desk + Quaternion.Euler(0, 45 + 90 * k, 0) * Vector3.forward * 2.1f + Vector3.up * 1.4f, desk, 60, 960, 444);
        Shot("43-doors-front", door + new Vector3(1.6f, 1.7f, -2.6f), door + new Vector3(0, 1.2f, 0), 60, 1280, 592);
        doors.Set(1);
        Physics.SyncTransforms();
        Go(460, .56f, false, i => false);
        Debug.Log($"AXE into the shop:{road} ends {t.position.x:0.0}, {t.position.y - shop.height:0.00}, {t.position.z:0.0}");
        Need(t.position.z > door.z + 1.2f, "he cannot walk into the shop");
        Need(Mathf.Abs(t.position.y - door.y) < .12f, "the shop's floor is not where it looks");
        Shot("44-inside", 0, 1.6f, -3.0f, 1.05f, 60, 1280, 592);
        Shot("44-inside-b", door + new Vector3(5.2f, 2.2f, 1.6f), door + new Vector3(-4, 1, 9), 68, 1280, 592);
        Shot("44-inside-c", door + new Vector3(-7, 1.6f, 11), door + new Vector3(3, 1.1f, 2), 68, 1280, 592);
        Shot("44-inside-d", door + new Vector3(-1, 1.5f, 6), door + new Vector3(-9, 1.2f, 7), 60, 1280, 592);

        Shot("43-shop-sign", door + new Vector3(6.6f, 2.6f, -7.2f), door + new Vector3(1.2f, 3.0f, -1.5f), 55, 1280, 592);
        Shot("43-sign-close", door + new Vector3(5.6f, 3.4f, -7.2f), door + new Vector3(3.5f, 4.2f, -4.2f), 50, 1280, 592);
        Shot("43-shop-side", door + new Vector3(9, 3.2f, -13), door + new Vector3(5, 2.6f, 0), 62, 1280, 592);
        Shot("43-shop-far", door + new Vector3(-16, 9, -14), door + new Vector3(-3, 2, 5), 60, 1280, 592);
        var pack = GameObject.FindObjectsByType<Renderer>(FindObjectsSortMode.None).First(r => r.name.Contains("shell_c6")).bounds;
        Vector3 room = new Vector3(door.x - 4, pack.center.y, door.z + 7), shelf = pack.ClosestPoint(room);
        Shot("44-packs", shelf + (room - shelf).normalized * 1.8f + Vector3.up * .3f, shelf, 55, 1280, 592);
        Boxes(door);
        Knocks(door);
        Fights(door);
        Shut(door);
    }

    // the fort: along its wall, up its ladder, hanging from its walk; and the lookout
    static void Walls()
    {
        Transform t = him.transform;
        Weapon(false);
        var fort = Find(Land.Place.Fort, new Vector2(58, 6));
        Stand(In(fort, 1.44f, 0, 12.9f), fort.turn + 180);
        Shot("45-fort", In(fort, 9, 5, 24), In(fort, 0, 2, 0), 60, 1280, 592);
        Shot("45-fort-yard", In(fort, -2.5f, 1.8f, 10.5f), In(fort, 5, 2, -8), 65, 1280, 592);
        bool shot = false;
        float ran = 0, up = 0;
        Go(200, 1, true, i => { float z = (Quaternion.Euler(0, -fort.turn, 0) * (t.position - In(fort, 0, 0, 0))).z; return z < 8.7f && z > 7.4f; }, i =>
        {
            if (!him.moves.WallRun) return;
            ran += him.flight.across.magnitude * Tick;
            if (!shot && ran > 1) { shot = true; Shot("46-wallrun", 1.2f, 1.1f, 2.6f, .7f, 50, 960, 592); Shot("46-wallrun-back", .3f, 1.2f, -2.8f, .7f, 50, 960, 592); }
        });
        Debug.Log($"AXE wall run {ran:0.0} m:{road}");
        Need(ran > 1.5f, "no wall run in the fort");
        Stand(In(fort, 2.3f, 0, 3), fort.turn + 270);
        shot = false;
        Go(420, 1, false, i => false, i => { up = Mathf.Max(up, t.position.y - fort.height); if (!shot && him.moves.Climbing && t.position.y - fort.height > 1.6f) { shot = true; Shot("47-ladder", 2, 1.0f, -1.4f, .7f, 50, 960, 592); Shot("47-ladder-side", 1.7f, .9f, .3f, .7f, 40, 480, 444); } });
        Debug.Log($"AXE fort ladder, {up:0.0} m up:{road}");
        Need(Did(5) && up > 3.6f, "the fort's ladder does not take him up");
        // one of the great blocks in the yard, with the jetpack up to its edge
        Vector3 west = Quaternion.Euler(0, fort.turn, 0) * Vector3.left, block = In(fort, 1.2f, 2.1f, 7.75f);
        Physics.SyncTransforms();
        World.Main.Fill(In(fort, 0, 0, 8), him.moves);
        if (Physics.Raycast(block, west, out var side, 8, Feet.World)) block = side.point;
        float brink = Physics.Raycast(block + west * .3f + Vector3.up * 3, Vector3.down, out var over, 5, Feet.World) ? over.point.y : 0;
        Debug.Log($"AXE block {(side.collider ? side.collider.name : "none")}, {brink - fort.height:0.00} m high");
        Stand(new Vector3(block.x, fort.height, block.z) - west * .40f, fort.turn + 270);
        up = 0;
        Go(130, 0, false, i => t.position.y < brink - .75f && (i < 8 || i > 10) && i < 100, i => up = Mathf.Max(up, t.position.y - fort.height));
        Shot("48-hang", 1.9f, 1.0f, -1.2f, .6f, 50, 960, 592);
        Debug.Log($"AXE hang, highest {up:0.00}:{road}");
        Need(Did(7) || Did(3), "he does not catch the wall's edge");
        Go(110, 1, false, i => false, i => { if (i == 22) Shot("48-pull-up", 1.9f, 1.0f, -1.2f, .6f, 50, 960, 592); });
        Debug.Log($"AXE pulled up:{road} {t.position.y - fort.height:0.0} m");

        // the lookout
        var post = Find(Land.Place.Lookout, new Vector2(-34, 9));
        Shot("49-lookout", In(post, 4.5f, 1.8f, 7), In(post, 0, 1.4f, 0), 55, 1280, 592);
        Stand(In(post, 0, 0, 5.2f), post.turn + 180);
        Go(330, 1, false, i => false, i => { if (i == 200) up = t.position.y - post.height; });
        Debug.Log($"AXE lookout, {up:0.0} m up:{road}");
        Need(up > 1.7f, "the lookout's ladder does not take him up");
        Shot("49-on-deck", 1.4f, 1.3f, -2.6f, .8f, 55, 1280, 592);

        Play(50);
        Close("49-hand", him.arms.RightHand.position, .7f, .1f, .35f);
    }

    // up a trunk, and as high and as far as he likes
    static void Heights()
    {
        Transform t = him.transform;
        Weapon(false);
        float up;
        Stand(0, 0, 0);
        var tree = UnityEngine.Object.FindObjectsByType<ChopTree>(FindObjectsSortMode.None).Where(x => x.transform.position.magnitude > 4 && x.transform.position.z < 2).OrderBy(x => x.transform.position.sqrMagnitude).First();
        Debug.Log("AXE hand after climbing: " + him.arms.Where);
        Need(him.arms.Slip < .01f, "the axe has left his hand");
        Vector3 from = tree.transform.position + Vector3.ProjectOnPlane(-tree.transform.position, Vector3.up).normalized * 1.5f;
        Stand(from.x, from.z, Quaternion.LookRotation(Vector3.ProjectOnPlane(tree.transform.position - from, Vector3.up)).eulerAngles.y);
        Debug.Log($"AXE trunk at {tree.transform.position}, {tree.thick:0.00} thick, stands {tree.Stands}, he is at {t.position}");
        up = 0;
        Go(330, 1, false, i => i > 4 && i < 200 && Vector3.ProjectOnPlane(tree.transform.position - t.position, Vector3.up).magnitude < tree.thick + .62f && !him.moves.Climbing && !him.flight.Airborne, i => { up = Mathf.Max(up, t.position.y - tree.transform.position.y); if (i == 210) { Shot("50-trunk", 1.7f, .9f, -1.1f, .7f, 50, 960, 592); Shot("50-trunk-side", 1.6f, .6f, .5f, .7f, 40, 480, 444); } });
        Debug.Log($"AXE trunk, {up:0.0} m up:{road}");
        foreach (var c in Physics.OverlapSphere(t.position + Vector3.up * .6f, .5f, Feet.World)) Debug.Log($"AXE beside him: {c.name} of {c.transform.root.name} {c.bounds}");
        Need(Did(5) && up > 1.5f, "he does not climb a trunk");

        // no edge and no lid: straight up, and far out
        Stand(0, 0, 0);
        float ground = t.position.y, highest = 0;
        Go(520, 0, false, i => i < 4 || i > 9, i => highest = Mathf.Max(highest, t.position.y - ground));
        Debug.Log($"AXE flew {highest:0.0} m up");
        Need(highest > 24, "something stops him flying up");
        Shot("51-high", 0, 1.6f, -3.4f, .2f, 60, 1280, 592);
        Shot("51-high-far", t.position + new Vector3(0, 2, 0), t.position + new Vector3(12, -5, 30), 60, 1280, 592);
        Stand(640, -410, 40);
        Vector3 start = t.position;
        Go(480, 1, true, i => false);
        Debug.Log($"AXE far out he ran {Vector3.Distance(start, t.position):0} m in 8 s:{road}");
        Need(Vector3.Distance(start, t.position) > 12, "he cannot run far out in the forest");
        Shot("52-far-out", 0, 1.6f, -3.4f, 1.05f, 52, 1280, 592);
    }
}
