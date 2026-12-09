// Import settings for the images copied from art-source by Tools/sync-assets.mjs.
// The chick is pixel art: point filtering and no compression keep its pixels sharp.
// The zombie chick sheet is the exception (see below).
using UnityEditor;
using UnityEngine;

namespace PewPewSquad.EditorTools
{
    public sealed class SpriteImportRules : AssetPostprocessor
    {
        private const string SpritesFolder = "Assets/PewPewSquad/Resources/Sprites/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(SpritesFolder)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Point;

            // The zombie and the alien are smooth 3D renders in 4x4 sheets (GameView cuts the
            // frames): bilinear, and big enough for the 500 HP giant
            if (assetPath.StartsWith(SpritesFolder + "zombie/") || assetPath.StartsWith(SpritesFolder + "alien/"))
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
            }

            // The poster is a painted illustration, not pixel art: smooth scaling
            if (assetPath.StartsWith(SpritesFolder + "poster/"))
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
            }
        }
    }
}
