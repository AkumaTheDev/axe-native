using UnityEngine;

// How a body that is hit but still stands takes it, as the people of the shop do (Person.Reel): it bends round where it went in, is turned by it,
// the limb that was struck is knocked away, and it comes up again. For the player here, and for the others until their own phones have answered.
public class Reeling
{
    readonly Transform spine, chest, head;
    readonly Transform[] arm = new Transform[2];
    public float Left { get; private set; }
    float lasts, most;
    Vector3 axis;
    float twist;
    int limb;

    public Reeling(Transform model)
    {
        spine = Ik.Find(model, "spine"); chest = Ik.Find(model, "chest"); head = Ik.Find(model, "head");
        arm[0] = Ik.Find(model, "upper_arm.L"); arm[1] = Ik.Find(model, "upper_arm.R");
    }
    public void Hit(Vector3 middle, Vector3 at, Vector3 dir, int part, float amount, float seconds = .75f)
    {
        Left = 1; lasts = seconds; most = amount; limb = part;
        Vector3 way = new Vector3(dir.x, 0, dir.z).normalized;
        axis = Vector3.Cross(Vector3.up, way);
        twist = Mathf.Clamp(Vector3.Dot(Vector3.Cross(at - middle, way), Vector3.up) * 260, -34, 34);
    }
    public void Stop() { Left = 0; }
    // after he has been posed. sits: his trunk stays where the seat has it; free: his hands hold nothing together
    public void Put(float dt, bool sits, bool free)
    {
        if (Left <= 0) return;
        Left = Mathf.MoveTowards(Left, 0, dt / lasts);
        float k = most * Ik.Smooth(Mathf.Min(1, (1 - Left) * 12 * lasts)) * Ik.Smooth(Mathf.Min(1, Left * 1.5f));
        bool skull = limb == Online.Skull;
        if (!sits)
        {
            Ik.Turn(spine, axis, (skull ? 13 : 24) * k);
            Ik.Turn(chest, axis, (skull ? 10 : -10) * k);
            Ik.Turn(chest, Vector3.up, twist * k);
        }
        Ik.Turn(head, axis, (skull ? 40 : 22) * k);
        if (sits) return;
        // the arm that was struck flies back; the others come up to where it hurts
        for (int i = 0; i < 2; i++)
        {
            bool struck = limb == 6 + i * 2 || limb == 7 + i * 2;
            if (struck) Ik.Turn(arm[i], axis, 48 * k); else if (free) Ik.Turn(arm[i], axis, -30 * k);
        }
    }
}
