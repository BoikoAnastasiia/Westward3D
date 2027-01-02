using UnityEditor;
using UnityEngine;

namespace Westward
{
    /// <summary>How the Poly Haven photos and things are taken into the project.</summary>
    public class PhotoImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var im = (TextureImporter)assetImporter;
            if (assetPath.StartsWith("Assets/Resources/Icons/")) { im.mipmapEnabled = true; im.alphaIsTransparency = true; im.wrapMode = TextureWrapMode.Clamp; im.filterMode = FilterMode.Trilinear; im.textureCompression = TextureImporterCompression.Uncompressed; }
            if (assetPath.StartsWith("Assets/Backdrop/")) { im.npotScale = TextureImporterNPOTScale.None; im.maxTextureSize = 8192; im.wrapModeU = TextureWrapMode.Mirror; im.wrapModeV = TextureWrapMode.Clamp; im.mipmapEnabled = true; im.filterMode = FilterMode.Trilinear; im.anisoLevel = 4; im.alphaIsTransparency = true; im.textureCompression = TextureImporterCompression.CompressedHQ; }
            if (!assetPath.StartsWith("Assets/Photo/")) return;
            im.sRGBTexture = !assetPath.Contains("_bumps") && !assetPath.Contains("_gloss") && !assetPath.Contains("/Deep") && !assetPath.Contains("/Coat") && !assetPath.Contains("/Kerchief") && !assetPath.Contains("/Print");
            im.wrapMode = TextureWrapMode.Repeat; im.anisoLevel = 8; im.mipmapEnabled = true; im.maxTextureSize = 1024;
            if (assetPath.Contains("DeepFaceHair")) im.maxTextureSize = 2048;
            if (assetPath.Contains("Sprigs")) { im.maxTextureSize = 2048; im.wrapMode = TextureWrapMode.Clamp; im.mipMapsPreserveCoverage = true; im.alphaTestReferenceValue = 0.5f; }
            im.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/Things/")) return;
            var im = (ModelImporter)assetImporter;
            im.materialImportMode = ModelImporterMaterialImportMode.None; im.importAnimation = false; im.isReadable = assetPath.Contains("Cliff"); im.useFileScale = false; im.globalScale = 1;
        }
    }
}
