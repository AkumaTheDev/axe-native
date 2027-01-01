using System;
using System.Linq;
using UnityEngine;

// The roads: laid without holes, driven along and round a roundabout by the left, and what the tyres leave on them and beside them.
public static partial class Build
{
    // a place beside the road past the shop: metres to the right of its middle as one drives north, and metres over it
    static Vector3 Beside(float z, float right, float over)
    {
        float k = Roads.Slope(false, 0, z), n = 1 / Mathf.Sqrt(1 + k * k);
        Vector2 p = new Vector2(Roads.X(0, z), z) + new Vector2(1, -k) * (n * right);
        return new Vector3(p.x, Land.Bare(p.x, p.y) + Roads.Over + over, p.y);
    }
    static Vector3 WayAt(float z) { float k = Roads.Slope(false, 0, z); return new Vector3(k, 0, 1).normalized; }

    // puts the car on open soil beside the road, all four wheels on it, and tells where; zero when there is no such place. Each spot is filled before
    // it is judged: what was not put up yet could not be seen, and since the yard stands where this was always tried, the car came to stand on other things
    static Vector3 Soil(Vector3 home)
    {
        for (int pass = 0; pass < 2; pass++)
            for (float z = home.z - 40; z > home.z - 130; z -= 3)
                foreach (float side in new[] { 11f, -11f, 14f, -14f })
                {
                    Vector3 p = Beside(z, side, 0), way = WayAt(z);
                    if (Roads.Edge(p.x, p.z) < 3 || Land.Way(p.x, p.z) || !Tiger.Open(p)) continue;
                    World.Main.Fill(p, him.moves);
                    // (first only where the whole car has room, before it and behind it)
                    if (!Tiger.Open(p) || !Tiger.Open(p + way * 3) || pass == 0 && !(Tiger.Open(p - way * 3) && Tiger.Open(p + way * 5.5f))) continue;
                    car_.Place(p, Quaternion.LookRotation(way).eulerAngles.y); car_.motor.Start(true);
                    Roll(60);
                    if (car_.tyres.All(y => y.Grounded && !Tarmac.Is(y.hit.collider) && Named.Ground(y.hit.collider) && y.load > 500)) return p;
                    Debug.Log($"AXE road: no good soil at {p}: " + string.Join(", ", car_.tyres.Select(y => (y.Grounded ? y.hit.collider.name : "in the air") + $" {y.load:0}")));
                }
        return Vector3.zero;
    }

