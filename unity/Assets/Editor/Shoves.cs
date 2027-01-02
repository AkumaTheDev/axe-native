using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// He rides the tiger into things and keeps pushing: a wall straight and askew, a corner, a trunk, the car from all sides, a bank. It has to
// come to rest there. How much its head shakes is measured from one picture to the next, and the camera with it.
public static partial class Build
{
    struct Shake { public float mean, most, turns, speed, high, eye; }

    static Shake Push(float seconds, float stick, bool uneven, out string log)
    {
        var head = cat.bones.First(b => b.name == "c_head_00");
        var at = new List<Vector3>(); var way = new List<Vector3>(); var pace = new List<float>(); var high = new List<float>(); var eyes = new List<Vector3>(); var took = new List<float>();
        var said = new System.Text.StringBuilder();
        int all = Mathf.RoundToInt(seconds * 50);
        for (int i = 0; i < all; i++)
        {
            // as on a phone: not every picture takes equally long
            float dt = uneven ? (i % 3 == 0 ? .029f : i % 3 == 1 ? .017f : .021f) : .02f;
            World.Main.Fill(cat.At, him.moves);
            him.look = Quaternion.Euler(6, face, 0) * Vector3.forward;
            who.Steer(new Vector2(0, stick), face, false, dt);
            Physics.SyncTransforms();
            him.Pose(dt);
            view.See(face, 9, false, dt);
            if (i < all / 2) continue;
            took.Add(dt); at.Add(head.position); way.Add(head.forward); pace.Add(cat.Speed); high.Add(cat.At.y); eyes.Add(view.transform.position);
            if (at.Count <= 10) said.Append($" [{cat.Speed:0.00} {cat.At.x % 100:0.000} {cat.At.y:0.000} {cat.At.z % 100:0.000} {cat.Yaw:0.0}]");
        }
        if (at.Count < 3) { log = ""; return default; }
        var s = new Shake { speed = pace.Max() - pace.Min(), high = high.Max() - high.Min() };
        int n = 0;
        for (int i = 2; i < at.Count; i++)
        {
            // by how much its way changes, as if each picture took a fiftieth of a second
            float Jerk(List<Vector3> p) => ((p[i] - p[i - 1]) / took[i] - (p[i - 1] - p[i - 2]) / took[i - 1]).magnitude * 20;
            float j = Jerk(at);
            s.mean += j; s.most = Mathf.Max(s.most, j);
            s.eye += Jerk(eyes);
            Vector3 a = way[i] - way[i - 1], b = way[i - 1] - way[i - 2];
            if (a.magnitude > .004f && b.magnitude > .004f && Vector3.Dot(a, b) < 0) s.turns++;
            n++;
        }
        s.mean /= n; s.eye /= n;
        log = said.ToString();
        return s;
    }

    static void Shoved()
    {
        Weapon(false);
        view = eye.GetComponent<FollowCam>();
        cat = who.tiger;
        cat.Setup();
        Player.Main = who;
        var (lane, yaw) = Lane(33, 1.6f);
        Vector3 ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        Set(lane, yaw, new Vector3(-1.2f, 0, 0), 0);
        Climb();
        view.See(yaw, 9, false, 0);

        // (rests: it comes to a stand there; else it goes along it, with the ups and downs of its walk)
        void Try(string what, float stick, Action make, bool still = true, bool rests = true)
        {
            foreach (bool uneven in new[] { false, true })
            {
                Set2(lane, yaw);
                make?.Invoke();
                Physics.SyncTransforms();
                view.See(yaw, 9, false, 0);
                var s = Push(3.2f, stick, uneven, out string log);
                float into = Into();
                Debug.Log($"AXE shove, {what}{(uneven ? ", uneven" : "")}: head {s.mean:0.0} mm from picture to picture, {s.most:0} at most, turns back {s.turns} times; pace {s.speed:0.00}, height {s.high * 1000:0} mm, camera {s.eye:0.0} mm, {into * 1000:0} mm in it;{log}");
                if (!still) { Clear_(); continue; }
                // (a third of a millimetre is its breath, however often that turns back.
                // What slips past it gallops on: that alone is 13 mm on level ground, 21 over humps. The old shaking turned back 30 times)
                Need(s.mean < (rests ? 1.5f : 25) && (!rests || s.most < 14) && (s.turns < (rests ? 5 : 14) || rests && s.mean < .3f && s.most < 3) && (!rests || s.speed < .02f), $"the tiger's head shakes against {what}: {s.mean:0.0} mm, {s.most:0} at most, back {s.turns} times");
                Need(s.eye < (rests ? 1 : 18), $"the camera shakes against {what}: {s.eye:0.0} mm");
                Need(into < .06f, $"the tiger is {into * 1000:0} mm in {what}");
                Clear_();
            }
        }
        Vector3 mid = new Vector3(lane.x, H(lane.x, lane.z), lane.z);
        Try("nothing, standing", 0, null, false);
        Try("nothing, walking", .4f, null, false);
        Try("nothing, running", 1, null, false);
        Try("a wall", 1, () => Wall(mid, yaw, 4));
        Try("a wall, slowly", .4f, () => Wall(mid, yaw, 2.4f));
        Try("a wall askew", 1, () => { Wall(mid, yaw + 25, 4, 20); }, true, false);
        Try("a corner", 1, () => { Wall(mid, yaw + 45, 3); Wall(mid, yaw - 45, 3); });
        Try("a trunk", 1, () => Pole(mid + ahead * 4));
        Try("a trunk, a little beside it", 1, () => Pole(mid + ahead * 4 + Vector3.Cross(Vector3.up, ahead) * .3f), true, false);
        if (who.car)
        {
            bool on = who.car.gameObject.activeSelf;
            Vector3 was = who.car.transform.position; float turned = who.car.Yaw;
            who.car.gameObject.SetActive(true);
            who.car.Setup();
            foreach (int a in new[] { 0, 90, 180, 40, 115 })
                Try($"the car at {a}", 1, () => { Vector3 p = mid + ahead * 6; who.car.Place(new Vector3(p.x, H(p.x, p.z), p.z), yaw + a); }, true, a % 90 == 0);
            who.car.Place(was, turned);
            who.car.gameObject.SetActive(on);
        }
        // held up by a wall he can still turn it away and ride off
        Set2(lane, yaw);
        Wall(mid, yaw, 3);
        Push(1.5f, 1, true, out _);
        for (int i = 0; i < 150; i++) { face += i < 60 ? 2.5f : 0; Push(.02f, 1, false, out _); }
        float off = Vector3.ProjectOnPlane(cat.At - mid, Vector3.up).magnitude;
        Debug.Log($"AXE shove: turned away from the wall it is {off:0.0} m from where it began, turned {Mathf.DeltaAngle(yaw, cat.Yaw):0}");
        Need(off > 5 && Mathf.Abs(Mathf.DeltaAngle(yaw + 150, cat.Yaw)) < 25, $"it does not get away from a wall: {off:0.0} m, turned {Mathf.DeltaAngle(yaw, cat.Yaw):0}");
        Clear_();
        Set2(lane, yaw);
        Alight();
        view.See(0, 9, false, 0);
        Player.Main = null;
        Stand(0, 0, 0); Play(20);
    }
}
