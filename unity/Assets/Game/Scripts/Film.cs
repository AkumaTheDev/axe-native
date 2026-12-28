using UnityEngine;

// Soft glow, film tone curve, warm grade and darker corners.
[ExecuteAlways, RequireComponent(typeof(Camera))]
public class Film : MonoBehaviour
{
    public Shader shader;
    Material mat;

    void Awake()
    {
        if (!Application.isPlaying) return;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowDistance = 30;
        QualitySettings.shadowCascades = 2;
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.lodBias = 1.5f;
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
        Graphics.Blit(src, dst, mat, 2);
        RenderTexture.ReleaseTemporary(a);
        RenderTexture.ReleaseTemporary(b);
        RenderTexture.ReleaseTemporary(c);
    }
}
