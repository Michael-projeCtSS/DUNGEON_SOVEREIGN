using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>Modular armour (GD review CP023, P0): equip / unequip / swap, covered body regions hidden only
    /// while their piece is worn, the source mesh asset never modified, and the HERO-TANK-B pattern prefab.</summary>
    public class U09ModularOutfitTests
    {
        const string TankPrefab = "Assets/DungeonSovereign/Prefabs/Characters/Heroes/PF_U09_HERO_TANK_C_MOD.prefab"; // CP052: B-MOD archived (Legacy Purge), C-MOD is the modular pattern in the game

        // body with 4 submeshes: 0 = always visible, 1 = under the cuirass, 2/3 = under the left/right pauldron (1/2/3/4 quads)
        static Mesh BodyMesh()
        {
            var m = new Mesh { name = "test_body" };
            var v = new List<Vector3>(); var subs = new List<int[]>();
            int[] quads = { 1, 2, 3, 4 };
            foreach (var q in quads)
            {
                var t = new List<int>();
                for (int k = 0; k < q; k++)
                {
                    int b = v.Count;
                    v.Add(new Vector3(k, subs.Count, 0)); v.Add(new Vector3(k + 1, subs.Count, 0)); v.Add(new Vector3(k + 1, subs.Count + 1, 0)); v.Add(new Vector3(k, subs.Count + 1, 0));
                    t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                }
                subs.Add(t.ToArray());
            }
            m.SetVertices(v); m.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s);
            return m;
        }

        static (ModularOutfit o, Mesh src, GameObject root) Rig()
        {
            var root = new GameObject("modular_test");
            var body = new GameObject("body").AddComponent<SkinnedMeshRenderer>(); body.transform.SetParent(root.transform);
            var src = BodyMesh(); body.sharedMesh = src;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            body.sharedMaterials = new[] { mat, mat, mat, mat };
            var o = root.AddComponent<ModularOutfit>(); o.body = body;
            Renderer R(string n) { var g = new GameObject(n); g.transform.SetParent(root.transform); return g.AddComponent<MeshRenderer>(); }
            o.pieces.Add(new ModularOutfit.Piece { id = "CUIRASS", slot = EquipmentSlot.Chest, renderer = R("cuirass"), coveredSubmeshes = new[] { 1 } });
            o.pieces.Add(new ModularOutfit.Piece { id = "PAULDRON_L", slot = EquipmentSlot.Shoulders, renderer = R("pl"), coveredSubmeshes = new[] { 2 } });
            o.pieces.Add(new ModularOutfit.Piece { id = "PAULDRON_R", slot = EquipmentSlot.Shoulders, renderer = R("pr"), coveredSubmeshes = new[] { 3 } });
            return (o, src, root);
        }

        [Test]
        public void RebuiltBodyKeepsItsMeshLods()
        {
            var (o, src, root) = Rig();
            // LOD1 of every submesh = its first quad only (a cheaper level), stored after LOD0 in the same submesh buffer
            var lod = new List<int[]>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var l0 = src.GetTriangles(s); var l1 = l0.Take(6).ToArray();
                src.SetTriangles(l0.Concat(l1).ToArray(), s);
                lod.Add(new[] { l0.Length, l1.Length });
            }
            src.lodCount = 2;
            for (int s = 0; s < src.subMeshCount; s++)
                src.SetLods(new[] { new MeshLodRange(0, (uint)lod[s][0]), new MeshLodRange((uint)lod[s][0], (uint)lod[s][1]) }, s, UnityEngine.Rendering.MeshUpdateFlags.Default);
            o.Apply();
            var m = o.body.sharedMesh;
            Assert.AreEqual(2, o.BodyLodCount, "body keeps both LOD levels after the rebuild");
            Assert.AreEqual(2 * (1 + 2 + 3 + 4) - 2 * (2 + 3 + 4), o.VisibleBodyTriangles, "LOD0: only the uncovered submesh (all pieces worn)");
            Assert.AreEqual(2, m.GetTriangles(0, 1, true).Length / 3, "LOD1: one quad of the visible submesh");
            o.Unequip("CUIRASS");
            Assert.AreEqual(4, m.GetTriangles(0, 1, true).Length / 3, "LOD1 shows the uncovered chest too");
            Object.DestroyImmediate(root);
        }

        [Test]
        public void VisibleSubmeshesHideOnlyRegionsUnderWornPieces()
        {
            var pieces = new[]
            {
                new ModularOutfit.Piece { id = "A", coveredSubmeshes = new[] { 1, 2 }, equipped = true },
                new ModularOutfit.Piece { id = "B", coveredSubmeshes = new[] { 3 }, equipped = false },
            };
            CollectionAssert.AreEqual(new[] { 0, 3, 4 }, ModularOutfit.VisibleSubmeshes(5, pieces));
            pieces[0].equipped = false;
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, ModularOutfit.VisibleSubmeshes(5, pieces));
        }

        [Test]
        public void EquipUnequipAndSwapRebuildTheVisibleBody()
        {
            var (o, src, root) = Rig();
            try
            {
                o.Apply();                                         // full set: only submesh 0 (1 quad)
                Assert.AreEqual(2, o.VisibleBodyTriangles);
                Assert.IsTrue(o.pieces.All(p => p.renderer.enabled));
                Assert.IsTrue(o.Unequip("CUIRASS"));               // chest anatomy visible again (+2 quads)
                Assert.AreEqual(6, o.VisibleBodyTriangles);
                Assert.IsFalse(o.Find("CUIRASS").renderer.enabled);
                Assert.AreEqual(2, o.SetSlot(EquipmentSlot.Shoulders, false));   // naked: all 10 quads
                Assert.AreEqual(20, o.VisibleBodyTriangles);
                Assert.IsTrue(o.Swap("PAULDRON_L", "CUIRASS"));     // swap keeps exactly one rebuild consistent
                Assert.IsTrue(o.IsEquipped("CUIRASS")); Assert.IsFalse(o.IsEquipped("PAULDRON_L"));
                Assert.AreEqual(16, o.VisibleBodyTriangles);
                o.SetLoadout(new[] { "PAULDRON_R" });
                Assert.AreEqual(12, o.VisibleBodyTriangles);
                Assert.IsFalse(o.Equip("UNKNOWN"));
                // CP025: a worn piece hides other renderers (hair under a helmet) and shows them again when removed
                var hair = new GameObject("hair").AddComponent<MeshRenderer>(); hair.transform.SetParent(root.transform);
                o.Find("PAULDRON_R").hides = new Renderer[] { hair }; o.Apply();
                Assert.IsFalse(hair.enabled);
                o.Unequip("PAULDRON_R"); Assert.IsTrue(hair.enabled);
                // the imported mesh asset is never modified: the outfit works on its own instance
                Assert.AreEqual(4, src.subMeshCount);
                Assert.AreNotSame(src, o.body.sharedMesh);
                Assert.AreEqual(1, o.body.sharedMaterials.Length);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(src); }
        }

        [Test]
        public void TankPatternPrefabHasSeparatePiecesOnTheBodySkeleton()
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(TankPrefab);
            if (pf == null) Assert.Ignore("PF_U09_HERO_TANK_C_MOD is a local Meshy-derived asset (gitignored); not present in this checkout");
            var o = pf.GetComponent<ModularOutfit>();
            Assert.NotNull(o, "ModularOutfit");
            Assert.NotNull(o.body, "body renderer");
            int subs = o.body.sharedMesh.subMeshCount;
            // CP025: without Read/Write only the first instance in the editor rebuilt its body; later instances and builds lost it
            Assert.IsTrue(o.body.sharedMesh.isReadable, "modular body mesh is readable (Read/Write, *_MOD_* import rule)");
            Assert.Greater(subs, 1, "body has covered-region submeshes");
            Assert.GreaterOrEqual(o.pieces.Count, 10, "helmet-less armour split into at least 10 pieces");
            var bodyBones = new HashSet<Transform>(o.body.bones);
            var covered = o.pieces.SelectMany(p => p.coveredSubmeshes).ToList();
            Assert.AreEqual(covered.Count, covered.Distinct().Count(), "each body region belongs to one piece");
            Assert.AreEqual(subs - 1, covered.Count, "every piece covers its own region, one base region stays visible");
            Assert.AreEqual(1, ModularOutfit.VisibleSubmeshes(subs, o.pieces.Select(p => new ModularOutfit.Piece { id = p.id, coveredSubmeshes = p.coveredSubmeshes, equipped = true })).Count, "full set leaves the base region");
            foreach (var p in o.pieces)
            {
                Assert.NotNull(p.renderer, p.id);
                Assert.IsTrue(p.coveredSubmeshes.All(s => s >= 0 && s < subs), p.id + " covered submesh index");
                if (p.renderer is SkinnedMeshRenderer smr)
                    Assert.IsTrue(smr.bones.All(b => b == null || bodyBones.Contains(b)), p.id + " skinned to the body skeleton");
            }
            foreach (var id in new[] { "CUIRASS", "PAULDRON_L", "PAULDRON_R", "BRACER_L", "BRACER_R", "GAUNTLET_L", "GAUNTLET_R", "FAULD", "GREAVE_L", "GREAVE_R", "SABATON_L", "SABATON_R" }) // C pattern: FAULD = belt + tassets (B-MOD called it BELT_TASSETS)
                Assert.NotNull(o.Find(id), id);
        }
    }
}
