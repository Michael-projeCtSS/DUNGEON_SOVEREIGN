using System.Linq;
using UnityEditor;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// Import contract for character art exported by tools/blender/u01_race_bases.py.
    /// FBX in metres, Y-up, front +Z, pivot between the feet. Materials are created as URP assets
    /// by RaceStagingBuilder, so embedded FBX materials are ignored.
    /// </summary>
    public sealed class CharacterArtPostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/DungeonSovereign/Art/Characters/";
        public const string Bodies = Root + "Bodies/";         // U02 rigged bodies: Humanoid avatar + test clips
        public const string Parts = Root + "Parts/";           // U02 hair / facial hair in body bind space
        public const string Equipment = Root + "Equipment/";   // U02 rigid and skinned equipment
        static readonly string[] Loops = { "Idle", "Walk", "Run" };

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
            importer.animationType = ModelImporterAnimationType.None; // rigging is a later, separate gate
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.weldVertices = true;
            if (assetPath.StartsWith(Bodies))
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                importer.importBlendShapes = true;
                importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
                importer.optimizeGameObjects = false;          // equipment attaches to named bones
                importer.skinWeights = ModelImporterSkinWeights.Standard;   // 4 influences
            }
            else if (assetPath.StartsWith(Equipment) || assetPath.StartsWith(Parts))
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.importAnimation = false;
            }
        }

        /// <summary>Clip names without the Blender armature prefix; locomotion clips loop; clips stay in place.</summary>
        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Bodies)) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                string name = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
                c.name = name;
                c.loopTime = Loops.Contains(name);
                c.lockRootRotation = true;
                c.lockRootHeightY = false;
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;   // BC7 colour, BC5 normal
            importer.anisoLevel = 4;                                                // oblique strategy view
            importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;          // keeps painted detail in mips
            if (assetPath.EndsWith("_Normal.png"))
            {
                importer.textureType = TextureImporterType.NormalMap;
            }
            else if (assetPath.EndsWith("_MetallicSmoothness.png"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
            }
            else if (assetPath.Contains("/Parts/") && assetPath.EndsWith("_Strands.png"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.wrapMode = UnityEngine.TextureWrapMode.Repeat;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
            }
        }
    }
}
