using UnityEngine;

// What comes out of the car's two pipes: white steam and smoke, thick just after a start and when it is given gas, blown away at speed; and
// now and then, with a bang, a tongue of fire: petrol that only burns in the pipes, when it changes up or when the gas is let go at high revs.
public class Exhaust : MonoBehaviour
{
    public Renderer[] flames;
    public Light glow;
    public ParticleSystem smoke, sparks;
    readonly float[] fire = new float[2], wait = new float[2], hot = new float[2];
    float owed, cold;
    bool was;
    MaterialPropertyBlock block;
    // for the checks
    public int Puffs { get; private set; }
    public int Spits { get; private set; }
    public float Fire => Mathf.Max(fire[0], fire[1]);

    // one bang: out of one pipe or, a moment apart, out of both
    public void Spit(float hard)
    {
        int first = Random.Range(0, 2);
        bool both = Random.value < .6f;
        for (int k = 0; k < (both ? 2 : 1); k++) { int i = first ^ k; hot[i] = hard * Random.Range(.8f, 1.1f); wait[i] = .001f + k * Random.Range(0, .05f); }
        Spits++;
    }

    public void Show(Car car, float dt)
    {
        if (dt <= 0 || flames == null) return;
        block ??= new MaterialPropertyBlock();
        bool on = car.motor.On && !car.motor.Starting;
        if (on && !was) cold = 1;
        was = on;
        cold = Mathf.MoveTowards(cold, 0, dt / 25);
        Vector3 go = car.body.isKinematic ? Vector3.zero : car.body.linearVelocity, back = -car.transform.forward;
        float most = 0;
        for (int i = 0; i < 2; i++)
        {
            if (wait[i] > 0 && (wait[i] -= dt) <= 0)
            {
                wait[i] = 0;
                fire[i] = hot[i];
                for (int k = 0; k < 7; k++)
                    sparks.Emit(new ParticleSystem.EmitParams { position = flames[i].transform.position + back * .1f, velocity = go + back * Random.Range(2.5f, 6) + Random.insideUnitSphere * 1.3f, startSize = Random.Range(.006f, .016f), startLifetime = Random.Range(.12f, .35f), startColor = new Color(1, .62f, .25f) }, 1);
            }
            // it is out as soon as it has come: a tenth of a second or so
            else fire[i] = Mathf.MoveTowards(fire[i], 0, dt * 7.5f);
            flames[i].enabled = fire[i] > .02f;
            most = Mathf.Max(most, fire[i]);
            if (fire[i] <= .02f) continue;
            block.SetVector("_Bend", new Vector4(0, 0, .12f, i * 3.1f + Spits * 1.7f));
            block.SetVector("_Fire", new Vector4(Mathf.Clamp01(fire[i] * 1.6f), Mathf.Lerp(.6f, 1.1f, fire[i]), 0, 0));
            flames[i].SetPropertyBlock(block);
        }
        glow.enabled = most > .02f;
        glow.intensity = most * 2.2f;
        if (on)
        {
            float fast = go.magnitude, thick = Mathf.Lerp(1, .15f, Mathf.InverseLerp(6, 22, fast));
            for (owed += dt * (9 + 20 * car.Gas + 12 * cold) * thick; owed >= 1; owed--)
            {
                Vector3 from = flames[Random.Range(0, 2)].transform.position + back * .05f + Random.insideUnitSphere * .02f;
                smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = from,
                    velocity = go * .3f + back * (Random.Range(.5f, .9f) + car.Gas * 2.2f) + Vector3.up * Random.Range(.02f, .2f) + Random.insideUnitSphere * .12f,
                    startSize = Random.Range(.12f, .22f) * (1 + car.Gas * .6f), startLifetime = Random.Range(.8f, 1.5f) * (1 + .4f * cold), rotation = Random.value * 360,
                    startColor = new Color(.96f, .97f, 1, Mathf.Min(.5f, .19f + .13f * car.Gas + .14f * cold)),
                }, 1);
                Puffs++;
            }
        }
        // (in the editor nothing moves by itself)
        if (!Application.isPlaying) { smoke.Simulate(dt, false, false, false); sparks.Simulate(dt, false, false, false); }
    }
}
