using UnityEngine;

// A roller door: it goes up when he comes near and down again behind him. Each slat that has reached the top is wound away there.
public class Roller : MonoBehaviour
{
    public MeshFilter curtain;
    public BoxCollider solid;
    public float high = 3, near = 5;
    float t;
    Mesh mesh;
    Vector3[] flat, now;

    void Update()
    {
        var p = Player.Main;
        if (!p) return;
        Vector3 d = p.transform.position - transform.position;
        bool wanted = new Vector2(d.x, d.z).magnitude < near && Mathf.Abs(d.y) < 5;
        // it does not come down on a box, a body or anyone else who lies in the doorway
        if (!wanted && t > 0 && Physics.CheckBox(transform.position + Vector3.up * .6f, new Vector3(1.4f, .5f, .3f), transform.rotation, ~(1 << 2), QueryTriggerInteraction.Ignore) && t > .9f) wanted = true;
        float to = Mathf.MoveTowards(t, wanted ? 1 : 0, Time.deltaTime / (wanted ? .8f : 1.6f));
        if (to != t) Set(to);
    }

    // 0 shut, 1 all the way up; a hand's breadth of it always hangs down
    public void Set(float to)
    {
        t = to;
        if (!mesh)
        {
            mesh = curtain.sharedMesh = Instantiate(curtain.sharedMesh);
            mesh.MarkDynamic();
            flat = mesh.vertices;
            now = new Vector3[flat.Length];
        }
        float up = (high - .12f) * Ik.Smooth(t);
        for (int i = 0; i < flat.Length; i++) now[i] = new Vector3(flat[i].x, Mathf.Min(flat[i].y + up, high), flat[i].z);
        mesh.vertices = now;
        solid.center = new Vector3(0, (high + up) / 2, 0);
        solid.size = new Vector3(solid.size.x, high - up, solid.size.z);
    }
    void OnDestroy() { if (mesh) Destroy(mesh); }
}
