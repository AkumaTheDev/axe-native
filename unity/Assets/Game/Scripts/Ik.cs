using UnityEngine;

// Axe's exact two-bone IK (src/main.js solveTwoBoneIK): the middle joint sits on the reach circle, bent towards the pole.
public static class Ik
{
    public static void Turn(Transform t, Quaternion delta, float w = 1) => t.rotation = Quaternion.Slerp(Quaternion.identity, delta, w) * t.rotation;
    public static void Turn(Transform t, Vector3 axis, float degrees) => t.rotation = Quaternion.AngleAxis(degrees, axis) * t.rotation;

    public static void TwoBone(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 pole, float w = 1)
    {
        Vector3 s = upper.position, e = lower.position, h = end.position, to = target - s;
        float a = Vector3.Distance(s, e), b = Vector3.Distance(e, h), c = to.magnitude;
        if (a < 1e-4f || b < 1e-4f || c < 1e-5f || w <= 0) return;
        c = Mathf.Min((a + b) * .999f, Mathf.Max(Mathf.Abs(a - b) + 1e-3f, c));
        Vector3 dir = to.normalized;
        float along = (a * a + c * c - b * b) / (2 * c), up = Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
        pole -= dir * Vector3.Dot(pole, dir);
        if (pole.sqrMagnitude < 1e-8f) pole = Vector3.Cross(dir, Mathf.Abs(dir.y) > .99f ? Vector3.right : Vector3.up);
        Vector3 mid = s + dir * along + pole.normalized * up;
        Turn(upper, Quaternion.FromToRotation(e - s, mid - s), w);
        e = lower.position;
        h = end.position;
        Turn(lower, Quaternion.FromToRotation(h - e, s + dir * c - e), w);
    }

    public static float Ease(float rate, float dt) => 1 - Mathf.Exp(-dt / rate);
    public static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

    public static Transform Find(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        throw new System.Exception("no bone " + name);
    }
}
