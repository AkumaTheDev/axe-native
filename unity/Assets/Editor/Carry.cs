using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Checks of the delivery: a box taken from the shop's stock, carried, held against a wall, put down, and brought to its place.
public static partial class Build
{
    static void Turn(int steps, float stick = 0, System.Action<int> each = null)
    {
        for (int i = 0; i < steps; i++)
        {
            Play(1, stick);
            Physics.Simulate(Tick);
            who.boxes.Tick(Tick);
            each?.Invoke(i);
        }
    }

    // his skin that is inside the box he carries, but for his hands: the deepest (mm)
    static string deepest;
    static float Into(Delivery.Crate c, bool arms = true)
    {
        var m = new Mesh();
        him.skin.BakeMesh(m, true);
        var bones = him.skin.bones;
        var w = him.skin.sharedMesh.boneWeights;
        var v = m.vertices;
        float worst = 0;
        for (int i = 0; i < v.Length; i++)
        {
            var b = bones[w[i].boneIndex0];
            if (b == him.arms.Hands.Hand(0) || b == him.arms.Hands.Hand(1) || b.IsChildOf(him.arms.Hands.Hand(0)) || b.IsChildOf(him.arms.Hands.Hand(1))) continue;
            if (!arms && b.name.Contains("_arm")) continue;
            Vector3 p = c.t.InverseTransformPoint(him.skin.transform.TransformPoint(v[i]));
            float deep = Delivery.Half - Mathf.Max(Mathf.Abs(p.x), Mathf.Max(Mathf.Abs(p.y), Mathf.Abs(p.z)));
            if (deep > worst) { worst = deep; deepest = b.name; }
        }
        Object.DestroyImmediate(m);
        return worst * 1000;
    }
    // how far each palm is off the side it lies on (mm)
    static float Palms(Delivery.Crate c)
    {
        float worst = 0;
        for (int i = 0; i < 2; i++)
        {
            Vector3 p = c.t.InverseTransformPoint(him.arms.Hands.Palm(i));
            worst = Mathf.Max(worst, Mathf.Abs(Mathf.Max(Mathf.Abs(p.x), Mathf.Max(Mathf.Abs(p.y), Mathf.Abs(p.z))) - Delivery.Half));
        }
        return worst * 1000;
    }
    static float Sunk(Delivery.Crate c)
    {
        float worst = 0;
        foreach (var o in Physics.OverlapBox(c.t.position, Vector3.one * Delivery.Half, c.t.rotation, Feet.World, QueryTriggerInteraction.Ignore))
            if (o != c.box && Physics.ComputePenetration(c.box, c.t.position, c.t.rotation, o, o.transform.position, o.transform.rotation, out _, out float deep)) worst = Mathf.Max(worst, deep);
        return worst * 1000;
    }

    static void Around(string name, Delivery.Crate c)
    {
        Vector3 at = him.transform.position + Vector3.up * .55f;
        Quaternion q = him.transform.rotation;
        Shot(name + "-side", at + q * new Vector3(1.9f, .35f, .75f), at, 38, 960, 592);
        Shot(name + "-front", at + q * new Vector3(-.75f, .5f, 1.9f), at, 38, 960, 592);
    }

    // he stands before a box, wherever there is room, and looks at it
    static bool Before(Delivery.Crate c, float far)
    {
        for (int k = 0; k < 16; k++)
        {
            Vector3 way = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.back, at = c.t.position + way * far;
            at.y = c.t.position.y;
            if (!Physics.Raycast(at + Vector3.up * .5f, Vector3.down, out var g, 3, Feet.World)) continue;
            at.y = g.point.y;
            // free where he stands and a good way behind him
            if (Physics.CheckCapsule(at + Vector3.up * .4f, at + Vector3.up * 1.1f, .3f, Feet.World) || Physics.CapsuleCast(at + Vector3.up * .4f, at + Vector3.up * 1.1f, .3f, way, 2.4f, Feet.World)) continue;
            Stand(at + Vector3.up * .02f, Quaternion.LookRotation(-way).eulerAngles.y);
            Turn(20);
            if (who.boxes.Offer == c) return true;
        }
        return false;
    }

