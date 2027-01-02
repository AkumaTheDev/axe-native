using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// The high street looked at: the ground it stands on, its paving from end to end, and each of its shops, gone into by the door.
public static partial class Build
{
    static void Streeted()
    {
        var spot = Land.Street;
        Weapon(false);
        Vector3 W(float x, float y, float z = 0) => Parade.On(x, y, z);
        float floor = Parade.On(0, 0).y;
        float Yaw(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        Stand(W(-60, 0, .03f), Yaw(W(0, 0), W(1, 0)));
        Play(30);
        var yard = World.Main.Yard;
        Need(yard, "there is no high street");
        if (!yard) return;

        // ---- where it stands: level ground under it, out of the road, nothing else in its place
        float road = 99, high = -9, low = 9;
        for (float x = -64.5f; x <= 64.5f; x += 2.5f) for (float y = -43.5f; y <= 43.5f; y += 2.5f) { var p = W(x, y); road = Mathf.Min(road, Roads.Off(p.x, p.z)); float g = Land.Bare(p.x, p.z) - p.y; high = Mathf.Max(high, g); low = Mathf.Min(low, g); }
        Debug.Log($"AXE high street at {Land.StreetAt}: {road:0.0} m from the nearest road, the ground {low * 100:0.0} to {high * 100:0.0} cm under its paving");
        Need(road > 1, $"the high street stands in the road: {road:0.0} m");
        Need(high < -.02f && low > -.24f, $"the ground does not lie level under the high street: {low:0.000} to {high:0.000}");
        foreach (var s in new[] { Land.Two, Land.Dip, Land.King })
        {
            float gap = Mathf.Max(Mathf.Abs(s.at.x - spot.at.x) - s.half.x - spot.half.x, Mathf.Abs(s.at.y - spot.at.y) - s.half.y - spot.half.y);
            Need(gap > 0, $"the high street stands in {s.place}: {gap:0.0} m");
        }
        // from the road into it and down to its other end: whole, level, and no step but the kerbs'
        int holes = 0; float step = 0, tilt = 0; Vector2 worst = default;
        foreach (float y in new[] { -6.2f, -4f, -1.5f, 0, 1.5f, 4, 6.2f })
        {
            float last = float.NaN;
            for (float x = 64.5f; x > -90; x -= .1f)
            {
                var p = W(x, y, 2.9f);
                if (Roads.Off(p.x, p.z) < .3f) break;
                if (!Physics.Raycast(p, Vector3.down, out var h, 5, ~(1 << 2), QueryTriggerInteraction.Ignore)) { holes++; continue; }
                if (h.normal.y < .9f || h.point.y > p.y - 2.6f) { last = float.NaN; continue; }
                if (!float.IsNaN(last) && Mathf.Abs(h.point.y - last) > step) { step = Mathf.Abs(h.point.y - last); worst = new Vector2(x, y); }
                if (x > -64) tilt = Mathf.Max(tilt, Mathf.Abs(h.point.y - floor));
                last = h.point.y;
            }
        }
        Debug.Log($"AXE high street: paving with {holes} holes, the biggest step {step * 100:0.0} cm at {worst}, at most {tilt * 100:0.0} cm off level");
        Need(holes == 0 && step < .2f && tilt < .25f, $"the high street's paving is not whole: {holes} holes, a step of {step:0.00} m at {worst}, {tilt:0.00} m off level");
        foreach (var (name, a, b, lens) in new[]
        {
            ("end", W(-88, 6, 3.2f), W(-40, 0, 4), 62f), ("down", W(-62, 1, 1.75f), W(0, -1, 4), 66f), ("east", W(-24, -6, 1.75f), W(-44, 8, 5), 70f), ("west", W(-20, 6, 1.75f), W(-44, -9, 4.5f), 70f),
            ("middle", W(0, 0, 1.75f), W(40, 2, 4), 66f), ("back", W(62, 1, 1.75f), W(0, 0, 4.5f), 66f), ("above", W(-104, 62, 46), W(0, 0, 0), 56f), ("yards", W(70, -62, 16), W(0, -24, 3), 62f), ("roofs", W(20, -3, 30), W(-30, 14, 6), 66f),
        })
            Shot("99-street-" + name, a, b, lens, 1400, 760);
        // he walks it from the road to its end
        Stand(W(-74, .5f, .05f), Yaw(W(0, 0), W(1, 0)));
        float Along() => Land.StreetAt.y - him.moves.At.z;
        for (int i = 0; i < 2600 && Along() < 50; i++) Play(1, 1, true);
        Debug.Log($"AXE high street: from the road he comes {Along():0.0} m along it, {(him.moves.At.y - floor) * 100:0.0} cm over its paving");
        Need(Along() >= 50 && Mathf.Abs(him.moves.At.y - floor) < .12f, $"he does not come down the high street: {Along():0.0} m");

        // ---- and it all goes again when he leaves
        Stand(W(0, 0, .05f), 0);
        Play(20);
        int near = Enumerable.Range(0, Parade.Rooms.Length).Count(k => World.Main.Room(k));
        Need(near > 1 && near < 9, $"{near} shops are there from the middle of the high street");
        Stand(W(-90, 0, .05f), 0);
        Play(20);
        int left = Enumerable.Range(0, Parade.Rooms.Length).Count(k => World.Main.Room(k) && Land.Out(Parade.Rooms[k].spot, him.moves.At.x, him.moves.At.z) > Parade.Goes);
        Need(left == 0, $"{left} shops of the high street are still there from the road");
        Stand(0, 0, 0);
        Play(20);
        Need(!World.Main.Yard, "the high street is still there from far away");
    }

    // some of its shops: from the first of these to before the last
    static void Shopped(int first, int end)
    {
        Weapon(false);
        Vector3 W(float x, float y, float z = 0) => Parade.On(x, y, z);
        float Yaw(Vector3 a, Vector3 b) => Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
        Stand(W(Parade.Rooms[first].at, 0, .03f), 0);
        Play(20);
        var yard = World.Main.Yard;
        Need(yard, "there is no high street");
        if (!yard) return;
        // ---- the shops
        int biggest = 0;
        for (int k = first; k < end; k++)
        {
            var r = Parade.Rooms[k];
            Vector3 M(float x, float y, float z = 0) => r.On(x, y, z);
            Vector3 Mine() { var p = Quaternion.Euler(0, -r.Turn, 0) * (him.moves.At - r.On(0, 0)); return new Vector3(-p.x, -p.z, p.y); }
            float in_ = Yaw(M(0, 0), M(0, 1));
            void Before() => Stand(M(-.44f, -1.6f, .03f), in_);
            Stand(W(r.at, r.east ? -2.5f : 2.5f, .03f), in_);
            Play(4);
            // (the picture behind its window, as he sees it from afar, and then the shop itself)
            var there = World.Main.Room(k);
            bool board = yard.plugs[k].activeSelf;
            if (there) there.gameObject.SetActive(false);
            yard.plugs[k].SetActive(true);
            Shot("99-street-far-" + r.key, M(0, -11.5f, 1.8f), M(0, 0, 2.8f), 66, 1400, 760);
            yard.plugs[k].SetActive(board);
            if (there) there.gameObject.SetActive(true);
            Before();
            Play(10);
            var site = World.Main.Room(k);
            Need(site && !yard.plugs[k].activeSelf, $"the shop {r.key} is not there when he stands at its door");
            if (!site) continue;
            Shot("99-street-front-" + r.key, M(0, -11.5f, 1.8f), M(0, 0, 2.8f), 66, 1400, 760);
            var door = site.GetComponent<Door>();
            door.Set(0); Physics.SyncTransforms();
            Before();
            Play(200, .8f);
            Need(Mine().y < 1.2f, $"he walks through the shut door of {r.key}: {Mine()}");
            door.Set(1); Physics.SyncTransforms();
            Before();
            for (int i = 0; i < 480 && Mine().y < 3; i++) Play(1, .8f);
            Debug.Log($"AXE high street {r.key}: in at the door he ends {Mine()}");
            Need(Mine().y >= 3 && Mathf.Abs(Mine().z) < .12f, $"he does not come in at the door of {r.key}: {Mine()}");
            door.Set(0);
            Vector2 mid = new Vector2((r.x0 + r.x1) / 2, r.deep / 2);
            // its floor: wherever he can stand in it, it holds
            int stood = 0, fell = 0; Vector3 where = default;
            for (float x = r.x0 + 1.5f; x < r.x1; x += 4.5f)
                for (float y = 1.5f; y < r.deep; y += 4.5f)
                {
                    var p = M(x, y, 1.2f);
                    if (!Physics.Raycast(p, Vector3.down, out var h, 1.35f, Feet.World, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.point.y - M(0, 0).y) > .06f) continue;
                    if (Physics.CheckCapsule(p + Vector3.down * .7f, p + Vector3.up * .5f, .34f, Feet.World, QueryTriggerInteraction.Ignore)) continue;
                    Stand(M(x, y, .05f), 0);
                    Play(40);
                    stood++;
                    if (Mine().z < -.15f) { fell++; where = Mine(); }
                }
            Need(stood > 2 && fell == 0, $"the floor of {r.key} does not hold: {fell} of {stood} times he fell, {where}");
            // who works there
            var staff = site.GetComponent<Staff>();
            Vector2 look = r.look.normalized, half = (r.staff[0] + r.staff[1]) / 2;
            Stand(M(mid.x, mid.y, .05f), 0);
            for (int i = 0; i < 60; i++) { staff.Tick(Fixed); staff.Show(Fixed); }
            Need(staff.people.Length == 2 && staff.people.All(p => p.Ready && !p.Down && Mathf.Abs(p.At.y - M(0, 0).y) < .06f), $"the staff of {r.key} are not there");
            for (int i = 0; i < staff.people.Length; i++)
            {
                var p = staff.people[i];
                var should = M(r.staff[i].x, r.staff[i].y);
                Need(new Vector2(p.At.x - should.x, p.At.z - should.z).magnitude < .3f, $"{p.name} of {r.key} is not at the counter: {p.At} and not {should}");
                var hit = Physics.OverlapCapsule(p.At + Vector3.up * .3f, p.At + Vector3.up * 1.0f, .16f, Feet.World, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !Person.Of(c));
                Need(!hit, $"{p.name} of {r.key} stands in {(hit ? hit.name : "")}");
                // (and who comes to the counter sees him: no wall between)
                Vector3 eyes = M(r.staff[i].x + look.x * 2.6f, r.staff[i].y + look.y * 2.6f, 1.5f), head = p.At + Vector3.up * 1.25f;
                Need(!Physics.Linecast(eyes, head, out var wall, Feet.World, QueryTriggerInteraction.Ignore) || Person.Of(wall.collider), $"{p.name} of {r.key} cannot be seen from before the counter: {(wall.collider ? wall.collider.name : "")} {wall.distance:0.00} m on");
            }
            Vector2 before = half + look * 4.4f, eye = new Vector2(0, 2.6f);
            Shot("99-street-in-" + r.key, M(eye.x, eye.y, 1.75f), M(mid.x, mid.y, 1.2f), 74, 1400, 760);
            Shot("99-street-staff-" + r.key, M(before.x, before.y, 1.75f), M(half.x, half.y, 1.2f), 70, 1400, 760);
            // its goods: nothing moves when it is woken, and what is shot goes
            var loose = site.GetComponentInChildren<global::Loose>();
            if (!loose) { Debug.Log($"AXE high street {r.key}: no loose goods"); continue; }
            var mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            var lay = loose.all.Select(q => q.thing.transform.position).ToArray();
            // (but what leans on a stand of its own is held by it until it is hit itself)
            foreach (int tray in loose.all.Select(q => q.tray).Distinct().Where(q => q < Stood).ToArray()) loose.Wake(tray);
            for (int i = 0; i < 90; i++) Physics.Simulate(Tick);
            loose.Show();
            var off = loose.all.Select((q, i) => (q.thing.name, by: Vector3.Distance(q.thing.transform.position, lay[i]), at: new Vector2(M(0, 0, 0).x - lay[i].x, M(0, 0, 0).z - lay[i].z))).OrderByDescending(q => q.by).ToArray();
            int moved = off.Count(q => q.by > .05f), went = 0, shot = 0;
            foreach (var q in loose.all.Where((_, i) => i % 9 == 0))
            {
                var c = q.thing.GetComponent<Collider>();
                Physics.SyncTransforms();
                Vector3 was = q.thing.transform.position, to = M(mid.x, mid.y, 0) - was;
                to.y = 0;
                shot++;
                Need(global::Loose.Shot(c, c.bounds.center, to.normalized, 2), "not a loose thing: " + q.thing.name);
                for (int i = 0; i < 30; i++) Physics.Simulate(Tick);
                if ((q.thing.transform.position - was).magnitude > .03f) went++;
            }
            loose.Show();
            Physics.simulationMode = mode;
            Debug.Log($"AXE high street {r.key}: {loose.all.Count()} loose, {moved} moved by themselves ({string.Join(", ", off.Take(8).Select(q => $"{q.name} {q.by * 100:0} cm {q.at}"))}); {went} of {shot} went when shot");
            Need(moved <= loose.all.Count() / 50, $"{moved} things in {r.key} move when nothing hits them");
            var held = loose.all.Where(q => q.tray >= Stood).ToArray();
            if (held.Length > 0)
            {
                int hit = loose.all.Where((_, i) => i % 9 == 0).Count(q => q.tray >= Stood), down = held.Count(q => !q.thing.body.isKinematic);
                Debug.Log($"AXE high street {r.key}: {held.Length} on stands of their own; {hit} were shot and {down} are down");
                Need(held.Select(q => q.tray).Distinct().Count() == held.Length && down >= hit * .85f && down <= hit * 3, $"{down} of {held.Length} things on stands in {r.key} are down after {hit} were shot");
            }
            Need(went >= shot * .85f, $"only {went} of {shot} things in {r.key} can be shot off their places");
            biggest = Mathf.Max(biggest, loose.all.Count());
        }
        Debug.Log($"AXE high street: at most {biggest} loose things in a shop");

        Stand(0, 0, 0);
        Play(20);
    }
}
