using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.Tests
{
    public class U07EquipmentTests
    {
        static List<T> All<T>(string folder) where T : Object
            => AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder }).Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).ToList();

        [Test]
        public void NineSetsCoverEveryArchetypeWithFullArmourAndSocketedWeapons()
        {
            var sets = All<EquipmentSetDefinition>("Assets/DungeonSovereign/Data/Characters/Equipment/Sets");
            Assert.AreEqual(9, sets.Count);
            foreach (ClassArchetype a in System.Enum.GetValues(typeof(ClassArchetype)))
                Assert.AreEqual(1, sets.Count(s => s.archetype == a), a.ToString());
            var ids = new HashSet<string>();
            foreach (var s in sets)
            {
                foreach (var slot in new[] { EquipmentSlot.Head, EquipmentSlot.Shoulders, EquipmentSlot.Chest, EquipmentSlot.Hands, EquipmentSlot.Wrists,
                                             EquipmentSlot.Waist, EquipmentSlot.Legs, EquipmentSlot.Feet, EquipmentSlot.Back })
                    Assert.IsTrue(s.planned.Any(p => p.slot == slot), $"{s.setId} {slot}");
                Assert.IsTrue(s.planned.Any(p => p.slot == EquipmentSlot.MainHand && p.weaponKind != WeaponKind.None), s.setId);
                foreach (var p in s.planned)
                {
                    Assert.IsTrue(ids.Add(p.itemId), "duplicate " + p.itemId);
                    if (p.weaponKind != WeaponKind.None) { Assert.AreNotEqual(AttachmentPoint.None, p.equipPoint, p.itemId); Assert.AreNotEqual(AttachmentPoint.None, p.stowPoint, p.itemId); }
                    if (p.handedness == Handedness.TwoHand) Assert.AreEqual(EquipmentSlot.MainHand, p.slot, p.itemId);
                }
                Assert.AreNotEqual("ACCEPT_ART", s.status, "only the owner accepts art");
            }
            Assert.IsTrue(sets.SelectMany(s => s.planned).Any(p => p.weaponKind == WeaponKind.Bow));
            Assert.IsTrue(sets.SelectMany(s => s.planned).Any(p => p.weaponKind == WeaponKind.Crossbow));
        }

        [Test]
        public void BestInSlotFollowsSpecWeightsArmourAndArchetype()
        {
            var tank = ScriptableObject.CreateInstance<StatWeightsDefinition>();
            tank.archetype = ClassArchetype.Warrior; tank.preferredArmor = ArmorWeight.Plate;
            tank.weights = new() { new(StatId.Stamina, 1f), new(StatId.Block, 0.8f) };
            EquipmentDefinition Item(string id, ArmorWeight w, params StatValue[] st)
            {
                var i = ScriptableObject.CreateInstance<EquipmentDefinition>();
                i.itemId = id; i.slot = EquipmentSlot.Chest; i.armorWeight = w; i.stats = st.ToList(); return i;
            }
            var plate = Item("b.plate", ArmorWeight.Plate, new StatValue(StatId.Stamina, 20));
            var cloth = Item("a.cloth", ArmorWeight.Cloth, new StatValue(StatId.Stamina, 30));      // 30 * 0.5 = 15 < 20
            var mageOnly = Item("c.mage", ArmorWeight.Plate, new StatValue(StatId.Stamina, 99));
            mageOnly.archetypes = new() { ClassArchetype.Mage };
            var tie = Item("a.plate", ArmorWeight.Plate, new StatValue(StatId.Stamina, 20));
            Assert.AreEqual(15f, ItemScoring.Score(cloth, tank), 1e-4f);
            Assert.AreEqual(0f, ItemScoring.Score(mageOnly, tank));
            Assert.AreSame(tie, ItemScoring.BestInSlot(new[] { plate, cloth, mageOnly, tie }, EquipmentSlot.Chest, tank), "deterministic tie-break");
            Assert.IsNull(ItemScoring.BestInSlot(new[] { plate }, EquipmentSlot.Head, tank));
        }

        [Test]
        public void SocketsResolveToBonesAndOverridesWin()
        {
            var go = new GameObject("body");
            var hand = new GameObject("hand").transform; hand.SetParent(go.transform);
            var sockets = go.AddComponent<AttachmentSockets>();
            Assert.AreEqual(HumanBodyBones.LeftLowerArm, AttachmentSockets.Default(AttachmentPoint.ForearmLeft).bone);
            sockets.overrides.Add(new AttachmentSockets.Socket { point = AttachmentPoint.HandRight, bone = HumanBodyBones.RightHand, localPosition = new Vector3(0, 0.1f, 0) });
            var s = sockets.Get(AttachmentPoint.HandRight, b => b == HumanBodyBones.RightHand ? hand : null);
            Assert.AreSame(hand, s.parent);
            Assert.AreEqual(0.1f, s.localPosition.y, 1e-5f);
            Assert.AreSame(s, sockets.Get(AttachmentPoint.HandRight, b => hand), "built once");
            Assert.IsNull(sockets.Get(AttachmentPoint.Quiver, b => null), "missing bone gives no socket");
            Object.DestroyImmediate(go);
        }

        [Test]
        public void U02ItemsKeepTheirBindSpaceFit()
        {
            foreach (var i in All<EquipmentDefinition>("Assets/DungeonSovereign/Data/Characters/Equipment").Where(i => !i.assetId.StartsWith("U07-ARM-")))
                Assert.AreEqual(AttachmentPoint.None, i.equipPoint, i.itemId);   // U02 bind-space items; U07 socket items are checked in U07ArmsTests
        }

        [Test]
        public void StatWeightsExistForEveryArchetype()
        {
            var w = All<StatWeightsDefinition>("Assets/DungeonSovereign/Data/Characters/Equipment/Weights");
            foreach (ClassArchetype a in System.Enum.GetValues(typeof(ClassArchetype)))
                Assert.IsTrue(w.Any(x => x.archetype == a), a.ToString());
            Assert.IsTrue(w.Any(x => x.role == CombatRole.Healer) && w.Any(x => x.role == CombatRole.Tank));
        }
    }
}
