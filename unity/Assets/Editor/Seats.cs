using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// What the shop's map names but does not bring along (blender/seats.py): the round chairs along the walls, the two office chairs behind the
// desk, and the laptops. Places are the map's own, in the building's straight axes: x along the desk, y towards the wall behind it.
public static partial class Build
{
    // The round chairs' places are at their backs, against the wall. The two beside the desk stood where the delivery boxes are now: moved along.
    // the turn is counter-clockwise from facing the door's side, in degrees
    static readonly (float x, float y, float turn)[] Tubs = {
        (-1.37f, 12.20f, 5f),
        (14.01f, 7.10f, 270f),
        (13.91f, 5.11f, 275f),
        (14.03f, 8.98f, 275f),
        (-4.80f, 5.74f, 100f),
        (-4.96f, 7.60f, 95f),
        (-4.99f, 9.60f, 100f),
        (8.45f, 11.93f, 2f),
        (9.30f, 11.91f, 0f) };
    const float LaptopY = 12.79f;

    static Vector3 Straight(Func<float, float, float, Vector3> at, float x, float y, float h)
    {
        const float a = 10.12f * Mathf.Deg2Rad;
        return at(-(x * Mathf.Cos(a) + y * Mathf.Sin(a)), h, -(y * Mathf.Cos(a) - x * Mathf.Sin(a)));
    }
    static Quaternion Facing(Func<float, float, float, Vector3> at, float turn)
    {
        float t = turn * Mathf.Deg2Rad;
        return Quaternion.LookRotation(Straight(at, Mathf.Sin(t), -Mathf.Cos(t), 0) - Straight(at, 0, 0, 0));
    }

    // a model under a holder that faces forward: what stands highest is a chair's back, or a laptop's lid, which is on its far side
    static Transform Faced(string model, string name, Transform root, bool lid)
    {
        var t = new GameObject(name).transform;
        t.SetParent(root, false);
        var o = Make(model, t, t.position);
        var f = o.GetComponentInChildren<MeshFilter>();
        var v = f.sharedMesh.vertices.Select(p => t.InverseTransformPoint(f.transform.TransformPoint(p))).ToArray();
        float top = v.Max(p => p.y), low = v.Min(p => p.y);
        Vector3 high = Vector3.zero;
        int n = 0;
        foreach (var p in v) if (p.y > top - (top - low) * .08f) { high += p; n++; }
        high /= n;
        high.y = 0;
        if (high.magnitude < .03f || Mathf.Abs(low) > .01f) throw new Exception($"{model} stands wrong: {high}, {low}");
        o.transform.rotation = Quaternion.FromToRotation(lid ? high : -high, Vector3.forward) * o.transform.rotation;
        return t;
    }

    static void Under(Transform t, float wide)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = "Shade";
        q.layer = 2;
        q.transform.SetParent(t, false);
        q.transform.localPosition = Vector3.up * .006f;
        q.transform.localRotation = Quaternion.Euler(90, 0, 0);
        q.transform.localScale = new Vector3(wide, wide, 1);
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = Mat("blob");
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // the chairs; back come the shapes 00's movement has to know of, and which of them are only for that
    static Collider[] Chairs(Transform root, Func<float, float, float, Vector3> at, List<Collider> brief)
    {
        var all = new List<Collider>();
        Physics.SyncTransforms();
        foreach (var (x, y, turn) in Tubs)
        {
            var t = Faced("tub_0", "Tub", root, false);
            t.localRotation = Facing(at, turn);
            t.localPosition = Straight(at, x, y, .005f) + t.localRotation * Vector3.forward * .43f;
            Physics.SyncTransforms();
            foreach (var c in Physics.OverlapCapsule(t.position + Vector3.up * .36f, t.position + Vector3.up * .5f, .35f)) Debug.Log($"AXE the round chair at {x}, {y} stands in {c.name}");
            Under(t, 1.08f);
            var f = t.GetComponentInChildren<MeshFilter>();
            var s = f.gameObject.AddComponent<MeshCollider>();
            s.sharedMesh = f.sharedMesh;
            all.Add(s);
            // he can step on to the seat, not walk on up its back: for 00 that goes higher, up to the wall
            var high = t.gameObject.AddComponent<BoxCollider>();
            high.center = new Vector3(0, .55f, -.31f); high.size = new Vector3(.74f, 1.1f, .24f);
            all.Add(high); brief.Add(high);
        }
        foreach (float x in new[] { 2.86f, 4.56f })
        {
            var t = Faced("chair_0", "Chair", root, false);
            t.localPosition = Straight(at, x, Staff.Sit, .005f);
            t.localRotation = Facing(at, 0);
            Under(t, .75f);
            void Box(Vector3 mid, Vector3 wide) { var b = t.gameObject.AddComponent<BoxCollider>(); b.center = mid; b.size = wide; all.Add(b); brief.Add(b); }
            Box(new Vector3(0, .24f, 0), new Vector3(.46f, .47f, .44f));
            Box(new Vector3(0, .68f, -.25f), new Vector3(.38f, .46f, .10f));
        }
        return all.ToArray();
    }

