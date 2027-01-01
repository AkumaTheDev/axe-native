using System.Linq;
using UnityEngine;

// The traffic lights at the crossing by the shop, and the street name plates: brought in, standing where they belong, in the British order.
public static partial class Build
{
    static Mesh[] Lights()
    {
        var all = Load<GameObject>("Models/signals.fbx").GetComponentsInChildren<MeshFilter>();
        var m = new Mesh[12];
        for (int i = 0; i < 12; i++)
        {
            string name = new[] { "head", "men", "push", "post" }[i / 3] + "_" + i % 3;
            var f = all.FirstOrDefault(a => a.name == name) ?? throw new System.Exception("the traffic lights have no " + name);
            var t = f.transform.localToWorldMatrix;
            for (int k = 0; k < 16; k++) if (Mathf.Abs(t[k] - Matrix4x4.identity[k]) > .001f) throw new System.Exception($"{name} came in turned or in another size: {t}");
            m[i] = f.sharedMesh;
            if (m[i].colors32.Length == 0) throw new System.Exception(name + " lost the numbers of its lamps");
        }
        return m;
    }

    static void Lit_()
    {
        var tar = World.Main.tarmac;
        float c = Roads.Crossing;
        Vector3 mid = Beside(c, 0, 0);
        World.Main.Fill(mid, him.moves);
        tar.Lay(mid, true);
        Physics.SyncTransforms();
        // the order they burn in after a push, and nobody walks while cars may go; before it the cars have green
        var spot = tar.SpotOf(true, 0, 0);
        double t0 = 4000 * Tarmac.Half;
        string Order(Tarmac.Spot s, double from, float long_, bool east)
        {
            string all = "";
            for (float t = 0; t < long_; t += .25f)
            {
                var b = s.Now(from + t, east);
                string now = (b.red ? "R" : "") + (b.amber ? "A" : "") + (b.green ? "G" : "") + (b.man ? "m" : "") + (b.wait ? "w" : "");
                if (!all.EndsWith(" " + now)) all += " " + now;
                Need(!b.man || b.red && !b.amber && !b.green && !b.wait, "the green man burns while cars may go");
            }
            return all;
        }
        Need(Order(spot, t0, 90, false) == " G", "by the shop the cars have no green while nobody asks:" + Order(spot, t0, 90, false));
        tar.Push(spot, t0);
        Need(Order(spot, t0, 60, false) == " Gw Aw Rw Rm R RA G", "the lights change in the wrong order:" + Order(spot, t0, 60, false));
        double man = spot.man;
        Need(man - t0 > 6 && man - t0 < 10, $"the green man comes {man - t0:0.0} s after the push");
        Need(!spot.Takes(t0 + 1) && !spot.Takes(man + 2) && spot.Takes(man + 9), "the button takes a push when it should not");
        // pushed again at once: the cars have their shortest green between
        tar.Push(spot, man + 9);
        Need(Order(spot, man + 9, 60, false) == " Rw RAw Gw Aw Rw Rm R RA G", "pushed again, the lights change in the wrong order:" + Order(spot, man + 9, 60, false));
        spot.man = spot.before = spot.asked = -1e9;
        tar.Push(spot, t0); man = spot.man;

        var posts = tar.GetComponentsInChildren<LODGroup>().Where(g => g.name == "Traffic light").ToArray();
        Need(posts.Length == 2, $"{posts.Length} posts with lights at the crossing");
        foreach (var p in posts)
        {
            Vector3 a = p.transform.position;
            float kerb = Roads.Off(a.x, a.z);
            var box = p.GetLODs()[0].renderers[0].bounds;
            Debug.Log($"AXE lights: a post {kerb:0.00} m behind the kerb, {a.z - c:0.00} from the middle of the crossing, {box.max.y - a.y:0.00} m high, {string.Join("/", p.GetLODs().Select(l => l.renderers[0].GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3))} triangles");
            Need(kerb > .5f && kerb < .75f && box.max.y - a.y > 3.3f && box.max.y - a.y < 4, "a traffic light stands wrong");
            Need(!Physics.OverlapCapsule(a + Vector3.up * .5f, a + Vector3.up * 3.6f, .28f).Any(h => h.transform != p.transform && h.name != "Ground"), "a traffic light stands in something");
        }
        // as a driver sees them from either side, each of the four pictures, then close
        foreach (var (name, t) in new[] { ("green", 1f), ("amber", 5f), ("red", 10f), ("both", 23f) })
        {
            tar.Light(t0 + t);
            Shot("56-lights-" + name, Beside(c - 15, -2.2f, 1.5f), Beside(c, -.6f, 1.7f), 46, 1400, 800);
        }
        tar.Light(t0 + 1);
        Shot("56-lights-south", Beside(c + 17, 2.2f, 1.5f), Beside(c, .6f, 1.5f), 46, 1400, 800);
        Shot("56-lights-above", Beside(c - 20, 0, 13), Beside(c, 0, 0), 62, 1400, 1000);
        var west = posts.OrderBy(p => p.transform.position.x).First().transform;
        var east = posts.OrderBy(p => p.transform.position.x).Last().transform;
        Vector3 head = Vector3.up * 2.95f;
        tar.Light(t0 + 10);
        Shot("56-lights-head", west.position + head + west.forward * 1.9f - west.right * .8f + Vector3.down * .5f, west.position + head, 50, 900, 1100);
        Shot("56-lights-man", west.position + new Vector3(-.4f, 1.6f, 1.7f), east.position + Vector3.up * 2, 42, 1400, 900);
        tar.Light(t0 + 1);
        Shot("56-lights-box", west.position - west.forward * 1.0f + west.right * .35f + Vector3.up * 1.42f, west.position + Vector3.up * 1.22f, 40, 800, 1000);
        Shot("56-lights-whole", west.position + west.forward * 4.6f - west.right * 3.4f + Vector3.up * 1.6f, west.position + Vector3.up * 1.75f, 50, 900, 1200);

        Pushed_(tar, spot);
        Snapped(tar);

        // the names
        var plates = tar.GetComponentsInChildren<BoxCollider>().Where(b => b.name == "Street name").ToArray();
        Need(plates.Length >= 8 && plates.Length % 8 == 0, $"{plates.Length} street name plates");
        Vector2 ring = Roads.Cross(0, 0);
        foreach (var p in plates)
        {
            Vector3 a = p.transform.position, r = p.transform.right * (p.size.x / 2);
            Need(Mathf.Min(Roads.Off(a.x - r.x, a.z - r.z), Roads.Off(a.x + r.x, a.z + r.z)) > .7f, $"a street name plate reaches over the road at {a}");
            // it stands along the road it names, its face to it
            Vector3 to = a + p.transform.forward * 2;
            Need(Mathf.Abs(Roads.Off(a.x - r.x, a.z - r.z) - Roads.Off(a.x + r.x, a.z + r.z)) < .35f && Roads.Off(to.x, to.z) < Roads.Off(a.x, a.z) - 1.2f, $"a street name plate does not stand along its road at {a}");
        }
        foreach (var (name, p) in new[] { ("arkash", plates.Where(q => q.GetComponent<MeshFilter>().sharedMesh.name == Tarmac.Name(false, 0)).OrderBy(q => (q.transform.position - mid).sqrMagnitude).First()),
            ("eli", plates.Where(q => q.GetComponent<MeshFilter>().sharedMesh.name == Tarmac.Name(true, 0)).OrderBy(q => (q.transform.position - mid).sqrMagnitude).First()) })
        {
            Transform t = p.transform;
            Shot("57-name-" + name, t.position + t.forward * 2.1f + t.right * .5f + Vector3.up * 1.25f, t.position + Vector3.up * .72f, 44, 1300, 800);
            Shot("57-name-" + name + "-far", t.position + t.forward * 9 + Vector3.up * 1.7f, t.position + Vector3.up * .9f, 50, 1400, 800);
        }
        tar.Light(Tarmac.Clock);
        World.Main.Fill(him.transform.position, him.moves);
        tar.Lay(him.transform.position, true);
        Physics.SyncTransforms();
    }

