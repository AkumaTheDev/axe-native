using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// The mall looked at: its plot and car park, its floors, its moving stairs, and each of its shops, gone into by the door.
public static partial class Build
{
    static void Malled()
    {
        var spot = Land.Mall;
        Weapon(false);
        Vector3 M(float x, float y, float z) => Mall.At(x, y, z);
        // where he is, in the mall's own axes
        Vector3 Me() { var p = him.moves.At; var o = Mall.At(0, 0, 0); return new Vector3(o.x - p.x, o.z - p.z, p.y - o.y); }
        float Yaw(Vector2 way) => Mathf.Atan2(-way.x, -way.y) * Mathf.Rad2Deg;
        Stand(M(0, -30, .02f), Yaw(Vector2.up));
        Play(30);
        var yard = World.Main.Yard;
        Need(yard, "there is no mall");
        if (!yard) return;

        // ---- where it stands: level ground under it, out of the road, nothing else in its place
        float road = 99, high = -9, low = 9;
        for (float x = -57.5f; x <= 57.5f; x += 2.5f) for (float y = -38; y <= 127; y += 2.5f) { var p = M(x, y, 0); road = Mathf.Min(road, Roads.Off(p.x, p.z)); float g = Land.Bare(p.x, p.z) - p.y; high = Mathf.Max(high, g); low = Mathf.Min(low, g); }
        Debug.Log($"AXE mall at {Land.MallAt}: {road:0.0} m from the nearest road, the ground {low * 100:0.0} to {high * 100:0.0} cm over its floor");
        Need(road > 1, $"the mall stands in the road: {road:0.0} m");
        Need(high < -.02f && low > -.24f, $"the ground does not lie level under the mall: {low:0.000} to {high:0.000}");
        foreach (var s in new[] { Land.Two, Land.Dip })
        {
            float gap = Mathf.Max(Mathf.Abs(s.at.x - spot.at.x) - Mathf.Max(s.half.x, s.half.y) - spot.half.x, Mathf.Abs(s.at.y - spot.at.y) - Mathf.Max(s.half.x, s.half.y) - spot.half.y);
            Need(gap > 0, $"the mall stands in {s.place}: {gap:0.0} m");
        }
        // from the road over the pavement and the car park to the front: whole, and no step but the kerbs'
        foreach (float x in new[] { -50f, -36, -20, 0, 20, 36, 50 })
        {
            int holes = 0; float step = 0, last = float.NaN, at = 0;
            for (float y = 0; y > -60; y -= .1f)
            {
                var p = M(x, y, 2.6f);
                if (Roads.Off(p.x, p.z) < .3f) break;
                if (!Physics.Raycast(p, Vector3.down, out var h, 5, ~(1 << 2), QueryTriggerInteraction.Ignore)) { holes++; continue; }
                if (h.normal.y < .9f || h.point.y > p.y - 2.3f) { last = float.NaN; continue; }
                if (!float.IsNaN(last) && Mathf.Abs(h.point.y - last) > step) { step = Mathf.Abs(h.point.y - last); at = y; }
                last = h.point.y;
            }
            Debug.Log($"AXE mall: from the road at {x:0}: {holes} holes, the biggest step {step * 100:0.0} cm at {at:0.0}");
            Need(holes == 0 && step < .2f, $"the ground before the mall is not whole at {x:0}: {holes} holes, a step of {step:0.00} m at {at:0.0}");
        }
        foreach (var (name, a, b, lens) in new[] { ("road", M(30, -58, 3), M(-10, 0, 4), 62f), ("front", M(0, -36, 1.8f), M(0, 20, 4), 62f), ("park", M(-52, -36, 2.2f), M(10, -10, 1), 62f), ("above", M(70, -70, 42), M(0, 30, 0), 60f), ("back", M(-75, 150, 12), M(-5, 110, 3), 60f), ("side", M(-75, -45, 6), M(-52, 60, 4), 60f) })
            Shot("99-mall-" + name, a, b, lens, 1400, 760);

        // ---- its floors carry him, and he goes in from the road on foot
        Stand(M(0, -30, .02f), Yaw(Vector2.up));
        for (int i = 0; i < 900 && Me().y < 6; i++) Play(1, 1, true);
        Debug.Log($"AXE mall: from the car park he comes to {Me()}");
        Need(Me().y >= 6 && Mathf.Abs(Me().z) < .06f, $"he does not come from the car park into the mall: {Me()}");
        foreach (var (x, y, z) in new[] { (-12f, 12f, 0f), (14f, 20f, 0f), (-12f, 60f, 0f), (12f, 66f, 0f), (0f, 88f, 0f), (0f, 110f, 0f), (-21f, 30f, 5.6f), (21f, 30f, 5.6f), (0f, 66.5f, 5.6f), (-29f, 76f, 5.6f), (28f, 78f, 5.6f), (-56f, 60f, 0f), (56f, 60f, 0f), (20f, 126f, 0f) })
        {
            Stand(M(x, y, z + .25f), 0);
            Play(90);
            Need(Mathf.Abs(Me().z - z) < .2f && new Vector2(Me().x - x, Me().y - y).magnitude < .6f, $"the mall does not carry him at {x}, {y}, {z}: {Me()}");
        }
        foreach (var (name, a, b, lens) in new[] { ("yard", M(0, 6, 1.7f), M(0, 60, 3), 66f), ("left", M(8, 40, 1.7f), M(-22, 62, 3.4f), 66f), ("right", M(-8, 40, 1.7f), M(22, 62, 3.4f), 66f), ("upstairs", M(-21, 24, 7.3f), M(6, 64, 4), 66f), ("passage", M(0, 118, 1.7f), M(0, 60, 2.4f), 66f), ("stairs", M(4, 46, 1.7f), M(0, 60, 2.6f), 60f), ("names", M(0, 70, 7.3f), M(-20, 88, 7), 66f) })
            Shot("99-mall-" + name, a, b, lens, 1400, 760);

        // ---- the moving stairs take him, two up and two down, without a step of his own
        for (int s = 0; s < 2; s++)
            for (int l = 0; l < 2; l++)
            {
                bool up = yard.Up(s, l);
                Vector2 f = MallYard.Foot[s];
                float way = Mathf.Sign(f.y - f.x), from = up ? f.x + way * 1.2f : f.y - way * 1.2f, t = Mathf.InverseLerp(f.x, f.y, from);
                Stand(M(l == 0 ? -.66f : .94f, from, t * 5.62f + .12f), Yaw(new Vector2(0, up ? way : -way)));
                int took = 0;
                float end = up ? 5.55f : .06f;
                for (; took < 2400 && (up ? Me().z < end : Me().z > end); took++) Play(1, 0, each: _ => yard.Carry(him.moves, beat));
                Debug.Log($"AXE mall: moving stairs {s}, lane {l}, {(up ? "up" : "down")}: {took * beat:0.0} s to {Me()}");
                Need(took < 2400 && Mathf.Abs(Me().x - (l == 0 ? -.66f : .94f)) < .3f, $"the mall's moving stairs {s} {l} do not take him {(up ? "up" : "down")}: {Me()}");
            }

        // ---- the shops
        float biggest = 0;
        for (int k = 0; k < Mall.Rooms.Length; k++)
        {
            var r = Mall.Rooms[k];
            float a = r.along * Mathf.Deg2Rad;
            Vector2 mid = (r.lo + r.hi) / 2, n = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
            if (Vector2.Dot(n, mid - r.door) < 0) n = -n;
            Vector2 outside = r.door - n * 1.9f + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r.wide / 4);
            void Before() { Stand(M(outside.x, outside.y, r.floor + .03f), Yaw(n)); }
            Before();
            Play(10);
            var site = World.Main.Room(k);
            Need(site && !yard.plugs[k].activeSelf, $"the mall's shop {r.key} is not there when he stands at its door");
            if (!site) continue;
            float In() => Vector2.Dot(new Vector2(Me().x, Me().y) - r.door, n);
            var door = site.GetComponent<Door>();
            door.Set(0); Physics.SyncTransforms();
            Before();
            Play(200, .8f);
            Need(In() < .1f, $"he walks through the shut door of {r.key}: {Me()}");
            Shot("99-mall-door-" + r.key, M(r.door.x - n.x * 6, r.door.y - n.y * 6, r.floor + 1.9f), M(r.door.x, r.door.y, r.floor + 2), 62, 1400, 760);
            door.Set(1); Physics.SyncTransforms();
            Before();
            for (int i = 0; i < 420 && In() < 1.8f; i++) Play(1, .8f);
            Debug.Log($"AXE mall {r.key}: in at the door he ends {Me()}, {In():0.0} m inside");
            Need(In() >= 1.8f && Mathf.Abs(Me().z - r.floor) < .12f, $"he does not come in at the door of {r.key}: {Me()}");
            door.Set(0);
            // its floor: wherever he can stand in it, it holds
            int stood = 0, fell = 0; Vector3 where = default;
            for (float x = r.lo.x + 1.5f; x < r.hi.x; x += 4.5f)
                for (float y = r.lo.y + 1.5f; y < r.hi.y; y += 4.5f)
                {
                    var p = M(x, y, r.floor + 1.2f);
                    if (!Physics.Raycast(p, Vector3.down, out var h, 1.35f, Feet.World, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.point.y - M(0, 0, r.floor).y) > .06f) continue;
                    if (Physics.CheckCapsule(p + Vector3.down * .7f, p + Vector3.up * .5f, .34f, Feet.World, QueryTriggerInteraction.Ignore)) continue;
                    Stand(M(x, y, r.floor + .05f), 0);
                    Play(40);
                    stood++;
                    if (Me().z < r.floor - .15f) { fell++; where = Me(); }
                }
            Need(stood > 2 && fell == 0, $"the floor of {r.key} does not hold: {fell} of {stood} times he fell, {where}");
            // who works there
            var staff = site.GetComponent<Staff>();
            Vector2 look = r.look.normalized, half = (r.staff[0] + r.staff[1]) / 2;
            Stand(M(mid.x, mid.y, r.floor + .05f), 0);
            for (int i = 0; i < 60; i++) { staff.Tick(Fixed); staff.Show(Fixed); }
            Need(staff.people.Length == 2 && staff.people.All(p => p.Ready && !p.Down && Mathf.Abs(p.At.y - M(0, 0, r.floor).y) < .06f), $"the staff of {r.key} are not there");
            for (int i = 0; i < staff.people.Length; i++)
            {
                var p = staff.people[i];
                var should = M(r.staff[i].x, r.staff[i].y, r.floor);
                Need(new Vector2(p.At.x - should.x, p.At.z - should.z).magnitude < .3f, $"{p.name} of {r.key} is not at the counter: {p.At} and not {should}");
                var hit = Physics.OverlapCapsule(p.At + Vector3.up * .3f, p.At + Vector3.up * 1.0f, .16f, Feet.World, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !Person.Of(c));
                Need(!hit, $"{p.name} of {r.key} stands in {(hit ? hit.name : "")}");
                // (and who comes to the counter sees him: no wall between)
                Vector3 eyes = M(r.staff[i].x + look.x * 2.6f, r.staff[i].y + look.y * 2.6f, r.floor + 1.5f), head = p.At + Vector3.up * 1.25f;
                Need(!Physics.Linecast(eyes, head, out var wall, Feet.World, QueryTriggerInteraction.Ignore) || Person.Of(wall.collider), $"{p.name} of {r.key} cannot be seen from before the counter: {(wall.collider ? wall.collider.name : "")} {wall.distance:0.00} m on");
            }
            Vector2 before = half + look * 4.4f, in_ = r.door + n * 1.2f;
            Shot("99-mall-in-" + r.key, M(in_.x, in_.y, r.floor + 1.75f), M(mid.x, mid.y, r.floor + 1.2f), 74, 1400, 760);
            Shot("99-mall-staff-" + r.key, M(before.x, before.y, r.floor + 1.75f), M(half.x, half.y, r.floor + 1.2f), 70, 1400, 760);
            // its goods: nothing moves when it is woken, and what is shot goes
            var loose = site.GetComponentInChildren<global::Loose>();
            if (!loose) { Debug.Log($"AXE mall {r.key}: no loose goods"); continue; }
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
            Debug.Log($"AXE mall {r.key}: {loose.all.Count()} loose, {moved} moved by themselves ({string.Join(", ", off.Take(8).Select(q => $"{q.name} {q.by * 100:0} cm {q.at}"))}); {went} of {shot} went when shot");
            Need(moved <= loose.all.Count() / 50, $"{moved} things in {r.key} move when nothing hits them");
            var held = loose.all.Where(q => q.tray >= Stood).ToArray();
            if (held.Length > 0)
            {
                int hit = loose.all.Where((_, i) => i % 9 == 0).Count(q => q.tray >= Stood), down = held.Count(q => !q.thing.body.isKinematic);
                Debug.Log($"AXE mall {r.key}: {held.Length} on stands of their own; {hit} were shot and {down} are down");
                Need(held.Select(q => q.tray).Distinct().Count() == held.Length && down >= hit * .85f && down <= hit * 3, $"{down} of {held.Length} things on stands in {r.key} are down after {hit} were shot");
            }
            Need(went >= shot * .85f, $"only {went} of {shot} things in {r.key} can be shot off their places");
            biggest = Mathf.Max(biggest, loose.all.Count());
        }
        Debug.Log($"AXE mall: at most {biggest} loose things in a shop");

        // ---- and it all goes again when he leaves
        Stand(M(0, -30, .02f), 0);
        int left = Enumerable.Range(0, Mall.Rooms.Length).Count(k => World.Main.Room(k));
        Need(left == 0 && yard.plugs.All(p => p.activeSelf), $"{left} shops of the mall are still there from the car park");
        Stand(0, 0, 0);
        Play(20);
        Need(!World.Main.Yard, "the mall is still there from far away");
    }
}
