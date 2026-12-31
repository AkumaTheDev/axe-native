using System.Collections.Generic;
using UnityEngine;

// What a thing in the world is, by its name. A name asked for is a new piece of text every time; so each thing is asked once.
public static class Named
{
    [System.Flags] public enum Of { None = 0, Ground = 1, Rock = 2, Base = 4, Pane = 8 }
    static readonly Dictionary<EntityId, Of> known = new Dictionary<EntityId, Of>();
    public static Of What(Component c)
    {
        var id = c.GetEntityId();
        if (known.TryGetValue(id, out var k)) return k;
        // (what was left behind long ago is forgotten)
        if (known.Count > 4000) known.Clear();
        string n = c.name;
        k = (n == "Ground" ? Of.Ground : 0) | (n == "Rock" ? Of.Rock : 0) | (n.Contains("_base") ? Of.Base : 0) | (n.Contains("pane") ? Of.Pane : 0);
        return known[id] = k;
    }
    public static bool Is(Component c, Of k) => (What(c) & k) != 0;
    public static bool Ground(Component c) => Is(c, Of.Ground);
}
