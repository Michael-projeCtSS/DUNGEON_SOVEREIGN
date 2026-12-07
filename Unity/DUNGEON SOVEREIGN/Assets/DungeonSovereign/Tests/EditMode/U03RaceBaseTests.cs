using System.Linq;
using DungeonSovereign.EditorTools;
using DungeonSovereign.Lab;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U03 contract for every neutral base that was actually produced (folders under Art/Characters/U03).</summary>
    public class U03RaceBaseTests
    {
        static string[] Keys => U03RaceLabBuilder.Discover().Select(b => b.info.key).ToArray();

        [Test]
        public void AtLeastOneBaseWasProduced() => Assert.Greater(Keys.Length, 0);

        [Test]
        public void EveryBaseIsAValidHumanoidWithItsOwnClips()
        {
            foreach (var (folder, info) in U03RaceLabBuilder.Discover())
            {
                var fbx = folder + $"SK_{info.key}.fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
                Assert.AreEqual(ModelImporterAnimationType.Human, importer.animationType, fbx);
                var avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
                Assert.IsTrue(avatar != null && avatar.isValid && avatar.isHuman, $"{info.key}: humanoid avatar");
                var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Select(c => c.name).ToList();
                foreach (var c in new[] { "Idle", "Walk", "Run", "Attack", "Cast", "Hit", "Death" })
                    Assert.Contains(c, clips, $"{info.key}: clip {c}");
            }
        }

        [Test]
        public void SkinIsMatteAndTonesAreMaskedMaterials()
        {
            foreach (var (folder, info) in U03RaceLabBuilder.Discover())
            {
                var baseMat = AssetDatabase.LoadAssetAtPath<Material>(folder + $"M_{info.key}.mat");
                Assert.IsNotNull(baseMat, info.key);
                Assert.AreEqual(0f, baseMat.GetFloat("_Metallic"), info.key);
                Assert.IsNotNull(baseMat.GetTexture("_BaseMap"), info.key);
                for (int i = 0; i < 6; i++)
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(folder + $"M_{info.key}_Tone{i}.mat");
                    Assert.IsNotNull(m, $"{info.key} tone {i}");
                    Assert.IsTrue(m.IsKeywordEnabled("_DETAIL_MULX2"), $"{info.key} tone {i}: detail albedo");
                    Assert.IsNotNull(m.GetTexture("_DetailMask"), $"{info.key} tone {i}: skin mask");
                    Assert.AreSame(baseMat.GetTexture("_BaseMap"), m.GetTexture("_BaseMap"), "tones never repaint the atlas");
                }
            }
        }

        [Test]
        public void EveryBaseHasFiveFaceBlendShapes()
        {
            foreach (var (folder, info) in U03RaceLabBuilder.Discover())
            {
                var mesh = AssetDatabase.LoadAllAssetsAtPath(folder + $"SK_{info.key}.fbx").OfType<Mesh>().First();
                var faces = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).Where(n => n.StartsWith("Face_")).ToList();
                Assert.AreEqual(5, faces.Count, $"{info.key}: Face_* blend shapes");
            }
        }

        [Test]
        public void RaceLabListsEveryProducedBase()
        {
            EditorSceneManager.OpenScene(U03RaceLabBuilder.LabScene);
            var lab = Object.FindAnyObjectByType<RaceLab>();
            Assert.IsNotNull(lab);
            CollectionAssert.AreEquivalent(Keys, lab.entries.Select(e => e.key).ToArray());
            foreach (var e in lab.entries)
            {
                Assert.IsNotNull(e.body, e.key);
                Assert.IsNotNull(e.animator, e.key);
                Assert.AreEqual(7, e.tones.Length, $"{e.key}: generator + 6 palette tones");
                lab.SetFace(System.Array.IndexOf(lab.entries, e), 1);
                Assert.AreEqual(1, e.Face, $"{e.key}: face variant switch");
                lab.SetFace(System.Array.IndexOf(lab.entries, e), 0);
            }
        }
    }
}
