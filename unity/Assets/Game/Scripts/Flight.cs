using UnityEngine;

// How he is moving, read from 00's movement each frame for everything that needs to know.
public class Flight
{
    public float up, spent;
    public bool thrust, Airborne;
    public Vector3 across;

    public void Read(Moves m) { up = m.Up; spent = m.Spent; thrust = m.Thrust; Airborne = m.Airborne; across = m.Across; }
}
