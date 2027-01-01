using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The second seat on the tiger: where he touches the hide, chosen on the skin itself as blender/tiger.py chose the first one's places, and a look at
// two people on one tiger.
static partial class Build
{
    static void SecondSeat(Tiger t, Mesh mesh)
    {
        var first = new CatMoves(t.file.bytes, t.bones.Length).spots;
        var v = mesh.vertices; var n = mesh.normals; var w = mesh.boneWeights; var bind = mesh.bindposes;
        var on = t.bones.Select((b, i) => t.transform.worldToLocalMatrix * b.localToWorldMatrix * bind[i]).ToArray();
        Vector3 Put(Vector3 p, BoneWeight b) => on[b.boneIndex0].MultiplyPoint3x4(p) * b.weight0 + on[b.boneIndex1].MultiplyPoint3x4(p) * b.weight1 + on[b.boneIndex2].MultiplyPoint3x4(p) * b.weight2 + on[b.boneIndex3].MultiplyPoint3x4(p) * b.weight3;
        Vector3 Known(string name)
        {
            var s = first[name]; Vector3 p = Vector3.zero;
            for (int i = 0; i < s.share.Length; i++) for (int k = i * 4; k < i * 4 + 4; k++) if (s.weight[k] > 0) p += on[s.bone[k]].MultiplyPoint3x4(s.at[i]) * (s.share[i] * s.weight[k]);
            return p;
        }
        // (the first seat lies .303 m ahead of its middle: that says how large it stands here)
        Vector3 seat = Known("seat"), foot = Known("footL");
        float big = .303f / seat.z;
        var at = v.Select((p, i) => Put(p, w[i]) * big).ToArray();
        seat *= big; foot *= big;
        Vector3 Best(Func<Vector3, float> far, Func<Vector3, float> good)
        {
            var d = at.Select(far).ToArray();
            float within = Mathf.Max(.03f, d.OrderBy(x => x).ElementAt(2));
            return Enumerable.Range(0, at.Length).Where(i => d[i] <= within).Select(i => at[i]).OrderByDescending(good).First();
        }
        // (the skin has few corners along the back: only those of the back itself, or the nearest one is on the belly)
        Vector3 Top(float z) { var p = at.Where(q => q.y > seat.y - .2f && Mathf.Abs(q.x) < .15f).OrderBy(q => new Vector2(q.x * .6f, q.z - z).sqrMagnitude).First(); p.x = 0; return p; }
        float z2 = .303f - Tiger.Second;
        var top = Top(z2);
        float low = foot.y - (seat.y - top.y), ahead = foot.z - .303f;
        Vector3 Flank(int s) => Best(q => q.x * s < 0 ? 9 : new Vector2(q.y - low, q.z - z2 - ahead).magnitude, q => Mathf.Abs(q.x));
        var names = new List<string>(); var all = new List<CatMoves.Spot>();
        void Add(string name, Vector3 p, float near)
        {
            var i = Enumerable.Range(0, at.Length).OrderBy(k => (at[k] - p).sqrMagnitude).Take(14).ToArray();
            var g = i.Select(k => Mathf.Exp(-(at[k] - p).sqrMagnitude / (near * near))).ToArray();
            float sum = g.Sum();
            names.Add(name);
            all.Add(new CatMoves.Spot
            {
                share = g.Select(x => x / sum).ToArray(), at = i.Select(k => v[k]).ToArray(), face = i.Select(k => n[k]).ToArray(),
                bone = i.SelectMany(k => new[] { w[k].boneIndex0, w[k].boneIndex1, w[k].boneIndex2, w[k].boneIndex3 }).ToArray(),
                weight = i.SelectMany(k => new[] { w[k].weight0, w[k].weight1, w[k].weight2, w[k].weight3 }).ToArray(),
            });
            Debug.Log($"AXE tiger: {name} at {p:0.000}");
        }
        Add("seat2", top, .06f); Add("ahead2", Top(z2 + .16f), .05f); Add("behind2", Top(z2 - .16f), .05f); Add("footL2", Flank(-1), .05f); Add("footR2", Flank(1), .05f);
        Debug.Log($"AXE tiger: the first seat at {seat:0.000}, its foot at {foot:0.000}, stands {big:0.000} times as large");
        Vector3 fore = Top(z2 + .16f), aft = Top(z2 - .16f);
        Need(fore.z > top.z + .08f && aft.z < top.z - .08f && Mathf.Abs(fore.y - top.y) < .15f && Mathf.Abs(aft.y - top.y) < .15f, $"the back under the second seat is not found: {fore} {top} {aft}");
        t.moreNames = names.ToArray(); t.more = all.ToArray();
        Need(Mathf.Abs(seat.x) < .03f && foot.x < 0 && Mathf.Abs(top.y - seat.y) < .25f, $"the second seat is not found: {seat} {foot} {top}");
    }

