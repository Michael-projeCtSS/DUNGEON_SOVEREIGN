using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using NUnit.Framework;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP028: the living world (parties, dungeon choice, progression), the difficulty ladder and the lord economy.</summary>
    public class U09WorldTests
    {
        ArchitectCatalog cat;

        [SetUp]
        public void Setup() { cat = U05ArchitectContent.Load(); CombatTuning.Reset(); }

        [Test]
        public void WorldFormsRoleCompletePartiesAndIsDeterministic()
        {
            string Run()
            {
                var w = HeroWorld.Standard(cat, LordPlan.Preset("balanced"), 60, 5);
                for (int d = 0; d < 4; d++) w.Day();
                foreach (var r in w.records)
                {
                    var party = r.party.Select(n => w.heroes.First(h => h.Name == n)).ToList();
                    Assert.AreEqual(1, party.Count(h => h.c.role == HeroRole.Tank), "one tank");
                    Assert.AreEqual(1, party.Count(h => h.c.role == HeroRole.Healer), "one healer");
                    Assert.AreEqual(1, party.Select(h => h.P.faction).Distinct().Count(), "factions do not queue together");
                }
                return string.Join("|", w.records.Select(r => $"{r.domain}{r.difficulty}{r.trail}{string.Join(",", r.party)}"));
            }
            var a = Run();
            Assert.IsNotEmpty(a, "parties form and go on expeditions");
            Assert.AreEqual(a, Run(), "same seed, same world");
        }

        [Test]
        public void HeroesProgressLearnAndRememberTheDungeons()
        {
            var w = HeroWorld.Standard(cat, LordPlan.Preset("balanced"), 60, 9);
            float gear0 = w.heroes.Average(h => h.GearLevel);
            for (int d = 0; d < 10; d++) w.Day();
            Assert.Greater(w.heroes.Average(h => h.GearLevel), gear0, "loot raises gear across the population");
            var veteran = w.heroes.OrderByDescending(h => h.history.Count).First();
            Assert.Greater(veteran.history.Count, 1, "the same hero returns (persistent identity)");
            Assert.IsTrue(veteran.opinion.Count > 0, "heroes remember dungeons they visited");
            Assert.IsTrue(w.heroes.Any(h => h.c.knowledge.Values.Any(k => k > 0)), "encounter knowledge carries over between expeditions");
        }

        static PartyExpedition Party(ArchitectCatalog cat, int ilvl, float skill, ulong seed, Difficulty d)
        {
            var plan = LordPlan.Preset("balanced"); plan.difficulty = d;
            var ex = new PartyExpedition(cat, seed, plan);
            foreach (var h in ex.heroes) { h.skill = skill; h.reaction = skill; foreach (var s in CombatSim.Slots) h.gear[s] = ilvl; LootRules.Recompute(h); h.hp = h.maxHp; }
            return ex;
        }

        [Test]
        public void DifficultyDependsOnGearSkillAndMechanicsNotOnlyHealth()
        {
            var l = ArchitectDemoLayouts.VerticalSlice(cat);
            int Clears(int ilvl, float skill, Difficulty d) => Enumerable.Range(1, 6).Count(s => ExpeditionRunner.Run(Party(cat, ilvl, skill, (ulong)(s * 31 + ilvl), d), l).cleared);
            Assert.GreaterOrEqual(Clears(10, 0.8f, Difficulty.Normal), 5, "veterans clear Normal at its gear");
            Assert.AreEqual(0, Clears(10, 0.6f, Difficulty.Mythic), "Mythic is out of reach at Normal gear");
            Assert.GreaterOrEqual(Clears(20, 0.8f, Difficulty.Mythic), 5, "geared veterans clear Mythic");
            Assert.Greater(Clears(15, 0.8f, Difficulty.Heroic), Clears(15, 0.4f, Difficulty.Heroic), "skill matters at the same gear");
            var m = DifficultyRules.Of(Difficulty.Mythic);
            Assert.Less(m.cast, 1f, "harder profiles shorten telegraphs");
            Assert.Less(m.enrage, DifficultyRules.Of(Difficulty.Normal).enrage, "and the enrage timer");
            var k5 = DifficultyRules.Of(Difficulty.Mythic, 5, "tyrania");
            Assert.Greater(k5.hp, m.hp); Assert.Greater(k5.lootBonus, m.lootBonus);
        }

        [Test]
        public void HarderDifficultiesDropBetterVersionsOfTheSameItem()
        {
            var b = LootCatalog.Items.First(i => i.tier == 1 && !i.isWeapon);
            var h = LootCatalog.Upgraded(b, DifficultyRules.Of(Difficulty.Heroic).lootBonus, "h");
            Assert.AreEqual(b.ilvl + 4, h.ilvl);
            Assert.AreSame(h, LootCatalog.Item(h.id), "upgraded versions resolve by id (equipped items survive)");
            Assert.AreEqual(b.id, LootCatalog.BaseId(h.id), "BiS targets the base item");
        }

        [Test, Timeout(900000)]   // CP041: 8 worlds x 3 presets x 18 days (~1.5 min)
        public void TheEconomyRewardsAnAttractiveChallengeNotPassivityOrSlaughter()
        {
            (int visits, int souls) Season(string preset)
            {
                int v = 0, s = 0;
                // CP032: 4 worlds (seeds 10, 17, 24, 31), not 2 - with the reaction-based interrupts the 2-world sample (3, 11)
                // flipped balanced vs passive by noise (478 vs 530); 4 worlds 1494 > 1264 > -454, 8 worlds 3287 > 2649 > -977
                // (tools/unity/u09/U09EcoTune.cs, reports/U09/data/economy_probe_cp032.txt).
                // CP041: 8 worlds. With one experience rule for world and runner (ISS-006) the passive margin narrowed:
                // 4 worlds 1319 < 1377 (flip), 8 worlds 3195 > 2839, 12 worlds 4156 > 4060 (economy_cp041.json).
                // Not tuned (no evidence that the economy must change); the thin margin is ISS-013 for the GD.
                foreach (ulong seed in Enumerable.Range(1, 8).Select(i => (ulong)(i * 7 + 3)))
                {
                    var w = HeroWorld.Standard(cat, LordPlan.Preset(preset), 100, seed);
                    for (int d = 0; d < 18; d++) w.Day();
                    v += w.Player.totalVisits; s += w.Player.eco.souls;
                }
                return (v, s);
            }
            var bal = Season("balanced"); var pas = Season("passive"); var kil = Season("killer");
            Assert.Greater(bal.visits, pas.visits, "a stingy, passive dungeon attracts fewer parties");
            Assert.Greater(bal.visits, kil.visits, "a slaughterhouse scares parties away");
            Assert.Greater(bal.souls, kil.souls, "killing everyone does not pay");
            Assert.Greater(bal.souls, pas.souls, "doing nothing does not pay either");
        }

        [Test]
        public void UnlocksFollowTheGatesAndUpdateTheLayoutOffers()
        {
            var w = HeroWorld.Standard(cat, LordPlan.Preset("generous"), 80, 4);
            var p = w.Player;
            Assert.AreEqual(Difficulty.Normal, p.unlocked);
            for (int d = 0; d < 20 && p.unlocked == Difficulty.Normal; d++) w.Day();
            Assert.AreEqual(Difficulty.Heroic, p.unlocked, "Heroic after proven Normal clears and reputation");
            Assert.IsTrue(p.layout.difficulties.Any(o => o.profile == DifficultyProfile.Heroic && o.unlocked && o.offered), "the dungeon's own offer follows");
            Assert.GreaterOrEqual(p.clears[0], 8);
        }
    }
}
