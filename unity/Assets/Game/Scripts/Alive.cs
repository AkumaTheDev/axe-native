using System.Collections.Generic;
using UnityEngine;

// Blinking eyes and swinging hair, using the timing and spring values from the original Axe game and SchizoAxe's VRM file.
// The moving hair pattern is in the Axe/Hair shader.
public class Alive : MonoBehaviour
{
    public Renderer eyes;
    // the eyes he has chosen: open, and the picture for a blink
    Material other;
    Texture open, lids;
    public void Other(Material m, Texture o, Texture shut) { other = m; open = o; lids = shut; }
    const float Close = .08f, Hold = .05f, Open = .12f, Stiffness = 1f, Drag = .4f, Wind = .16f, MaxBend = 62, SkullR = .235f, BackR = .15f;
    class Joint { public Transform t; public Quaternion rest; public Vector3 tip; public float len; public Vector3 cur, prev; }
    readonly List<Joint> joints = new List<Joint>();
    float timer, blink = -1, last = 1f / 60;
    bool started;
    Vector3 wasAt, headBall;
    Quaternion wasTurn = Quaternion.identity;
    Transform head, chest;
    Material eyeMat;

    void Start()
    {
        eyeMat = eyes.material;
        timer = 2 + Random.value * 3;
    }

    void Collect(Transform p)
    {
        if (!head)
        {
            head = Ik.Find(transform, "head");
            chest = Ik.Find(transform, "upper_chest");
            headBall = head.InverseTransformPoint(head.position + Vector3.up * .17f);
        }
        foreach (Transform c in p)
        {
            if (c.name.StartsWith("hair") && c.GetComponent<Renderer>() == null)
            {
                // the last bone of a strand carries on the way the strand hangs, as in the VRM rules (it used to point up,
                // so the tips swung the wrong way)
                Vector3 tip = c.childCount > 0 && c.GetChild(0).localPosition.sqrMagnitude > 1e-10f
                    ? c.GetChild(0).localPosition
                    : c.InverseTransformPoint(c.position + (c.position - p.position).normalized * .07f);
                var j = new Joint { t = c, rest = c.localRotation, tip = tip };
                j.cur = j.prev = c.TransformPoint(tip);
                j.len = Vector3.Distance(c.position, j.cur);
                joints.Add(j);
            }
            Collect(c);
        }
    }

    void Update()
    {
        if (blink < 0)
        {
            timer -= Time.deltaTime;
            if (timer <= 0) blink = 0;
            return;
        }
        blink += Time.deltaTime;
        bool shut = blink > Close * .5f && blink < Close + Hold + Open * .5f;
        if (other) other.mainTexture = shut ? lids : open;
        eyeMat.mainTextureOffset = new Vector2(shut ? .5f : 0, 0);
        if (blink > Close + Hold + Open) { blink = -1; timer = 2.5f + Random.value * 4; }
    }

    // The hair swings in the body's own space: running carries it along, and only a light share of that speed becomes wind,
    // so it streams back a little, bounces with every step and settles, at any frame rate.
    void LateUpdate() { Swing(Time.deltaTime); }

    public void Swing(float dt)
    {
        if (joints.Count == 0) Collect(transform);
        dt = Mathf.Clamp(dt, 1f / 240, 1f / 20);
        Vector3 at = transform.position, moved = at - wasAt;
        // steps are followed exactly, turns only partly, so a quick turn still whips the hair round
        Quaternion turn = Quaternion.Slerp(Quaternion.identity, transform.rotation * Quaternion.Inverse(wasTurn), .7f);
        Vector3 Carry(Vector3 p) => at + turn * (p - wasAt);
        bool jump = !started || moved.magnitude > 1.5f;
        started = true;
        Vector3 wind = Vector3.ClampMagnitude(-moved / dt * Wind, .75f);
        wind += transform.right * (Mathf.Sin(Time.time * 1.9f) * .05f) + transform.forward * (Mathf.Sin(Time.time * 1.3f + 1) * .04f);
        float keep = Mathf.Pow(1 - Drag, dt * 60), ratio = Mathf.Min(dt / last, 2);
        last = dt;
        Vector3 skull = head.TransformPoint(headBall), back = chest.position;
        foreach (var j in joints)
        {
            j.t.localRotation = j.rest;
            Vector3 root = j.t.position, want = (j.t.TransformPoint(j.tip) - root).normalized;
            if (jump) j.cur = j.prev = root + want * j.len;
            else { j.cur = Carry(j.cur); j.prev = Carry(j.prev); }
            Vector3 next = j.cur + (j.cur - j.prev) * (keep * ratio) + (want * Stiffness + wind) * dt;
            next = Out(next, skull, SkullR, root + want * j.len);
            next = Out(next, back, BackR, root + want * j.len);
            Vector3 dir = Vector3.RotateTowards(want, (next - root).normalized, MaxBend * Mathf.Deg2Rad, 0);
            j.prev = j.cur;
            j.cur = root + dir * j.len;
            j.t.rotation = Quaternion.FromToRotation(want, dir) * j.t.rotation;
        }
        wasAt = at;
        wasTurn = transform.rotation;
    }

    // keeps hair out of the head and back, but never pushes it further than its own rest place
    static Vector3 Out(Vector3 p, Vector3 c, float r, Vector3 rest)
    {
        r = Mathf.Min(r, Vector3.Distance(rest, c) * .97f);
        Vector3 d = p - c;
        return d.magnitude < r ? c + d.normalized * r : p;
    }
}
