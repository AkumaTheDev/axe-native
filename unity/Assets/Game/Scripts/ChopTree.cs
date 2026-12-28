using System.Collections.Generic;
using UnityEngine;

// A tree in two pieces: the stump stays, the top falls after a few hits.
public class ChopTree : MonoBehaviour
{
    public Transform top;
    public int hits = 4;
    static readonly List<ChopTree> all = new List<ChopTree>();
    float wobble, angle, spin, gone;
    Vector3 axis, wobbleAxis = Vector3.right;
    bool falling;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public static ChopTree Nearest(Vector3 from, Vector3 facing, float range)
    {
        ChopTree best = null;
        float score = float.MaxValue;
        foreach (var t in all)
        {
            if (t.falling) continue;
            Vector3 d = t.transform.position - from;
            d.y = 0;
            if (d.magnitude > range || Vector3.Angle(facing, d) > 75) continue;
            float s = d.magnitude + Vector3.Angle(facing, d) * .01f;
            if (s < score) { score = s; best = t; }
        }
        return best;
    }

    // true when this hit brings the tree down
    public bool Hit(Vector3 from)
    {
        Vector3 away = transform.position - from;
        away.y = 0;
        wobbleAxis = Vector3.Cross(Vector3.up, away.normalized);
        wobble = 1;
        if (--hits > 0) return false;
        axis = wobbleAxis;
        falling = true;
        foreach (var c in top.GetComponentsInChildren<Collider>()) c.enabled = false;
        return true;
    }

    void Update()
    {
        if (falling)
        {
            if (angle < 87)
            {
                spin += (5 + angle * 1.9f) * Time.deltaTime;
                angle = Mathf.Min(87, angle + spin * Time.deltaTime);
                top.rotation = Quaternion.AngleAxis(angle, axis) * transform.rotation;
            }
            else
            {
                gone += Time.deltaTime;
                if (gone > 5) top.position += Vector3.down * (.35f * Time.deltaTime);
                if (gone > 9) { top.gameObject.SetActive(false); enabled = false; }
            }
        }
        else if (wobble > 0)
        {
            wobble = Mathf.Max(0, wobble - Time.deltaTime * 2.5f);
            top.rotation = Quaternion.AngleAxis(Mathf.Sin(wobble * 22) * wobble * .7f, wobbleAxis) * transform.rotation;
        }
    }
}