    // the crossroads with lights: those of one road never go while the other's may, and every post stands where it belongs
    static void Junctions()
    {
        var tar = World.Main.tarmac;
        // nobody asks: they take turns. Somebody asks: all who walk have theirs when the next green is over, and after it all is as it was
        var s_ = new Tarmac.Spot { a = 1 }; var calm = new Tarmac.Spot { a = 1 };
        double t0 = 4000 * Tarmac.Half;
        string Both_(Tarmac.Spot s, double from, float long_)
        {
            string all = "";
            for (float t = 0; t < long_; t += .25f)
            {
                var n = s.Now(from + t, false); var e = s.Now(from + t, true);
                bool Goes(Tarmac.Burns b) => b.green || b.amber;
                Need(!Goes(n) || !Goes(e), $"both roads may go at {t}");
                Need(n.man == e.man && !(n.man && (Goes(n) || Goes(e))), $"the men and the cars may go at {t}");
                string now = (n.red ? "R" : "") + (n.amber ? "A" : "") + (n.green ? "G" : "") + "/" + (e.red ? "R" : "") + (e.amber ? "A" : "") + (e.green ? "G" : "") + (e.man ? "m" : "") + (e.wait ? "w" : "");
                if (!all.EndsWith(" " + now)) all += " " + now;
            }
            return all;
        }
        const string Turn_ = " RA/R G/R A/R R/R R/RA R/G R/A R/R";
        Need(Both_(s_, t0, 50) == Turn_, "the lights of the crossroads change in the wrong order:" + Both_(s_, t0, 50));
        foreach (float at in new[] { 3f, 24.5f, 31f })
        {
            s_.man = s_.before = s_.asked = -1e9;
            s_.Set(t0 + at, s_.Ask(t0 + at));
            double wait = s_.man - t0 - at;
            Need(wait >= 1 && wait <= 26 && s_.man % Tarmac.Half < .001, $"the green man comes {wait:0.0} s after the push");
            string told = Both_(s_, s_.man - .5, 52);
            Need(told.StartsWith(" R/Rw R/Rm R/R ") && told.Split(' ').Count(w => w.Contains("G")) == 2, "asked, the crossroads goes wrong:" + told);
            for (float t = 0; t < 60; t += .5f) { var x = s_.Now(s_.man + 50 + t, false); var y = calm.Now(s_.man + 50 + t, false); Need(x.green == y.green && x.red == y.red, "after the men the turns are not where they were"); }
        }
        foreach (var (a, b) in new[] { (1, 0), (0, 1) })
        {
            Vector2 c = Roads.Cross(a, b);
            Vector3 mid = new Vector3(c.x, Land.H(c.x, c.y), c.y);
            World.Main.Fill(mid, him.moves);
            tar.Lay(mid, true);
            Physics.SyncTransforms();
            var posts = tar.GetComponentsInChildren<LODGroup>().Where(g => g.name == "Traffic light" && (g.transform.position - mid).magnitude < 40).Select(g => g.transform).ToArray();
            Need(posts.Length == 8, $"{posts.Length} posts with lights at the crossroads {a} {b}");
            foreach (var p in posts)
            {
                Vector3 at = p.position;
                float kerb = Roads.Off(at.x, at.z);
                Need(kerb > .5f && kerb < .8f, $"a traffic light stands {kerb:0.00} m from the kerb at {at - mid}");
                var hit = Physics.OverlapCapsule(at + Vector3.up * .5f, at + Vector3.up * 3.6f, .28f).FirstOrDefault(h => h.transform != p && h.name != "Ground");
                Need(!hit, $"a traffic light stands in {(hit ? hit.name : "")} at {at - mid}");
            }
            if (a == 1) foreach (var (name, t) in new[] { ("ns", 10f), ("ew", 35f), ("walk", 52f) })
            {
                if (name == "walk") { var of = tar.SpotOf(false, a, b); of.Set(t0 + 40, of.Ask(t0 + 40)); }
                tar.Light(t0 + t);
                float s = c.y - 27, m = Roads.X(a, s);
                Vector3 eye = new Vector3(m - 2.2f, Land.H(m, s) + 1.6f, s);
                Shot("58-cross-" + name, eye, mid + new Vector3(-.5f, 1.3f, 0), 58, 1600, 860);
                if (name == "ns") continue;
                float q = c.x - 27, r = Roads.Z(b, q);
                Shot("58-cross-side-" + name, new Vector3(q, Land.H(q, r) + 1.6f, r + 2.2f), mid + new Vector3(0, 1.3f, .5f), 58, 1600, 860);
            }
            tar.Light(t0 + 10);
            Shot($"58-cross-above-{a}{b}", mid + new Vector3(-9, 32, -30), mid, 62, 1700, 1100);
            if (a != 1) continue;
            var near = posts.OrderBy(p => p.position.x + p.position.z).First();
            Shot("58-cross-corner", near.position + near.right * -2.5f + near.forward * 6 + Vector3.up * 1.7f, mid + Vector3.up * .6f, 62, 1600, 900);
            Shot("58-cross-kerb", near.position + near.forward * 4.5f + near.right * .9f + Vector3.up * 1.9f, near.position - near.forward * 1.9f + Vector3.up * .1f, 52, 1300, 900);
        }
        tar.Light(Tarmac.Clock);
        World.Main.Fill(him.transform.position, him.moves);
        tar.Lay(him.transform.position, true);
        Physics.SyncTransforms();
    }

