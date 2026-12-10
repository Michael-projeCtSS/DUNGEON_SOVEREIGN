using System.IO;
using DungeonSovereign.Characters;
using NUnit.Framework;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>Single source of truth for heights (GD review CP022): canonical M/F table, every character resolves, DS is a 3 m boss.</summary>
    public class U09RaceHeightTests
    {
        static RaceHeightTable T() => RaceHeightTable.Parse(File.ReadAllText(RaceHeightTable.AssetPath));

        [TestCase("human", 1.82f, 1.72f), TestCase("orc", 2.10f, 1.95f), TestCase("undead", 1.80f, 1.72f), TestCase("werewolf", 2.20f, 2.05f)]
        [TestCase("troll", 2.35f, 2.20f), TestCase("dwarf", 1.45f, 1.38f), TestCase("high_elf", 1.92f, 1.85f), TestCase("dark_elf", 1.88f, 1.80f)]
        [TestCase("goblin", 1.20f, 1.12f), TestCase("bullkin", 2.50f, 2.30f), TestCase("gnome", 1.05f, 1.00f), TestCase("ogre", 2.90f, 2.70f), TestCase("wood_elf", 1.90f, 1.82f)]
        public void RaceBaselinesMatchTheGameDirectorTable(string race, float male, float female)
        {
            var t = T();
            Assert.AreEqual(male, t.Baseline(race, "m"), 1e-4f);
            Assert.AreEqual(female, t.Baseline(race, "f"), 1e-4f);
        }

        [Test]
        public void EveryCharacterResolvesToAPlausibleHeight()
        {
            var t = T();
            Assert.Greater(t.characters.Count, 40);
            foreach (var c in t.characters)
            {
                float h = t.Target(c);
                Assert.That(h, Is.InRange(0.9f, 3.5f), c.id);
                if (c.fixed_m <= 0) Assert.IsNotNull(t.FindRace(c.race), c.id);
            }
        }

        [Test]
        public void DeathSovereignIsAThreeMetreBossAndLookupsWorkByPrefab()
        {
            var t = T();
            Assert.AreEqual(3.0f, t.Target("DS"), 1e-4f);
            Assert.AreEqual(1.45f, t.Target("PF_U09_HERO_TANK_B"), 1e-4f);
            Assert.AreEqual(1.38f, t.Target("PF_U09_HERO_HEALER"), 1e-4f);
        }
    }
}
