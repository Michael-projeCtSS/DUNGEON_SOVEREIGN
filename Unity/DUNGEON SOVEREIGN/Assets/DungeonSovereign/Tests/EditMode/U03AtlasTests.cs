using System.Linq;
using DungeonSovereign.EditorTools;
using DungeonSovereign.Lab;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U03 ATLAS contract: 24 slots, modules with their own bones, animation method test with finger bones.</summary>
    public class U03AtlasTests
    {
        [Test]
        public void AtlasHas24SlotsAndMarksMissingBases()
        {
            if (!System.IO.File.Exists(U03AtlasBuilder.Scene)) Assert.Inconclusive("atlas scene not built");
            EditorSceneManager.OpenScene(U03AtlasBuilder.Scene);
            var lab = Object.FindAnyObjectByType<RaceLab>();
            Assert.NotNull(lab);
            Assert.AreEqual(24, lab.entries.Length);
            foreach (var e in lab.entries)
            {
                Assert.NotNull(e.instance, e.key);
                if (e.body == null) Assert.IsTrue(e.instance.name.StartsWith("MISSING_"), $"{e.key}: missing base must be an explicit marker");
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }

        [Test]
        public void BasePrefabsShowTheStandardFace()
        {
            foreach (var g in new[] { U03RaceLabBuilder.U03, U03RaceLabBuilder.U03F })
                foreach (var (_, info) in U03RaceLabBuilder.Discover(g))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(g.prefabRoot + $"PF_{g.tag}_{info.key}.prefab");
                    if (prefab == null) continue;
                    foreach (var r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>())
                        for (int i = 0; i < r.sharedMesh.blendShapeCount; i++)
                            Assert.AreEqual(0f, r.GetBlendShapeWeight(i), $"{info.key}: {r.sharedMesh.GetBlendShapeName(i)} must be 0 by default");
                }
        }

        [Test]
        public void SkinnedBoundsContainTheBindPoseMesh()
        {
            foreach (var g in new[] { U03RaceLabBuilder.U03, U03RaceLabBuilder.U03F })
                foreach (var (_, info) in U03RaceLabBuilder.Discover(g))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(g.prefabRoot + $"PF_{g.tag}_{info.key}.prefab");
                    if (prefab == null) continue;
                    var go = Object.Instantiate(prefab);
                    try
                    {
                        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                        {
                            var root = r.rootBone != null ? r.rootBone : r.transform;
                            var baked = new Mesh(); r.BakeMesh(baked, true);
                            foreach (var v in baked.vertices)
                                Assert.IsTrue(r.localBounds.Contains(root.InverseTransformPoint(r.transform.TransformPoint(v))), $"{info.key}/{r.name}: vertex outside bounds (culled at close range)");
                            Object.DestroyImmediate(baked);
                        }
                    }
                    finally { Object.DestroyImmediate(go); }
                }
        }

        [Test]
        public void TailModuleHasItsOwnFourBones()
        {
            var tail = AssetDatabase.LoadAssetAtPath<GameObject>(U03FAnimLabBuilder.TailFbx);
            if (tail == null) Assert.Inconclusive("tail module not exported");
            var smr = tail.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.NotNull(smr);
            CollectionAssert.AreEquivalent(new[] { "Tail1", "Tail2", "Tail3", "Tail4" }, smr.bones.Select(b => b.name).ToArray());
        }

        [Test]
        public void AnimationTestHasNineClipsAndMappedFingers()
        {
            var fbx = U03FAnimLabBuilder.AnimFbx;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null) Assert.Inconclusive("animation test not exported");
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Select(c => c.name).ToList();
            foreach (var c in U03FAnimLabBuilder.Clips) Assert.Contains(c, clips, c);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().First();
            Assert.IsTrue(avatar.isValid && avatar.isHuman);
            var fingers = avatar.humanDescription.human.Count(h => h.humanName.Contains("Proximal") || h.humanName.Contains("Intermediate") || h.humanName.Contains("Distal"));
            Assert.AreEqual(30, fingers, "5 fingers x 3 bones x 2 hands mapped in Humanoid");
        }
    }
}
