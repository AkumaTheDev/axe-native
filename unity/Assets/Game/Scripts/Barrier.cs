using UnityEngine;

// The arm across a way into the warehouse's yard: up for a vehicle or whoever comes near, down again behind them.
public class Barrier : MonoBehaviour
{
    // the middle of the lane it bars, in the yard's own axes
    public Vector3 lane;
    public float near = 7.5f, up = 86;
    public Vector3 axis = Vector3.right;
    float t, seen;
    bool wanted;
    Quaternion flat;
    bool known;

    void Update()
    {
        var p = Player.Main;
        if (!p) return;
        Vector3 mid = transform.parent.TransformPoint(lane), d = p.transform.position - mid;
        if (d.sqrMagnitude > 60 * 60) return;
        // (who drives it does not matter: everybody's vehicles are solid)
        if ((seen -= Time.deltaTime) <= 0) { seen = .2f; wanted = new Vector2(d.x, d.z).magnitude < near || Physics.CheckSphere(mid, near - 1, 1 << Car.Layer, QueryTriggerInteraction.Ignore); }
        float to = Mathf.MoveTowards(t, wanted ? 1 : 0, Time.deltaTime / (wanted ? 1.1f : 2.2f));
        if (to != t) Set(to);
    }

    // 0 across the lane, 1 upright
    public void Set(float to)
    {
        if (!known) { flat = transform.localRotation; known = true; }
        t = to;
        transform.localRotation = Quaternion.AngleAxis(up * Ik.Smooth(t), axis) * flat;
    }
}
