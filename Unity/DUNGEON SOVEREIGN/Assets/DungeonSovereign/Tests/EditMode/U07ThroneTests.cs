using System.IO;
using System.Linq;
using DungeonSovereign.Dungeon;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U07D throne hall: kit contract (U04 standard), grid, levels, NavMesh routes to every boss phase, throne.</summary>
    public sealed class U07ThroneTests
    {
        const int FloorMask = 1 << U04CryptBuilder.FloorLayer;

        static void Open()
        {
            if (EditorSceneManager.GetActiveScene().path != U07ThroneBuilder.Scene)
                EditorSceneManager.OpenScene(U07ThroneBuilder.Scene, OpenSceneMode.Single);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void EveryThroneKitPieceHasAPrefabModuleAndId()
        {
            var ids = U07ThroneBuilder.KitIds().ToList();
            Assert.GreaterOrEqual(ids.Count, 18);
            foreach (var id in ids)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(U07ThroneBuilder.PrefabRoot + $"PF_U07_{id}.prefab");
                Assert.IsNotNull(pf, id);
                var m = pf.GetComponent<DungeonModule>();
                Assert.IsNotNull(m, id);
                StringAssert.StartsWith("U07-THRONE-", m.assetId, id);
                Assert.IsTrue(File.ReadAllText(U07ThroneBuilder.ArtRoot + id + "/kit.json").Contains("\"approved\": false"), id + " is not owner-approved");
            }
        }

        [Test]
        public void GridModulesSnap()
        {
            Open();
            var mods = Object.FindObjectsByType<DungeonModule>().Where(m => m.category is not (ModuleCategory.Prop or ModuleCategory.Column or ModuleCategory.WallProp)).ToList();
            Assert.Greater(mods.Count, 300);
            foreach (var m in mods) Assert.IsTrue(DungeonGrid.IsSnapped(m.transform, m), $"{m.name} at {m.transform.position}");
        }

        [TestCase(0f, 10f, 0f)]
        [TestCase(0f, 24f, 1.2f)]
        [TestCase(0f, 30f, 2.4f)]
        [TestCase(-10f, 28f, 1.2f)]
        [TestCase(9f, 38f, 3.6f)]
        public void LevelsHaveTheStandardHeights(float x, float z, float y)
        {
            Open();
            Assert.IsTrue(Physics.Raycast(new Vector3(x, 30, z), Vector3.down, out var hit, 40f, FloorMask), $"floor at {x},{z}");
            Assert.AreEqual(y, hit.point.y, 0.08f);
        }

        [Test]
        public void PartyCanReachEveryPhaseAndTheThrone()
        {
            Open();
            var arena = Object.FindFirstObjectByType<BossArena>();
            Assert.IsNotNull(arena);
            Assert.AreEqual(3, arena.phases.Count);
            Assert.IsTrue(NavMesh.SamplePosition(arena.entrance.position, out var start, 1.5f, NavMesh.AllAreas), "entrance on NavMesh");
            var targets = arena.phases.SelectMany(p => p.addSpawns.Append(p.bossAnchor)).ToList();
            targets.Add(arena.throneSeat);
            foreach (var t in targets)
            {
                var goal = t == arena.throneSeat ? t.position + new Vector3(0, -2.17f, -3.2f) : t.position;   // in front of the dais
                Assert.IsTrue(NavMesh.SamplePosition(goal, out var end, 1.5f, NavMesh.AllAreas), $"{t.name} on NavMesh");
                var path = new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path), t.name);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"route to {t.name}");
            }
        }

        [Test]
        public void ThroneFacesTheHallAndWarmFireStaysAtTheEntrance()
        {
            Open();
            var throne = Object.FindObjectsByType<DungeonModule>().First(m => m.assetId == "U07-THRONE-THRONE");
            Assert.Greater(Vector3.Dot(throne.transform.forward, Vector3.back), 0.99f, "throne front (local +Z = Blender -Y) turned toward the hall (-Z world)");
            var lights = Object.FindObjectsByType<Light>().Where(l => l.type == LightType.Point).ToList();
            var warm = lights.Where(l => l.color.r > l.color.b).ToList();
            Assert.Greater(lights.Count - warm.Count, warm.Count * 4, "cold light dominates");
            Assert.IsTrue(warm.All(l => l.transform.position.z < 6f), "warm fire only at the entrance");
        }
    }
}