    static void Boxes(Vector3 door)
    {
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        var d = who.boxes;
        d.Tick(Tick);
        Physics.SyncTransforms();
        // the warehouse has boxes of its own
        int stock = d.all.Count(c => c.slot >= 0 && c.slot < Delivery.Six), others = d.all.Count(c => c.slot >= Delivery.Six);
        Debug.Log($"AXE boxes: {stock} in the shop, {others} in the warehouse, {d.all.Count} in all");
        Need(stock == 6 && stock + others == d.all.Count, $"the shop has {stock} boxes of its 6");
        foreach (var c in d.all)
        {
            foreach (var o in Physics.OverlapBox(c.t.position, Vector3.one * (Delivery.Half - .006f), c.t.rotation, Feet.World, QueryTriggerInteraction.Ignore))
                Need(o == c.box, $"a box in the shop stands in {o.name}");
            if (c.slot < 2) Need(Physics.Raycast(c.t.position, Vector3.down, out var g, 1, Feet.World) && Mathf.Abs(g.distance - Delivery.Half) < .02f, "a box in the shop does not stand on the floor");
        }
        var top = d.all.First(c => c.slot == 2);
        Need(Before(top, .52f), "he cannot reach the boxes in the shop");
        Shot("50-stock", him.transform.position + him.transform.rotation * new Vector3(1.2f, 1.7f, -2.6f), top.t.position, 55, 1280, 592);
        Screen("50-screen-pick", new string[0], null, Vector2.zero);
        Need(d.Use() && d.Held == top, "he does not take the box");
        float palms = 0, into = 0;
        Turn(100, 0, i =>
        {
            if (i == 14) Around("51-reach", top);
            if (i == 34) Around("52-lift", top);
            if (i > 60) { palms = Mathf.Max(palms, Palms(top)); into = Mathf.Max(into, Into(top)); }
        });
        Around("53-hold", top);
        Need(him.moves.Carrying == Moves.Carry.Hold, "he does not hold the box");
        Debug.Log($"AXE holds the box {top.t.position.y - him.transform.position.y:0.00} up, palms off by {palms:0.0} mm, box into him {into:0.0} mm, wrists bent {him.arms.Hands.Bend(0):0} {him.arms.Hands.Bend(1):0}");
        // away with it, then turned about and into whatever is there
        face += 180;
        float walls = 0;
        string where = "";
        Turn(150, .8f, i =>
        {
            if (him.moves.Carrying != Moves.Carry.Hold) return;
            // while it is still coming round after him his hands follow it as far as they reach
            if (i > 45) palms = Mathf.Max(palms, Palms(top));
            // swung round fast it lags, as 00's does, and for a moment his arm is behind it; his body never is
            float now = Into(top, i > 45);
            if (now > into + 4) { into = now; where = $"{deepest} at step {i}"; if (now > 32) Around("54-into", top); }
            walls = Mathf.Max(walls, Sunk(top));
            if (i == 60) Around("54-walk", top);
        });
        Debug.Log($"AXE walked with the box: {him.moves.Carrying}, palms off by {palms:0.0} mm, into him {into:0.0} mm ({where}), into walls {walls:0.0} mm");
        Need(him.moves.Carrying == Moves.Carry.Hold, "he loses the box when he turns round");
        // more turns, each way, walking and standing: he keeps hold of it
        foreach (var (by, stick) in new[] { (-180f, .8f), (120f, 1f), (-90f, 0f), (175f, 0f), (-120f, .6f) })
        {
            face += by;
            Turn(60, stick);
            Need(him.moves.Carrying == Moves.Carry.Hold, $"he loses the box turning {by:0} degrees at {stick:0.0}");
        }
        Need(palms < 8, "his palms are not on the box");
        Need(into < 50, "the box is in his body");
        Need(walls < 25, "the box goes into walls");
        if (d.Held == null) { Need(Before(top, .5f) && d.Use(), "he cannot take the box from the floor"); Turn(80); }
        Need(d.Use(), "he does not put the box down");
        Turn(120, 0, i => { if (i == 10) Around("55-down", top); });
        Around("56-lies", top);
        Debug.Log($"AXE put down: stage {him.moves.Carrying}, {top.t.position.y - him.transform.position.y:0.000} up, turned {Quaternion.Angle(top.t.rotation, Quaternion.Euler(0, top.t.eulerAngles.y, 0)):0.0}, layer {top.t.gameObject.layer}");
        Need(him.moves.Carrying == Moves.Carry.None && d.Held == null, "he does not let go of the box");
        Need(top.body.linearVelocity.magnitude < .1f && top.t.position.y - him.transform.position.y > Delivery.Half - .03f && top.t.position.y - him.transform.position.y < Delivery.Half + .06f, "the box does not lie on the floor");

        // to its place in the forest
        Need(d.On, "there is no place for the box to go");
        Vector3 spot = d.Spot, from = spot + new Vector3(0, 0, -3.2f);
        from.y = H(from.x, from.z);
        Stand(from, 0);
        top.body.isKinematic = true;
        top.t.SetPositionAndRotation(new Vector3(from.x, H(from.x, from.z + .5f) + Delivery.Half + .01f, from.z + .5f), Quaternion.Euler(0, 20, 0));
        Physics.SyncTransforms();
        Turn(40);
        Need(d.Offer == top, "he cannot reach the box in the forest");
        Need(d.Use(), "he does not take the box in the forest");
        Turn(70);
        Shot("57-place", 2.6f, 1.9f, -4.6f, 1.2f, 58, 1280, 592);
        Screen("57-screen-place", new[] { "triangle" }, new Vector2(430, 760), new Vector2(0, .6f));
        Shot("57-place-far", spot + new Vector3(-9, 2.4f + H(spot.x - 9, spot.z - 22) - spot.y, -22), spot + Vector3.up * 2.5f, 50, 1280, 592);
        for (int i = 0; i < 400 && d.Away > .75f && him.moves.Laden; i++) Turn(1, .6f);
        Turn(25);
        int cash = d.Cash;
        Need(d.Use(), "he does not put the box down in the forest");
        Turn(110);
        Screen("58-screen-paid", new string[0], null, Vector2.zero);
        Shot("58-paid", 2.2f, 1.5f, -2.8f, .5f, 50, 1280, 592);
        Debug.Log($"AXE delivered {Vector3.Distance(spot, door):0} m from the shop, {d.Away:0.0} m off its middle: ${cash} to ${d.Cash}, paid {d.Paid}");
        Need(d.Cash > cash && d.Paid == d.Cash - cash, "he is not paid");
        Need(!d.On, "the place stays lit");
        Physics.simulationMode = mode;
        Stand(door + new Vector3(.2f, 0, -4), 0);
        Play(20);
        d.Tick(Tick);
        Need(d.all.Count(c => c.slot >= 0 && c.slot < Delivery.Six) == 6, "the shop does not fill up again");
    }
}