    // he walks up to the box by himself and his finger is on the button; then the lights change for him, and the others are told
    static void Pushed_(Tarmac tar, Tarmac.Spot spot)
    {
        var on = Online.Main; Online.Main = null; Tarmac.Main = tar;
        spot.man = spot.before = spot.asked = -1e9;
        Player.Main = who;
        var b = tar.Before_(Beside(Roads.Crossing, -(Roads.Wide(99) + .8f), 0), 2.5f);
        Need(b != null, "nobody finds the button");
        Vector3 right = Vector3.Cross(Vector3.up, -b.looks);
        float worst = 0;
        int k = 0; bool taken = false;
        foreach (float side in new[] { -.5f, .1f, .6f })
        {
            spot.man = spot.before = spot.asked = -1e9;
            Vector3 from = b.at + b.looks * .95f + right * side;
            Stand(from.x, from.z, side * 200);
            Weapon(false);
            // (he is put down a little over the ground: in the air nobody pushes a button)
            Play(40);
            Need(!him.flight.Airborne, "he does not stand before the button");
            string says = who.PushHint(out var over);
            Need(says == "Push the button" && Vector3.Distance(over, b.at) < .5f, $"no word of the button: {says}");
            Need(who.PushButton(), "he does not go to the button");
            float off = 9; int took = 0;
            for (; took < 400 && who.Pushing; took++)
            {
                him.moves.Ask(Vector2.zero, him.moves.Yaw, 0, false, false, false, false, 0);
                who.Pushes(him.moves, Vector2.zero, Fixed);
                Vector3 was = him.moves.At;
                him.moves.Step(Fixed);
                who.Keep(him.moves, was);
                him.flight.Read(him.moves);
                him.transform.SetPositionAndRotation(him.moves.At, Quaternion.Euler(0, him.moves.Yaw, 0));
                Physics.SyncTransforms();
                him.Pose(Fixed);
                if (him.finger != null && him.FingerOff < off)
                {
                    off = him.FingerOff;
                    if (k == 0 && off < .02f && !taken) { taken = true; tar.Light(spot.asked > 0 ? spot.asked + .1 : 0); Shot("59-push", b.at + b.looks * 1.3f - right * 1.5f + Vector3.up * .35f, b.at + b.looks * .2f + Vector3.down * .15f, 46, 1300, 900); }
                }
            }
            Need(!who.Pushing && spot.asked > 0, $"he did not push it in {took} steps");
            worst = Mathf.Max(worst, off);
            Debug.Log($"AXE button: from {side:0.0} his fingertip comes within {off * 1000:0} mm of it after {took} steps");
            Need(who.PushHint(out _) == null, "it asks again while it waits");
            k++;
        }
        Debug.Log($"AXE lights: his fingertip comes within {worst * 1000:0} mm of the button");
        Need(worst < .025f, $"his fingertip is {worst * 1000:0} mm from the button");
        double t = spot.asked;
        tar.Light(t + .1);
        Shot("59-waits", b.at + b.looks * .8f - right * .2f + Vector3.up * .2f, b.at + Vector3.up * .08f, 40, 900, 1000);
        // a phone that hears of it shows the same
        var there = new GameObject("There").AddComponent<Tarmac>();
        there.Heard(true, 0, 0, (float)(spot.man - t), t + .05);
        var far = there.SpotOf(true, 0, 0);
        Need(System.Math.Abs(far.man - spot.man) < .1, $"on another phone the lights change {far.man - spot.man:0.00} s later");
        UnityEngine.Object.DestroyImmediate(there.gameObject);
        Tarmac.Main = tar;
        spot.man = spot.before = spot.asked = -1e9;
        Player.Main = null;
        Online.Main = on;
        him.finger = null;
    }

