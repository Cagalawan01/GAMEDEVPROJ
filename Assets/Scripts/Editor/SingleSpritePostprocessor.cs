#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class SingleSpritePostprocessor : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Resources/"))
        {
            if (assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
            {
                TextureImporter importer = (TextureImporter)assetImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                }
            }
        }
    }
}
#endif
