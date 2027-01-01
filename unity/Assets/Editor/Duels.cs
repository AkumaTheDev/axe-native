using System;
using System.Collections.Generic;
using UnityEngine;

// Players shooting at each other: a hit is a hit and a miss a miss, what is sent is what the other one takes, and who has nothing left goes down.
static partial class Build
{
    static void Duels()
    {
        var on = UnityEngine.Object.FindFirstObjectByType<Online>();
        Online.Main = on; Player.Main = who;
        bool car__ = who.car && who.car.gameObject.activeSelf; if (who.car) who.car.gameObject.SetActive(false);
        var heard = new List<byte[]>();
        on.also = w => { var b = new byte[w.n]; Buffer.BlockCopy(w.b, 0, b, 0, w.n); heard.Add(b); };
        // the other one stands nine metres before him, as he himself stands
        Weapon(false);
        Stand(0, 0, 0); Play(30);
        var t = new Told(); Teller.Take(him, who, t);
        Vector3 off = new Vector3(0, 0, 9); off.y = H(0, 9) - H(0, 0);
        var o = on.Join(9, "Axe 9", "");
        o.g = UnityEngine.Object.Instantiate(on.guestLike); o.g.gameObject.SetActive(true); o.g.Setup(him);
        t.place += off; o.g.now.Between(t, t, 0, 1); o.g.Stand(.02f, null);

        // lines past him and through him
        Vector3 chest = o.g.Bone(2).position, head = o.g.Head + Vector3.up * .12f, knee = o.g.Bone(7).position, from = chest - Vector3.forward * 9;
        void At(string what, Vector3 to, bool hits, bool top)
        {
            var met = on.Met(from, (to - from).normalized, 40, 0, out var at, out int limb); bool skull = limb == Online.Skull;
            Need(met == o == hits && (!hits || skull == top && Vector3.Distance(at, to) < .5f), $"a shot at {what}: {(met == null ? "misses" : "hits")}{(skull ? " the head" : "")}, {Vector3.Distance(at, to):0.00} m from it");
        }
        At("his chest", chest, true, false); At("his head", head, true, true); At("his knee", knee, true, false);
        At("the air beside him", chest + Vector3.right * .55f, false, false); At("the air over him", head + Vector3.up * .5f, false, false); At("the air before his feet", o.g.Bone(8).position + Vector3.right * .6f, false, false);
        Need(on.Met(from, Vector3.forward, 5, 0, out _, out _) == null, "a shot hits him from further off than it goes");
        // the tightest: a limb end on, and one the line runs along
        Need(Online.Passes(Vector3.zero, Vector3.forward, 10, new Vector3(0, 0, 4), new Vector3(0, 0, 6), .1f, out float d) && Mathf.Abs(d - 3.9f) < .12f, $"a limb end on is met at {d:0.00}");

        // the rifle itself, as his thumb fires it
        him.Take(1); him.axe.GetComponent<Renderer>().enabled = false;
        void Aims(Vector3 to) { for (int i = 0; i < 3; i++) { Vector3 w = (to - who.cam.Pivot).normalized; who.cam.See(Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, -Mathf.Asin(w.y) * Mathf.Rad2Deg, true, 0); him.look = who.cam.Look; } }
        Aims(chest); Play(40, each: i => him.sim.Tick(false, true, false, 0, out _));
        Aims(chest);
        float off_ = Vector3.Angle(who.cam.Look, chest - who.cam.Pivot);
        Need(off_ < 1, $"the look is {off_:0.0} degrees off him");
        int shots_ = 0, hits_ = 0; float harm = 0; byte[] last = null;
        void Fires(int frames, Func<int, bool> trigger)
        {
            heard.Clear(); shots_ = hits_ = 0; harm = 0;
            for (int i = 0; i < frames; i++) { Time_(); who.marker.Run(trigger(i), true, false, 0, Fixed * 1.001f); who.marker.Fly(Fixed); }
            foreach (var b in heard) { if (b[1] == Online.Shoots) shots_++; if (b[1] == Online.Hurts) { hits_++; harm += b[4]; last = b; } }
        }
        void Time_() { who.shots.Tick(Fixed); }
        him.sim.mag = 30;
        Fires(60, i => true);
        Debug.Log($"AXE fight: the rifle fires {shots_} rounds at him, {hits_} hit, {harm:0} of harm");
        Need(shots_ >= 3 && hits_ >= shots_ * .6f, $"of {shots_} rounds aimed at him {hits_} hit");
        Shot("99-fight", him.transform.position + new Vector3(1.6f, 1.5f, -2.2f), chest, 42, 1280, 592);
        Aims(chest + Vector3.right * 2); him.sim.mag = 30;
        Fires(60, i => true);
        Need(shots_ >= 3 && hits_ == 0, $"of {shots_} rounds two metres beside him {hits_} hit");
        // a tree trunk, a wall: something solid between them saves him
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position = chest - Vector3.forward * 2; wall.transform.localScale = new Vector3(4, 4, .2f);
        Physics.SyncTransforms();
        Aims(chest); him.sim.mag = 30;
        Fires(60, i => true);
        Need(shots_ >= 3 && hits_ == 0, $"{hits_} of {shots_} rounds go through a wall");
        UnityEngine.Object.DestroyImmediate(wall); Physics.SyncTransforms();
        // paint does little, and never blood
        him.Take(0); him.sim.Draw(); Play(30, each: i => him.sim.Tick(false, true, false, 0, out _)); Aims(chest); him.sim.mag = 60;
        Fires(90, i => i < 50);
        Need(hits_ >= 2 && last != null && last[4] == 5 && last[5] == 0, $"{hits_} of {shots_} balls of paint hit him");

        // and the other way round: what he is told that others did to him
        var mode = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script;
        float High() => Ik.Find(him.model, "head").position.y - H(him.doll.Pelvis.position.x, him.doll.Pelvis.position.z);
        // the same as the other phones draw it
        float Seen_() { Teller.Take(him, who, t); o.g.now.Between(t, t, 0, 1); o.g.Stand(Fixed, null); return Vector3.Distance(o.g.Bone(5).position, Ik.Find(him.model, "head").position); }
        Weapon(false); Stand(0, 0, 0); Play(20);
        o.g.Stand(.02f, null);
        var w_ = new Wire(64);
        void Told_(Action<Wire> rest, int kind) { w_.Clear(); w_.Byte(2); w_.Short(9); w_.Byte(kind); rest(w_); var b = new byte[w_.n]; Buffer.BlockCopy(w_.b, 0, b, 0, w_.n); on.Hear(new Line.Said { b = b }); }
        void Hurts_(int whom, int much, int limb = 0) => Told_(w => { w.Short(whom); w.Byte(much); w.Byte(1); w.Near(Vector3.up * .2f); w.Part(0, 1); w.Part(0, 1); w.Part(-1, 1); w.Byte(limb); }, Online.Hurts);
        Need(who.Health == Player.Whole, $"he starts with {who.Health}");
        // the other one pushes the button of some lights: what is sent is what is understood
        {
            var tar = World.Main.tarmac; heard.Clear(); Tarmac.Main = tar;
            on.Pushed(false, 7, -4, 12.34f);
            var lit = tar.SpotOf(false, 7, -4); lit.man = lit.before = lit.asked = -1e9;
            byte[] said_ = heard[heard.Count - 1];
            Told_(w => { for (int i = 2; i < said_.Length; i++) w.Byte(said_[i]); }, Online.Pushes);
            double wait = lit.man - Tarmac.Clock;
            Need(said_[1] == Online.Pushes && wait > -1 && wait < 26, $"told of a push, the lights of the crossroads change in {wait:0.0} s");
        }
        Hurts_(on.Me + 77, 18);
        Need(who.Health == Player.Whole, "what hits another one hurts him");
        // one round: he reels and comes up again
        Vector3 up_ = Ik.Find(him.model, "head").position;
        Hurts_(on.Me, 18);
        Need(Mathf.Abs(who.Health - 82) < .01f && !him.Down && him.Reels > 0, $"after a round he has {who.Health} left, reels {him.Reels:0.00}");
        float bent = 0;
        for (int i = 0; i < 60; i++) { him.Pose(Fixed); bent = Mathf.Max(bent, Vector3.Distance(up_, Ik.Find(him.model, "head").position)); if (i == 12) Shot("99-reels", him.transform.position + new Vector3(1.5f, 1.1f, 1.3f), him.transform.position + Vector3.up * .7f, 42, 960, 592); }
        float back = Vector3.Distance(up_, Ik.Find(him.model, "head").position);
        Need(bent > .05f && back < .03f, $"hit he bends {bent * 1000:0} mm and comes back to {back * 1000:0} mm");
        foreach (var (gun, name) in new[] { (0, "paint"), (1, "a round"), (2, "a rocket") })
            Told_(w => { w.Byte(gun); w.Byte(1); w.Place(o.g.Bone(19).position); w.Place(him.transform.position + new Vector3(3, 0, 1)); }, Online.Shoots);
        Need(who.shots.Flying == 1, "another one's rocket is not seen");
        for (int i = 0; i < 90; i++) { who.shots.Tick(Fixed); who.marker.Fly(Fixed); }
        // two more at once: down he goes, alive, and each round throws the limb it hits
        who.Mend(1.2f); Hurts_(on.Me, 18); Need(!him.Down, "one round after a pause brings him down");
        Hurts_(on.Me, 18);
        Need(him.Down && !him.Dead && Mathf.Abs(who.Health - 46) < .01f, $"two rounds at once leave him {(him.Down ? "down" : "up")} with {who.Health}");
        for (int i = 0; i < 70; i++) { him.Step(false); Physics.Simulate(Fixed); him.Pose(Fixed); }
        Need(High() < .5f, $"down his head is {High():0.00} m over the ground");
        Shot("99-down", him.doll.Pelvis.position + new Vector3(1.5f, 1.2f, 1.3f), him.doll.Pelvis.position, 42, 960, 592);
        string went = "", lies_ = "";
        for (int limb = 0; limb < Online.Limbs.Length; limb++)
        {
            var part = him.doll.parts[Online.Limbs[limb]].body;
            Vector3 was = part.linearVelocity;
            // (from the side, whichever way it lies: along its own length its joint holds it, and nothing could throw it)
            Vector3 along_ = part.rotation * Vector3.up, from_ = Vector3.Cross(along_, Vector3.up);
            from_ = from_.sqrMagnitude < .05f ? Vector3.back : from_.normalized;
            lies_ += $" {Mathf.Abs(Vector3.Dot(along_, Vector3.back)):0.00}";
            him.Struck(limb, part.worldCenterOfMass + Vector3.up * .05f, from_);
            Need((part.linearVelocity - was).magnitude > .3f, $"a round in his {Online.Limbs[limb]} moves it by {(part.linearVelocity - was).magnitude:0.0} m/s");
            Vector3 lay_ = part.position; float gone = 0;
            for (int i = 0; i < 20; i++) { him.Step(false); Physics.Simulate(Fixed); him.Pose(Fixed); gone = Mathf.Max(gone, Vector3.Distance(part.position, lay_)); }
            went += $" {Online.Limbs[limb]} {gone * 1000:0}";
            Need(gone > .004f, $"a round in his {Online.Limbs[limb]} moves it only {gone * 1000:0} mm");
        }
        Debug.Log($"AXE fight: lying, each limb goes this far when it is hit (mm):{went}; how much they lie along the way north:{lies_}");
        Hurts_(on.Me, 18, 3); Hurts_(on.Me, 18, 1);
        Need(Mathf.Abs(who.Health - 10) < .01f && !him.Dead, $"lying he has {who.Health} left");
        heard.Clear();
        Hurts_(on.Me, 18);
        Need(him.Down && him.Dead && who.Health <= 0, $"with {who.Health} left he stays on his feet");
        Need(heard.Exists(b => b[1] == Online.Falls && b[2] == 9) && on.News == "Axe 9 took down you", "nobody is told who took him down: " + on.News);
        Hurts_(on.Me, 18);
        bool up = false;
        int lay = 0;
        for (int i = 0; i < 1200 && !up; i++)
        {
            up = him.Step(true); Physics.Simulate(Fixed); him.Pose(Fixed);
            if (him.Dead) lay++;
            if (i == 120)
            {
                Need(High() < .5f, $"dead his head is {High():0.00} m over the ground");
                float off2 = Seen_(); Need(off2 < .01f, $"another phone draws him {off2 * 1000:0} mm from where he lies");
            }
            if (i == 120) Shot("99-dead", him.doll.Pelvis.position + new Vector3(1.6f, 1.5f, 1.4f), him.doll.Pelvis.position, 44, 960, 592);
        }
        Need(lay >= Body.Lies - 2, $"dead he lies only {lay / 60f:0.0} s");
        Need(up, "he does not get up again");
        if (up) { him.Stand(out var on2, out float yaw2); him.moves.Place(on2, yaw2); }
        Play(40); Need(High() > .6f, $"up again his head is {High():0.00} m over the ground");
        who.Up_();
        Need(up && who.Health == Player.Whole, $"up again he has {who.Health}");
        Hurts_(on.Me, 50);
        Need(who.Health == Player.Whole, "he is hurt again before he can look round");
        who.Mend(3.1f); Hurts_(on.Me, 30);
        Need(Mathf.Abs(who.Health - 70) < .01f, $"three seconds later he can still not be hurt: {who.Health}");
        who.Mend(3); Need(Mathf.Abs(who.Health - 70) < .01f, "he mends at once");
        for (int i = 0; i < 80; i++) who.Mend(.1f);
        Need(who.Health == Player.Whole, $"after a quiet while he has only {who.Health}");
        Physics.simulationMode = mode;
        on.also = null;
        UnityEngine.Object.DestroyImmediate(o.g.gameObject);
        on.others.Clear(); Online.Main = null; Player.Main = null;
        if (who.car) who.car.gameObject.SetActive(car__);
        Weapon(false); Stand(0, 0, 0); Play(20);
    }
}
