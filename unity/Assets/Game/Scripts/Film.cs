using UnityEngine;

// Soft glow, film tone curve, warm grade and darker corners.
[ExecuteAlways, RequireComponent(typeof(Camera))]
public class Film : MonoBehaviour
{
    public Shader shader;
    public Transform sun;
    public float expose = 1, shafts = .55f;
    public Color sunTint = new Color(1, .84f, .62f);
    // the air a jetpack shakes: where its nozzles are and how hard it burns, and which way it blows
    public static Vector4 heat;
    public static Vector3 heatDown = Vector3.down;
    Material mat;
    Camera cam;
    Rush rush;

    void Awake()
    {
        if (!Application.isPlaying) return;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        // every tree this near stands as a whole one and throws its shadow (World.Tall), so none comes up all at once; at the edge they fade
        QualitySettings.shadowDistance = 34;
        QualitySettings.shadowCascades = 2;
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.lodBias = 1.6f;
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (!mat) mat = new Material(shader);
        int w = src.width / 4, h = src.height / 4;
        RenderTexture a = RenderTexture.GetTemporary(w, h, 0, src.format), b = RenderTexture.GetTemporary(w / 2, h / 2, 0, src.format), c = RenderTexture.GetTemporary(w / 4, h / 4, 0, src.format);
        a.filterMode = b.filterMode = c.filterMode = FilterMode.Bilinear;
        Graphics.Blit(src, a, mat, 0);
        Graphics.Blit(a, b, mat, 1);
        Graphics.Blit(b, c, mat, 1);
        mat.SetTexture("_Glow", b);
        mat.SetTexture("_Glow2", c);
        mat.SetFloat("_Expose", expose);
        // sun shafts fade in as the camera turns towards the sun
        RenderTexture g = RenderTexture.GetTemporary(w, h, 0, src.format), r = RenderTexture.GetTemporary(w, h, 0, src.format);
        g.filterMode = r.filterMode = FilterMode.Bilinear;
        if (!cam) cam = GetComponent<Camera>();
        Vector3 to = -sun.forward, at = cam.WorldToViewportPoint(cam.transform.position + to * 50);
        float facing = Mathf.Clamp01((Vector3.Dot(cam.transform.forward, to) - .25f) * 1.8f);
        if (facing > 0 && at.z > 0)
        {
            mat.SetVector("_Sun", new Vector4(at.x, at.y, .55f, cam.aspect));
            Graphics.Blit(a, g, mat, 3);
            Graphics.Blit(g, r, mat, 4);
            mat.SetVector("_Sun", new Vector4(at.x, at.y, .16f, cam.aspect));
            Graphics.Blit(r, g, mat, 4);
            mat.SetTexture("_Rays", g);
        }
        else mat.SetTexture("_Rays", Texture2D.blackTexture);
        Vector4 shake = Vector4.zero;
        if (heat.w > 0)
        {
            Vector3 mid = cam.WorldToViewportPoint((Vector3)heat + heatDown * .75f);
            if (mid.z > .2f) shake = new Vector4(mid.x, mid.y, .55f / (mid.z * 2 * Mathf.Tan(cam.fieldOfView / 2 * Mathf.Deg2Rad)), heat.w);
        }
        mat.SetVector("_Heat", shake);
        mat.SetFloat("_Wide", cam.aspect);
        mat.SetColor("_SunTint", sunTint * (shafts * facing));
        if (!rush) rush = GetComponent<Rush>();
        RenderTexture rushes = rush ? rush.Draw(cam, src) : null;
        mat.SetFloat("_Rushes", rushes ? 1 : 0);
        mat.SetTexture("_Rush", rushes ? rushes : Texture2D.blackTexture);
        Graphics.Blit(src, dst, mat, 2);
        if (rushes) RenderTexture.ReleaseTemporary(rushes);
        RenderTexture.ReleaseTemporary(g);
        RenderTexture.ReleaseTemporary(r);
        RenderTexture.ReleaseTemporary(a);
        RenderTexture.ReleaseTemporary(b);
        RenderTexture.ReleaseTemporary(c);
    }
}