    static void Ways()
    {
        if (!Ready()) return;
        var mode = Physics.simulationMode;
        Begin();
        Vector2 ring = Roads.Cross(0, 0);
        Vector3 home = car_.At;
        float yaw = car_.Yaw;
        Stand(home.x - 4, home.z - 6, 0);
        car_.Place(home, yaw);
        Roll(90);

        // the tarmac is there, and it is the uppermost thing: no ground comes through it
        int holes = 0, through_ = 0, looked = 0;
        float worst = 0;
        for (float z = home.z - 40; z < home.z + 40; z += .7f)
            for (float x = -4.2f; x <= 4.2f; x += .6f)
            {
                Vector3 p = Beside(z, x, 0);
                if (Vector2.Distance(new Vector2(p.x, p.z), ring) < Roads.Ring) continue;
                looked++;
                float top = -1e9f, soil = -1e9f;
                foreach (var h in Physics.RaycastAll(p + Vector3.up * 3, Vector3.down, 6, ~0, QueryTriggerInteraction.Ignore))
                    if (h.collider.name == "Ground") { if (Tarmac.Is(h.collider)) top = Mathf.Max(top, h.point.y); else soil = Mathf.Max(soil, h.point.y); }
                if (top < -1e8f) holes++; else { worst = Mathf.Max(worst, Mathf.Abs(top - p.y)); if (soil > top - .005f && through_++ < 4) Debug.Log($"AXE road: soil {(soil - top) * 1000:0} mm over the road at {p}, {x:0.0} m from its middle, edge {Roads.Edge(p.x, p.z):0.00}"); }
            }
        Debug.Log($"AXE road: {looked} places looked at, {holes} holes, {through_} with soil through it, at most {worst * 1000:0} mm off its line");
        Need(holes == 0, $"the road has {holes} holes"); Need(through_ == 0, $"the ground comes through the road at {through_} places"); Need(worst < .04f, "the road does not lie where the land says");

        Shot("50-road", Beside(home.z - 22, -.4f, 1.7f), Beside(home.z + 12, -.4f, .6f), 58, 1600, 760);
        Shot("50-road-back", Beside(home.z + 14, 1.5f, 1.6f), Beside(home.z - 24, 0, .3f), 58, 1600, 760);
        Shot("50-road-grain", Beside(home.z - 14, -1.2f, .55f), Beside(home.z - 11.6f, -.2f, 0), 50, 1600, 900);
        Shot("50-road-kerb", Beside(home.z + 7, -2.4f, 1.0f), Beside(home.z + 11, -4.6f, 0), 50, 1600, 900);
        Shot("50-road-giveway", Beside(ring.y - Roads.Ring - 15, -2.2f, 1.7f), new Vector3(ring.x, Land.H(ring.x, ring.y) + .6f, ring.y), 60, 1600, 760);
        Shot("50-road-high", Beside(home.z - 30, 14, 26), Beside(home.z + 22, 0, 0), 56, 1600, 900);

        // the pavement by the shop: whole, over the soil, level with its kerb, and he walks over it from the road to the shop's door
        int gaps = 0, soiled = 0, stones = 0;
        float step = 0;
        for (float z = Roads.PaveFrom + .5f; z < Roads.PaveTo - .4f; z += .7f)
            for (float x = z < Land.Shop.y - Land.ShopHalf.y - .3f ? Roads.PaveWest + .5f : z < 20 ? 0 : Land.Shop.x + Land.ShopHalf.x + .3f; x < Roads.PaveEdge(z) - .03f; x += .45f)
            {
                stones++;
                // (at the kerb he stands on the stone, level with its back; the land's own height only eases up under it)
                float top = -1e9f, soil = -1e9f, h0 = Land.Bare(Mathf.Min(x, Roads.PaveEdge(z) - .36f), z);
                foreach (var h in Physics.RaycastAll(new Vector3(x, h0 + 2, z), Vector3.down, 4, ~0, QueryTriggerInteraction.Ignore))
                    if (h.collider.name == "Ground") { if (Tarmac.Is(h.collider)) top = Mathf.Max(top, h.point.y); else soil = Mathf.Max(soil, h.point.y); }
                if (top < -1e8f) { if (gaps++ < 4) Debug.Log($"AXE pavement: a hole at ({x:0.0}, {z:0.0})"); }
                else { step = Mathf.Max(step, Mathf.Abs(top - h0)); if (soil > top - .005f && soiled++ < 4) Debug.Log($"AXE pavement: soil {(soil - top) * 1000:0} mm over it at ({x:0.0}, {z:0.0})"); }
            }
        Debug.Log($"AXE pavement: {stones} places, {gaps} holes, {soiled} with soil on it, at most {step * 1000:0} mm off the ground he stands on");
        Need(stones > 500 && gaps == 0 && soiled == 0, $"the pavement has {gaps} holes and soil on it at {soiled} places");
        Need(step < .07f, $"the pavement lies {step * 1000:0} mm off the ground");
        // the one across the road, as far as the store's step
        {
            int n_ = 0, bare = 0, mud = 0; float lies = 0;
            for (float z = Roads.FarFrom + .4f; z < Roads.FarTo - .3f; z += .5f)
                for (float x = Roads.FarEdge(z) + .03f; x < Mathf.Min(Land.Store.at.x - 7.5f, Roads.FarBack(z) - .05f); x += .3f)
                {
                    n_++;
                    float top = -1e9f, soil = -1e9f, h0 = Land.Bare(Mathf.Max(x, Roads.FarEdge(z) + .36f), z);
                    foreach (var h in Physics.RaycastAll(new Vector3(x, h0 + 2, z), Vector3.down, 4, ~0, QueryTriggerInteraction.Ignore))
                        if (h.collider.name == "Ground") { if (Tarmac.Is(h.collider)) top = Mathf.Max(top, h.point.y); else soil = Mathf.Max(soil, h.point.y); }
                    if (top < -1e8f) { if (bare++ < 4) Debug.Log($"AXE pavement across: a hole at ({x:0.0}, {z:0.0})"); }
                    else { lies = Mathf.Max(lies, Mathf.Abs(top - h0)); if (soil > top - .005f && mud++ < 4) Debug.Log($"AXE pavement across: soil {(soil - top) * 1000:0} mm over it at ({x:0.0}, {z:0.0})"); }
                }
            float step_ = Land.Store.height + .1f - Land.Bare(Land.Store.at.x - 7.5f, Roads.Crossing) - .004f;
            Debug.Log($"AXE pavement across: {n_} places, {bare} holes, {mud} with soil on it, at most {lies * 1000:0} mm off the ground, {Land.Store.at.x - 7.45f - Roads.FarEdge(Roads.Crossing):0.0} m wide before the store, a step of {step_ * 1000:0} mm up to it");
            Need(n_ > 500 && bare == 0 && mud == 0 && lies < .07f, $"the pavement before the store has {bare} holes, soil on it at {mud} places, lies {lies * 1000:0} mm off the ground");
            Need(step_ > 0 && step_ < .035f, $"the store's step is {step_ * 1000:0} mm over the pavement");
            float e_ = Roads.FarEdge(Roads.Crossing), y_ = Land.ShopHeight;
            Shot("53-far", new Vector3(e_ - 5, y_ + 1.9f, Roads.Crossing - 6), new Vector3(e_ + 3, y_ + .6f, Roads.Crossing + 2), 62, 1600, 900);
            Shot("53-far-along", new Vector3(e_ + 2, y_ + 1.7f, 36), new Vector3(e_ + 2.2f, y_ + .4f, 16), 60, 1600, 900);
            Shot("53-far-cross", new Vector3(e_ - 2.4f, y_ + 1.3f, Roads.Crossing - 2.2f), new Vector3(e_ + .8f, y_, Roads.Crossing + .3f), 56, 1400, 800);
            Shot("53-far-high", new Vector3(e_ - 9, y_ + 13, 2), new Vector3(e_ + 3, y_, 20), 60, 1600, 900);
            Shot("53-number", new Vector3(2, y_ + 3.2f, 4), new Vector3(-5, y_ + 4.4f, 15), 60, 1600, 900);
            Shot("53-number-road", new Vector3(18, y_ + 2.2f, 28), new Vector3(6, y_ + 4.6f, 29), 60, 1600, 900);
        }
        float over = Roads.PaveEdge(Roads.Crossing), shopY = Land.ShopHeight;
        Shot("53-pave", new Vector3(over - 3.4f, shopY + 1.7f, 9), new Vector3(over - 4.4f, shopY + .5f, 24), 62, 1600, 900);
        Shot("53-pave-door", new Vector3(over + 3, shopY + 1.8f, Roads.Crossing - 3.5f), new Vector3(1, shopY + .5f, 20), 60, 1600, 900);
        Shot("53-pave-high", new Vector3(over + 9, shopY + 13, 2), new Vector3(3, shopY, 20), 56, 1600, 900);
        Shot("53-pave-near", new Vector3(8.2f, shopY + .75f, 13), new Vector3(9.4f, shopY, 15.2f), 50, 1600, 900);
        Shot("53-pave-cross", new Vector3(over + 1.9f, shopY + 1.0f, Roads.Crossing - 2.4f), new Vector3(over - .5f, shopY, Roads.Crossing + .2f), 52, 1600, 900);
        Shot("53-pave-grate", new Vector3(over + 1.8f, shopY + .9f, -1.4f), new Vector3(over + .1f, shopY, .3f), 46, 1600, 900);
        Stand(over + 1.2f, Roads.Crossing + .2f, -90);
        Go(800, .7f, false, i => him.transform.position.x < 1);
        Debug.Log($"AXE pavement: from the road he came to {him.transform.position}");
        Need(him.transform.position.x < 1.2f, "he does not get over the pavement to the shop");
        Stand(home.x - 4, home.z - 6, 0);

        // no sign stands where one drives
        int inWay = 0, stand = 0;
        foreach (var c in Tarmac.Main ? Tarmac.Main.GetComponentsInChildren<BoxCollider>() : World.Main.tarmac.GetComponentsInChildren<BoxCollider>()) { if (c.name == "solid" || c.name == "Bay" || System.Enum.TryParse<Tarmac.Kit>(c.name, out _)) continue; stand++; if (Roads.Off(c.transform.position.x, c.transform.position.z) < .45f) inWay++; }
        Debug.Log($"AXE road: {stand} signs stand about, {inWay} of them in the way");
        Need(inWay == 0 && stand > 8, $"{inWay} of {stand} signs stand on the road");

        Rings();
        Streets();
        Lit_();
        Junctions();
        // along the left lane and clockwise round the roundabout, off again on the other side
        car_.Driven = true; car_.motor.Start(true);
        float jolt = 0, off = -99, far = 0, fast = 0;
        bool round = false;
        Vector3 before = car_.body.linearVelocity, last = car_.At;
        int steps = 0;
        float steer = 0, go = 0;
        for (; steps < 60 * 26 && !(round && car_.At.z > ring.y + 42); steps++)
        {
            Vector2 at = new Vector2(car_.At.x, car_.At.z), d = at - ring;
            Vector3 to;
            // off it where the road north leaves it: that bends away to the right
            Vector3 exit = Beside(ring.y + Roads.Ring + 4, -2.1f, 0);
            float turn = Mathf.Atan2(d.x, d.y), leave = Mathf.Atan2(exit.x - ring.x, exit.z - ring.y);
            if (round && (d.magnitude > Roads.Ring + 1 || turn > leave - .75f && turn < leave + 1.2f)) to = Beside(Mathf.Max(exit.z, car_.At.z + 9), -2.1f, 0);
            else if (d.magnitude < Roads.Ring + 9)
            {
                // clockwise seen from above
                float a = turn + 7.5f / 12.6f;
                to = new Vector3(ring.x + Mathf.Sin(a) * 12.6f, 0, ring.y + Mathf.Cos(a) * 12.6f);
                if (d.x < -6) round = true;
            }
            else to = Beside(car_.At.z + 9, -2.1f, 0);
            Vector3 l = car_.transform.InverseTransformPoint(new Vector3(to.x, car_.At.y, to.z));
            steer = Mathf.Clamp(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg / 22, -1, 1);
            float want = d.magnitude < Roads.Ring + 22 ? 7 : 13;
            go = Mathf.Clamp((want - car_.Speed) * .35f, -.6f, .7f);
            Roll(1, go, steer);
            off = Mathf.Max(off, Roads.Off(car_.At.x, car_.At.z));
            float hit = (car_.body.linearVelocity - before).magnitude / Fixed;
            if (hit > 40 && jolt < 40)
                Debug.Log($"AXE road: hit at {car_.At}, going {before}, by {string.Join(", ", System.Linq.Enumerable.Select(Physics.OverlapBox(car_.At + car_.transform.up * .5f, new Vector3(1.7f, .9f, 3.6f), car_.transform.rotation, ~(1 << Car.Layer), QueryTriggerInteraction.Ignore), c => c.name + " in " + (c.transform.parent ? c.transform.parent.name : "-") + " " + c.bounds.center))}");
            jolt = Mathf.Max(jolt, hit); before = car_.body.linearVelocity;
            far += (car_.At - last).magnitude; last = car_.At;
            fast = Mathf.Max(fast, car_.Speed);
            if (steps == 60 * 4) CarShot("51-drive", 3.6f, 1.5f, 6, 0, .3f, 0, 46);
            if (round && d.y > -2 && d.y < -1.6f) CarShot("51-round", 5.2f, 2.2f, 6, 0, .3f, 0, 56);
        }
        Debug.Log($"AXE road: {far:0} m along the lane and round the roundabout in {steps * Fixed:0} s, {fast * 3.6f:0} km/h at most, hardest jolt {jolt / 9.81f:0.0} g, middle of the car {off:0.0} m outside the tarmac");
        Need(round && car_.At.z > ring.y + 40, $"the car did not get round the roundabout: at {car_.At}, the ring at {ring}");
        Need(off < -.5f, "the car leaves the road"); Need(jolt / 9.81f < 2.5f, $"the road is not smooth: {jolt / 9.81f:0.0} g");

        // sliding on tarmac leaves rubber
        var t = car_.tracks;
        car_.Place(Beside(home.z - 34, -1.5f, .1f), Quaternion.LookRotation(WayAt(home.z - 34)).eulerAngles.y); car_.motor.Start(true);
        Roll(60);
        car_.body.linearVelocity = car_.transform.forward * 15;
        int had = t.Made;
        Roll(110, 0, .55f, true);
        Debug.Log($"AXE road: a slide leaves {t.Made - had} marks");
        Need(t.Made - had > 12, "a sliding car leaves no rubber");
        CarShot("52-skid", 1.6f, 2.6f, -7.5f, 0, -.2f, 0, 60, 1600, 900);

        // and in the forest wheels that spin throw soil
        Vector3 soilAt = Soil(home);
        Need(soilAt != Vector3.zero, "no soil to spin on");
        if (soilAt != Vector3.zero)
        {
            had = t.Thrown;
            Roll(38, 1, .7f);
            Debug.Log($"AXE road: spinning wheels throw {t.Thrown - had} clods at {soilAt}, the car at {car_.At}, {car_.Speed:0.0} m/s, its ground {Land.H(car_.At.x, car_.At.z):0.00}; wheels: " + string.Join(", ", car_.tyres.Select(y => $"{(y.Grounded ? y.hit.collider.name + (Tarmac.Is(y.hit.collider) ? " tarmac" : Named.Ground(y.hit.collider) ? " soil" : " neither") : "in the air")} load {y.load:0} spin {y.spin:0.0} slides {y.Slides:0.00}")));
            Need(t.Thrown - had > 10, "spinning wheels throw no soil");
            CarShot("52-dirt", -3.3f, .5f, -4.2f, 0, 0, -1.4f, 50, 1600, 900);
            Roll(50, .5f);
            CarShot("52-ruts", -1.2f, 2.3f, -7.5f, 0, -.4f, -1, 56, 1600, 900);
        }
        // out in the country, where it has no kerbs
        car_.Place(Beside(-78, -2.1f, .1f), Quaternion.LookRotation(WayAt(-78)).eulerAngles.y);
        Roll(40);
        Stand(Beside(-88, 6.5f, 0), 0);
        World.Main.Fill(car_.At, him.moves);
        Shot("50-country", Beside(-92, -1.6f, 1.6f), Beside(-66, 0, .4f), 58, 1600, 760);
        Shot("50-country-edge", Beside(-84, 2.0f, 1.1f), Beside(-80, 4.6f, 0), 52, 1600, 900);
        car_.motor.Start(false); car_.Driven = false;
        World.Main.Fill(home, him.moves);
        car_.Place(home, yaw);
        Roll(60);
        // out of the car and on to the tiger
        cat = who.tiger;
        cat.Setup();
        var (lane, along) = Lane(33, 1.6f);
        for (int i = 0; i < 2; i++) { Set(lane, along, new Vector3(-1.5f, 0, .3f), 60); Debug.Log($"AXE after the road, {i}: {(who.Mountable ? "he can get on" : "he cannot get on")}: {Bars()}"); Play(60); }
        Physics.simulationMode = mode;
        Player.Main = null;
    }

