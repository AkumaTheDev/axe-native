using UnityEngine;

// The engine and its gears, as the vehicle's sheet has them: how hard it pulls at which revs, and when it changes up and down.
public class Motor
{
    readonly Sheet of;
    public Motor(Sheet s) { of = s; ratio = s.gears; Revs = s.idle; }
    // turns a minute
    public float Idle => of.idle;
    public float Red => of.red;
    float Launch => of.launch;
    readonly float[] ratio;
    public int gear { get; private set; } = 1;
    public float Revs { get; private set; }
    public float Pull { get; private set; }
    public bool On { get; private set; }
    // 1 right after a change, for the bang in the exhaust
    public float Changed { get; private set; }
    float changing, held, starts;
    public float Ratio => ratio[gear] * of.final;
    public bool Back => gear == 0;
    public bool Changing => changing > 0;

    // of the most it can give, at these revs
    public float Curve(float revs)
    {
        if (of.pulls != null && of.pulls.length > 1) return of.pulls.Evaluate(Mathf.InverseLerp(Idle, Red, revs));
        float x = revs / 1000;
        if (x < 2) return Mathf.Lerp(.52f, .84f, (x - .7f) / 1.3f);
        if (x < 4) return Mathf.Lerp(.84f, 1, (x - 2) / 2);
        if (x < 6.4f) return 1;
        return Mathf.Lerp(1, .74f, (x - 6.4f) / 1.9f);
    }

    public void Start(bool on) { if (on == On) return; On = on; starts = on ? 1.15f : 0; gear = 1; if (!on) Pull = 0; }
    public bool Starting => On && starts > 0;
    // somebody else's: as his phone says
    public void Shown(bool on, float revs, bool back) { On = on; starts = 0; Revs = revs; gear = back ? 0 : Mathf.Max(1, gear); }
    public void Reverse(bool back) { gear = back ? 0 : Mathf.Max(1, gear); }

    // (free: with the clutch down it only turns the engine: he stands on the hand brake and plays with the gas)
    // spin: how fast the driven wheels turn (rad/s). Gives the turning force at each axle pair together, before it is shared out
    public float Step(float gas, float spin, bool slips, float dt, bool free = false)
    {
        Changed = Mathf.MoveTowards(Changed, 0, dt * 6);
        if (!On) { Revs = Mathf.MoveTowards(Revs, 0, dt * 2600); return Pull = 0; }
        if (starts > 0) { starts -= dt; Revs = starts > .55f ? 0 : starts > .35f ? Mathf.Lerp(1500, 420, (starts - .35f) / .2f) : Mathf.Lerp(1500, Idle, 1 - starts / .35f); return Pull = 0; }
        if (free)
        {
            Revs = Mathf.MoveTowards(Revs, Mathf.Lerp(Idle, Red - 500, gas), dt * (gas > .1f ? 11000 : 7000));
            changing = 0;
            return Pull = 0;
        }
        float wheels = Mathf.Abs(spin * Ratio) * 60 / (2 * Mathf.PI);
        // from a stand the clutch slips until the wheels have caught up
        float want = Mathf.Max(wheels, Mathf.Lerp(Idle, Launch, gas));
        if (changing > 0) want = Mathf.Max(Idle, wheels);
        Revs = Mathf.MoveTowards(Revs, Mathf.Min(want, Red + 60), dt * (changing > 0 ? 26000 : 14000));
        if (changing > 0) { changing -= dt; return Pull = 0; }
        held += dt;
        if (gear > 0)
        {
            float up = Mathf.Lerp(of.upAt, Red - 180, gas * gas * .55f + gas * .45f), down = Mathf.Lerp(of.downAt, of.kickAt, gas * gas);
            if (wheels > up && gear < ratio.Length - 1 && !slips && held > .22f) To(gear + 1);
            else if (gear > 1 && held > .35f && wheels * ratio[gear - 1] / ratio[gear] < Mathf.Min(up * .93f, Red - 500) && wheels < down) To(gear - 1);
        }
        // off the gas it holds the car back
        float brake = Mathf.InverseLerp(Idle, Red, wheels) * 95 + (wheels > Idle * 1.3f ? 22 : 0);
        float full = of.newton * Curve(Revs) * Mathf.InverseLerp(Red + 40, Red - 60, Revs);
        Pull = gas * full - (1 - gas) * brake * Mathf.Sign(spin * Ratio);
        return Pull * Ratio * .93f;
    }
    void To(int g) { Down = g < gear; gear = g; changing = of.change; held = 0; Changed = 1; Changes++; }
    // the last change was to a lower gear
    public bool Down { get; private set; }
    // how often it has changed gear
    public int Changes { get; private set; }
    public void Rest() { gear = 1; changing = 0; Revs = On ? Idle : 0; }
}
