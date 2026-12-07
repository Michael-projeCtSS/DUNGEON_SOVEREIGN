using System.Linq;
using DungeonSovereign.Characters;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U02 contract: catalog data, deterministic appearance, rigged bodies, separate parts and items.</summary>
    public class U02CharacterSystemTests
    {
        static CharacterCatalog Catalog => AssetDatabase.LoadAssetAtPath<CharacterCatalog>(U02CharacterBuilder.CatalogPath);

        [Test]
        public void SameSeedGivesSameAppearance()
        {
            var a = CharacterAppearance.Generate(1234, Catalog, "race.orc").ToJson();
            var b = CharacterAppearance.Generate(1234, Catalog, "race.orc").ToJson();
            Assert.AreEqual(a, b);
            var distinct = Enumerable.Range(0, 12).Select(s => CharacterAppearance.Generate((ulong)s, Catalog, "race.orc").ToJson()).Distinct().Count();
            Assert.Greater(distinct, 3, "seeds should produce different orcs");
        }

        [Test]
        public void AppearanceJsonRoundTrips()
        {
            var a = CharacterAppearance.Generate(77, Catalog, "race.orc");
            var b = CharacterAppearance.FromJson(a.ToJson());
            Assert.AreEqual(a.ToJson(), b.ToJson());
            Assert.AreEqual(1, b.version);
        }

        [TestCase("body.orc.male")]
        [TestCase("body.orc.female")]
        public void OrcBodyIsRiggedHumanoidWithLods(string id)
        {
            var body = Catalog.Body(id);
            Assert.IsNotNull(body, id);
            Assert.IsTrue(body.humanoid, "Unity Humanoid avatar");
            Assert.IsFalse(body.ownerApproved, "owner gate pending");
            var prefab = body.riggedPrefab;
            Assert.IsNotNull(prefab);
            Assert.AreEqual(3, prefab.GetComponent<LODGroup>().lodCount);
            var anim = prefab.GetComponentInChildren<Animator>();
            Assert.IsNotNull(anim.runtimeAnimatorController);
            Assert.IsTrue(anim.avatar != null && anim.avatar.isValid && anim.avatar.isHuman);
            Assert.GreaterOrEqual(body.skinTones.Length, 2, "skin tones");
            foreach (var r in prefab.GetComponentsInChildren<Renderer>())
                Assert.AreEqual(0f, r.sharedMaterial.GetFloat("_Metallic"), r.name + " skin/cloth must not be metallic");
        }

        [Test]
        public void OrcMaleHasTwoHairstylesAndTwoBeards()
        {
            var body = Catalog.Body("body.orc.male");
            Assert.GreaterOrEqual(Catalog.PartsFor(body, AppearanceKind.Hair).Count(), 2);
            Assert.GreaterOrEqual(Catalog.PartsFor(body, AppearanceKind.FacialHair).Count(), 2);
            foreach (var p in Catalog.parts)
            {
                Assert.IsNotNull(p.prefab, p.partId);
                Assert.IsNotEmpty(p.compatibleBodies, p.partId);
            }
        }

        [Test]
        public void EquipmentItemsAreSeparatePrefabs()
        {
            foreach (var e in Catalog.equipment)
            {
                Assert.IsNotNull(e.prefab, e.itemId);
                Assert.IsNotEmpty(e.compatibleBodies, e.itemId);
                if (e.slot == EquipmentSlot.Chest) Assert.AreEqual(AttachmentMode.Skinned, e.attachment, e.itemId);
                else Assert.AreEqual(AttachmentMode.RigidBone, e.attachment, e.itemId);
            }
        }
    }
}
