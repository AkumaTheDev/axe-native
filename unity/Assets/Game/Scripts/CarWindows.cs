using UnityEngine;

// The four side windows: each slides down into its door by itself (CarGlass.shader draws it lower and nothing of it under the sill).
public partial class Car
{
    readonly float[] down = new float[4], toDown = new float[4];
    // when a passenger on this phone last used one: for a moment the owner's word about it is old
    public readonly float[] mineDown = { -9, -9, -9, -9 };
    static readonly int DropId = Shader.PropertyToID("_CarDrop");
    const float WindowTime = .9f;
    bool slid;
    public float Down_(int i) => down[i];
    public bool Lowered(int i) => toDown[i] > .5f;
    public void Window(int i, float to) => toDown[i] = Mathf.Clamp01(to);
    void Windows(float dt)
    {
        for (int i = 0; i < 4; i++)
        {
            if (down[i] == toDown[i]) continue;
            down[i] = Mathf.MoveTowards(down[i], toDown[i], dt / WindowTime);
            slid = true;
        }
    }
    // the middle of a window in the car's own metres, and the way out through it
    public Vector3 Opening(int i) => leaves[i].t.localPosition + new Vector3(i < 2 ? .17f : -.17f, sheet.pane.y + .17f, i % 2 == 0 ? -.6f : -.45f);
}
