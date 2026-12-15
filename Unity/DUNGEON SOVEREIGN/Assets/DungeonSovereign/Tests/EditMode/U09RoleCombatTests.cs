using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP031: role behaviour measured by U09CombatAudit (reports/U09/data/combat_audit_cp031_*.json):
    /// the boss cannot be kited forever, keeps using ranged abilities while closing in, the healer manages mana and
    /// shields the tank, heals scale with gear, and the Mythic+ layer is beatable at its recommended gear.</summary>
    public class U09RoleCombatTests
    {
        ArchitectCatalog cat;
        DungeonLayout slice;

        [SetUp]
        public void Setup()
        {
            cat = U05ArchitectContent.Load();
            slice = ArchitectDemoLayouts.VerticalSlice(cat);
            CombatTuning.Reset();
        }

        ProgressionNode Node(string label) => slice.progression.nodes.First(n => n.label == label);

        static ArenaGrid Arena() => ArenaGrid.Open(Vector2.zero, 20f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) });

        static void Gear(Combatant h, int ilvl) { foreach (var s in CombatSim.Slots) h.gear[s] = ilvl; LootRules.Recompute(h); h.hp = h.maxHp; }

        [Test]
        public void ALoneHunterCannotKiteTheBossForever()
        {
            // the hunter outruns the boss (6 vs 4 m/s); before CP031 such fights ran into the time limit with the boss idle
            var ex = new PartyExpedition(cat, 11);
            var hunter = ex.heroes.First(h => h.role == HeroRole.Ranged);
            var sim = new CombatSim(cat, new[] { hunter }, ex.Enemies(slice, Node("Król Śmierci")), 11) { encounterName = "kite", bossKey = "death_king" };
            sim.UseArena(Arena(), new Vector2(0, -12), new Vector2(0, 5));
            var outcome = sim.Run();
            Assert.AreNotEqual(CombatOutcome.Timeout, outcome, "the fight is decided, not stalled");
            var boss = sim.Enemies.First(e => e.isBoss);
            Assert.IsTrue(sim.events.Any(e => e.source == boss.id && e.target == hunter.id && e.text.Contains("Kościana włócznia")), "the boss answers kiting with a ranged attack");
        }

        [Test]
        public void BossUsesItsAbilitiesWhileItsTargetIsOutOfReach()
        {
            // a melee ability out of reach used to end the boss's ability check: no cones or novas while chasing
            var ex = new PartyExpedition(cat, 12);
            var party = ex.heroes.Where(h => h.role != HeroRole.Tank).ToList();
            var sim = new CombatSim(cat, party, ex.Enemies(slice, Node("Pan Kości")), 12) { encounterName = "no-tank", bossKey = "bone_lord" };
            sim.UseArena(Arena(), new Vector2(0, -12), new Vector2(0, 5));
            while (sim.outcome == CombatOutcome.Running && sim.time < 60f) sim.Step();
            var boss = sim.Enemies.First(e => e.isBoss);
            Assert.Greater(sim.events.Count(e => e.kind == CombatEventKind.Telegraph && e.source == boss.id), 1, "telegraphed abilities keep coming without a tank in melee");
        }

        [Test]
        public void HealerShieldsTheTankAndRecoversMana()
        {
            int wards = 0, focus = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var plan = LordPlan.Preset("balanced"); plan.difficulty = Difficulty.Mythic;
                var ex = new PartyExpedition(cat, seed * 7, plan);
                foreach (var h in ex.heroes) Gear(h, 20);
                var sim = ex.Begin("Król Śmierci", ex.Enemies(slice, Node("Król Śmierci")), true);
                sim.UseArena(Arena(), new Vector2(0, -12), new Vector2(0, 5));
                sim.Run();
                var healer = sim.Party.First(h => h.role == HeroRole.Healer);
                var tank = sim.Party.First(h => h.role == HeroRole.Tank);
                wards += sim.events.Count(e => e.kind == CombatEventKind.Defensive && e.source == healer.id && e.target == tank.id);
                focus += sim.events.Count(e => e.kind == CombatEventKind.Resource && e.source == healer.id);
            }
            Assert.Greater(wards, 0, "an external defensive on the tank in trouble");
            Assert.Greater(focus, 0, "the healer recovers mana in a quiet moment");
        }

        [Test]
        public void HealsGrowWithTheHealersGear()
        {
            float FirstHeal(int ilvl)
            {
                // the tank has a deep health pool at half health: the first heal is never capped by missing health
                var ex = new PartyExpedition(cat, 3);
                foreach (var h in ex.heroes) Gear(h, ilvl);
                var tank = ex.heroes.First(h => h.role == HeroRole.Tank);
                var healer = ex.heroes.First(h => h.role == HeroRole.Healer);
                var sim = new CombatSim(cat, new[] { tank, healer }, ex.Enemies(slice, Node("Pan Kości")), 3) { encounterName = "heal", bossKey = "bone_lord" };
                tank.maxHp = 100000f; tank.hp = 50000f;
                float first = 0;
                sim.OnEvent += e => { if (first == 0 && e.kind == CombatEventKind.Heal && e.source == healer.id) first = e.amount; };
                while (first == 0 && sim.outcome == CombatOutcome.Running && sim.time < 20f) sim.Step();
                return first;
            }
            float low = FirstHeal(10), high = FirstHeal(20);
            Assert.Greater(low, 0);
            Assert.Greater(high, low * 1.4f, $"item level 20 heals harder than item level 10 ({high:0} vs {low:0})");
        }

        [Test]
        public void MythicPlusKeyIsBeatableAtItsRecommendedGear()
        {
            int clears = 0;
            var rules = DifficultyRules.Of(Difficulty.Mythic, 4, "ufortyfikowani");
            for (ulong seed = 1; seed <= 4; seed++)
            {
                var plan = LordPlan.Preset("balanced"); plan.difficulty = Difficulty.Mythic; plan.keyLevel = 4; plan.affix = "ufortyfikowani";
                var ex = new PartyExpedition(cat, seed * 53 + 4, plan);
                foreach (var h in ex.heroes) { h.skill = h.reaction = 0.8f; Gear(h, rules.recommendedIlvl); }
                if (ExpeditionRunner.Run(ex, slice).cleared) clears++;
            }
            Assert.GreaterOrEqual(clears, 3, "veterans at the recommended item level clear a +4 key");
        }
    }
}
