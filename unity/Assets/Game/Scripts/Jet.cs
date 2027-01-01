using System.Collections.Generic;
using UnityEngine;

// The jetpack on his back, as 00 wears it (things/biped/look/jetpack.rs): one stiff thing seated on the back of the chest.
// It is fixed to the shirt itself, not to one bone, so however his spine turns it stays on the same spot. Its fire is two
// real volumes of flame with sparks, exhaust, light and shaking air, and 00's own roar.
public class Jet : MonoBehaviour
{
    // where it sits when he stands in the T shape, seen from his feet
    public Vector3 seat;
    public Quaternion seatTurn = Quaternion.identity;
    public Renderer[] flames;
    public Light glow;
    public ParticleSystem smoke, sparks;
    public AudioClip loop;
    public const float Length = .62f;
    // on somebody else's back: the shaking air is only made for the one on this phone
    public bool guest;

    // the patch of shirt under it, as each bone's share
    struct Share { public Transform bone; public Matrix4x4 turn; public Vector3 sum; public float weight; }
    Share[] shares;
    Vector3 off, forward, up;
    readonly List<KeyValuePair<Transform, Vector4>[]> patch = new List<KeyValuePair<Transform, Vector4>[]>();
    Vector3[] patchAt;
    AudioSource roar;
    float burn, puffs, bits, dust;
    Vector3 lag;
    MaterialPropertyBlock block;

