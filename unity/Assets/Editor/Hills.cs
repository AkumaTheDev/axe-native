using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The steepest banks of the forest near the start: he runs, sprints and jumps up and down them and stays on top of the ground.
public static partial class Build
{
    static List<(Vector2 at, float way, float steep, float rise)> Banks()
    {
        // a bank is a straight way of eight metres with no tree and no wall on it
        var banks = new List<(Vector2 at, float way, float steep, float rise)>();
        for (int x = -90; x <= 90; x += 3)
            for (int z = -90; z <= 90; z += 3)
                for (int k = 0; k < 8; k++)
                {
                    Vector2 d = new Vector2(Mathf.Sin(k * Mathf.PI / 4), Mathf.Cos(k * Mathf.PI / 4)), a = new Vector2(x, z);
                    float steep = 0, h = H(a.x, a.y), first = h;
                    bool free = true;
                    for (float u = .5f; u <= 8 && free; u += .5f)
                    {
                        Vector2 p = a + d * u;
                        float n = H(p.x, p.y);
                        steep = Mathf.Max(steep, (n - h) * 2);
                        h = n;
                        plots.Clear();
                        Land.Near(p.x, p.y, 1.5f, plots);
                        free = plots.Count == 0;
                        int i = Mathf.FloorToInt(p.x / Land.TreeCell), j = Mathf.FloorToInt(p.y / Land.TreeCell);
                        for (int q = 0; q < 9 && free; q++) { var t = Land.TreeAt(i + q % 3 - 1, j + q / 3 - 1); free = !t.here || (t.at - p).magnitude > 1.3f; }
                    }
                    if (free) banks.Add((a, k * 45, steep, h - first));
                }
        var chosen = new List<(Vector2 at, float way, float steep, float rise)>();
        foreach (var b in banks.OrderByDescending(b => b.rise)) if (chosen.Count < 4 && chosen.All(c => (c.at - b.at).magnitude > 15)) chosen.Add(b);
        Need(chosen.Count == 4, "no banks found");
        return chosen;
    }

    static void Hills()
    {
        Weapon(false);
        var chosen = Banks();
        int shot = 0;
        foreach (var b in chosen)
        {
            foreach (var (how, stick, sprint, jump, down) in new[] { ("run up", 1f, false, false, false), ("sprint up", 1f, true, false, false), ("jump up", 1f, true, true, false), ("sprint down", 1f, true, false, true) })
            {
                Vector3 way = Quaternion.Euler(0, b.way, 0) * Vector3.forward, from = new Vector3(b.at.x, 0, b.at.y) + (down ? way * 8 : Vector3.zero);
                Stand(from.x, from.z, down ? b.way + 180 : b.way);
                Play(20);
                float deep = 0, shoe = 0, high = 0, sum = 0;
                int n = 0;
                Vector3 at0 = him.moves.At;
                for (int i = 0; i < 150; i++)
                {
                    Play(1, stick, sprint, jump && i % 50 > 35);
                    Vector3 p = him.moves.At;
                    if ((p - at0).magnitude > 9) break;
                    deep = Mathf.Max(deep, H(p.x, p.z) - p.y);
                    for (int k = 0; k < 2; k++)
                    {
                        float g = him.feet.SoleGap(k);
                        // rocks and trunks he runs against say nothing about the hill
                        Vector3 toe = Ik.Find(him.model, k == 0 ? "toes.L" : "toes.R").position;
                        if (g > .9f || shoved || him.moves.Holds || Physics.OverlapSphere(toe, .3f, Feet.World, QueryTriggerInteraction.Ignore).Any(c => c.name != "Ground")) continue;
                        if (-g > .08f && -g > shoe) Debug.Log($"AXE shoe {-g * 1000:0} mm in, bank {shot}, {how}, step {i}: airborne {him.moves.Airborne}, stage {him.moves.Stage}, planted {him.moves.Planted(k)}, under it {(Physics.Raycast(toe + Vector3.up * .4f, Vector3.down, out var what, 1.2f, Feet.World, QueryTriggerInteraction.Ignore) ? what.collider.name : "nothing")}, he is {(H(p.x, p.z) - p.y) * 1000:0} mm under");
                        shoe = Mathf.Max(shoe, -g);
                        if (him.moves.Planted(k) && !shoved) { high = Mathf.Max(high, g); sum += Mathf.Abs(g); n++; }
                    }
                    if (i == 40 || i == 46) Shot($"14-hill-{shot}-{how.Replace(' ', '-')}-{i}", p + Quaternion.Euler(0, b.way + 90, 0) * Vector3.forward * 2.6f + Vector3.up * 1.0f, p + Vector3.up * .55f, 46, 960, 592);
                }
                Vector3 end = him.moves.At;
                Debug.Log($"AXE bank {shot}, {b.rise:0.0} m in 8, steepest {b.steep:0.00}, {how}: he is {deep * 1000:0} mm under at most, a shoe {shoe * 1000:0} mm in, a standing shoe {sum / Mathf.Max(1, n) * 1000:0} mm off on average, {high * 1000:0} at most; went {(end - at0).magnitude:0.0} m, {end.y - at0.y:0.0} up");
                Need(deep < .2f, $"he runs into the hill ({how}, {deep:0.00} m)");
                Need(shoe < (jump ? .13f : .08f), $"his shoes go into the hill ({how}, {shoe * 1000:0} mm)");
            }
            shot++;
        }
    }
    static readonly List<Land.Spot> plots = new List<Land.Spot>();
}