    // the roundabouts: tarmac without a hole from kerb to kerb, and behind it kerb and footway all the way round but for the roads
    static void Rings()
    {
        var tar = World.Main.tarmac;
        foreach (var (a, b) in new[] { (0, 0), (1, 0), (0, 1), (-1, -1) })
        {
            Vector2 c = Roads.Cross(a, b);
            Vector3 mid = new Vector3(c.x, Land.H(c.x, c.y), c.y);
            World.Main.Fill(mid, him.moves);
            tar.Lay(mid, true);
            Physics.SyncTransforms();
            int seen = 0, holes = 0, bare = 0, soil = 0, off = 0;
            const float Far = Roads.Ring + 13;
            for (float x = -Far; x <= Far; x += .31f)
                for (float z = -Far; z <= Far; z += .31f)
                {
                    float r = Mathf.Sqrt(x * x + z * z) + Roads.Ring - Roads.Size(c), px = c.x + x, pz = c.y + z;
                    if (r > Far || r < Roads.Isle + .15f) continue;
                    float o = Roads.Off(px, pz);
                    if (o > 1.1f || Mathf.Abs(o) < .08f) continue;
                    seen++;
                    float y = Land.Bare(px, pz), top = -1e9f, earth = -1e9f;
                    foreach (var h in Physics.RaycastAll(new Vector3(px, y + 2, pz), Vector3.down, 4, ~0, QueryTriggerInteraction.Ignore))
                        if (h.collider.name == "Ground") { if (Tarmac.Is(h.collider)) top = Mathf.Max(top, h.point.y); else earth = Mathf.Max(earth, h.point.y); }
                    if (top < -1e8f) { if (o < 0) holes++; else bare++; if (holes + bare < 5) Debug.Log($"AXE ring {a} {b}: nothing at ({x:0.0}, {z:0.0}) from its middle, {o:0.00} outside"); continue; }
                    // (the last hand's breadth of the footway may go under the soil; its back edge lies up to 7 cm over it in the sharpest corner)
                    if (o > .95f) continue;
                    if (earth > top + .002f && soil++ < 3) Debug.Log($"AXE ring {a} {b}: soil {(earth - top) * 1000:0} mm over it at ({x:0.0}, {z:0.0}), {o:0.00} outside");
                    if ((o < 0 || o > .35f) && Mathf.Abs(top - y) > .08f && off++ < 3) Debug.Log($"AXE ring {a} {b}: {(top - y) * 1000:0} mm off its height at ({x:0.0}, {z:0.0}), {o:0.00} outside");
                }
            Debug.Log($"AXE ring {a} {b}: {seen} places, {holes} holes in the tarmac, {bare} in the kerb and footway, soil over {soil}, {off} off their height");
            Need(holes == 0 && bare == 0, $"the roundabout {a} {b} has {holes} holes and {bare} gaps in its kerb");
            Need(soil == 0 && off == 0, $"at the roundabout {a} {b} soil lies over {soil} places and {off} are off their height");
            if (!Roads.Lit(a, b)) Shot($"55-ring-{a}{b}-high", mid + new Vector3(-6, 40, -34), mid + new Vector3(0, 0, -1), 62, 1600, 1000);
            if (a != 0 || b != 0) continue;
            // where he stood when he saw the gap, and the other three corners
            foreach (var (name, x, z, tx, tz) in new[] { ("sw", -27f, -1f, -9f, -15f), ("nw", -17f, 1f, -9f, 16f), ("ne", 17f, 0f, 12f, 17f), ("se", 5f, -29f, 14f, -13f), ("pave", -4f, -21f, -13f, -17f) })
            {
                Vector3 At(float u, float v) => new Vector3(c.x + u, Land.H(c.x + u, c.y + v), c.y + v);
                Shot($"55-ring-{name}", At(x, z) + Vector3.up * 3.2f, At(tx, tz) + Vector3.up * .2f, 60, 1600, 760);
            }
        }
        World.Main.Fill(car_.At, him.moves);
        tar.Lay(him.transform.position, true);
        Physics.SyncTransforms();
    }

