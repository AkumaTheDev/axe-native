using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Motion blur while he rides: the forest streaks by, near things more than far ones, and what he rides and he himself stay sharp. It costs
// nothing on foot and at a walk. For anything he will ride later it is enough that Along holds its parts and Velocity its speed.
[DefaultExecutionOrder(20)]
public class Rush : MonoBehaviour
{
    public Material mat;
    public Body body;
    // how long the shutter is open (s), how much of a turn of the camera shows, and the longest streak (in picture heights)
    public const float Shutter = 1 / 42f, Turned = .3f, Most = .085f, From = 3.6f, Full = 8.5f;
    // how the camera goes through the world now, and how much of it shows; static, for the check pictures are taken by copies of the camera
    public static Vector3 Velocity, Spin;
    public static float Amount;
    // left out for a few pictures (Weigh.cs)
    public static bool Off;
    public static readonly List<Renderer> Along = new List<Renderer>();
    // how many pieces each is drawn in (asking a renderer for its materials makes a new list of them every time)
    static readonly List<int> pieces = new List<int>();
    static readonly List<Material> mats = new List<Material>();
    static readonly List<LODGroup> groups = new List<LODGroup>();
    static readonly HashSet<Renderer> finer = new HashSet<Renderer>();
    public static int Pieces(Renderer r) { r.GetSharedMaterials(mats); int n = mats.Count; mats.Clear(); return n; }
    static readonly List<Renderer> found = new List<Renderer>();
    Quaternion was;
    float next;
    Component on;
    bool fresh;
    CommandBuffer draw;

    void OnDisable() { draw?.Release(); draw = null; if (Application.isPlaying) { Amount = 0; Along.Clear(); pieces.Clear(); } }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        var ride = body.Carrier;
        if (dt <= 0) return;
        if (!ride) { Amount = 0; fresh = false; next = 0; return; }
        Vector3 spin = Vector3.zero;
        if (fresh)
        {
            (transform.rotation * Quaternion.Inverse(was)).ToAngleAxis(out float a, out var axis);
            if (a > 180) a -= 360;
            if (Mathf.Abs(a) > .001f && Mathf.Abs(a) < 40) spin = axis * (a / dt);
        }
        was = transform.rotation;
        float k = Ik.Ease(.05f, dt);
        Velocity = fresh ? Vector3.Lerp(Velocity, body.CarryGoing, k) : body.CarryGoing;
        Spin = fresh ? Vector3.Lerp(Spin, spin, k) : Vector3.zero;
        fresh = true;
        Amount = Ik.Smooth(Mathf.InverseLerp(From, Full, Velocity.magnitude));
        // (now and then anew, for what he holds changes)
        if ((next -= dt) <= 0 || ride != on) { next = 2; on = ride; Goes(body, ride); }
    }

    // he and what he rides; their shades lie on the ground and are the ground's
    public static void Goes(Body body, Component ride)
    {
        Along.Clear(); pieces.Clear();
        foreach (var from in new Component[] { body, ride })
        {
            // of a thing that has several finenesses one that is coarse will do: this picture is a quarter as wide and high. (All four of the
            // car were drawn here, 390,000 triangles for every picture)
            finer.Clear();
            from.GetComponentsInChildren(groups);
            foreach (var g in groups)
            {
                var l = g.GetLODs();
                int coarse = Mathf.Min(2, l.Length - 1);
                for (int i = 0; i < l.Length; i++) if (i != coarse) foreach (var r in l[i].renderers) if (r) finer.Add(r);
                foreach (var r in l[coarse].renderers) finer.Remove(r);
            }
            from.GetComponentsInChildren(found);
            foreach (var r in found) if ((r is SkinnedMeshRenderer || r is MeshRenderer) && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && !finer.Contains(r) && r.name != "Shade") { Along.Add(r); pieces.Add(Pieces(r)); }
        }
    }

    // the half picture with everything drawn out; its alpha says how much of it to take. Null: nothing rushes
    public RenderTexture Draw(Camera cam, RenderTexture src)
    {
        if (!mat || Off || Amount < .02f || !World.Main) return null;
        int w = src.width / 4, h = src.height / 4;
        var kind = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf) ? RenderTextureFormat.RGHalf : RenderTextureFormat.ARGBHalf;
        var relief = RenderTexture.GetTemporary(w, h, 24, kind, RenderTextureReadWrite.Linear);
        relief.filterMode = FilterMode.Bilinear;
        draw ??= new CommandBuffer { name = "Relief" };
        draw.Clear();
        draw.SetRenderTarget(relief);
        // what is not drawn is as far off as the mist lets one see
        draw.ClearRenderTarget(true, true, new Color(90, 0, 0, 0));
        draw.SetViewProjectionMatrices(cam.worldToCameraMatrix, cam.nonJitteredProjectionMatrix);
        World.Main.Relief(draw, mat, cam);
        for (int k = 0; k < Along.Count; k++)
        {
            var r = Along[k];
            if (r && r.enabled && r.gameObject.activeInHierarchy) for (int i = 0; i < pieces[k]; i++) draw.DrawRenderer(r, mat, i, 1);
        }
        Graphics.ExecuteCommandBuffer(draw);

        var t = cam.transform;
        float up = Mathf.Tan(cam.fieldOfView / 2 * Mathf.Deg2Rad), wide = up * cam.aspect, open = Shutter * Amount;
        Quaternion back = Quaternion.AngleAxis(-Spin.magnitude * open * Turned, Spin.sqrMagnitude > 0 ? Spin.normalized : Vector3.up);
        mat.SetVector("_Fore", t.forward); mat.SetVector("_Right", t.right * wide); mat.SetVector("_Up", t.up * up);
        mat.SetVector("_Went", Velocity * open);
        mat.SetVector("_Fore0", back * t.forward); mat.SetVector("_Right0", back * t.right / wide); mat.SetVector("_Up0", back * t.up / up);
        mat.SetFloat("_Wide", cam.aspect); mat.SetFloat("_Most", Most);
        mat.SetTexture("_Relief", relief);
        RenderTexture half = RenderTexture.GetTemporary(src.width / 2, src.height / 2, 0, RenderTextureFormat.ARGBHalf), done = RenderTexture.GetTemporary(half.width, half.height, 0, RenderTextureFormat.ARGBHalf);
        half.filterMode = done.filterMode = FilterMode.Bilinear;
        half.wrapMode = TextureWrapMode.Clamp;
        Graphics.Blit(src, half, mat, 2);
        // where each spot goes, and the longest way in and round each tile, half a longest streak wide
        RenderTexture Small(int x, int y, FilterMode f) { var r = RenderTexture.GetTemporary(x, y, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); r.filterMode = f; r.wrapMode = TextureWrapMode.Clamp; return r; }
        RenderTexture ways = Small(w, h, FilterMode.Bilinear), tiles = Small(Mathf.CeilToInt(w / 12f), Mathf.CeilToInt(h / 12f), FilterMode.Point), round = Small(tiles.width, tiles.height, FilterMode.Point);
        Graphics.Blit(relief, ways, mat, 3);
        Graphics.Blit(ways, tiles, mat, 4);
        Graphics.Blit(tiles, round, mat, 5);
        mat.SetTexture("_Ways", ways); mat.SetTexture("_Tiles", round);
        Graphics.Blit(half, done, mat, 6);
        RenderTexture.ReleaseTemporary(ways); RenderTexture.ReleaseTemporary(tiles); RenderTexture.ReleaseTemporary(round);
        RenderTexture.ReleaseTemporary(half);
        RenderTexture.ReleaseTemporary(relief);
        return done;
    }
}
