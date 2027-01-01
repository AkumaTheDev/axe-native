using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Playing together, what can be checked without a second phone: the messages come out as they went in, and somebody else moves evenly over a
// line that is late, bunched and full of holes.
static partial class Build
{
    static void Lines() { Said_(); Calls(); Meet(); Along(); Both(); Duels(); Garage(); }

    // the line itself against a small server here: the greeting, words and bytes both ways, a message in two pieces, and the end
    static void Calls()
    {
        var l = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        l.Start();
        string asked = null; var heard = new List<(int kind, byte[] b)>();
        var server = System.Threading.Tasks.Task.Run(() =>
        {
            using var c = l.AcceptTcpClient(); c.NoDelay = true;
            var s = c.GetStream();
            int Get() { int v = s.ReadByte(); if (v < 0) throw new Exception("gone"); return v; }
            var text = new System.Text.StringBuilder();
            while (!text.ToString().EndsWith("\r\n\r\n")) text.Append((char)Get());
            asked = text.ToString();
            string key = asked.Split(new[] { "Sec-WebSocket-Key: " }, StringSplitOptions.None)[1].Split('\r')[0];
            string good = Convert.ToBase64String(System.Security.Cryptography.SHA1.Create().ComputeHash(System.Text.Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
            void Put(params byte[] b) { s.Write(b, 0, b.Length); s.Flush(); }
            Put(System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nSec-WebSocket-Accept: " + good + "\r\n\r\n"));
            Put(0x81, 2, (byte)'h', (byte)'i');
            Put(0x02, 2, 1, 2); Put(0x80, 1, 3);
            var big = new byte[304]; big[0] = 0x82; big[1] = 126; big[2] = 1; big[3] = 44; for (int i = 4; i < 304; i++) big[i] = (byte)i; Put(big);
            for (int k = 0; k < 3; k++)
            {
                int kind = Get() & 15, n = Get() & 127; if (n == 126) n = Get() << 8 | Get();
                var mask = new[] { Get(), Get(), Get(), Get() };
                var b = new byte[n]; for (int i = 0; i < n; i++) b[i] = (byte)(Get() ^ mask[i & 3]);
                lock (heard) heard.Add((kind, b));
            }
            Put(0x88, 2, 0x10, 0x01);
        });
        var line = new Line("127.0.0.1", ((System.Net.IPEndPoint)l.LocalEndpoint).Port, false, "/in?v=1&name=a");
        bool Until(Func<bool> f) { var w = System.Diagnostics.Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 4000) { if (f()) return true; System.Threading.Thread.Sleep(2); } return false; }
        Need(Until(() => line.Now == Line.Is.Open), "the line does not open: " + line.Trouble);
        Need(Until(() => line.came.Count == 3), $"{line.came.Count} of 3 messages came");
        line.came.TryDequeue(out var a); line.came.TryDequeue(out var b_); line.came.TryDequeue(out var c_);
        Need(a.words && a.b.Length == 2 && !b_.words && b_.b.SequenceEqual(new byte[] { 1, 2, 3 }) && c_.b.Length == 300 && c_.b[299] == 47, "what came over the line is not what was sent");
        line.Words("hello"); line.Bytes(new byte[] { 2, 9 }, 2);
        Until(() => { lock (heard) return heard.Count == 2; });
        line.State(new byte[200], 200);
        Need(Until(() => line.Now == Line.Is.Shut) && line.Why == 4097, $"the end of the line is not noticed ({line.Why}, {line.Trouble})");
        Need(heard.Count == 3 && heard[0].kind == 1 && heard[1].b[1] == 9 && heard[2].b.Length == 200, "the server does not hear it right");
        l.Stop();
        Debug.Log($"AXE online: the line opens, carries {heard.Count} messages out and 3 in, and ends with {line.Why}; asked: {asked?.Split('\r')[0]}");
    }

    // another player made from what this one's phone would send: every bone beside his own, and pictures
    static void Meet()
    {
        var on = UnityEngine.Object.FindFirstObjectByType<Online>();
        var sender = new GameObject("Sender").AddComponent<Sender>(); sender.online = on;
        var o = on.Join(7, "Axe 7", ""); var two = on.Join(8, "Axe 8", "");
        var w = new Wire(400); double now = 1000;
        void Tell(Online.Other to, Vector3 by, Action<Told> more = null)
        {
            var t = new Told();
            sender.Take(who, t, now);
            t.place += by; t.on += by; more?.Invoke(t);
            w.Clear(); t.Write(w);
            on.Moment(to, w.b, 1, w.n - 1, now + .03);
        }
        float Apart(Online.Other to, Vector3 by)
        {
            float worst = 0;
            for (int i = 0; i < Told.Bones.Length; i++) worst = Mathf.Max(worst, Vector3.Distance(Ik.Find(him.model, Told.Bones[i]).position + by, to.g.Bone(i).position));
            return worst;
        }
        Vector3 by = Vector3.right * 1.5f;
        int at = 0;
        foreach (string does in new[] { "stands", "runs", "aims" })
        {
            Weapon(does == "aims");
            Stand(0, 0, 0);
            Play(does == "stands" ? 30 : 45, does == "runs" ? 1 : 0, does == "runs");
            Tell(o, by); on.Show(now + .2, 1 / 60f); now += .5;
            o.g.alive.Swing(1 / 60f);
            // (what is shown is carried on at his speed from the last moment: that much is taken off again)
            Vector3 on_ = o.Now.place - who.transform.position;
            float off = Apart(o, on_);
            Debug.Log($"AXE online: another who {does}: his bones are off by {off * 1000:0.0} mm at most, holds {o.Now.item}");
            Need(off < .012f, $"another who {does} stands otherwise than he does: {off * 1000:0} mm");
            Vector3 mid = him.transform.position + by / 2;
            Shot($"95-two-{at++}-{does}", mid + him.transform.rotation * new Vector3(-.9f, 1.3f, -2.9f), mid + Vector3.up * .8f, 44, 1200, 760);
        }
        // the car and the tiger of two others, as their phones tell of them
        Weapon(false); Stand(0, 0, 0); Play(10);
        Vector3 here = him.transform.position;
        for (int k = 0; k < 30; k++)
        {
            Tell(o, new Vector3(-4, 0, 3), t => { t.has = Told.Has.Tiger; t.on = here + new Vector3(-3, 0, 2.5f); t.on.y = Land.H(t.on.x, t.on.z); t.onTurn = Quaternion.Euler(0, 130, 0); t.onSpeed = Vector3.zero; t.phase = 0; t.idle = k / 60f; });
            if (on.carLike) Tell(two, new Vector3(6, 0, 3), t => { t.has = Told.Has.Car; t.on = here + new Vector3(3, 0, 5); t.on.y = Land.H(t.on.x, t.on.z) + .6f; t.onTurn = Quaternion.Euler(0, 210, 0); t.onSpeed = Vector3.zero; t.steer = .5f; t.revs = 900; t.open = 1; });
            on.Show(now + .2, 1 / 60f); now += .05;
            if (two.car) two.car.Show(1 / 60f);
        }
        Need(o.cat && o.cat.gameObject.activeSelf && Tiger.Main != o.cat && Vector3.Distance(o.cat.At, o.Now.on) < .01f, "the other one's tiger is not where he says");
        Need(!on.carLike || two.car && two.car.Open(Car.Part.DriverDoor) && Car.Main != two.car, "the other one's car does not stand as he says");
        Shot("95-others", here + new Vector3(.5f, 2.2f, -5.5f), here + new Vector3(.5f, .6f, 3), 58, 1500, 800);
        on.Show(now + 20, 1 / 60f);
        // (the tiger he had got off stays where he left it: Garage.cs)
        Need(!o.g.Shown && o.cat.gameObject.activeSelf, "who is heard of no more is still there, or what he left standing is not");
        foreach (var x in new[] { o, two }) { UnityEngine.Object.DestroyImmediate(x.g.gameObject); if (x.car) UnityEngine.Object.DestroyImmediate(x.car.gameObject); if (x.cat) UnityEngine.Object.DestroyImmediate(x.cat.gameObject); }
        on.others.Clear();
        UnityEngine.Object.DestroyImmediate(sender.gameObject);
    }

    static void Said_()
    {
        var rnd = new System.Random(4);
        float R(float most) => (float)(rnd.NextDouble() * 2 - 1) * most;
        Quaternion Q() => new Quaternion(R(1), R(1), R(1), R(1)).normalized;
        float turnOff = 0, placeOff = 0; int size = 0;
        var w = new Wire(512); var r = new Wire(1);
        for (int k = 0; k < 400; k++)
        {
            var a = new Told { at = (uint)rnd.Next(), place = new Vector3(R(4000), R(300), R(4000)), speed = new Vector3(R(60), R(60), R(60)), yaw = R(180), item = k % 8, health = k % 101, hips = new Vector3(R(3), R(3), R(3)), held = Q(), heldAt = new Vector3(R(1), R(1), R(1)),
                has = k % 3 == 0 ? Told.Has.Car | Told.Has.Rides : k % 3 == 1 ? Told.Has.Tiger | Told.Has.Jet : 0, on = new Vector3(R(4000), R(300), R(4000)), onTurn = Q(), steer = R(1), revs = 4000 + R(3000), act = k % 5, open = k % 64, phase = .5f + R(.5f) };
            for (int i = 0; i < a.turn.Length; i++) a.turn[i] = Q();
            for (int i = 0; i < a.fingers.Length; i++) a.fingers[i] = .5f + R(.5f);
            w.Clear(); a.Write(w); size = Mathf.Max(size, w.n);
            var b = new Told();
            r.Read(w.b, 1, w.n - 1);
            Need(b.Read(r) && r.n == w.n, "a message does not come out whole");
            Need(b.at == a.at && b.has == a.has && b.item == a.item && b.health == a.health && ((a.has & Told.Has.Car) == 0 || b.open == a.open), "a message comes out as another");
            placeOff = Mathf.Max(placeOff, (a.place - b.place).magnitude, (a.hips - b.hips).magnitude);
            for (int i = 0; i < a.turn.Length; i++) { var x = a.turn[i]; var y = b.turn[i]; float s = Mathf.Sign(Quaternion.Dot(x, y)); turnOff = Mathf.Max(turnOff, new Vector4(x.x - y.x * s, x.y - y.y * s, x.z - y.z * s, x.w - y.w * s).magnitude * 2 * Mathf.Rad2Deg); }
            r.Read(w.b, 1, rnd.Next(w.n - 1));
            Need(!new Told().Read(r), "a message cut short is taken for a whole one");
        }
        Debug.Log($"AXE online: a moment is {size} bytes at most, off by {placeOff * 1000:0.0} mm and {turnOff:0.000} degrees");
        Need(size < 260 && placeOff < .0015f && turnOff < .02f, $"the messages lose too much: {size} bytes, {placeOff * 1000:0.0} mm, {turnOff:0.000} degrees");

        // somebody runs a winding way, and drives it at 30 m/s; what we see beside where he was, and how evenly he moves
        foreach (var (name, pace, shake, lost, most) in new[] { ("a good line", 7f, .008f, 0f, .12f), ("a phone line", 7f, .045f, .02f, .24f), ("a bad line", 7f, .12f, .06f, .4f), ("a car on a phone line", 30f, .045f, .02f, .24f) })
        {
            Vector3 Way(double t) => new Vector3((float)(pace * t), 0, 6 * Mathf.Sin((float)t * pace / 14));
            Vector3 Fast(double t) => new Vector3(pace, 0, 6 * pace / 14 * Mathf.Cos((float)t * pace / 14));
            var p = new Playback(); var see = new Told();
            var come = new List<(double when, double at)>();
            double free = 0;
            for (double t = 0; t < 40; t += .05)
            {
                if (rnd.NextDouble() < lost) free = Math.Max(free, t + .2);   // a hole: this and all after it wait for it to be sent again
                double when = Math.Max(free, t + .04 + Math.Pow(rnd.NextDouble(), 3) * shake * 2); free = when;
                come.Add((when, t));
            }
            int next = 0; Vector3 had = Vector3.zero, step = Vector3.zero;
            float behind = 0, jolt = 0, off = 0, n = 0, backs = 0;
            for (double now = .5; now < 40; now += 1 / 60.0)
            {
                while (next < come.Count && come[next].when <= now) { var t = come[next++].at; var m = p.Next(); m.at = (uint)Math.Round(t * 1000) + 777000; m.place = Way(t); m.speed = Fast(t); p.Took(now); }
                if (!p.Show(now, 1 / 60f, .05f, see)) continue;
                Vector3 s = see.place - had;
                if (now > 5)
                {
                    float d = (Way(now) - see.place).x / pace; behind += d; n++;
                    off = Mathf.Max(off, Mathf.Abs(see.place.z - Way(see.place.x / pace).z));
                    jolt = Mathf.Max(jolt, (s - step).magnitude / (pace / 60)); if (s.x < -.001f) backs++;
                }
                had = see.place; step = s;
            }
            Debug.Log($"AXE online: {name}: seen {behind / n * 1000:0} ms late, off his way by {off * 100:0} cm at most, a picture's step changes by {jolt * 100:0}% at most, {backs} times backwards");
            Need(behind / n < most && backs == 0 && off < .35f && jolt < .7f, $"over {name} he is seen {behind / n * 1000:0} ms late, {off * 100:0} cm off his way, {backs} times backwards");
        }
    }
}
