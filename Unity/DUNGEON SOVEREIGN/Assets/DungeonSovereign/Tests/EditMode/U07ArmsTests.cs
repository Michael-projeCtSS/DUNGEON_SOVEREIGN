using System.Linq;
using DungeonSovereign.Characters;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U07F rigid equipment: each kit item has a prefab without colliders, a socket, data for loot/BiS and a set.</summary>
    public sealed class U07ArmsTests
    {
        static EquipmentDefinition[] Items() => AssetDatabase.FindAssets("t:EquipmentDefinition", new[] { U07ArmsContent.DataRoot })
            .Select(g => AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

        [Test]
        public void EveryKitItemHasPrefabSocketStatsAndSet()
        {
            var items = Items();
            Assert.AreEqual(U07ArmsContent.Ids().Count(), items.Length);
            Assert.GreaterOrEqual(items.Length, 20);
            foreach (var i in items)
            {
                Assert.IsNotNull(i.prefab, i.itemId);
                Assert.AreEqual(0, i.prefab.GetComponentsInChildren<Collider>().Length, i.itemId + " has colliders");
                Assert.AreNotEqual(AttachmentPoint.None, i.equipPoint, i.itemId);
                Assert.Greater(i.stats.Count, 0, i.itemId);
                StringAssert.StartsWith("U07-ARM-", i.assetId);
                if (i.slot == EquipmentSlot.Shoulders) Assert.IsNotNull(i.mirroredPrefab, i.itemId + " needs a left pauldron");
            }
        }

        [Test]
        public void EverySetWithModelsCarriesItsPiecesAndAwaitsArtReview()
        {
            var sets = AssetDatabase.FindAssets("t:EquipmentSetDefinition", new[] { U07ArmsContent.SetRoot })
                .Select(g => AssetDatabase.LoadAssetAtPath<EquipmentSetDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            Assert.AreEqual(9, sets.Count);
            foreach (var s in sets)
            {
                Assert.Greater(s.pieces.Count, 0, s.setId);
                Assert.IsTrue(s.pieces.All(p => p.setId == s.setId), s.setId);
                Assert.AreEqual("ART REVIEW REQUIRED", s.status, s.setId);
            }
        }

        [Test]
        public void MirrorPairsSockets()
        {
            Assert.AreEqual(AttachmentPoint.ShoulderLeft, AttachmentSockets.Mirror(AttachmentPoint.ShoulderRight));
            Assert.AreEqual(AttachmentPoint.HandRight, AttachmentSockets.Mirror(AttachmentPoint.HandLeft));
            Assert.AreEqual(AttachmentPoint.Head, AttachmentSockets.Mirror(AttachmentPoint.Head));
        }
    }
}
