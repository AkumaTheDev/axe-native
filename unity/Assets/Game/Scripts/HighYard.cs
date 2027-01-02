using UnityEngine;

// What the high street has that comes and goes: the picture of each shop behind its windows as long as the shop itself is not there, and the small
// work on the fronts, which is drawn only from near by.
public class HighYard : MonoBehaviour
{
    public GameObject[] plugs;
    public Renderer[] fine;
    // where along the street each of those is, and how far it reaches from there
    public float[] along;
    public const float Reach = 13, Near = 34;
    public void Look(Vector3 eye)
    {
        float x = Land.StreetAt.y - eye.z, y = Mathf.Max(0, Mathf.Abs(eye.x - Land.StreetAt.x) - Parade.Line);
        for (int i = 0; i < fine.Length; i++)
        {
            float d = Mathf.Max(0, Mathf.Abs(x - along[i]) - Reach) + y;
            bool on = d < (fine[i].enabled ? Near + 3 : Near);
            if (fine[i].enabled != on) fine[i].enabled = on;
        }
    }
}