    // two on one tiger: one sits on his, the other gets on behind him and holds on
    static void Both()
    {
        var on = UnityEngine.Object.FindFirstObjectByType<Online>();
        if (!on.tigerLike) return;
        Online.Main = on; Player.Main = who;
        bool car__ = who.car && who.car.gameObject.activeSelf; if (who.car) who.car.gameObject.SetActive(false);
        var own = who.tiger;
        Weapon(false);
        var lane = on.player.body.world.lane;
        Vector3 from = new Vector3(lane.x, 0, lane.y), way = (new Vector3(lane.z, 0, lane.w) - from).normalized, mid = from + way * 3.2f;
        float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        World.Main.Fill(mid, him.moves);
        Physics.SyncTransforms();
        // how the front one sits: taken from him on his own tiger, as his phone would tell it
        own.gameObject.SetActive(true);
        own.transform.SetPositionAndRotation(mid, Quaternion.Euler(0, yaw, 0));
        own.Setup();
        var o = on.Join(9, "Axe 9", "");
        o.g = UnityEngine.Object.Instantiate(on.guestLike); o.g.gameObject.SetActive(true); o.g.id = 9; o.g.who = o.name; o.g.Setup(him);
        o.cat = UnityEngine.Object.Instantiate(on.tigerLike); o.cat.gameObject.SetActive(true); o.cat.Ghost();
        Stand(mid.x - 1.2f, mid.z, yaw);
        him.Mount(own, -1); him.hop = 1;
        him.look = way;
        var t = new Told(); float first = 9;
        void Front(float speed, float phase, float dt)
        {
            own.gameObject.SetActive(true);
            own.Follow(Like(speed, phase), true, dt);
            him.Mount(own, -1); him.hop = 1;
            him.transform.SetPositionAndRotation(mid, Quaternion.Euler(0, yaw, 0));
            him.Pose(dt);
            first = Mathf.Min(first, him.Pose_.Hips.y - own.Touch("seat", out _).y);
            Teller.Take(him, who, t);
            t.has |= Told.Has.Tiger;
            own.Tell(t);
        }
        Told Like(float speed, float phase) => new Told { on = mid, onTurn = Quaternion.Euler(0, yaw, 0), onSpeed = way * speed, phase = phase };
        Front(0, 0, .02f); Front(0, 0, .02f);
        void Ghosts(float dt) { o.cat.Follow(t, true, dt); o.g.now.Between(t, t, 0, 1); o.g.Stand(dt, o.cat.transform); }
        void See(string name, Vector3 at, Vector3 to, float fov, int w = 800, int h = 600) => Shot(name, mid + Quaternion.Euler(0, yaw, 0) * at, mid + Quaternion.Euler(0, yaw, 0) * to, fov, w, h);
        Ghosts(.02f);
        him.Mount(null, -1);
        own.gameObject.SetActive(false);
        // he comes up to it, is told that he can, and gets on
        Vector3 beside = mid - way * .4f - Vector3.Cross(Vector3.up, way) * 1.5f;
        Stand(beside.x, beside.z, yaw);
        Physics.SyncTransforms();
        string said = who.TigerHint(out _);
        Need(said == "Ride with Axe 9", "no word that he can ride along: " + said);
        who.Climb(9, o.cat, o.g);
        int n = 0;
        for (; n < 240 && who.seat != Player.Seat.Sits; n++)
        {
            Ghosts(Fixed);
            if (!who.Rides)
            {
                World.Main.Fill(him.moves.At, him.moves);
                him.moves.Ask(Vector2.zero, yaw, 0, false, false, false, false, 0);
                who.Approach(him.moves, Fixed);
                if (!who.Rides)
                {
                    Vector3 was = him.moves.At;
                    him.moves.Step(Fixed); who.Keep(him.moves, was); him.flight.Read(him.moves);
                    him.transform.SetPositionAndRotation(him.moves.At, Quaternion.Euler(0, him.moves.Yaw, 0));
                }
            }
            if (who.Rides) { who.Steer(Vector2.zero, 0, false, Fixed); who.Goes_Along(); }
            him.Pose(Fixed); alive.Swing(Fixed);
            if (who.seat == Player.Seat.Up && n % 14 == 0) See($"98-both-up-{n:000}", new Vector3(-3.2f, 1.9f, -1.8f), new Vector3(0, 1.3f, 0), 40, 640, 480);
        }
        Need(who.seat == Player.Seat.Sits && who.Behind && him.mount == o.cat, $"he never gets on behind: {who.seat}");
        if (who.seat == Player.Seat.Sits)
        {
            var line_ = new System.Text.StringBuilder();
            float off_ = 0, worst = 0, heads = 9, sunk = 9; string when = "";
            foreach (var (speed, name) in new[] { (0f, "stands"), (1.4f, "walks"), (4f, "trots"), (9f, "gallops") })
                for (int k = 0; k < 8; k++)
                {
                    Front(speed, k / 8f, .05f);
                    him.Mount(null, -1); own.gameObject.SetActive(false);
                    Ghosts(.05f);
                    him.Mount(o.cat, -1, o.g); him.hop = 1;
                    who.Goes_Along();
                    him.Pose(.05f); him.Pose(.05f); alive.Swing(.05f);
                    if (k == 0) line_.Append($"{name} "); line_.Append($"{him.Pose_.Short * 1000:0}/{him.Pose_.Leans:0} ");
                    if (him.Pose_.Short > worst) { worst = him.Pose_.Short; when = name + " " + k; }
                    // how far his palms are from the front one's trunk, hips to chest
                    Vector3 low_ = o.g.Bone(0).position, up_ = o.g.Bone(2).position - low_;
                    for (int q = 0; q < 2; q++) { Vector3 palm = him.arms.Hands.Palm(q); off_ = Mathf.Max(off_, Vector3.Distance(palm, low_ + up_ * Mathf.Clamp01(Vector3.Dot(palm - low_, up_) / up_.sqrMagnitude))); }
                    heads = Mathf.Min(heads, Vector3.Distance(Ik.Find(him.model, "head").position, o.g.Head));
                    sunk = Mathf.Min(sunk, him.Pose_.Hips.y - o.cat.Touch("seat2", out _).y);
                    if (k % 4 == 0)
                    {
                        See($"98-both-{name}-{k}-side", new Vector3(-3.4f, 1.9f, .2f), new Vector3(0, 1.45f, 0), 36);
                        See($"98-both-{name}-{k}-near", new Vector3(-1.7f, 1.95f, .1f), new Vector3(0, 1.78f, .1f), 40);
                        See($"98-both-{name}-{k}-back", new Vector3(1.9f, 2.5f, -2.9f), new Vector3(0, 1.5f, .1f), 36);
                    }
                }
            See("98-both-hands", new Vector3(-1.5f, 2.0f, .7f), new Vector3(0, 1.75f, .1f), 40);
            See("98-both-above", new Vector3(0, 4.2f, -1.2f), new Vector3(0, 1.5f, 0), 34);
            Debug.Log("AXE both: short in mm / leaning, " + line_);
            Debug.Log($"AXE both: his hands give way by at most {worst * 1000:0} mm ({when}) and are at most {off_ * 1000:0} mm from the middle of the front one's trunk, their heads at least {heads * 100:0} cm apart, his hips {sunk * 1000:0} mm over the hide, the front one's {first * 1000:0}");
            Need(off_ < .32f, $"his hands come off the front one: {off_ * 1000:0} mm from the middle of him");
            Need(sunk > first - .02f, $"he sits {sunk * 1000:0} mm over the hide, the front one {first * 1000:0}");
            Need(heads > .3f, $"their heads are only {heads * 100:0} cm apart");
            Front(0, 0, .05f);
            him.Mount(null, -1); own.gameObject.SetActive(false);
            Ghosts(.02f);
            him.Mount(o.cat, -1, o.g); him.hop = 1; who.Goes_Along(); him.Pose(.05f);
            // what the others are told of him, and where they see him
            var told = new Told(); Teller.Take(him, who, told);
            o.cat.transform.position += way * 3; o.cat.Follow(Shifted(t, way * 3), true, .02f);
            var third = UnityEngine.Object.Instantiate(on.guestLike); third.gameObject.SetActive(true); third.Setup(him); third.now.Between(told, told, 0, 1);
            Vector3 hips = him.Pose_.Hips;
            third.Stand(.02f, o.cat.transform, o.cat.Touch("seat2", out _));
            Need((third.Bone(0).position - hips - way * 3).magnitude < .02f, $"others see him {(third.Bone(0).position - hips - way * 3).magnitude * 1000:0} mm off his seat");
            UnityEngine.Object.DestroyImmediate(third.gameObject);
            o.cat.Follow(t, true, .02f);
            Need(who.GetOff(), "he cannot get off behind");
            for (n = 0; n < 120 && who.seat != Player.Seat.None; n++) { Ghosts(Fixed); who.Steer(Vector2.zero, 0, false, Fixed); him.Pose(Fixed); }
            Need(who.seat == Player.Seat.None && !him.mount && !who.Behind, "he never gets off behind");
        }
        else him.Mount(null, -1);
        UnityEngine.Object.DestroyImmediate(o.g.gameObject); UnityEngine.Object.DestroyImmediate(o.cat.gameObject);
        on.others.Clear(); Online.Main = null; Player.Main = null;
        own.gameObject.SetActive(true);
        if (who.car) who.car.gameObject.SetActive(car__);
        Stand(0, 0, 0);
    }
    static Told Shifted(Told t, Vector3 by) { var s = new Told(); s.Between(t, t, 0, 1); s.on += by; return s; }
}
