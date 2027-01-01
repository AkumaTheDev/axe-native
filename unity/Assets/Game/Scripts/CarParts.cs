using UnityEngine;

// What moves on the car besides its wheels: four doors, the bonnet and the boot, each on its own hinges with a catch and a stay, and the lamps.
public partial class Car
{
    public enum Heard { Catch, Shut, Start, Bump }
    public enum Part { DriverDoor, BackLeft, FrontRight, BackRight, Bonnet, Boot }
    [System.Serializable]
    public class Leaf
    {
        public Transform t;
        // about which of its own axes it opens, and how far (degrees)
        public Vector3 axis;
        public float most;
        public BoxCollider box;
        // where a hand takes it, in its own metres: outside, and inside to pull it to
        public Vector3 outer, inner;
        // how far from its hinges its edge goes round (m)
        public float sweep;
        // one that does not turn but slides: how far, and how far out of its frame first; one at its back end
        public Vector3 slides;
        public bool rear;
        [System.NonSerialized] public Vector3 home;
        [System.NonSerialized] public float open, want, speed;
        [System.NonSerialized] public bool shut = true;
        public float Degrees => open * most;
    }
    public Leaf[] leaves;
    // the boot lid, solid while it is shut
    public BoxCollider[] lids;
    public Renderer[] shell;
    MaterialPropertyBlock block;
    readonly float[] lamp = new float[8];
    float blinks, turned;

    public Leaf Of(Part p) => leaves[(int)p];
    public bool Open(Part p) => leaves[(int)p].open > .01f;
    // the one whose handle is within reach of a place
    public int Near(Vector3 p, float far)
    {
        int best = -1;
        for (int i = 0; i < leaves.Length; i++) { Vector3 d = leaves[i].t.TransformPoint(leaves[i].outer) - p; d.y *= .4f; if (d.magnitude < far) { far = d.magnitude; best = i; } }
        return best;
    }
    // the two doors behind, or the one lid
    public void Back(float to) { Move(Part.Boot, to); if (sheet.twin) Move(Part.BackLeft, to); }
    public void ShutAll() { for (int i = 0; i < leaves.Length; i++) if (!leaves[i].shut) Move((Part)i, 0); }
    void Doors() { foreach (var l in leaves) { l.open = l.want = l.speed = 0; l.shut = true; l.home = l.t.localPosition; } Lids(); }
    void Lids() { bool shut = leaves[(int)Part.Boot].open < .02f && !(sheet.twin && leaves[(int)Part.BackLeft].open >= .02f); foreach (var b in lids) if (b.enabled != shut) b.enabled = shut; }

    // opens or shuts it by itself, as far as this
    public void Move(Part p, float to) { var l = leaves[(int)p]; l.want = Mathf.Clamp01(to); if (l.shut && to > 0) { l.shut = false; Sound(Heard.Catch, l.t.position); } }
    // in somebody's hand it is just as far open as the hand has it
    public void Hold(Part p, float at) { var l = leaves[(int)p]; if (l.shut && at > 0) { l.shut = false; Sound(Heard.Catch, l.t.position); } l.open = l.want = Mathf.Clamp01(at); l.speed = 0; Latch(l); }

    void Swing(float dt)
    {
        foreach (var l in leaves)
        {
            if (!l.shut && dt > 0)
            {
                // a heavy leaf on a damper: it starts slowly, runs, and is caught before the end
                float pull = (l.want - l.open) * 26 - l.speed * 8.5f;
                l.speed = Mathf.Clamp(l.speed + pull * dt, -2.4f, 2);
                l.open = Mathf.Clamp01(l.open + l.speed * dt);
                Latch(l);
            }
            if (l.slides == Vector3.zero) l.t.localRotation = Quaternion.AngleAxis(l.Degrees, l.axis);
            else l.t.localPosition = l.home + new Vector3(l.slides.x * Mathf.Clamp01(l.open * 6), 0, l.slides.z * Mathf.Clamp01((l.open - .1f) / .9f));
        }
        Lids();
    }
    void Latch(Leaf l)
    {
        if (l.want > 0 || l.open > .012f) return;
        l.open = l.speed = 0;
        l.shut = true;
        Sound(Heard.Shut, l.t.position);
    }

