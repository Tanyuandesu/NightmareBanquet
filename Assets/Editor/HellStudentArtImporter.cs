#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace TaninSokuJigoku.Editor
{
    // All PixelLab source sheets keep exact cells and transparent edges.
    public sealed class HellStudentArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/HellStudent/") ||
                !assetPath.EndsWith(".png")) return;

            var texture = (TextureImporter)assetImporter;
            texture.textureType = TextureImporterType.Default;
            texture.mipmapEnabled = false;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.alphaIsTransparency = true;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.maxTextureSize = 4096;
        }
    }
}
#endif
