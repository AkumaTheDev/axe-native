using System.Linq;
using UnityEngine;

// The traffic lights at the crossing by the shop, and the street name plates: brought in, standing where they belong, in the British order.
public static partial class Build
{
    static Mesh[] Lights()
    {
        var all = Load<GameObject>("Models/signals.fbx").GetComponentsInChildren<MeshFilter>();
        var m = new Mesh[12];
        for (int i = 0; i < 12; i++)
        {
            string name = new[] { "head", "men", "push", "post" }[i / 3] + "_" + i % 3;
            var f = all.FirstOrDefault(a => a.name == name) ?? throw new System.Exception("the traffic lights have no " + name);
            var t = f.transform.localToWorldMatrix;
            for (int k = 0; k < 16; k++) if (Mathf.Abs(t[k] - Matrix4x4.identity[k]) > .001f) throw new System.Exception($"{name} came in turned or in another size: {t}");
            m[i] = f.sharedMesh;
            if (m[i].colors32.Length == 0) throw new System.Exception(name + " lost the numbers of its lamps");
        }
        return m;
    }

    static void Lit_()
    {
        var tar = World.Main.tarmac;
        float c = Roads.Crossing;
        Vector3 mid = Beside(c, 0, 0);
        World.Main.Fill(mid, him.moves);
        tar.Lay(mid, true);
        Physics.SyncTransforms();
        // the order they burn in, and nobody walks while cars may go
        string seen = "";
        for (float t = 0; t < Tarmac.Turn; t += .25f)
        {
            var b = Tarmac.At(7 * Tarmac.Turn + t);
            string now = (b.red ? "R" : "") + (b.amber ? "A" : "") + (b.green ? "G" : "") + (b.man ? "m" : "");
            if (!seen.EndsWith(" " + now)) seen += " " + now;
            Need(!b.man || b.red && !b.amber && !b.green, "the green man burns while cars may go");
        }
        Need(seen == " G A R Rm R RA", "the lights change in the wrong order:" + seen);

        var posts = tar.GetComponentsInChildren<LODGroup>().Where(g => g.name == "Traffic light").ToArray();
        Need(posts.Length == 2, $"{posts.Length} posts with lights at the crossing");
        foreach (var p in posts)
        {
            Vector3 a = p.transform.position;
            float kerb = Roads.Off(a.x, a.z);
            var box = p.GetLODs()[0].renderers[0].bounds;
            Debug.Log($"AXE lights: a post {kerb:0.00} m behind the kerb, {a.z - c:0.00} from the middle of the crossing, {box.max.y - a.y:0.00} m high, {string.Join("/", p.GetLODs().Select(l => l.renderers[0].GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3))} triangles");
            Need(kerb > .5f && kerb < .75f && box.max.y - a.y > 3.3f && box.max.y - a.y < 4, "a traffic light stands wrong");
            Need(!Physics.OverlapCapsule(a + Vector3.up * .5f, a + Vector3.up * 3.6f, .28f).Any(h => h.transform != p.transform && h.name != "Ground"), "a traffic light stands in something");
        }
        // as a driver sees them from either side, each of the four pictures, then close
        foreach (var (name, t) in new[] { ("green", 2f), ("amber", 25f), ("red", 30f), ("both", Tarmac.Turn - 1) })
        {
            tar.Light(t);
            Shot("56-lights-" + name, Beside(c - 15, -2.2f, 1.5f), Beside(c, -.6f, 1.7f), 46, 1400, 800);
        }
        tar.Light(2);
        Shot("56-lights-south", Beside(c + 17, 2.2f, 1.5f), Beside(c, .6f, 1.5f), 46, 1400, 800);
        Shot("56-lights-above", Beside(c - 20, 0, 13), Beside(c, 0, 0), 62, 1400, 1000);
        var west = posts.OrderBy(p => p.transform.position.x).First().transform;
        var east = posts.OrderBy(p => p.transform.position.x).Last().transform;
        Vector3 head = Vector3.up * 2.95f;
        tar.Light(30);
        Shot("56-lights-head", west.position + head + west.forward * 1.9f - west.right * .8f + Vector3.down * .5f, west.position + head, 50, 900, 1100);
        Shot("56-lights-man", west.position + new Vector3(-.4f, 1.6f, 1.7f), east.position + Vector3.up * 2, 42, 1400, 900);
        tar.Light(2);
        Shot("56-lights-box", west.position - west.forward * 1.0f + west.right * .35f + Vector3.up * 1.42f, west.position + Vector3.up * 1.22f, 40, 800, 1000);
        Shot("56-lights-whole", west.position + west.forward * 4.6f - west.right * 3.4f + Vector3.up * 1.6f, west.position + Vector3.up * 1.75f, 50, 900, 1200);

        // the names
        var plates = tar.GetComponentsInChildren<BoxCollider>().Where(b => b.name == "Street name").ToArray();
        Need(plates.Length >= 8 && plates.Length % 8 == 0, $"{plates.Length} street name plates");
        Vector2 ring = Roads.Cross(0, 0);
        foreach (var p in plates)
        {
            Vector3 a = p.transform.position, r = p.transform.right * (p.size.x / 2);
            Need(Mathf.Min(Roads.Off(a.x - r.x, a.z - r.z), Roads.Off(a.x + r.x, a.z + r.z)) > .7f, $"a street name plate reaches over the road at {a}");
        }
        foreach (var (name, p) in new[] { ("arkash", plates.Where(q => q.GetComponent<MeshFilter>().sharedMesh.name == Tarmac.Name(false, 0)).OrderBy(q => (q.transform.position - mid).sqrMagnitude).First()),
            ("eli", plates.Where(q => q.GetComponent<MeshFilter>().sharedMesh.name == Tarmac.Name(true, 0)).OrderBy(q => (q.transform.position - mid).sqrMagnitude).First()) })
        {
            Transform t = p.transform;
            Shot("57-name-" + name, t.position + t.forward * 2.1f + t.right * .5f + Vector3.up * 1.25f, t.position + Vector3.up * .72f, 44, 1300, 800);
            Shot("57-name-" + name + "-far", t.position + t.forward * 9 + Vector3.up * 1.7f, t.position + Vector3.up * .9f, 50, 1400, 800);
        }
        tar.Light(Tarmac.Clock);
        World.Main.Fill(him.transform.position, him.moves);
        tar.Lay(him.transform.position, true);
        Physics.SyncTransforms();
    }
}
