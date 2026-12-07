using UnityEditor;
using UnityEngine;

namespace DermagaLestari.EditorTools
{
    /// <summary>
    /// Import rules for the generated assets in Assets/Models (see Docs/02_ASSET_PIPELINE.md).
    ///  - Textures: *_N.png -> normal map, 512 max, mipmaps, compressed. *_A.png -> sRGB albedo.
    ///  - Models: scale 1 (file scale), no animation (NPC_* excepted), no cameras/lights, embedded materials kept by name
    ///    so <see cref="DLMaterialBuilder"/> can remap them to Assets/Materials/*.mat.
    /// Bump <see cref="Version"/> whenever a rule changes so Unity reimports affected assets.
    /// </summary>
    public class DLImportSettings : AssetPostprocessor
    {
        const uint Version = 4;
        public const string ModelsRoot = "Assets/Models/";
        public const string TexturesRoot = "Assets/Models/Textures/";

        public override uint GetVersion() => Version;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TexturesRoot)) return;
            var ti = (TextureImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool isNormal = file.EndsWith("_N");

            ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !isNormal;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 512;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.alphaSource = isNormal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelsRoot)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            // the story NPCs carry a skeleton and gesture clips
            bool rigged = System.IO.Path.GetFileName(assetPath).StartsWith("NPC_");
            mi.bakeAxisConversion = false;
            mi.importAnimation = rigged;
            mi.animationType = rigged ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.importBlendShapes = false;
            // boats stay CPU-readable: FishingRig bends the player's rod mesh at runtime, and BoatWaterMask builds the
            // invisible water lid from each hull mesh (also in builds)
            string file = System.IO.Path.GetFileName(assetPath);
            mi.isReadable = file.StartsWith("Boat_") || file.StartsWith("PatrolBoat") || file.StartsWith("Trawler");
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
            mi.addCollider = false;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }
    }
}
