using UnityEngine;

// What is in everybody's van. Its owner tells how many boxes lie in it; whoever takes the wheel of it while it stands empty has them, and what
// was in his own goes to the other one with that. Until they are paid for they are play money on each phone: nothing here may ever be worth a coin.
public partial class Online
{
    public const int Cargo = 14, Keeps = 15, MostBoxes = 30;
    readonly Wire loads = new Wire(8);
    int toldLoad = -1, before;
    double loadsAt;
    static Car VanOf(Player p) { foreach (var c in p.cars) if (Delivery.Hauls(c)) return c; return null; }

    void Loads_(double now)
    {
        if (!In || !Company) { toldLoad = -1; return; }
        var van = VanOf(player);
        if (!van) return;
        int n = player.boxes.Load(van);
        if (n == toldLoad && now < loadsAt) return;
        toldLoad = n; loadsAt = now + (n > 0 ? 1 : 4);
        loads.Clear(); loads.Byte(2); loads.Byte(Cargo); loads.Byte(van.sheet.kind); loads.Byte(n);
        Event(loads);
    }
    void Loaded(int who, int kind, double now)
    {
        if (kind == Keeps)
        {
            // he was in it himself after all: the boxes are his as well
            int to = wire.UShort(), k = wire.Byte() & 15;
            if (wire.Broken || to != Me || k >= player.cars.Length || !Delivery.Hauls(player.cars[k])) return;
            player.boxes.Fill(player.cars[k], before);
            toldLoad = -1;
            return;
        }
        int of = wire.Byte() & 15, n = wire.Byte();
        // (just exchanged: this may be from before)
        if (wire.Broken || !others.TryGetValue(who, out var o) || now < o.spots[of].until) return;
        o.cargo[of] = Mathf.Min(n, MostBoxes);
    }

    // this phone's player has taken the other one's van, and the other way round
    void Took(Other o, Car mine, int had)
    {
        int kind = mine.sheet.kind, got = o.cargo[kind];
        before = had;
        player.boxes.Fill(mine, got);
        o.cargo[kind] = had;
        toldLoad = -1;
        if (got > 0) Says_($"You took {o.name}'s van with {Boxes(got)}");
    }
    void Lost(Other o, Car mine, int his)
    {
        int kind = mine.sheet.kind, had = player.boxes.Load(mine);
        player.boxes.Fill(mine, Mathf.Min(his, MostBoxes));
        o.cargo[kind] = had;
        toldLoad = -1;
        if (had > 0) Says_($"{o.name} took your van with {Boxes(had)}");
    }
    void Keep(int who, int kind) { loads.Clear(); loads.Byte(2); loads.Byte(Keeps); loads.Short(who); loads.Byte(kind); Event(loads); }
    static string Boxes(int n) => n == 1 ? "1 box" : n + " boxes";
    void Says_(string s) { News = s; NewsAt = Time.unscaledTime; }

    // the nearest van with something in it that is not his: where it is, and what it would bring
    public bool Prey(out Vector3 at, out int worth)
    {
        at = Vector3.zero; worth = 0;
        float near = 170 * 170;
        foreach (var o in others.Values)
            for (int k = 0; k < carsLike.Length; k++)
            {
                var c = o.cars[k];
                if (o.cargo[k] == 0 || !c || !c.gameObject.activeSelf) continue;
                float far = (c.At - player.transform.position).sqrMagnitude;
                if (far >= near) continue;
                near = far; at = c.At + Vector3.up * 3.3f; worth = Delivery.Worth(o.cargo[k]);
            }
        return worth > 0;
    }
}
