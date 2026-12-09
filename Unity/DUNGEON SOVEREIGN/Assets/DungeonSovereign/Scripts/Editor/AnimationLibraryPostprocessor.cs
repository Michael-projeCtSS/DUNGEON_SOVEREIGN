using System.Linq;
using UnityEditor;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// Import contract for third-party animation libraries under Art/Animation/Library/ (U04: Quaternius Universal
    /// Animation Library 1 and 2, CC0): Humanoid avatar from the file, root travel/yaw extracted (U09 policy), loop flags for locomotion. Also Mixamo packs (U09).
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
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            foreach (var c in clips)
            {
                // Mixamo files hold one take named "mixamo.com": the file name is the clip name
                if (c.name == "mixamo.com" || c.name.StartsWith("Take 0")) c.name = file;
                var n = c.name.ToLowerInvariant();
                bool loop = LoopHints.Any(n.Contains) && !n.Contains("start") && !n.Contains("stop") && !n.Contains("enter")
                            && !n.Contains("exit") && !n.Contains("turn") && !n.Contains("to ") && !n.Contains("jump");
                c.loopTime = loop;
                // U09 root policy: travel and yaw are EXTRACTED to the root (not baked into the pose), so an in-place
                // unit (applyRootMotion off, moved by NavMesh / script) keeps its body over the root instead of walking
                // off and snapping back at the loop; states that need it (turns, lunges) apply the extracted motion
                // through DungeonSovereign.Characters.RootMotionPolicy. Height stays in the pose (falls, sits, jumps).
                c.lockRootRotation = false; c.keepOriginalOrientation = true;
                c.lockRootPositionXZ = false; c.keepOriginalPositionXZ = false;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
            }
            importer.clipAnimations = clips;
        }
    }
}
