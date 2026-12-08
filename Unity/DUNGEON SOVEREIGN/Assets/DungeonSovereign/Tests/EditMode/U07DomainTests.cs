using System.Linq;
using DungeonSovereign.Dungeon;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U07E domain approach: gate, bridge, Ash Bell sanctuary and royal crypt form one walkable route on the grid.</summary>
    public sealed class U07DomainTests
    {
        static void Open()
        {
            if (EditorSceneManager.GetActiveScene().path != U07DomainBuilder.Scene)
                EditorSceneManager.OpenScene(U07DomainBuilder.Scene, OpenSceneMode.Single);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void Clean() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void GridModulesSnap()
        {
            Open();
            var mods = Object.FindObjectsByType<DungeonModule>().Where(m => m.category is not (ModuleCategory.Prop or ModuleCategory.Column or ModuleCategory.WallProp)).ToList();
            Assert.Greater(mods.Count, 150);
            foreach (var m in mods) Assert.IsTrue(DungeonGrid.IsSnapped(m.transform, m), $"{m.name} at {m.transform.position}");
        }

        [TestCase(14f, 35f, "royal crypt")]
        [TestCase(0f, 41f, "Ash Bell sanctuary, in front of the altar")]
        [TestCase(0f, 15f, "middle of the bridge")]
        public void PartyWalksFromTheOuterCourt(float x, float z, string what)
        {
            Open();
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(0, 0, -9), out var a, 1.5f, NavMesh.AllAreas), "court on NavMesh");
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(x, 0, z), out var b, 1.5f, NavMesh.AllAreas), what + " on NavMesh");
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path));
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, what);
        }

        [Test]
        public void BridgeHasNoWayIntoTheChasm()
        {
            Open();
            Assert.IsFalse(NavMesh.SamplePosition(new Vector3(5f, 0, 15), out _, 1.0f, NavMesh.AllAreas), "walkable area beside the bridge");
            Assert.IsFalse(Physics.Raycast(new Vector3(5f, 5, 15), Vector3.down, 30f, 1 << U04CryptBuilder.FloorLayer), "floor beside the bridge");
        }
    }
}