    // what stands by a London road: lamps, bollards, the camera, where they belong
    static void Streets()
    {
        // (the shops hang on the same root: only what the road itself put up)
        var all = World.Main.tarmac.GetComponentsInChildren<BoxCollider>().Where(c => c.name is "Street light" or "Bollard" or "Speed camera" or "Sign").ToArray();
        Vector3[] At(string n) => all.Where(c => c.name == n).Select(c => c.transform.position).ToArray();
        Vector3[] lamps = At("Street light"), posts = At("Bollard"), eyes = At("Speed camera"), signs = At("Sign");
        float Kerb(Vector3 p) => Roads.Off(p.x, p.z);
        Debug.Log($"AXE street: {lamps.Length} street lights, {posts.Length} bollards {posts.Min(Kerb):0.00} to {posts.Max(Kerb):0.00} m behind the kerb, {eyes.Length} speed cameras, {signs.Length} signs");
        Need(lamps.Length >= 5 && lamps.All(p => Kerb(p) > .45f && Kerb(p) < 1), $"{lamps.Length} street lights, not all beside the road");
        Need(posts.Length >= 6 && posts.All(p => Kerb(p) > .5f && Kerb(p) < .65f), $"{posts.Length} bollards, not all half a metre behind the kerb");
        Need(posts.All(p => Mathf.Abs(p.z - Roads.Crossing) >= 1.5f), "a bollard stands in the crossing");
        foreach (var a in all) foreach (var b in all)
            if (a != b && a.GetInstanceID() < b.GetInstanceID()) Need((a.transform.position - b.transform.position).magnitude > .6f, $"{a.name} and {b.name} stand in each other at {a.transform.position}");
        // no tree through a lantern
        Physics.SyncTransforms();
        int through = lamps.Count(p => Physics.OverlapCapsule(p + Vector3.up * 1.5f, p + Vector3.up * 7.8f, .25f).Any(c => c.name != "Street light" && c.name != "Ground"));
        Need(through == 0, $"{through} street lights stand in something");
        float y = Land.ShopHeight, over = Roads.PaveEdge(Roads.Crossing);
        Shot("54-street", new Vector3(over + 5.5f, y + 1.7f, 2), new Vector3(over - 1, y + 2.2f, 26), 64, 1600, 900);
        Shot("54-street-path", new Vector3(over - 1.9f, y + 1.65f, 9.5f), new Vector3(over - .9f, y + 1.3f, 24), 58, 1600, 900);
        Shot("54-street-bollard", new Vector3(over - 2.2f, y + 1.1f, 20), new Vector3(Roads.PaveEdge(21) - .5f, y + .5f, 21.4f), 44, 1200, 900);
        var lamp_ = lamps.OrderBy(p => Mathf.Abs(p.z - 26) + Mathf.Abs(p.x - over)).First();
        Shot("54-street-light", lamp_ + new Vector3(5.5f, 1.6f, -6), lamp_ + Vector3.up * 4.6f, 66, 900, 1200);
        // the camera and what tells of it are farther than what lies about him
        float t = Roads.Cross(0, 0).y - Roads.Ring - Tarmac.Watch;
        World.Main.tarmac.Lay(Beside(t, 0, 0), true);
        Shot("54-street-camera", Beside(t - 9, -1.2f, 1.7f), Beside(t + 2, -4.6f, 2.1f), 52, 1600, 900);
        Shot("54-street-camera-face", Beside(t + 7, -2.6f, 1.8f), Beside(t, -5.5f, 2.6f), 40, 1200, 900);
        Shot("54-street-told", Beside(t - Tarmac.Told - 8, -2, 1.6f), Beside(t - Tarmac.Told, -5.3f, 2.2f), 46, 1200, 900);
        Need(World.Main.tarmac.GetComponentsInChildren<BoxCollider>().Any(c => c.name == "Speed camera" && Mathf.Abs(c.transform.position.z - t) < 2), "no speed camera stands south of the shop");
        Shot("54-street-zone", Beside(-52, -2, 1.6f), Beside(-44, -5.3f, 2.2f), 46, 1200, 900);
        World.Main.tarmac.Lay(him.transform.position, true);
    }
}
