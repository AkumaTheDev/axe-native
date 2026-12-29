using UnityEngine;

// Doors that swing away from him when he comes near, and close behind him.
public class Door : MonoBehaviour
{
    public Transform[] leaf;
    public float[] open;
    public float near = 2.6f;
    float t;
    bool solid = true;

    void Update()
    {
        var p = Player.Main;
        if (!p) return;
        float d = float.MaxValue;
        foreach (var l in leaf) d = Mathf.Min(d, (l.position - p.transform.position).sqrMagnitude);
        float was = t;
        t = Mathf.MoveTowards(t, d < near * near ? 1 : 0, Time.deltaTime / .55f);
        if (t != was) Set(t);
    }
    public void Set(float to) { t = to; for (int i = 0; i < leaf.Length; i++) leaf[i].localRotation = Quaternion.Euler(0, open[i] * Ik.Smooth(t), 0); bool still = t <= 0 || t >= 1; if (still != solid) { solid = still; foreach (var l in leaf) if (l.TryGetComponent<Collider>(out var c)) c.enabled = solid; } }
}
