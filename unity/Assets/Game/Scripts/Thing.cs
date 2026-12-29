using UnityEngine;

// One thing on a table of the shop (Loose.cs).
public class Thing : MonoBehaviour
{
    public Loose of;
    public int tray;
    public Rigidbody body;
    // thrown against another tray it takes that one along
    void OnCollisionEnter(Collision c)
    {
        if (c.gameObject.layer == Loose.Layer && c.relativeVelocity.sqrMagnitude > .1f && c.gameObject.TryGetComponent<Thing>(out var t) && t.body.isKinematic) t.of.Wake(t.tray);
    }
}