    public void Wear(Transform root, SkinnedMeshRenderer skin)
    {
        var mesh = skin.sharedMesh;
        Matrix4x4 to = root.worldToLocalMatrix * skin.transform.localToWorldMatrix, back = to.inverse;
        Vector3[] v = mesh.vertices, n = mesh.normals;
        BoneWeight[] w = mesh.boneWeights;
        Matrix4x4[] binds = mesh.bindposes;
        var bones = skin.bones;
        var turn = new Matrix4x4[bones.Length];
        var sum = new Vector3[bones.Length];
        var weight = new float[bones.Length];
        Vector3 mid = Vector3.zero;
        var at = new List<Vector3>();
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = to.MultiplyPoint3x4(v[i]);
            if (Mathf.Abs(p.x) > .11f || Mathf.Abs(p.y - seat.y) > .13f || p.z > -.03f || to.MultiplyVector(n[i]).normalized.z > -.35f) continue;
            mid += p;
            at.Add(p);
            var own = new List<KeyValuePair<Transform, Vector4>>();
            void Add(int b, float k)
            {
                if (k <= 0) return;
                Vector3 q = binds[b].MultiplyPoint3x4(v[i]);
                for (int e = 0; e < 16; e++) turn[b][e] += binds[b][e] * k;
                sum[b] += q * k;
                weight[b] += k;
                own.Add(new KeyValuePair<Transform, Vector4>(bones[b], new Vector4(q.x, q.y, q.z, k)));
            }
            Add(w[i].boneIndex0, w[i].weight0); Add(w[i].boneIndex1, w[i].weight1); Add(w[i].boneIndex2, w[i].weight2); Add(w[i].boneIndex3, w[i].weight3);
            patch.Add(own.ToArray());
        }
        if (at.Count < 6) throw new System.Exception("no shirt under the jetpack: " + at.Count);
        mid /= at.Count;
        var list = new List<Share>();
        for (int b = 0; b < bones.Length; b++) if (weight[b] > 0) list.Add(new Share { bone = bones[b], turn = turn[b], sum = sum[b] / at.Count, weight = weight[b] / at.Count });
        shares = list.ToArray();
        Quaternion un = Quaternion.Inverse(seatTurn);
        off = un * (seat - mid);
        patchAt = at.ConvertAll(p => un * (p - seat)).ToArray();
        forward = back.MultiplyVector(seatTurn * Vector3.forward);
        up = back.MultiplyVector(seatTurn * Vector3.up);
        Debug.Log($"AXE jetpack rides on {at.Count} points of his shirt, {shares.Length} bones");
        Ride();
    }

    // after everything else has moved him
    // in the car there is no room for it on his back: it lies in the boot
    public void Away(bool on) { gameObject.SetActive(!on); }

    public void Ride()
    {
        Vector3 at = Vector3.zero, f = Vector3.zero, u = Vector3.zero;
        foreach (var s in shares)
        {
            Matrix4x4 m = s.bone.localToWorldMatrix;
            at += m.MultiplyVector(s.sum) + (Vector3)m.GetColumn(3) * s.weight;
            f += m.MultiplyVector(s.turn.MultiplyVector(forward));
            u += m.MultiplyVector(s.turn.MultiplyVector(up));
        }
        Quaternion turn = Quaternion.LookRotation(f, u);
        transform.SetPositionAndRotation(at + turn * off, turn);
    }

    // for checks: how far his shirt has moved under it at most since the T shape (m), on average
    public float Drift()
    {
        float sum = 0;
        for (int i = 0; i < patch.Count; i++)
        {
            Vector3 p = Vector3.zero;
            foreach (var b in patch[i]) p += b.Key.TransformPoint(b.Value) * b.Value.w;
            sum += (Quaternion.Inverse(transform.rotation) * (p - transform.position) - patchAt[i]).magnitude;
        }
        return sum / patch.Count;
    }

    // dead's guttering: three waves that never fall into step
    static float Gutter(float t, float phase) => (Mathf.Sin(t * 13.1f + phase) + .6f * Mathf.Sin(t * 21.7f + phase * 1.7f) + .35f * Mathf.Sin(t * 34.3f + phase * 2.3f)) / 1.95f;

    public void Burn(bool on, Vector3 speed, float dt)
    {
        burn = Mathf.MoveTowards(burn, on ? 1 : 0, dt * (on ? 14 : 7));
        float t = Application.isPlaying ? Time.time : 3.7f;
        // the fire hangs behind him as he flies, and straightens as he slows
        Vector3 jet = -transform.up * 9, air = jet - speed * .45f;
        lag = Vector3.Lerp(lag, air.normalized - jet.normalized, 1 - Mathf.Exp(-14 * dt));
        block ??= new MaterialPropertyBlock();
        for (int i = 0; i < flames.Length; i++)
        {
            flames[i].enabled = burn > .01f;
            if (burn <= .01f) continue;
            Vector3 bend = flames[i].transform.InverseTransformDirection(lag);
            block.SetVector("_Bend", new Vector4(bend.x, 0, bend.z, i * 3.1f));
            block.SetVector("_Fire", new Vector4(burn, 1 + .12f * Gutter(t, i * 2.1f), 0, 0));
            flames[i].SetPropertyBlock(block);
        }
        glow.enabled = burn > .01f;
        glow.intensity = burn * 1.5f * (1 + .3f * Gutter(t, 1));
        if (!guest) Film.heat = burn > .01f ? new Vector4(transform.position.x, transform.position.y, transform.position.z, burn) : Vector4.zero;
        if (!guest) Film.heatDown = -transform.up;
        if (!Application.isPlaying) return;
        Bits(speed, dt);
        Roar(on, dt);
    }

    public void Bits(Vector3 speed, float dt)
    {
        Vector3 down = -transform.up;
        for (puffs += burn * dt * 34; puffs >= 1; puffs--)
        {
            Vector3 from = flames[Random.Range(0, flames.Length)].transform.position + (down + lag * .5f) * Random.Range(.3f, .5f);
            smoke.Emit(new ParticleSystem.EmitParams { position = from, velocity = speed * .35f + down * Random.Range(2, 3.4f) + Random.insideUnitSphere * .5f, startSize = Random.Range(.12f, .2f), startLifetime = Random.Range(.8f, 1.5f), rotation = Random.value * 360, startColor = new Color(.62f, .60f, .58f, .5f) }, 1);
        }
        for (bits += burn * dt * 26; bits >= 1; bits--)
            sparks.Emit(new ParticleSystem.EmitParams { position = flames[Random.Range(0, flames.Length)].transform.position + down * .1f, velocity = speed * .75f + down * Random.Range(3, 6.5f) + Random.insideUnitSphere * .9f, startSize = Random.Range(.005f, .011f), startLifetime = Random.Range(.15f, .55f) }, 1);
        // close to the ground the blast throws up dust, out all round
        if (burn < .2f || !Physics.Raycast(transform.position, down, out var h, 2.2f, Feet.World, QueryTriggerInteraction.Ignore)) return;
        float near = 1 - h.distance / 2.2f;
        for (dust += burn * near * dt * 70; dust >= 1; dust--)
        {
            Vector3 way = Vector3.ProjectOnPlane(Random.onUnitSphere, h.normal).normalized;
            smoke.Emit(new ParticleSystem.EmitParams { position = h.point + way * .1f + h.normal * .05f, velocity = way * Random.Range(1.6f, 4) * (.4f + near) + h.normal * Random.Range(.1f, .6f), startSize = Random.Range(.14f, .28f), startLifetime = Random.Range(.6f, 1.3f), rotation = Random.value * 360, startColor = new Color(.46f, .38f, .28f, .42f) }, 1);
        }
    }

    // apps/web/src/fx/jetsound.ts: its loop, its gain eased in 30 ms
    void Roar(bool on, float dt)
    {
        if (!roar)
        {
            roar = gameObject.AddComponent<AudioSource>();
            roar.clip = loop;
            roar.loop = true;
            roar.volume = 0;
            roar.spatialBlend = 1;
            roar.minDistance = 8;
            roar.dopplerLevel = 0;
        }
        roar.volume = Mathf.Lerp(roar.volume, on ? 1 : 0, 1 - Mathf.Exp(-dt / .03f));
        if (on && !roar.isPlaying) roar.Play();
        if (!on && roar.volume < .002f && roar.isPlaying) roar.Stop();
    }
}
