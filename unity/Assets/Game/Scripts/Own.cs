using UnityEngine;

// A mesh made for this one thing goes when it goes.
[ExecuteAlways]
public class Own : MonoBehaviour
{
    void OnDestroy() { var f = GetComponent<MeshFilter>(); if (f && f.sharedMesh) { if (Application.isPlaying) Destroy(f.sharedMesh); else DestroyImmediate(f.sharedMesh); } }
}
