using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// The three people the user made, standing behind the desk at Zabubus, and the pile of boxes they hand over.
public static partial class Build
{
    static Person Someone(int k, Transform parent)
    {
        var o = new GameObject("Person" + k);
        o.transform.SetParent(parent, false);
        var m = Make("person_" + k, o.transform, o.transform.position);
        Vector3 toes = Find(m.transform, "toes.L").position - Find(m.transform, "foot.L").position;
        toes.y = 0;
        m.transform.rotation = Quaternion.FromToRotation(toes.normalized, Mathf.Abs(toes.z) > Mathf.Abs(toes.x) ? Vector3.forward * Mathf.Sign(toes.z) : Vector3.right * Mathf.Sign(toes.x)) * m.transform.rotation;
        if (toes.z < 0) m.transform.rotation = Quaternion.Euler(0, 180, 0) * m.transform.rotation;
        if (m.TryGetComponent(out Animator anim)) UnityEngine.Object.DestroyImmediate(anim);
        var p = o.AddComponent<Person>();
        o.AddComponent<Lids>().shut = Tex("person_" + k + "_shut");
        p.model = m.transform;
        p.skin = m.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!p.skin) throw new Exception("person " + k + " has no bones");
        p.skin.updateWhenOffscreen = true;
        p.skin.quality = SkinQuality.Bone4;
        var stands = new Mesh();
        p.skin.BakeMesh(stands, true);
        var b = new Bounds(p.skin.transform.TransformPoint(stands.vertices[0]), Vector3.zero);
        foreach (var v in stands.vertices) b.Encapsulate(p.skin.transform.TransformPoint(v));
        UnityEngine.Object.DestroyImmediate(stands);
        Debug.Log($"AXE person {k}: {b.size}, feet at {b.min.y:0.000}, {p.skin.sharedMesh.vertexCount} points, {p.skin.bones.Length} bones, facing {toes}");
        if (b.size.y < 1.3f || b.size.y > 1.7f || Mathf.Abs(b.min.y) > .03f) throw new Exception("person " + k + " is the wrong size");
        // what others bump into, and what a shot meets
        var s = new GameObject("Solid", typeof(Rigidbody), typeof(CapsuleCollider), typeof(SphereCollider));
        s.transform.SetParent(o.transform, false);
        s.GetComponent<Rigidbody>().isKinematic = true;
        var c = s.GetComponent<CapsuleCollider>();
        c.radius = .17f; c.height = 1.0f; c.center = Vector3.up * .5f;
        var h = s.GetComponent<SphereCollider>();
        h.radius = .23f; h.center = Vector3.up * 1.16f;
        p.solid = new Collider[] { c, h };
        p.blobs = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Shade";
            q.transform.SetParent(o.transform, false);
            q.transform.localScale = new Vector3(.15f, .24f, 1);
            q.GetComponent<Renderer>().sharedMaterial = Mat("blob");
            q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            p.blobs[i] = q.transform;
        }
        return p;
    }

    static void Hire(Transform root, Func<float, float, float, Vector3> at)
    {
        // the building's straight axes, as blender/shop.py has them: x along the desk, y towards the wall behind it
        Vector3 Place(float x, float y)
        {
            const float a = 10.12f * Mathf.Deg2Rad;
            return at(-(x * Mathf.Cos(a) + y * Mathf.Sin(a)), 0, -(y * Mathf.Cos(a) - x * Mathf.Sin(a)));
        }
        var desk = new GameObject("Desk").transform;
        desk.SetParent(root, false);
        desk.localPosition = Place(0, 0) + Vector3.up * .005f;
        desk.localRotation = Quaternion.LookRotation(Place(0, 1) - Place(0, 0));
        Vector3 along = desk.localRotation * Vector3.right, should = (Place(1, 0) - Place(0, 0)).normalized;
        if (Vector3.Angle(along, should) > 1) throw new Exception("the desk's axes are mirrored");
        var s = root.gameObject.AddComponent<Staff>();
        s.desk = desk;
        s.posts = new[] { 2.86f, 3.71f, 4.56f };
        var chairs = root.Cast<Transform>().Where(t => t.name == "Chair").ToArray();
        if (chairs.Length != 2) throw new Exception("the office chairs are missing");
        s.chairs = new[] { chairs[0], null, chairs[1] };
        s.laptops = new[] { root.Find("Loose/Laptop0"), null, root.Find("Loose/Laptop1") };
        s.people = new Person[3];
        for (int k = 0; k < 3; k++)
        {
            var p = s.people[k] = Someone(k + 1, root);
            p.transform.localPosition = desk.localPosition + desk.localRotation * new Vector3(s.posts[k], 0, s.chairs[k] ? Staff.Sit : Staff.Post);
            p.transform.localRotation = desk.localRotation * Quaternion.Euler(0, 180, 0);
        }
        // the pile they take from
        for (int k = 0; k < 3; k++)
        {
            var b = new GameObject("Stock" + (3 + k)).transform;
            b.SetParent(root, false);
            b.localPosition = desk.localPosition + desk.localRotation * new Vector3(Staff.PileX + (k == 1 ? .012f : 0), Delivery.Half + .017f + k * (Delivery.Edge + .002f), Staff.PileZ);
            b.localRotation = desk.localRotation * Quaternion.Euler(0, k == 0 ? 3 : k == 1 ? -5 : 2, 0);
        }
    }

    // the desk by itself
    static void Desk()
    {
        var shop = Find(Land.Place.Shop, Vector2.zero);
        Weapon(false);
        Stand(new Vector3(Land.Door.x + .2f, shop.height + .1f, Land.Door.y - 4), 0);
        Play(30);
        who.boxes.Tick(beat);
        Attend(40);
        Served(World.Main.Shop.transform);
    }

    // the staff as they stand when he is about
    static void Attend(int steps)
    {
        var staff = World.Main.Shop.GetComponent<Staff>();
        for (int i = 0; i < steps; i++) { staff.Tick(beat); staff.Show(beat); }
    }

    // ---- what is checked: he comes to the desk and gets his box
    static void Served(Transform shop)
    {
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        var staff = shop.GetComponent<Staff>();
        var desk = staff.desk;
        Vector3 W(float x, float y, float z) => desk.TransformPoint(new Vector3(x, y, z));
        float to = desk.eulerAngles.y;
        var d = who.boxes;
        UnityEngine.Random.InitState(5);
        void Run(int steps, Action<int> each = null)
        {
            for (int i = 0; i < steps; i++)
            {
                Play(1);
                d.Tick(beat);
                foreach (var p in staff.people) p.Lie();
                Physics.Simulate(beat);
                staff.Tick(beat); staff.Show(beat);
                each?.Invoke(i);
            }
        }
        // a look at the three of them from the door's side, and at each
        Stand(W(3.75f, 0, 9.4f), to);
        Run(20);
        Seated(staff, n => Run(n));
        Stand(W(3.75f, 0, 9.4f), to);
        Run(20);
        Debug.Log($"AXE before being served: an order {(d.On ? "is" : "is not")} open, he holds {(d.Held == null ? "nothing" : "a box")}");
        Need(staff.people.All(p => p.Ready && !p.Down), "the staff are not there");
        foreach (var p in staff.people)
        {
            Vector3 at = desk.InverseTransformPoint(p.At);
            Need(Mathf.Abs(at.y) < .03f && Mathf.Abs(at.z - Staff.Post) < .1f, $"{p.name} is not at the desk but at {at}");
            float low = Low(p);
            Debug.Log($"AXE {p.name} at {at}, shoes {low * 1000:0} mm off the floor");
            if (!p.Sits) Need(Mathf.Abs(low) < .02f, p.name + "'s shoes are not on the floor");
        }
        Shot("90-staff", W(3.75f, 1.45f, 9.0f), W(3.75f, .95f, 13), 50, 1280, 592);
        Run(25);
        Shot("90-staff-wave", W(3.75f, 1.45f, 10.2f), W(3.75f, .95f, 13), 55, 1280, 592);
        for (int k = 0; k < 3; k++)
        {
            Vector3 a = desk.InverseTransformPoint(staff.people[k].At);
            Shot($"91-person-{k + 1}", W(a.x + .5f, 1.25f, a.z - 1.9f), W(a.x, .85f, a.z), 42, 740, 592);
            var lids = staff.people[k].GetComponent<Lids>();
            lids.Set(true);
            Shot($"91-person-{k + 1}-shut", W(a.x + .5f, 1.25f, a.z - 1.9f), W(a.x, .85f, a.z), 42, 740, 592);
            lids.Set(false);
            // half a minute by the clock: how often, how long, and open at the end of each
            int blinks = 0, dark = 0;
            bool was = false;
            for (int i = 0; i < 1800; i++) { lids.Tick(1f / 60); if (lids.Shut && !was) blinks++; if (lids.Shut) dark++; was = lids.Shut; }
            Debug.Log($"AXE {staff.people[k].name} blinks {blinks} times in 30 s, {dark / 60f / Mathf.Max(blinks, 1):0.00} s each");
            Need(blinks >= 4 && blinks <= 13 && dark < blinks * 12, staff.people[k].name + " does not blink as the player does");
            lids.Set(false);
            Shot($"91-person-{k + 1}-back", W(a.x + .7f, 1.3f, a.z + 1.35f), W(a.x, .75f, a.z), 60, 740, 592);
        }
        // what they cost: all three, one step of time
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 120; i++) { staff.Tick(beat); staff.Show(beat); }
        Debug.Log($"AXE the staff take {watch.Elapsed.TotalMilliseconds / 120:0.00} ms a frame here");
        Run(120);
        // up to the desk
        Stand(W(4.1f, 0, 11.75f), to);
        int n = 0;
        var seen = new System.Collections.Generic.HashSet<Staff.Job>();
        float miss = 0, lean = 0;
        Need(d.all.Count(c => c.slot >= 3 && c.slot < Delivery.Six) == 3, "there is no pile behind the desk");
        void Look(string name) => Shot(name, W(2.9f, 1.75f, 10.6f), W(4.3f, .9f, 13.4f), 58, 1280, 592);
        void Beside(string name) { if (staff.job is Staff.Job.Set or Staff.Job.Slide) { Shot(name, W(2.9f, 1.35f, 12.0f), W(4.1f, .9f, 12.8f), 55, 960, 592); return; } Vector3 a = desk.InverseTransformPoint(staff.server.At); Shot(name, W(a.x - 1.9f, 1.2f, a.z + .2f), W(a.x, .8f, a.z), 48, 960, 592); }
        Delivery.Crate got = null;
        while (n++ < 900)
        {
            var was = staff.job;
            Run(1);
            if (staff.crate != null) got = staff.crate;
            if (staff.job != was)
            {
                Debug.Log($"AXE the staff: {was} to {staff.job} after {n / 60f:0.0} s");
                if (seen.Add(staff.job) && staff.server) { Look("92-" + staff.job); if (staff.job != Staff.Job.Fetch) Beside("93-" + staff.job); }
                if (staff.job == Staff.Job.Done) break;
            }
            if (staff.job is Staff.Job.Take or Staff.Job.Bring or Staff.Job.Set && staff.server.grip >= 1) { if (staff.server.Miss > miss) miss = staff.server.Miss; lean = Mathf.Max(lean, staff.server.Lean); }
            if (staff.job == Staff.Job.Bring && n % 40 == 0) Beside($"93-Bring-{n / 40}");
            if (staff.job == Staff.Job.Slide && staff.server.grip < .7f && seen.Add((Staff.Job)99)) { Beside("93-Slide-end"); Look("92-Slide-end"); }
        }
        Need(staff.job == Staff.Job.Done, $"he is not served: {staff.job}");
        Debug.Log($"AXE served in {n / 60f:0.0} s, hands off the box by {miss * 1000:0} mm, leaning up to {lean:0}");
        Need(miss < .05f, "their hands are not on the box");
        Run(20);
        Vector3 on = desk.InverseTransformPoint(got.t.position);
        Need(Mathf.Abs(on.y - Staff.Top - Delivery.Half) < .03f && on.z < 12.6f, $"the box is not on the desk: {on}");
        Look("94-handed");
        // he takes it, steps back and walks away with it
        Need(d.Offer == got, "he is not offered the box on the desk");
        Screen("94-screen", new string[0], null, Vector2.zero);
        Need(d.Use() && d.Held == got, "he cannot take the box from the desk");
        int held = 0;
        face = to;
        for (int i = 0; i < 70; i++) { Turn(1, 0, _ => { }); staff.Tick(beat); staff.Show(beat); }
        Look("95-taken");
        face = to + 180;
        for (int i = 0; i < 90; i++) { if (i == 15) Shot("95-turn", W(2.6f, 1.6f, 10.9f), W(4.1f, .8f, 12), 58, 1280, 592); Turn(1, .7f, _ => { }); staff.Tick(beat); staff.Show(beat); if (him.moves.Carrying == Moves.Carry.Hold) held++; }
        Look("95-away");
        Need(him.moves.Carrying == Moves.Carry.Hold && held > 80, $"he loses the box he was handed ({him.moves.Carrying}, held {held} steps)");
        // back to the desk with it: he raises it over the top, and his button sets it down there
        void Both(int steps, float stick, Action<int> each = null) { for (int i = 0; i < steps; i++) { Turn(1, stick, _ => { }); staff.Tick(beat); staff.Show(beat); each?.Invoke(i); } }
        Stand(W(3.0f, 0, 10.4f), to);
        got.t.position = him.moves.At + Quaternion.Euler(0, to, 0) * new Vector3(0, Delivery.Half + .01f, .42f);
        Physics.SyncTransforms();
        Both(10, 0);
        Need(d.Use(), "he cannot take the box from the floor again");
        Both(80, 0);
        float sunk = 0;
        Both(130, .56f, i => { sunk = Mathf.Max(sunk, Sunk(got)); if (i == 40) Beside2("95-back-near"); });
        void Beside2(string name) => Shot(name, him.moves.At + Quaternion.Euler(0, to, 0) * new Vector3(-1.7f, 1.15f, .35f), him.moves.At + Quaternion.Euler(0, to, 0) * new Vector3(0, .75f, .25f), 50, 960, 592);
        Beside2("95-back-raised");
        Debug.Log($"AXE at the desk with a box: raised by {d.Lift:0.00} m, {sunk:0} mm into anything at most, he is {him.moves.Carrying}");
        Need(him.moves.Carrying == Moves.Carry.Hold && d.Lift > .15f, "he does not raise the box over the desk");
        Need(sunk < 25, "the box goes into the desk");
        Need(d.Use(), "he does not set the box down");
        float hands = Palms(got);
        Debug.Log($"AXE raised, his hands are {hands:0} mm off the box");
        Both(33, 0, i => { if (i == 14 || i == 26) Beside2("95-back-down-" + i); if (i < 28) hands = Mathf.Max(hands, Palms(got)); });
        Both(70, 0);
        Beside2("95-back-lies");
        on = desk.InverseTransformPoint(got.t.position);
        Debug.Log($"AXE set down on the desk at {on}, hands off it by {hands:0} mm on the way, turned {Vector3.Angle(got.t.up, Vector3.up):0}, still {got.body.linearVelocity.magnitude:0.00} m/s, he is {him.moves.Carrying}");
        Need(hands < 45, "his hands are not on the box when he sets it down");
        Need(d.Held == null && Mathf.Abs(on.y - Staff.Top - Delivery.Half) < .02f && on.z > 12.07f, "the box does not stand on the desk");
        // and away with it once more
        Need(d.Use() && d.Held == got, "he cannot take it from the desk again");
        Both(70, 0);
        face = to + 180;
        Both(90, .7f);
        Need(him.moves.Carrying == Moves.Carry.Hold, "he loses the box he set down and took again");
        d.Drop();
        Run(200);
        // knocked over they get up and go back to their places
        foreach (var p in staff.people) p.Fall(new Vector3(.4f, .6f, 0) + desk.forward * 2.4f);
        Run(24);
        Look("96-down");
        Run(1100);
        foreach (var p in staff.people)
        {
            Vector3 at = desk.InverseTransformPoint(p.At);
            Need(!p.Down && Mathf.Abs(at.z - Staff.Post) < .1f, $"{p.name} is not back at the desk: {at}, down {p.Down}");
        }
        Look("97-back");
        ShotDead(staff, Run);
        Afterwards(staff, n => Run(n));
        Physics.simulationMode = mode;
    }

    // shot once they reel and stay on their feet; shot more they bleed, go limp all over and are thrown about by each further round
    static void ShotDead(Staff staff, Action<int, Action<int>> run)
    {
        var desk = staff.desk;
        var blood = who.GetComponent<Blood>();
        blood.Ready();
        Vector3 W(float x, float y, float z) => desk.TransformPoint(new Vector3(x, y, z));
        Stand(W(6.3f, 0, 11.2f), desk.eulerAngles.y);
        run(5, null);
        void At(int k, float high)
        {
            var p = staff.people[k];
            Vector3 to = (p.Down ? p.Middle : p.At + Vector3.up * high), from = W(4.4f, 1.2f, 10.6f);
            bool lands = Glass.Ray(from, (to - from).normalized, 9, out var h);
            Person.Ray(from, (to - from).normalized, 9, ref lands, ref h);
            Need(lands && Person.Of(h.collider) == p, $"a shot at {p.name} meets {(lands ? h.collider.name : "nothing")}");
            if (lands) who.shots.Round(from, h.point, true, h);
        }
        void See(string name, int k) { Vector3 a = desk.InverseTransformPoint(staff.people[k].Middle); Shot(name, W(a.x + 1.25f, 1.75f, Mathf.Min(a.z + 1.1f, 13.9f)), W(a.x, .45f, a.z), 66, 1280, 592); }
        void Wait(int steps, Action<int> each = null) => run(steps, i => { Loose(1, Vector3.zero); each?.Invoke(i); });
        var one = staff.people[1];
        At(1, .75f);
        Need(!one.Down && !one.Dead && one.Health < 90, $"one round knocks him down, or does nothing ({one.Health:0})");
        float bent = 0;
        Wait(8, i => bent = Mathf.Max(bent, one.Reeling)); See("98-reels", 1);
        Need(bent > .5f, "a round in the chest does not make him reel");
        int fired = 1;
        while (!one.Down && fired < 9) { At(1, .75f); fired++; if (!one.Down) Wait(6); }
        Need(one.Down && !one.Dead && fired is > 1 and < 5, $"he goes down after {fired} rounds, {(one.Dead ? "dead" : "alive")}");
        Wait(3); { Vector3 a = desk.InverseTransformPoint(one.Middle); Shot("98-splash", W(a.x - .75f, 1.35f, a.z + 1.0f), W(a.x, .75f, a.z), 60, 1280, 592); }
        See("98-shot-0", 1); Shot("98-shot-front", W(3.0f, 1.5f, 11.0f), W(3.75f, .8f, 13.4f), 55, 1280, 592);
        Wait(6); See("98-shot-1", 1);
        Wait(16); See("98-shot-2", 1);
        Wait(60); See("98-shot-3", 1);
        int before = blood.Stains;
        Need(before >= 3, "his blood lands nowhere: " + before);
        // the rest of a burst while he lies
        while (!one.Dead && fired < 14) { At(1, .5f); fired++; Wait(4); if (fired == 4) See("98-shot-lying", 1); Wait(4); }
        Debug.Log($"AXE {one.name} dies of {fired} rounds");
        Need(one.Dead && fired is > 3 and < 10, $"it takes {fired} rounds to kill");
        float fastest = 0;
        Wait(100, i => { if (i > 30) fastest = Mathf.Max(fastest, one.Fastest); });
        See("99-dead-1", 1);
        // another, in the head
        var two = staff.people[0];
        At(0, 1.2f);
        Need(!two.Dead, "one round in the head kills already");
        for (fired = 1; !two.Dead && fired < 6; fired++) { Wait(5); At(0, two.Down ? 1 : 1.2f); }
        Debug.Log($"AXE {two.name} dies of {fired} rounds, the first in the head");
        Need(two.Dead && fired is > 1 and < 7, $"it takes {fired} rounds, the first in the head, to kill");
        Wait(4); See("99-head-0", 0);
        Wait(14); See("99-head-1", 0);
        Wait(240, i => { if (i > 60) fastest = Mathf.Max(fastest, Mathf.Max(one.Fastest, two.Fastest)); });
        See("99-pool-1", 1); See("99-pool-2", 0);
        Debug.Log($"AXE shot: {blood.Stains} stains, hips {one.Middle.y - one.At.y:0.00} and {two.Middle.y - two.At.y:0.00} m up, the fastest limb of the dead {fastest:0.0} m/s");
        Need(fastest < 6, "the dead throw their limbs about");
        Need(one.Middle.y - one.At.y < .4f && two.Middle.y - two.At.y < .4f, "the dead do not lie on the floor");
        while (one.Dissolved < .5f && one.Dead) Wait(5);
        See("99-fades", 1);
        Wait(900);
        Need(staff.people.All(p => !p.Down && p.Dissolved == 0), "the dead do not come back");
        Shot("99-after", W(3.75f, 1.45f, 10.2f), W(3.75f, .95f, 13), 55, 1280, 592);
        Shot("99-floor", W(3.2f, 1.7f, 14.5f), W(3.4f, 0, 13.2f), 65, 1280, 592);
        // a rocket among them
        who.shots.Burst(W(3.75f, .1f, 14.0f), Vector3.up, null);
        Wait(20);
        Shot("99-rocket", W(5.6f, 1.7f, 11.4f), W(3.75f, .7f, 13.6f), 60, 1280, 592);
        Need(staff.people.All(p => p.Down), "a rocket leaves them standing");
        Wait(1200);
    }

    // how far the lowest point of the shoes is over the floor
    static float Low(Person p)
    {
        var m = new Mesh();
        p.skin.BakeMesh(m, true);
        float low = 9;
        foreach (var v in m.vertices) low = Mathf.Min(low, p.skin.transform.TransformPoint(v).y);
        UnityEngine.Object.DestroyImmediate(m);
        return low - p.At.y;
    }
}