    // the laptops lie on the desk as loosely as the trays (Loose.cs)
    static void Laptops(Transform root, Func<float, float, float, Vector3> at, Transform on, global::Loose loose, List<global::Loose.Piece> all, List<Vector3> feet, List<Vector2> uv, List<int> tris)
    {
        var spots = new (float x, float y, float turn)[] { (2.86f, LaptopY, 0f), (4.56f, LaptopY, 0f), (1.66f, 13.41f, -90f) };
        Mesh mesh = null, lid = null;
        Material mat = null;
        for (int i = 0; i < spots.Length; i++)
        {
            if (!mesh)
            {
                var o = Faced("laptop_0", "o", root, true);
                var f = o.GetComponentInChildren<MeshFilter>();
                var to = o.worldToLocalMatrix * f.transform.localToWorldMatrix;
                mat = f.GetComponent<Renderer>().sharedMaterial;
                mesh = UnityEngine.Object.Instantiate(f.sharedMesh);
                mesh.name = "laptop";
                mesh.vertices = f.sharedMesh.vertices.Select(p => to.MultiplyPoint3x4(p)).ToArray();
                mesh.normals = f.sharedMesh.normals.Select(p => to.MultiplyVector(p).normalized).ToArray();
                if (to.determinant < 0) mesh.triangles = mesh.triangles.Reverse().ToArray();
                mesh.RecalculateTangents(); mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, Out + "laptop.asset");
                // the lid's own shape: a slab leaning back 18 degrees from the hinge
                var p8 = new List<Vector3>();
                Vector3 up = Quaternion.Euler(18, 0, 0) * Vector3.up, back = Quaternion.Euler(18, 0, 0) * Vector3.forward;
                for (int k = 0; k < 8; k++) p8.Add(new Vector3((k & 1) == 0 ? -.155f : .155f, .013f, .0985f) + up * ((k & 2) == 0 ? .004f : .205f) + back * ((k & 4) == 0 ? 0 : .007f));
                lid = new Mesh { name = "laptop_lid" };
                lid.SetVertices(p8);
                lid.SetTriangles(new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 }, 0);
                AssetDatabase.CreateAsset(lid, Out + "laptop_lid.asset");
                UnityEngine.Object.DestroyImmediate(o.gameObject);
            }
            var t = new GameObject("Laptop" + i, typeof(MeshFilter), typeof(MeshRenderer), typeof(Rigidbody), typeof(Thing)) { layer = global::Loose.Layer };
            t.transform.SetParent(on, false);
            t.transform.localPosition = Straight(at, spots[i].x, spots[i].y, .7505f);
            t.transform.localRotation = Facing(at, spots[i].turn);
            t.GetComponent<MeshFilter>().sharedMesh = mesh;
            t.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var b = t.AddComponent<BoxCollider>();
            b.center = Vector3.up * .007f; b.size = new Vector3(.31f, .013f, .205f);
            var l = t.AddComponent<MeshCollider>();
            l.convex = true; l.sharedMesh = lid;
            var body = t.GetComponent<Rigidbody>();
            body.mass = .4f; body.linearDamping = .05f; body.angularDamping = 1.2f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.isKinematic = true;
            var thing = t.GetComponent<Thing>();
            thing.of = loose; thing.tray = 100 + i; thing.body = body;
            int q = feet.Count, first = tris.Count;
            for (int k = 0; k < 4; k++)
            {
                feet.Add(t.transform.localPosition + Vector3.up * .001f + t.transform.localRotation * new Vector3((k % 2 - .5f) * .31f * 1.35f, 0, (k / 2 - .5f) * .205f * 1.35f));
                uv.Add(new Vector2(k % 2, k / 2));
            }
            tris.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 });
            all.Add(new global::Loose.Piece { thing = thing, tray = thing.tray, foot = new Vector2(.31f, .205f), under = 1, sheet = new[] { -1 }, start = new[] { first }, count = new[] { 6 } });
        }
    }

    // ---- what is checked: two of them sit at their laptops, the feet on the ring, the hands on the keys; nobody walks through a chair
    static void Seated(Staff staff, Action<int> run)
    {
        var desk = staff.desk;
        Vector3 W(float x, float y, float z) => desk.TransformPoint(new Vector3(x, y, z));
        // how far behind the customers' side the desk ends, a hand over the floor
        float back = 0;
        for (float h = .15f; h < .7f; h += .1f) if (Physics.Raycast(W(3.28f, h, 13.6f), -desk.forward, out var hit, 2, Feet.World, QueryTriggerInteraction.Ignore) && !Person.Of(hit.collider)) { back = Mathf.Max(back, desk.InverseTransformPoint(hit.point).z); }
        for (int k = 0; k < 3; k++)
        {
            var p = staff.people[k];
            if (!staff.chairs[k]) { Need(!p.Sits, p.name + " sits on nothing"); continue; }
            Need(p.Sits && p.Settled, p.name + " does not sit");
            float x = desk.InverseTransformPoint(p.At).x;
            foreach (bool keys in new[] { true, false })
            {
                p.Work(keys);
                float off = 0;
                run(60);
                for (int i = 0; i < 40; i++) { run(1); off = Mathf.Max(off, p.Slip); }
                var m = new Mesh();
                p.skin.BakeMesh(m, true);
                float low = 9, front = 99;
                foreach (var v in m.vertices)
                {
                    Vector3 q = desk.InverseTransformPoint(p.skin.transform.TransformPoint(v));
                    low = Mathf.Min(low, q.y);
                    if (q.y < .72f) front = Mathf.Min(front, q.z);
                }
                UnityEngine.Object.DestroyImmediate(m);
                Debug.Log($"AXE {p.name} sits {(keys ? "at the keys" : "back")}: hands off by {off * 1000:0} mm, leaning {p.Lean:0}, soles {low * 1000:0} mm up, his front at {front:0.000}, the desk's back at {back:0.000}");
                Need(off < .03f, $"{p.name}'s hands are not on the {(keys ? "keys" : "chair")} ({off * 1000:0} mm)");
                Need(Mathf.Abs(low - .205f) < .03f, p.name + "'s shoes are not on the ring");
                Need(front > back - .01f, p.name + "'s knees are in the desk");
                string n = $"89-{p.name}-{(keys ? "keys" : "back")}";
                Shot(n + "-front", W(x + .75f, 1.25f, 11.3f), W(x, .85f, 13), 45, 960, 592);
                Shot(n + "-side", W(x + 1.0f, 1.2f, 14.1f), W(x, .65f, 13.1f), 58, 960, 592);
            }
            p.Work(true);
        }
        Shot("89-desk", W(.4f, 1.5f, 9.6f), W(3.6f, .8f, 13), 50, 1280, 592);
        Shot("89-laptop", W(3.05f, .95f, 12.1f), W(2.86f, .84f, 12.85f), 40, 960, 592);
        // the round chairs
        Shot("88-tubs-wall", W(7.2f, 1.5f, 8.2f), W(9.0f, .3f, 12.0f), 60, 1280, 592);
        Shot("88-tubs-left", W(-1.6f, 1.5f, 6.0f), W(-5.0f, .2f, 7.6f), 65, 1280, 592);
        Shot("88-tubs-right", W(10.4f, 1.5f, 5.0f), W(14.2f, .2f, 7.0f), 65, 1280, 592);
        var tubs = World.Main.Shop.transform.Cast<Transform>().Where(t => t.name == "Tub").ToArray();
        Need(tubs.Length == Tubs.Length, "round chairs are missing");
        // he walks up to one from the front, and to one of the office chairs from behind
        foreach (var t in new[] { tubs[7], tubs[4] })
        {
            Stand(t.position + t.forward * 1.3f, t.eulerAngles.y + 180);
            float into = 9, high = 0;
            face = t.eulerAngles.y + 180;
            for (int i = 0; i < 120; i++)
            {
                Turn(1, .6f, _ => { });
                Vector3 d = him.moves.At - t.position;
                if (d.y < .25f) into = Mathf.Min(into, new Vector2(d.x, d.z).magnitude);
                high = Mathf.Max(high, d.y);
                if (i == 100) Shot("88-walks-" + t.GetSiblingIndex(), t.position + t.forward * 1.2f + t.right * 1.7f + Vector3.up * 1.3f, t.position + Vector3.up * .5f, 55, 960, 592);
            }
            Debug.Log($"AXE walking into the round chair he comes to {into:0.00} m from its middle, {high:0.00} up");
            // (he steps up on to its seat, over the low side)
            Need(into > .2f, "he walks through the round chair");
            Need(high < .55f, "he walks up the back of the round chair");
        }
        Stand(W(4.56f, 0, 14.05f), desk.eulerAngles.y + 180);
        face = desk.eulerAngles.y + 180;
        float near = 9;
        for (int i = 0; i < 60; i++) { Turn(1, .6f, _ => { }); near = Mathf.Min(near, Mathf.Abs(desk.InverseTransformPoint(him.moves.At).z - Staff.Sit)); }
        Debug.Log($"AXE walking into the office chair he comes to {near:0.00} m from its middle");
        Need(near > .25f, "he walks through the office chair");
    }

    // after everything else: they are back in their chairs, and a shot takes a laptop off the desk
    static void Afterwards(Staff staff, Action<int> run)
    {
        run(420);
        for (int k = 0; k < 3; k++) if (staff.chairs[k]) Need(staff.people[k].Settled, staff.people[k].name + " is not back in the chair");
        var l = staff.laptops[2];
        var c = l.GetComponent<MeshCollider>();
        Vector3 was = l.position;
        Need(global::Loose.Shot(c, c.bounds.center, staff.desk.forward, 2), "the laptop is not a loose thing");
        run(90);
        Debug.Log($"AXE a shot moves the laptop by {(l.position - was).magnitude:0.00} m");
        Need((l.position - was).magnitude > .05f, "a shot does not move the laptop");
        l.GetComponent<Thing>().of.Show();
        Shot("99-laptop-shot", staff.desk.TransformPoint(new Vector3(5.7f, 1.5f, 11.4f)), staff.desk.TransformPoint(new Vector3(4.5f, .7f, 13)), 55, 1280, 592);
    }
}
