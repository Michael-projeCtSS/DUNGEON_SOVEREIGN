using System.Linq;
using UnityEditor;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// Import contract for third-party animation libraries under Art/Animation/Library/ (U04: Quaternius Universal
    /// Animation Library 1 and 2, CC0): Humanoid avatar from the file, in-place root, loop flags for locomotion.
    /// The files stay local (git-ignored) until their licence files are checked; only the catalogue is versioned.
    /// </summary>
    public sealed class AnimationLibraryPostprocessor : AssetPostprocessor
    {
        public const string Root = "Assets/DungeonSovereign/Art/Animation/Library/";
        static readonly string[] LoopHints = { "idle", "walk", "run", "jog", "sprint", "loop" };

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false; importer.importLights = false;
            importer.resampleCurves = true;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var c in clips)
            {
                var n = c.name.ToLowerInvariant();
                bool loop = LoopHints.Any(n.Contains) && !n.Contains("start") && !n.Contains("stop") && !n.Contains("enter") && !n.Contains("exit");
                c.loopTime = loop;
                c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;   // in place: movement drives the unit
                c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
        }
    }
}
