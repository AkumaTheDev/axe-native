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
        p.model = m.transform;
        p.skin = m.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!p.skin) throw new Exception("person " + k + " has no bones");
        p.skin.updateWhenOffscreen = true;
        p.skin.quality = SkinQuality.Bone4;
        var b = p.skin.bounds;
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
        s.posts = new[] { 2.55f, 3.75f, 4.95f };
        s.people = new Person[3];
        for (int k = 0; k < 3; k++)
        {
            var p = s.people[k] = Someone(k + 1, root);
            p.transform.localPosition = desk.localPosition + desk.localRotation * new Vector3(s.posts[k], 0, Staff.Post);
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
        Debug.Log($"AXE before being served: an order {(d.On ? "is" : "is not")} open, he holds {(d.Held == null ? "nothing" : "a box")}");
        Need(staff.people.All(p => p.Ready && !p.Down), "the staff are not there");
        foreach (var p in staff.people)
        {
            Vector3 at = desk.InverseTransformPoint(p.At);
            Need(Mathf.Abs(at.y) < .03f && Mathf.Abs(at.z - Staff.Post) < .1f, $"{p.name} is not at the desk but at {at}");
            float low = Low(p);
            Debug.Log($"AXE {p.name} at {at}, shoes {low * 1000:0} mm off the floor");
            Need(Mathf.Abs(low) < .02f, p.name + "'s shoes are not on the floor");
        }
        Shot("90-staff", W(3.75f, 1.45f, 9.0f), W(3.75f, .95f, 13), 50, 1280, 592);
        Run(25);
        Shot("90-staff-wave", W(3.75f, 1.45f, 10.2f), W(3.75f, .95f, 13), 55, 1280, 592);
        for (int k = 0; k < 3; k++)
        {
            Vector3 a = desk.InverseTransformPoint(staff.people[k].At);
            Shot($"91-person-{k + 1}", W(a.x + .5f, 1.25f, a.z - 1.9f), W(a.x, .85f, a.z), 42, 740, 592);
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
        Need(d.all.Count(c => c.slot >= 3) == 3, "there is no pile behind the desk");
        void Look(string name) => Shot(name, W(2.9f, 1.75f, 10.6f), W(4.3f, .9f, 13.4f), 58, 1280, 592);
        void Beside(string name) { Vector3 a = desk.InverseTransformPoint(staff.server.At); Shot(name, W(a.x - 1.9f, 1.2f, a.z + .2f), W(a.x, .8f, a.z), 48, 960, 592); }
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
        for (int i = 0; i < 90; i++) { Turn(1, .7f, _ => { }); staff.Tick(beat); staff.Show(beat); if (him.moves.Carrying == Moves.Carry.Hold) held++; }
        Look("95-away");
        Need(him.moves.Carrying == Moves.Carry.Hold && held > 80, $"he loses the box he was handed ({him.moves.Carrying}, held {held} steps)");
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
        Physics.simulationMode = mode;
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