    // the speed camera by the shop: who keeps to the limit is left alone, who does not is flashed twice
    static void Snapped(Tarmac tar)
    {
        var g = tar.GetComponentsInChildren<Gatso>().OrderBy(x => (x.transform.position - him.transform.position).sqrMagnitude).FirstOrDefault();
        Need(g, "no speed camera by the shop");
        if (!g) return;
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        car_.Setup();
        Vector3 home = car_.At; float yaw = car_.Yaw;
        var body = car_.GetComponent<Rigidbody>();
        car_.Place(home, yaw);
        Vector3 right = Vector3.Cross(Vector3.up, g.way);
        foreach (var (mph, lane, back, want) in new[] { (30f, 3.2f, false, 0), (34f, 3.2f, false, 0), (45f, 3.2f, false, 2), (80f, 3.2f, false, 2), (60f, 3.2f, true, 0), (60f, g.wide + 2.5f, false, 0) })
        {
            int had = g.Flashes;
            float speed = mph / 2.23694f * Car.Big;
            Vector3 go = back ? -g.way : g.way, at = g.transform.position + right * lane - go * 20 + Vector3.up * .6f;
            bool shot = false;
            for (float t = 0; t < 40 / speed + 1.2f; t += Tick)
            {
                Vector3 p = at + go * (speed * t);
                car_.transform.SetPositionAndRotation(p, Quaternion.LookRotation(go));
                body.position = p; body.linearVelocity = go * speed;
                g.Look(car_);
                if (mph == 45 && !shot && g.Flashes > had) { shot = true; eye.transform.position = g.transform.position + g.way * 17 + right * 1.5f + Vector3.up * 1.7f; Shot("57-camera-flash", g.transform.position + g.way * 17 + right * 1.5f + Vector3.up * 1.7f, g.transform.position + right * 1.6f + Vector3.up * 1.6f, 50, 1400, 800); }
                g.Show(Tick);
            }
            Debug.Log($"AXE camera: {mph:0} mph {(back ? "the other way" : lane > g.wide ? "on the other side" : "past it")}: {g.Flashes - had} flashes");
            Need(g.Flashes - had == want, $"at {mph:0} mph the speed camera flashes {g.Flashes - had} times, not {want}");
        }
        body.linearVelocity = Vector3.zero;
        car_.Place(home, yaw);
        Physics.simulationMode = mode;
    }
}
