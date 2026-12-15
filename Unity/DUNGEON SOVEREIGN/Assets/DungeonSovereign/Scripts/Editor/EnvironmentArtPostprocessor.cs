using UnityEditor;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// Import contract for the U04 environment kit (tools/blender/u04_kit.py): FBX in metres, Y-up, room side +Z,
    /// pivot at floor level, no animation or rig; FBX material names are remapped to URP materials by U04CryptBuilder.
    /// Textures: T_*_BaseColor sRGB, T_*_Normal normal maps, max 2048.
    /// </summary>
    public sealed class EnvironmentArtPostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/DungeonSovereign/Art/Environment/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = true;                                   // MeshCollider cooking and tests
            importer.weldVertices = true;
            importer.generateSecondaryUV = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter;
            // CP029: the NecroKit ships .jpg normal maps — "_Normal.png" only made them sRGB Default textures (gamma-bent
            // normals, shimmering highlights). Match by name, keep data maps linear, filter floors at grazing angles.
            var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool normal = name.EndsWith("_Normal");
            bool data = name.EndsWith("_MS") || name.EndsWith("_ORM") || name.EndsWith("_Mask") || name.EndsWith("_Roughness")
                        || name.EndsWith("_Metallic") || name.EndsWith("_MetallicSmoothness") || name.EndsWith("_Occlusion") || name.EndsWith("_Height");
            bool grazing = name.Contains("Floor") || name.Contains("Stone") || name.Contains("Trim") || name.Contains("Marble");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !normal && !data;
            t.mipmapEnabled = true;
            t.anisoLevel = grazing ? 16 : 8;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
