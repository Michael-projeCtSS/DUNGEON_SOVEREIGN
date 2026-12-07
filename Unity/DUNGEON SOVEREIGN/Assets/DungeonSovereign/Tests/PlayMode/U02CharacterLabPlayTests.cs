using System.Collections;
using System.Linq;
using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DungeonSovereign.Tests.PlayMode
{
    /// <summary>Smoke: the Character Lab loads, the hero animates, and hair/equipment swaps attach real meshes.</summary>
    public class U02CharacterLabPlayTests
    {
        [UnityTest]
        public IEnumerator LabHeroAnimatesAndSwapsAppearance()
        {
            var op = SceneManager.LoadSceneAsync("U02_CharacterLab", LoadSceneMode.Single);
            Assert.IsNotNull(op, "U02_CharacterLab missing from build settings");
            while (!op.isDone) yield return null;
            for (int i = 0; i < 20; i++) yield return null;
            var hero = Object.FindObjectsByType<CharacterInstance>().FirstOrDefault();
            Assert.IsNotNull(hero, "hero");
            Assert.IsNotNull(hero.Body, "body spawned");
            Assert.IsTrue(hero.Animator != null && hero.Animator.isHuman, "humanoid animator");
            var hand = hero.Animator.GetBoneTransform(HumanBodyBones.RightHand).position;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreNotEqual(hand, hero.Animator.GetBoneTransform(HumanBodyBones.RightHand).position, "idle should move the skeleton");

            var look = hero.appearance.Clone();
            var hair = hero.catalog.PartsFor(hero.BodyDefinition, AppearanceKind.Hair).FirstOrDefault();
            if (hair != null) look.hairId = hair.partId;
            foreach (var slot in new[] { EquipmentSlot.Chest, EquipmentSlot.MainHand })
            {
                var item = hero.catalog.ItemsFor(hero.BodyDefinition, slot).FirstOrDefault();
                if (item != null) look.SetItem(slot, item.itemId);
            }
            hero.Apply(look);
            yield return null;
            Assert.Greater(hero.Attachments.Count, 0, "parts/items attached");
            LogAssert.NoUnexpectedReceived();
        }
    }
}
