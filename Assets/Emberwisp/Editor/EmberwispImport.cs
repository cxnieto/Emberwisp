using System.IO;
using UnityEditor;
using UnityEngine;

public class EmberwispImport : AssetPostprocessor
{
    const string Root = "Assets/Emberwisp/Resources/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var importer = (TextureImporter)assetImporter;
        string file = Path.GetFileNameWithoutExtension(assetPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 4096;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = !assetPath.Contains("/UI/") && file is not ("white" or "glow") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        var pivot = new Vector2(0.5f, 0.5f);
        importer.mipmapEnabled = false;
        importer.spritePixelsPerUnit = 100f;

        if (assetPath.StartsWith(Root + "Art/"))
        {
            bool set = file.StartsWith("bg") || file.StartsWith("sky") || file is "curtain" or "valance" or "audience";
            importer.mipmapEnabled = !set && file != "white";
            importer.spritePixelsPerUnit = set ? 108f : 128f;
            if (file.EndsWith("_bot") || file == "tail") pivot.y = file == "gbear_bot" ? 0.985f : 0.97f;
            else if (file.EndsWith("_top") || file is "snuffer" or "beak") pivot.y = file == "gbear_top" ? 0.015f : 0.03f;
            else if (file == "carp") pivot.y = 0.89f;
            else if (file.StartsWith("lamp")) pivot.y = 0.533f;
            else if (file.StartsWith("tassel")) pivot.y = 1f;
            else if (file == "flame") pivot.y = 0.05f;
            else if (file.StartsWith("bg") || file.StartsWith("sky")) pivot.y = 0f;
            else if (file == "curtain") pivot = new Vector2(0f, 1f);
            else if (file == "valance") pivot.y = 1f;
            else if (file == "audience") pivot.y = 0f;
            else if (file == "guard0_part") pivot = new Vector2(0.12f, 0.08f);
            else if (file == "guard1_part") pivot = new Vector2(0.08f, 0.05f);
            else if (file == "guard2_part") pivot = new Vector2(0.05f, 0.5f);
            else if (file == "guard3_part") pivot = new Vector2(0.5f, 0.95f);
            else if (file == "guard4_part") pivot = new Vector2(0.95f, 0.65f);
        }
        importer.spriteBorder = file switch
        {
            "bill" or "dark" or "card" or "card_on" => Vector4.one * 60f,
            "button" or "button_on" or "button_off" => new Vector4(60f, 40f, 60f, 40f),
            "ribbon" => new Vector4(60f, 40f, 60f, 40f),
            _ => Vector4.zero,
        };
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);
    }
}
