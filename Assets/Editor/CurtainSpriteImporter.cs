using UnityEditor;
using UnityEngine;

/// <summary>Import settings for the emitter curtain sprites: pixel art, tiled, PPU 32</summary>
public class CurtainSpriteImporter : AssetPostprocessor
{
    private const string Folder = "Assets/Resource/Interactable/Curtain/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;

        // Tiled draw mode needs a Full Rect mesh
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
