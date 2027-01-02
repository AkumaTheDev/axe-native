using UnityEngine;

// What the middle of the mall has that moves: its stairs, and the boards in the doorways of shops that are not there yet.
public class MallYard : MonoBehaviour
{
    // each lane's steps, and whether it goes up
    public Transform[] lanes;
    public bool[] ups;
    public GameObject[] plugs;
    // one step is this deep and this high; half a metre a second, as moving stairs go
    public const float Deep = .2875f, High = .1775f, Pace = .5f;
    // the slopes: from here at the foot to here at the top, in the mall's own axes
    public static readonly Vector2[] Foot = { new Vector2(53.0f, 62.1f), new Vector2(80.0f, 70.9f) };
    Vector3[] rest;
    float at;

    public static bool Lane(Vector3 p, out int stair, out int lane)
    {
        float x = Land.MallAt.x - p.x, y = Land.MallAt.y + Mall.Back + 63 - p.z, z = p.y - Land.Mall.height - .04f;
        stair = lane = -1;
        for (int i = 0; i < 2; i++)
        {
            float t = Mathf.InverseLerp(Foot[i].x, Foot[i].y, y);
            if (t <= 0 || t >= 1 || Mathf.Abs(x) > 1.62f || Mathf.Abs(z - t * 5.62f) > .5f) continue;
            stair = i; lane = x < .14f ? 0 : 1;
            return true;
        }
        return false;
    }
    static float Slope(int stair, float y) => Mathf.InverseLerp(Foot[stair].x, Foot[stair].y, y) * 5.62f;
    public bool Up(int stair, int lane) => ups[stair * 2 + lane];
    // he is taken along, as the stairs go
    public void Carry(Moves m, float dt)
    {
        if (m.Airborne || !Lane(m.At, out int s, out int l)) return;
        float way = Mathf.Sign(Foot[s].y - Foot[s].x) * (Up(s, l) ? 1 : -1), go = Pace * Deep / Mathf.Sqrt(Deep * Deep + High * High) * dt;
        // up or down with the step under him, and onto it should he be a little off it
        float y = Land.MallAt.y + Mall.Back + 63 - m.At.z, off = Land.Mall.height + .04f + Slope(s, y) - m.At.y;
        m.Ride(new Vector3(0, Slope(s, y + way * go) - Slope(s, y) + Mathf.Clamp(off, -.3f * dt, .3f * dt), -way * go));
    }
    void Update()
    {
        if (rest == null) { rest = new Vector3[lanes.Length]; for (int i = 0; i < rest.Length; i++) rest[i] = lanes[i].localPosition; }
        at = Mathf.Repeat(at + Time.deltaTime * Pace / Mathf.Sqrt(Deep * Deep + High * High), 1);
        for (int i = 0; i < lanes.Length; i++)
        {
            float k = ups[i] ? at : 1 - at, way = Mathf.Sign(Foot[i / 2].y - Foot[i / 2].x);
            lanes[i].position = lanes[i].parent.TransformPoint(rest[i]) + new Vector3(0, High, -way * Deep) * (k - 1);
        }
    }
}
