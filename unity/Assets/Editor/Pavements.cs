using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A pavement by a shop is level, as it is in any street: how far it slopes at each of them, from the kerb to the doors. Only where the kerb is
// let down for a crossing may it lean, and where it meets the road's own rounded corner.
public static partial class Build
{
    static void Level()
    {
        foreach (var (name, x0, x1, z0, z1) in new[] { ("first shop", -20f, 20f, 10.8f, 37.2f), ("clothes store", 18f, 32f, 9.6f, 37.2f), ("second shop", -156f, -112f, 688f, 726f), ("donut shop", -156f, -119f, 649f, 686f), ("burger place", -199f, -158f, 688f, 734f), ("high street", -275f, -190f, 655f, 700f) })
        {
            const float Step = .75f;
            var slopes = new List<float>(); float most = 0; Vector2 worst = default;
            // (not where the kerb is let down for the crossing between the first two)
            bool In(float x, float z) => Roads.Paved(x, z) < -.45f && (z > 400 || Mathf.Abs(z - Roads.Crossing) > 3.4f);
            for (float x = x0; x < x1; x += Step)
                for (float z = z0; z < z1; z += Step)
                {
                    if (!In(x, z) || !In(x + Step, z) || !In(x, z + Step)) continue;
                    float h = Land.Bare(x, z), s = new Vector2(Land.Bare(x + Step, z) - h, Land.Bare(x, z + Step) - h).magnitude / Step;
                    slopes.Add(s);
                    if (s > most) { most = s; worst = new Vector2(x, z); }
                }
            slopes.Sort();
            float mean = slopes.Average(), steep = slopes.Count(s => s > .03f) / (float)slopes.Count;
            Debug.Log($"AXE level: {name}: {slopes.Count} places, it slopes {mean * 100:0.0}% on the whole, {most * 100:0.0}% at most at {worst}, over 3% at {steep * 100:0}% of it");
            Need(slopes.Count > 50 && mean < .016f && steep < .16f && most < .22f, $"the pavement by the {name} slopes: {mean * 100:0.0}% on the whole, {most * 100:0.0}% at {worst}");
        }
    }
}
