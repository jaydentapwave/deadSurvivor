using UnityEditor;
using UnityEngine;

public static class ForestCastImporter
{
    private const string Folder = "Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/ForestCast";

    [MenuItem("DeadSurvivor/Forest Pixel/Import member motion")]
    public static void ImportMotion()
    {
        const string folder = "Assets/Game/03.Resources/Art/AIGenerated/Resources/Art/ForestMotion";
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            SaveSpriteTexture(importer);
        }
    }

    [MenuItem("DeadSurvivor/Forest Pixel/Import battle sprites")]
    public static void Import()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var road = path.StartsWith(Folder + "/fp_road", System.StringComparison.Ordinal);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = road ? 1 : Const.PixelsPerUnit;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = !road;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)(road ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
            settings.spritePivot = road ? Vector2.one * .5f : Vector2.right * .5f;
            // Keep the canopy, buildings and foreground intact when widening the playable lane.
            settings.spriteBorder = road ? new Vector4(0, 215, 0, 680) : Vector4.zero;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            SaveSpriteTexture(importer);
        }
    }

    private static void SaveSpriteTexture(TextureImporter importer)
    {
        foreach (string platform in new[] { "Android", "iPhone" })
        {
            var mobile = importer.GetPlatformTextureSettings(platform);
            mobile.overridden = true;
            mobile.format = TextureImporterFormat.RGBA32;
            mobile.maxTextureSize = 2048;
            importer.SetPlatformTextureSettings(mobile);
        }
        importer.SaveAndReimport();
    }
}
