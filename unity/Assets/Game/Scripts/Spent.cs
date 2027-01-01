using System.Collections.Generic;
using UnityEngine;

// Meshes that were made for one thing alone: they go when it goes.
[ExecuteAlways]
public class Spent : MonoBehaviour
{
    public readonly List<Mesh> meshes = new List<Mesh>();
    void OnDestroy() { foreach (var m in meshes) if (m) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); } }
}
