using System.Collections.Generic;
using UnityEngine;

// Blinking eyes and swinging hair, using the timing and spring values from the original Axe game and SchizoAxe's VRM file.
// The moving hair pattern is in the Axe/Hair shader.
public class Alive : MonoBehaviour
{
    public Renderer eyes;
    const float Close = .08f, Hold = .05f, Open = .12f, Stiffness = 1f, Drag = .4f, Step = 1f / 60f;
    class Joint { public Transform t; public Quaternion rest; public Vector3 tip; public float len; public Vector3 cur, prev; }
    readonly List<Joint> joints = new List<Joint>();
    float timer, blink = -1, spare;
    Material eyeMat;

    void Start()
    {
        eyeMat = eyes.material;
        timer = 2 + Random.value * 3;
        Collect(transform);
    }

    void Collect(Transform p)
    {
        foreach (Transform c in p)
        {
            if (c.name.StartsWith("hair") && c.GetComponent<Renderer>() == null)
            {
                Vector3 tip = c.childCount > 0 && c.GetChild(0).localPosition.sqrMagnitude > 1e-10f
                    ? c.GetChild(0).localPosition
                    : Vector3.up * (.07f / Mathf.Max(1e-4f, c.lossyScale.y));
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
        eyeMat.mainTextureOffset = new Vector2(shut ? .5f : 0, 0);
        if (blink > Close + Hold + Open) { blink = -1; timer = 2.5f + Random.value * 4; }
    }

    void LateUpdate()
    {
        spare = Mathf.Min(spare + Time.deltaTime, .1f);
        int steps = (int)(spare / Step);
        spare -= steps * Step;
        foreach (var j in joints)
        {
            j.t.localRotation = j.rest;
            Vector3 root = j.t.position, want = (j.t.TransformPoint(j.tip) - root).normalized;
            for (int i = 0; i < steps; i++)
            {
                Vector3 next = j.cur + (j.cur - j.prev) * (1 - Drag) + want * (Stiffness * Step);
                next = root + (next - root).normalized * j.len;
                j.prev = j.cur;
                j.cur = next;
            }
            j.t.rotation = Quaternion.FromToRotation(want, j.cur - root) * j.t.rotation;
        }
    }
}
