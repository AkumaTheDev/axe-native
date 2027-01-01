using UnityEngine;

// Tells the others how the player on this phone stands, after everything has moved him: twenty times a second while somebody is near, else
// twice a second, so that it costs nothing to be alone.
[DefaultExecutionOrder(5)]
public class Sender : MonoBehaviour
{
    public Online online;
    readonly Told told = new Told();
    readonly Wire wire = new Wire(400);
    double next;
    // the car or tiger he used last stays to be seen where he left it
    Told.Has his;

    void LateUpdate()
    {
        double now = Line.Clock;
        if (!online.In || now < next) return;
        next = Mathf.Max((float)(next - now), -.05f) + now + (online.Company ? .05 : .5);
        Take(online.player, told, now);
        wire.Clear();
        told.Write(wire);
        online.State(wire);
    }

    public void Take(Player p, Told t, double now)
    {
        var b = p.body;
        t.at = (uint)(long)(now * 1000);
        t.health = Mathf.RoundToInt(p.Health);
        Teller.Take(b, p, t);
        if (b.car && b.car == p.used) his = Told.Has.Car; else if (b.mount && b.mount == p.tiger) his = Told.Has.Tiger;
        t.has |= his;
        if (his == Told.Has.Car) p.used.Tell(t); else if (his == Told.Has.Tiger) p.tiger.Tell(t);
    }
}
