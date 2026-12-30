using UnityEngine;

// Lays the finished picture of the world on the screen (Lens.cs).
public class Shows : MonoBehaviour
{
    public Lens from;
    void OnPostRender() => from.Lay();
}
