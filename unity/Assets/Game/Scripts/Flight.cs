using UnityEngine;

// How he is moving, read from 00's movement each frame for everything that needs to know.
public class Flight
{
    public float up, spent;
    public bool thrust, Airborne;
    public Vector3 across;
    // how far he dropped (m), told in the step he lands: from where he last was not falling, or held himself up with the jetpack.
    // His speed says little: 00 lets nobody fall faster than he does after three metres
    public float fell;
    float high;

    public void Read(Moves m)
    {
        bool was = Airborne;
        up = m.Up; spent = m.Spent; thrust = m.Thrust; Airborne = m.Airborne; across = m.Across;
        float y = m.At.y;
        fell = was && !Airborne ? Mathf.Max(0, high - y) : 0;
        if (!Airborne || up > -2) high = y;
    }
}
