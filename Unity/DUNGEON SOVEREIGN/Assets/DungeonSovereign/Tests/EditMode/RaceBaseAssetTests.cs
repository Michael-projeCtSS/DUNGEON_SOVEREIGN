using System.Linq;
using DungeonSovereign.Characters;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U01 asset contract: four race bases imported, URP-lit, measured and honestly gated.</summary>
    public class RaceBaseAssetTests
    {
        static RaceStagingBuilder.RaceSpec[] Specs => RaceStagingBuilder.Races;

        [Test]
        public void UrpIsTheActivePipeline()
        {
            Assert.IsNotNull(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline, "No render pipeline asset");
            StringAssert.Contains("Universal", UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.GetType().FullName);
        }

        [TestCaseSource(nameof(Specs))]
        public void RaceDefinitionPointsToPrefab(RaceStagingBuilder.RaceSpec spec)
        {
            var def = AssetDatabase.LoadAssetAtPath<RaceBaseDefinition>(spec.Definition);
            Assert.IsNotNull(def, spec.Definition);
            Assert.AreEqual(spec.Id, def.raceId);
            Assert.IsNotNull(def.basePrefab, "basePrefab");
            Assert.IsFalse(def.ownerApproved, "U01 bases must wait for the owner's approval gate");
            Assert.IsFalse(def.rigReady, "No skeleton/weights yet; must not be marked rig-ready");
        }

        [TestCaseSource(nameof(Specs))]
        public void PrefabUsesUrpLitWithTextures(RaceStagingBuilder.RaceSpec spec)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.Prefab);
            Assert.IsNotNull(prefab, spec.Prefab);
            Assert.IsNotNull(prefab.GetComponent<RaceBaseInstance>(), "RaceBaseInstance marker");
            var renderers = prefab.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(renderers);
            foreach (var m in renderers.SelectMany(r => r.sharedMaterials))
            {
                Assert.IsNotNull(m, "missing material");
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name);
                Assert.IsNotNull(m.GetTexture("_BaseMap"), "_BaseMap");
                Assert.IsNotNull(m.GetTexture("_BumpMap"), "_BumpMap");
            }
        }

        [TestCaseSource(nameof(Specs))]
        public void PrefabScalePivotAndBudget(RaceStagingBuilder.RaceSpec spec)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.Prefab);
            Assert.IsNotNull(prefab, spec.Prefab);
            int triangles = 0; Bounds? bounds = null;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh; Assert.IsNotNull(mesh);
                for (int s = 0; s < mesh.subMeshCount; s++) triangles += (int)(mesh.GetIndexCount(s) / 3);
                var b = mesh.bounds; var m = mf.transform.localToWorldMatrix;
                var world = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
                world.Encapsulate(m.MultiplyPoint3x4(b.min)); world.Encapsulate(m.MultiplyPoint3x4(b.max));
                if (bounds == null) bounds = world; else { var x = bounds.Value; x.Encapsulate(world); bounds = x; }
            }
            Assert.IsTrue(bounds.HasValue);
            var bb = bounds.Value;
            Assert.That(bb.size.y, Is.EqualTo(spec.Height).Within(spec.Height * 0.03f), "height (m)");
            Assert.That(bb.min.y, Is.EqualTo(0f).Within(0.03f), "pivot at feet");
            Assert.That(Mathf.Abs(bb.center.x), Is.LessThan(0.2f), "centred X");
            Assert.That(Mathf.Abs(bb.center.z), Is.LessThan(0.25f), "centred Z");
            Assert.That(triangles, Is.GreaterThan(1000).And.LessThanOrEqualTo(RaceStagingBuilder.TriangleBudget), "triangle budget");
        }

        [Test]
        public void StagingSceneIsInBuildSettings()
        {
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.path == RaceStagingBuilder.ScenePath && s.enabled));
        }

        [Test]
        public void EquipmentSlotsCoverTheWorkingList()
        {
            var names = System.Enum.GetNames(typeof(EquipmentSlot));
            CollectionAssert.AreEquivalent(new[] { "Head", "Shoulders", "Chest", "Hands", "Wrists", "Waist", "Legs", "Feet", "Back", "MainHand", "OffHand", "Ammunition" }, names);   // U07F: Ammunition (quiver, bolt case)
        }
    }
}