    // ---- what is heard of it
    float popped, bumped;
    int changes;
    // the revs one hears. A lower gear is only heard to go in when he brakes; else the engine glides over to its new revs without a knock
    float heard, rolled;
    bool glides;
    // with no foot on anything it rolls out: the box finds its gears by itself, and nothing of that is heard
    public bool Rolls => Mathf.Abs(wantGo) < .05f && Brake <= .15f && motor.On && !motor.Starting && !Revving;
    public bool Knocks => !Rolls && (!motor.Down || Brake > .15f && !motor.Back);
    public float Hear(float dt)
    {
        // rolling out the tone only sinks, evenly, until the gas or the brake is touched; it rises only when a hill makes the car faster
        rolled = Rolls ? rolled + dt : 0;
        if (Rolls)
        {
            heard = motor.Revs < heard ? Mathf.MoveTowards(heard, motor.Revs, dt * 2400) : rolled > 1.5f && Pull.z > .25f ? Mathf.MoveTowards(heard, motor.Revs, dt * 500) : heard;
            glides = heard < motor.Revs - 5;
            return heard;
        }
        if (motor.Changed > .9f) glides = !Knocks;
        // (at the change itself the revs have not gone up yet: only once it is over can they have met)
        if (!motor.Changing && motor.Revs <= heard || Brake > .15f || !motor.On) glides = false;
        return heard = glides ? Mathf.MoveTowards(heard, motor.Revs, dt * (1800 + 5000 * Gas)) : motor.Revs;
    }
    public void Sound(Heard what, Vector3 at, float loud = 1) { if (Application.isPlaying) Sfx.Car((int)what, at, loud); }
    void Heard_(float dt)
    {
        if (!Application.isPlaying || dt <= 0) return;
        var cam = Camera.main;
        float d = cam ? Vector3.Distance(cam.transform.position, At) : 0;
        voice.Say(Hear(dt), Mathf.Max(Gas, motor.Changing && Knocks ? .3f : 0), Mathf.Min(1, 9 / Mathf.Max(d, 4)) * .55f, 0);
        // the gases that still burn in the pipes bang when it changes up under full gas
        if (motor.Changes != changes) { changes = motor.Changes; if (Driven && Knocks) voice.Shift(motor.Down ? Mathf.Lerp(.15f, .6f, Brake * Mathf.InverseLerp(1200, 5000, motor.Revs)) : Mathf.Clamp01(Gas * Mathf.InverseLerp(1500, 6500, motor.Revs) * 1.2f)); }
        popped -= dt;
        if (sheet.bangs && popped < 0 && motor.Revs > 4400 && (motor.Changed > .9f && Gas > .7f && !motor.Down))
        {
            float hard = Random.Range(.25f, .6f);
            voice.Pop(Random.Range(0, 8), hard);
            // not every bang shows a flame
            if (exhaust && Random.value < .65f) exhaust.Spit(Mathf.InverseLerp(.1f, .6f, hard));
            popped = Random.Range(.09f, .5f);
        }
        bumped -= dt;
    }
    void OnCollisionEnter(Collision c)
    {
        if (ghost) return;
        float hard = c.relativeVelocity.magnitude;
        // a trunk that is too thin for what hits it, or that an axe has been at, goes down
        var tree = c.collider.GetComponentInParent<ChopTree>();
        if (tree && tree.Stands && hard > 3) tree.Rammed(c.GetContact(0).point, -c.relativeVelocity, Mass);
        if (hard < 1.2f || bumped > 0) return;
        bumped = .18f;
        Sound(Heard.Bump, c.GetContact(0).point, Mathf.Clamp01(hard / 11));
        if (Driven && Player.Main) Player.Main.cam.Shake(Mathf.Min(.12f, hard * .009f));
    }

    // ---- lamps: which switch burns how brightly (the shader's list: 1 front, 2 back, 3 brake, 4 left, 5 right, 6 reverse, 7 always)
    readonly float[] told = new float[8];
    static readonly int LampId = Shader.PropertyToID("_CarLamp");
    public float Lamp(int i) => lamp[i];
    void Lamps()
    {
        block = new MaterialPropertyBlock();
        // (every kind has its own list of what it is made of)
        if (sheet.kind != 0) { block.SetVectorArray("_CarLook", look); block.SetVectorArray("_CarWork", work); block.SetFloatArray("_CarPaint", paint); }
        block.SetVector("_CarPane", sheet.pane);
        Light(0);
    }
    void Light(float dt)
    {
        bool on = motor != null && motor.On, open = false;
        foreach (var l in leaves) open |= !l.shut;
        blinks += dt;
        // it shows where it is about to turn
        turned = Mathf.Abs(Steer) > 14 && Mathf.Abs(Speed) < 9 && on ? Mathf.Sign(Steer) : 0;
        float blink = Mathf.Repeat(blinks, .74f) < .40f ? 1.3f : 0;
        void To(int i, float v, float fade) => lamp[i] = dt <= 0 ? v : Mathf.MoveTowards(lamp[i], v, dt / fade);
        To(1, on ? 1.25f : open ? .5f : 0, .12f);
        To(2, on && sheet.oneLamp && (Brake > .05f || HandOn) ? 1.7f : on ? .55f : open ? .3f : 0, sheet.oneLamp ? .05f : .12f);
        To(3, on && (Brake > .05f || HandOn) ? 1.7f : 0, .05f);
        To(4, turned < 0 ? blink : 0, .06f);
        To(5, turned > 0 ? blink : 0, .06f);
        To(6, on && motor.Back ? 1.2f : 0, .05f);
        // the four shapes are always lit: brighter with the engine on
        To(7, on ? 1.6f : 1.05f, .5f);
        // told to the shaders only when one of them has changed
        bool same = dt > 0;
        for (int i = 0; i < 8; i++) { same &= told[i] == lamp[i]; told[i] = lamp[i]; }
        if (same && !slid) return;
        slid = false;
        block.SetVector(DropId, new Vector4(down[0], down[1], down[2], down[3]));
        block.SetFloatArray(LampId, lamp);
        foreach (var r in shell) if (r) r.SetPropertyBlock(block);
    }
}
