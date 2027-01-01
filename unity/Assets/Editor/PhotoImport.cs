using UnityEditor;
using UnityEngine;

namespace Westward
{
    /// <summary>How the Poly Haven photos and things are taken into the project.</summary>
    public class PhotoImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Photo/")) return;
            var im = (TextureImporter)assetImporter;
            im.sRGBTexture = !assetPath.Contains("_bumps") && !assetPath.Contains("_gloss");
            im.wrapMode = TextureWrapMode.Repeat; im.anisoLevel = 8; im.mipmapEnabled = true; im.maxTextureSize = 1024;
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
