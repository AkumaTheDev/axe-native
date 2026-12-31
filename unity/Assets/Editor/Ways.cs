using System;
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
        foreach (var c in Tarmac.Main ? Tarmac.Main.GetComponentsInChildren<BoxCollider>() : World.Main.tarmac.GetComponentsInChildren<BoxCollider>()) { stand++; if (Roads.Off(c.transform.position.x, c.transform.position.z) < .45f) inWay++; }
        Debug.Log($"AXE road: {stand} signs stand about, {inWay} of them in the way");
        Need(inWay == 0 && stand > 8, $"{inWay} of {stand} signs stand on the road");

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
        Vector3 soilAt = Vector3.zero;
        for (float z = home.z - 40; z > home.z - 95 && soilAt == Vector3.zero; z -= 3)
            foreach (float side in new[] { 11f, -11f, 14f, -14f }) { Vector3 p = Beside(z, side, 0); if (Roads.Edge(p.x, p.z) > 3 && Tiger.Open(p) && Tiger.Open(p + WayAt(z) * 3)) { soilAt = p; break; } }
        Need(soilAt != Vector3.zero, "no soil to spin on");
        if (soilAt != Vector3.zero)
        {
            World.Main.Fill(soilAt, him.moves);
            car_.Place(soilAt, Quaternion.LookRotation(WayAt(soilAt.z)).eulerAngles.y); car_.motor.Start(true);
            Roll(60);
            had = t.Thrown;
            Roll(38, 1, .7f);
            Debug.Log($"AXE road: spinning wheels throw {t.Thrown - had} clods");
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
}
