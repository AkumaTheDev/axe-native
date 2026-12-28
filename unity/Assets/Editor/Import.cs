using System.Linq;
using UnityEditor;
using UnityEngine;

public class Import : AssetPostprocessor
{
    bool Mine => assetPath.StartsWith("Assets/Game/");
    bool Hero => assetPath.EndsWith("/hero.fbx");

    void OnPreprocessModel()
    {
        if (!Mine) return;
        var m = (ModelImporter)assetImporter;
        m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.importCameras = m.importLights = false;
        m.isReadable = true;
        m.importAnimation = Hero;
        m.animationType = Hero ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        if (Hero) m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
    }

    void OnPreprocessAnimation()
    {
        if (!Mine || !Hero) return;
        var m = (ModelImporter)assetImporter;
        var clips = m.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = c.name.Split('|').Last();
            c.loopTime = c.name != "swing";
        }
        m.clipAnimations = clips;
    }

    void OnPreprocessTexture()
    {
        if (!Mine) return;
        var t = (TextureImporter)assetImporter;
        bool nor = assetPath.Contains("_nor"), rough = assetPath.Contains("_rough"), cut = assetPath.EndsWith("_diff.png");
        bool hud = assetPath.EndsWith("/hud.png"), splat = assetPath.EndsWith("/splat.png"), fir = assetPath.Contains("/fir_");
        if (nor) t.textureType = TextureImporterType.NormalMap;
        t.sRGBTexture = !nor && !rough && !splat;
        t.wrapMode = hud ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = !hud && !assetPath.EndsWith("/sky.png");
        t.anisoLevel = hud ? 0 : 4;
        t.maxTextureSize = rough ? 512 : fir || splat ? 2048 : 1024;
        t.npotScale = TextureImporterNPOTScale.ToNearest;
        t.alphaIsTransparency = assetPath.EndsWith(".png") && !cut && !splat && !nor;
        t.mipMapsPreserveCoverage = cut;
        t.alphaTestReferenceValue = fir ? .35f : .4f;
        if (hud) t.textureCompression = TextureImporterCompression.Uncompressed;
        var a = t.GetPlatformTextureSettings("Android");
        a.overridden = true;
        a.maxTextureSize = t.maxTextureSize;
        a.format = hud ? TextureImporterFormat.RGBA32 : nor || assetPath.EndsWith(".png") ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
        t.SetPlatformTextureSettings(a);
    }
}
