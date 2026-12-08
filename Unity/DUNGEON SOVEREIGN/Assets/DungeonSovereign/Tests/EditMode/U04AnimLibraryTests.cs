using System.Linq;
using DungeonSovereign.Animation;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U04 library trial: runs only after the owner places the Quaternius UAL files (otherwise NOT RUN / ignored).</summary>
    public sealed class U04AnimLibraryTests
    {
        [Test]
        public void CatalogueCoversCoreMotionsWithHumanoidClips()
        {
            if (U04AnimLibraryBuilder.LibraryClips().Count == 0) Assert.Ignore("NOT RUN: animation library not downloaded yet");
            var cat = AssetDatabase.LoadAssetAtPath<AnimationCatalog>(U04AnimLibraryBuilder.CatalogPath);
            Assert.IsNotNull(cat, "run U04AnimLibraryBuilder.BuildCatalog");
            foreach (var m in new[] { MotionId.Idle, MotionId.Walk, MotionId.Run, MotionId.Death })
                Assert.IsTrue(cat.Find(m)?.clip != null && cat.Find(m).clip.isHumanMotion, m);
            Assert.IsTrue(cat.entries.Where(e => e.clip != null).All(e => e.status != ClipStatus.Reviewed),
                          "no clip is marked reviewed without a person's check");
        }
    }
}
