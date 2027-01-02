using System.Linq;
using UnityEditor;
using UnityEngine;

public class Import : AssetPostprocessor
{
    bool Mine => assetPath.StartsWith("Assets/Game/");
    bool Hero => assetPath.EndsWith("/hero.fbx");
    bool Person => assetPath.Contains("/Models/person_") || assetPath.EndsWith("/closet2.fbx");

    void OnPreprocessModel()
    {
        if (!Mine) return;
        var m = (ModelImporter)assetImporter;
        m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.importCameras = m.importLights = false;
        m.isReadable = true;
        m.importAnimation = Hero;
        m.animationType = Hero || Person ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        if (Hero || Person) m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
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

    void OnPreprocessAudio()
    {
        if (!Mine) return;
        var a = (AudioImporter)assetImporter;
        a.forceToMono = true;
        var s = a.defaultSampleSettings;
        s.loadType = AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = AudioCompressionFormat.PCM;
        a.defaultSampleSettings = s;
    }

    // the car's pictures: each sheet is a pile of equal squares, so that one material can wear them all
    void Sheet(TextureImporter t)
    {
        int side = assetPath.EndsWith("van_fine.png") ? 1 : assetPath.EndsWith("car_fine.png") || assetPath.EndsWith("van_wide.png") ? 3 : 5;
        bool bumps = assetPath.EndsWith("car_bump.png");
        t.sRGBTexture = !bumps;
        t.textureShape = TextureImporterShape.Texture2DArray;
        var s = new TextureImporterSettings();
        t.ReadTextureSettings(s);
        s.flipbookColumns = s.flipbookRows = side;
        t.SetTextureSettings(s);
        t.wrapMode = TextureWrapMode.Repeat;
        t.mipmapEnabled = true;
        t.anisoLevel = 4;
        t.maxTextureSize = 4096;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = false;
        var a = t.GetPlatformTextureSettings("Android");
        a.overridden = true;
        a.maxTextureSize = 4096;
        a.format = bumps ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
        t.SetPlatformTextureSettings(a);
    }

    void OnPreprocessTexture()
    {
        if (!Mine) return;
        var t = (TextureImporter)assetImporter;
        if (assetPath.Contains("/Car/") && !assetPath.Contains("/two_") && !assetPath.Contains("/dn_") && !assetPath.Contains("/ml_") && !assetPath.Contains("/mlt_") && !assetPath.Contains("/st_")) { Sheet(t); return; }
        bool nor = assetPath.Contains("_nor") || (assetPath.Contains("/ware_") || assetPath.Contains("/drip_") || assetPath.Contains("/two_") || assetPath.Contains("/st_")) && assetPath.EndsWith("_n.jpg"), rough = assetPath.Contains("_rough"), cut = assetPath.EndsWith("_diff.png");
        bool splat = assetPath.EndsWith("/splat.png"), fir = assetPath.Contains("/fir_");
        if (nor) t.textureType = TextureImporterType.NormalMap;
        bool data = assetPath.EndsWith("/road_data.png") || assetPath.EndsWith("/pave_data.png"), way = assetPath.EndsWith("/road_diff.jpg") || assetPath.EndsWith("/road_nor.jpg") || assetPath.EndsWith("/pave_diff.jpg") || assetPath.EndsWith("/pave_nor.jpg");
        t.sRGBTexture = !nor && !rough && !splat && !data;
        bool shop = assetPath.Contains("/shop_"), light = assetPath.EndsWith("/shop_light.png") || assetPath.Contains("/ml_") && assetPath.EndsWith("_light.png") || assetPath.EndsWith("/two_light.png") || assetPath.EndsWith("/dn_light.png"), pic = assetPath.EndsWith("/pictures_diff.png");
        if ((assetPath.EndsWith("shop_shell_floor_n.png") || assetPath.EndsWith("shop_out_blue_n.png"))) { nor = true; t.textureType = TextureImporterType.NormalMap; t.sRGBTexture = false; }
        if (light || assetPath.EndsWith("shop_shell_floor_s.png") || assetPath.EndsWith("ware_floor_s.jpg")) t.sRGBTexture = false;
        t.wrapMode = light || pic ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.mipmapEnabled = true;
        t.anisoLevel = way ? 8 : 4;
        t.maxTextureSize = rough ? 512 : pic ? 4096 : fir || way || splat || light || assetPath.EndsWith("/seats_diff.jpg") || assetPath.EndsWith("/signals_diff.jpg") || assetPath.EndsWith("/mway_signs.jpg") || assetPath.EndsWith("/streets_diff.jpg") || assetPath.EndsWith("/ware_props.jpg") || assetPath.EndsWith("/drip_props.jpg") || assetPath.EndsWith("/dn_props.jpg") || assetPath.Contains("/ml_") || assetPath.EndsWith("/dn_goods.jpg") || assetPath.EndsWith("/dn_sign.png") || assetPath.EndsWith("/two_props.jpg") || assetPath.EndsWith("/two_goods.jpg") || assetPath.EndsWith("/drip_tees.jpg") ? 2048 : 1024;
        t.npotScale = TextureImporterNPOTScale.ToNearest;
        t.alphaIsTransparency = assetPath.EndsWith(".png") && !cut && !splat && !nor && !light && !data;
        t.mipMapsPreserveCoverage = cut;
        t.alphaTestReferenceValue = fir ? .35f : .4f;
        var a = t.GetPlatformTextureSettings("Android");
        a.overridden = true;
        a.maxTextureSize = t.maxTextureSize;
        a.format = (shop || assetPath.Contains("/two_") || assetPath.Contains("/dn_") || assetPath.Contains("/ware_") || assetPath.Contains("/drip_")) && !light && !nor ? TextureImporterFormat.ASTC_5x5 : pic ? TextureImporterFormat.ASTC_6x6 : nor || assetPath.EndsWith(".png") ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
        t.SetPlatformTextureSettings(a);
        if (!assetPath.EndsWith("/hud_keys.png")) return;
        // the blurs of the buttons: numbers, not colours, and too soft to be packed
        t.sRGBTexture = t.alphaIsTransparency = t.mipmapEnabled = t.mipMapsPreserveCoverage = false;
        t.wrapMode = TextureWrapMode.Clamp;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        a.format = TextureImporterFormat.RGBA32;
        t.SetPlatformTextureSettings(a);
    }
}
