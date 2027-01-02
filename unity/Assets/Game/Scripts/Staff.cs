using UnityEngine;

// The three behind the desk at Zabubus. They keep an eye on whoever comes in, wave, and when he stands at the desk with his hands empty
// the nearest of them fetches a box from the pile behind and slides it over to him.
public class Staff : MonoBehaviour
{
    // the desk's own axes (Sites.cs): x along it, z from the customer's side to theirs, y up from the floor
    public Transform desk;
    public Person[] people;
    public float[] posts;
    // who has a chair sits in it at a laptop; the others stand, and serve
    public Transform[] chairs, laptops;
    // whether boxes are handed over here; and where they walk: behind themselves, round the end of the desk, before it
    public bool sells = true;
    public float lane = Lane, gap = Gap, leave = Leave;
    public const float Sit = 13.20f, Beside = .43f;
    public const float Top = .75f, Post = 13.15f, Lane = 13.8f, PileX = 5.35f, PileZ = 14.42f, Front = 12.07f;
    const float Pick = PileZ - .43f, Gap = 6.3f, Handed = 12.27f, First = 12.72f, Leave = 11.65f;
    const float Awake = 45;

    public enum Job { None, Fetch, Take, Bring, Set, Slide, Done }
    public Job job { get; private set; }
    public Person server { get; private set; }
    public Delivery.Crate crate { get; private set; }
    float clock, waiting, waved = 99, spotX, atPile;
    readonly float[] glance = new float[8], glanceIn = new float[8];
    readonly bool[] lay = new bool[8];
    Vector3 from;
    Quaternion fromTurn;
    Player player;
    Delivery boxes;

    Vector3 W(float x, float y, float z) => desk.TransformPoint(new Vector3(x, y, z));
    Vector3 L(Vector3 p) => desk.InverseTransformPoint(p);
    // facing the customers, and facing the wall behind
    float Out => Quaternion.LookRotation(-desk.forward).eulerAngles.y;
    float In => desk.eulerAngles.y;

    void Update() { Tick(Time.deltaTime); }
    void LateUpdate() { Show(Time.deltaTime); }

    bool Near => player && (player.transform.position - desk.position).sqrMagnitude < Awake * Awake;

    public void Tick(float dt)
    {
        if (!player) player = FindAnyObjectByType<Player>();
        if (!Near) return;
        boxes = player.boxes;
        for (int i = 0; i < people.Length; i++) people[i].Setup(desk.position.y);
        dt = Mathf.Min(dt, 1f / 20);
        Vector3 him = player.transform.position, at = L(him);
        waved += dt;
        for (int i = 0; i < people.Length; i++)
        {
            var p = people[i];
            if (p.Down) { lay[i] = true; continue; }
            // (who comes back another day is in his chair already)
            if (lay[i]) { lay[i] = false; if (!chairs[i] || new Vector2(p.At.x - chairs[i].position.x, p.At.z - chairs[i].position.z).magnitude > .02f) Home(p, i); }
            if (chairs[i] && !p.Sits && p.There)
            {
                Vector3 to = L(p.At) - L(chairs[i].position);
                to.y = 0;
                if (to.magnitude < .12f) p.Sit(chairs[i], laptops[i], true);
                else if (Mathf.Abs(to.x - Beside) < .08f && Mathf.Abs(to.z) < .08f) p.Sit(chairs[i], laptops[i], false);
                else Home(p, i);
            }
            Watch(p, i, him, dt);
            // he does not walk into the customer who came round the desk
            Vector3 d = him - p.At;
            d.y = 0;
            p.Step(dt, d.magnitude < .62f && Vector3.Dot(d, Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward) > .2f);
        }
        // somebody comes up to the desk
        if (waved > 25 && at.z > 8.6f && at.z < Front && at.x > .5f && at.x < 7 && job == Job.None && !player.body.Down)
        {
            var p = Greets(at.x);
            if (p && p.There) { p.Wave(); waved = 0; }
        }
        if (sells) Serve(at, dt);
    }

    public void Show(float dt)
    {
        if (!Near) return;
        foreach (var p in people) p.Pose(dt);
    }

    // whoever is nearest waves, sitting or standing
    Person Greets(float x)
    {
        Person best = null;
        float least = 99;
        foreach (var p in people) if (p.Ready && !p.Down) { float d = Mathf.Abs(L(p.At).x - x); if (d < least) { least = d; best = p; } }
        return best;
    }

    Person Closest(float x)
    {
        Person best = null;
        float least = 99;
        foreach (var p in people) if (p.Ready && !p.Down && !p.Sits && !chairs[System.Array.IndexOf(people, p)]) { float d = Mathf.Abs(L(p.At).x - x); if (d < least) { least = d; best = p; } }
        return best;
    }

    void Home(Person p, int i)
    {
        Vector3 at = L(p.At);
        if (chairs[i])
        {
            // round behind the chair to its side
            float x = posts[i] + Beside;
            if (at.z < Post - .25f) p.Go(Out, W(at.x, 0, leave), W(gap, 0, leave), W(gap, 0, lane), W(x, 0, lane), W(x, 0, Sit));
            else p.Go(Out, W(Mathf.Abs(at.x - posts[i]) < .4f ? x : at.x, 0, at.z), W(x, 0, lane), W(x, 0, Sit));
            return;
        }
        if (new Vector2(at.x - posts[i], at.z - Post).magnitude < .3f) p.Go(Out, W(posts[i], 0, Post));
        else if (at.z < Post - .25f) p.Go(Out, W(at.x, 0, leave), W(gap, 0, leave), W(gap, 0, lane), W(posts[i], 0, lane), W(posts[i], 0, Post));
        else p.Go(Out, W(posts[i], 0, lane), W(posts[i], 0, Post));
    }

