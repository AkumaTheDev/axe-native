using UnityEngine;

// The jetpack on his back (00's look/jetpack.rs, with round tanks): two flames, their light, smoke and a roar.
public class Jet : MonoBehaviour
{
    public Transform[] flames;
    public Light glow;
    public ParticleSystem smoke;
    AudioSource roar;
    float burn, spare;

    public void Burn(bool on, float dt)
    {
        if (on && burn == 0 && Application.isPlaying) Sfx.Whoosh();
        burn = Mathf.MoveTowards(burn, on ? 1 : 0, dt * (on ? 9 : 6));
        for (int i = 0; i < flames.Length; i++)
        {
            flames[i].gameObject.SetActive(burn > 0);
            float flick = 1 + .25f * Mathf.Sin(Time.time * 47 + i * 2.1f) + .1f * Mathf.Sin(Time.time * 113 + i);
            flames[i].localScale = new Vector3(.85f + .15f * burn, burn * flick, .85f + .15f * burn);
        }
        glow.enabled = burn > 0;
        glow.intensity = burn * (2.2f + .5f * Mathf.Sin(Time.time * 61));
        if (!Application.isPlaying) return;
        Smoke(dt);
        if (!Sfx.On) return;
        if (!roar)
        {
            roar = gameObject.AddComponent<AudioSource>();
            roar.clip = Sfx.Roar();
            roar.loop = true;
            roar.spatialBlend = 0;
        }
        roar.volume = .34f * burn;
        roar.pitch = .9f + .15f * burn;
        if (burn > 0 && !roar.isPlaying) roar.Play();
        if (burn == 0 && roar.isPlaying) roar.Stop();
    }

    void Smoke(float dt)
    {
        for (spare += burn * dt * 46; spare >= 1; spare--)
        {
            Transform f = flames[Random.Range(0, flames.Length)];
            smoke.Emit(new ParticleSystem.EmitParams { position = f.position - f.up * .22f, velocity = -f.up * Random.Range(1.6f, 3) + Random.insideUnitSphere * .35f, startSize = Random.Range(.07f, .16f), startLifetime = Random.Range(.5f, 1.1f), rotation = Random.value * 360 }, 1);
        }
    }
}
