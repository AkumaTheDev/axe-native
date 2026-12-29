using System.Collections.Generic;
using UnityEngine;

// A tree in two pieces: the stump stays, the top falls after a few hits.
public class ChopTree : MonoBehaviour
{
    public Transform top;
    public int hits = 4;
    // the height of the notch, and how thick the trunk is there
    public float cut = .52f, thick = .25f;
    [System.NonSerialized] public long id;
    static readonly List<ChopTree> all = new List<ChopTree>();
    public bool Stands => !falling;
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

    // how thick the trunk is this far up
    public float Round(float up) => thick * Mathf.Clamp(1.06f - up / (12.5f * transform.localScale.y), .2f, 1.06f);

    // it was cut before: only the stump is left
    public void Stump() { hits = 0; falling = true; top.gameObject.SetActive(false); enabled = false; }

    // a burst goes off here: every trunk this near takes a cut, and those with none left come down
    public static int Blast(Vector3 at, float reach)
    {
        int felled = 0;
        foreach (var t in all)
        {
            if (t.falling) continue;
            Vector3 d = t.transform.position - at;
            if (Mathf.Abs(d.y) > 4) continue;
            d.y = 0;
            if (d.magnitude < reach + t.thick && t.Hit(at)) felled++;
        }
        return felled;
    }

    // struck with a bare fist it only shakes
    public void Shiver(Vector3 from)
    {
        if (falling) return;
        Vector3 away = transform.position - from;
        away.y = 0;
        wobbleAxis = Vector3.Cross(Vector3.up, away.normalized);
        wobble = Mathf.Max(wobble, .45f);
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
        if (World.Main) World.Main.Fell(id);
        if (TryGetComponent(out LODGroup near)) near.ForceLOD(0);
        foreach (var c in top.GetComponentsInChildren<Collider>()) c.enabled = false;
        return true;
    }

    // a trunk coming down on him takes him off his feet
    void Strike()
    {
        var p = Player.Main;
        if (!p || p.Down || angle < 25) return;
        Vector3 chest = p.transform.position + Vector3.up * .75f, foot = transform.position + Vector3.up * .5f, along = top.up;
        float far = Vector3.Dot(chest - foot, along);
        if (far < .7f || far > 12) return;
        Vector3 to = chest - (foot + along * far);
        if (to.magnitude > .62f) return;
        Vector3 way = Vector3.Cross(axis, along) * Mathf.Min(6, spin * Mathf.Deg2Rad * far);
        p.Knock(new Vector3(way.x, Mathf.Max(way.y, -1.5f), way.z) * .8f);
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
                Strike();
                if (angle >= 87)
                {
                    if (World.Main) World.Main.stir.Crash(transform.position, top.up, 10 * transform.localScale.y);
                    if (Player.Main) Player.Main.cam.Shake(.09f * Mathf.Clamp01(8 / Vector3.Distance(transform.position, Player.Main.transform.position)));
                }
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