    void Watch(Person p, int i, Vector3 him, float dt)
    {
        if (p == server && job is Job.Fetch or Job.Take) { p.look = p == server ? crate.t.position : null; return; }
        // at work he looks up for who comes close
        if (p.Sits && p.AtWork && p.Typing > .5f && (player.body.Down || (him - p.At).magnitude > 2.6f)) { p.look = p.Screen; return; }
        if (!player.body.Down && (him - p.At).magnitude < 5.5f) { p.look = him + Vector3.up * 1.15f; return; }
        if ((glanceIn[i] -= dt) < 0) { glanceIn[i] = Random.Range(2.5f, 7f); glance[i] = Random.value < .4f ? 0 : Random.Range(-45f, 45f); }
        p.look = p.At + Quaternion.Euler(0, p.Yaw + glance[i], 0) * Vector3.forward * 4 + Vector3.up * 1.05f;
    }

    // a box already waits on the desk
    bool Waits()
    {
        foreach (var c in boxes.all) { Vector3 p = L(c.t.position); if (!c.done && c.slot < 0 && c != crate && p.y > Top * .9f && p.y < 1.6f && p.x > 1 && p.x < 6 && p.z > 11.9f && p.z < 13) return true; }
        return false;
    }

    void Serve(Vector3 at, float dt)
    {
        clock += dt;
        if (job != Job.None && (server.Down || !crate.t)) { if (crate.t) boxes.Give(crate); End(); return; }
        switch (job)
        {
            case Job.None:
                bool asks = at.z > Front - 1 && at.z < Front && at.x > 2.2f && at.x < 5.4f && !player.body.Down && !player.Rides && !player.body.flight.Airborne && boxes.Held == null && !boxes.On && !Waits();
                waiting = asks ? waiting + dt : 0;
                if (waiting < .7f) return;
                Delivery.Crate best = null;
                foreach (var c in boxes.all) if (c.slot >= 3 && c.slot < Delivery.Six && (best == null || c.t.position.y > best.t.position.y)) best = c;
                var who = Closest(at.x);
                if (best == null || !who || !who.There) return;
                crate = best;
                server = who;
                spotX = Mathf.Clamp(at.x, 3.4f, 4.0f);
                atPile = L(crate.t.position).x;
                who.Go(In, W(L(who.At).x, 0, Lane), W(atPile, 0, Pick));
                Next(Job.Fetch);
                return;
            case Job.Fetch:
                if (server.There) { boxes.Take(crate); server.box = crate.t; from = crate.t.position; fromTurn = crate.t.rotation; Next(Job.Take); }
                return;
            case Job.Take:
                server.grip = Mathf.Clamp01(clock / .4f);
                Carry(Ik.Smooth((clock - .4f) / .6f), .60f, .34f);
                if (clock < 1) return;
                server.Go(Out, W(spotX, 0, Lane), W(spotX, 0, Post));
                Next(Job.Bring);
                return;
            case Job.Bring:
                // up over the edge of the desk before he gets there
                float high = Ik.Smooth(1 - (L(server.At).z - Post - .12f) / .45f);
                if (Mathf.Abs(Mathf.DeltaAngle(server.Yaw, Out)) > 50) high = 0;
                lift = Mathf.MoveTowards(lift, high, dt / .45f);
                Carry(1, Mathf.Lerp(.60f, Top + Delivery.Half + .05f, Ik.Smooth(lift)), Mathf.Lerp(.34f, .43f, Ik.Smooth(lift)));
                if (server.There && lift >= 1) { from = crate.t.position; fromTurn = crate.t.rotation; Next(Job.Set); }
                return;
            case Job.Set:
                Put(W(spotX, Top + Delivery.Half + .002f, First), clock / .4f);
                server.push = Mathf.Clamp01((clock - .4f) / .35f);
                if (clock > .8f) { from = crate.t.position; fromTurn = crate.t.rotation; Next(Job.Slide); }
                return;
            case Job.Slide:
                Put(W(spotX, Top + Delivery.Half + .002f, Handed), clock / .85f);
                // the last of it goes by itself
                server.grip = 1 - Mathf.Clamp01((clock - .45f) / .35f);
                if (clock < 1) return;
                boxes.Give(crate);
                server.box = null;
                server.grip = server.push = 0;
                Next(Job.Done);
                return;
            case Job.Done:
                if (clock > 1.6f) End();
                return;
        }
    }
    float lift;
    void Next(Job j) { job = j; clock = 0; lift = 0; }
    void End()
    {
        if (server && !server.Down) { server.box = null; server.grip = server.push = 0; Home(server, System.Array.IndexOf(people, server)); }
        server = null;
        crate = null;
        waiting = 0;
        Next(Job.None);
    }

    // before him, this high and this far ahead; t: how far it has come there from where it lay
    void Carry(float t, float high, float ahead)
    {
        Quaternion q = Quaternion.Euler(0, server.Yaw, 0);
        Vector3 at = server.At + q * new Vector3(0, high, ahead);
        // the box is square: whichever side faced him goes on facing him
        float turn = Mathf.DeltaAngle(server.Yaw, fromTurn.eulerAngles.y), side = Mathf.Round(turn / 90) * 90;
        // first straight up, then to him
        Vector3 p = Vector3.Lerp(from, at, t);
        p.y += .05f * Mathf.Sin(t * Mathf.PI);
        crate.t.SetPositionAndRotation(p, Quaternion.Slerp(fromTurn, q * Quaternion.Euler(0, side, 0), t));
    }
    void Put(Vector3 at, float t) => crate.t.SetPositionAndRotation(Vector3.Lerp(from, at, Ik.Smooth(t)), fromTurn);
}
