using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using NUnit.Framework;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP026 vertical slice: deterministic party combat (threat, healing, interrupts, telegraphs, phases,
    /// dungeon lord, death and retry, loot) on the connected necropolis layout.</summary>
    public class U09CombatTests
    {
        ArchitectCatalog cat;
        DungeonLayout slice;

        [SetUp]
        public void Setup()
        {
            cat = U05ArchitectContent.Load();
            slice = ArchitectDemoLayouts.VerticalSlice(cat);
        }

        ProgressionNode Node(string label) => slice.progression.nodes.First(n => n.label == label);

        [Test]
        public void SliceIsAConnectedNecropolisThatCanOpen()
        {
            var rep = ProgressionValidator.Validate(slice, cat);
            Assert.IsTrue(rep.CanOpen, string.Join("\n", rep.issues.Select(i => $"{i.severity} {i.code} {i.message}")));
            foreach (var room in new[] { "Plac nekropolii", "Brama nekropolii", "Wielka Hala", "Most nad otchłanią", "Ossuarium", "Krypta Pana Kości", "Sala Tronowa" })
                Assert.IsTrue(slice.rooms.Any(r => r.displayName == room), room);
            Assert.AreEqual(2, slice.bosses.Count);
        }

        [Test]
        public void SameSeedGivesTheSameFight()
        {
            string Run()
            {
                var ex = new PartyExpedition(cat, 5);
                var sim = ex.Begin("Pan Kości", ex.Enemies(slice, Node("Pan Kości")));
                sim.Run();
                return string.Join("|", sim.events.Select(e => e.ToString()));
            }
            Assert.AreEqual(Run(), Run());
        }

        [Test]
        public void TankHoldsTheBossHealerHealsCastersInterrupt()
        {
            var ex = new PartyExpedition(cat, 26);
            var sim = ex.Begin("Pan Kości", ex.Enemies(slice, Node("Pan Kości")));
            Assert.AreEqual(CombatOutcome.Victory, sim.Run());
            var boss = sim.Enemies.First(e => e.isBoss);
            var tank = sim.Party.First(h => h.role == HeroRole.Tank);
            var bossHits = sim.events.Where(e => e.kind == CombatEventKind.Attack && e.source == boss.id).ToList();
            Assert.Greater(bossHits.Count, 5);
            Assert.GreaterOrEqual(bossHits.Count(e => e.target == tank.id) / (float)bossHits.Count, 0.8f, "aggro: the boss's melee hits land on the tank");
            Assert.Greater(sim.events.Count(e => e.kind == CombatEventKind.Heal), 2);
            Assert.Greater(sim.events.Count(e => e.kind == CombatEventKind.Telegraph), 2, "telegraphed mechanics");
            Assert.Greater(sim.events.Count(e => e.kind == CombatEventKind.Dodge), 0, "heroes react to telegraphs");
            Assert.Greater(sim.events.Count(e => e.kind == CombatEventKind.Interrupt), 0, "interruptible casts get interrupted");
            Assert.Greater(sim.events.Count(e => e.kind == CombatEventKind.Phase), 0, "boss phases");
        }

        [Test]
        public void LordInterventionsSpendWillAndChangeTheFight()
        {
            var ex = new PartyExpedition(cat, 26) { lordWill = 2 };
            var sim = ex.Begin("Pan Kości", ex.Enemies(slice, Node("Pan Kości")), lordMayIntervene: true);
            int before = sim.Enemies.Count();
            Assert.IsTrue(sim.Intervene(LordAction.Reinforce));
            Assert.AreEqual(before + 2, sim.Enemies.Count(), "reinforcements join the fight");
            Assert.IsTrue(sim.Intervene(LordAction.Empower));
            Assert.IsFalse(sim.Intervene(LordAction.Trap), "no will left");
            sim.Run();
            ex.Finish(sim, 3, true, false);
            Assert.AreEqual(0, ex.lordWill, "will is an expedition budget");
            var none = ex.Begin("x", ex.Enemies(slice, Node("Straż Wielkiej Hali")));
            Assert.AreEqual(0, none.lordWill, "the lord intervenes only where allowed");
        }

        [Test]
        public void WipeRevivesThePartyAndTheyLearn()
        {
            var ex = new PartyExpedition(cat, 3);
            float k0 = ex.heroes[1].knowledge.TryGetValue("death_king", out var kk) ? kk : 0f;
            var sim = ex.Begin("test", ex.Enemies(slice, Node("Król Śmierci")));
            foreach (var h in sim.Party) h.hp = 1;                       // force the wipe
            sim.Run();
            Assert.AreEqual(CombatOutcome.Wipe, sim.outcome);
            ex.Finish(sim, 3, true, false);
            Assert.AreEqual(1, ex.wipes);
            Assert.IsTrue(ex.heroes.All(h => h.Alive && h.hp == h.maxHp), "revived at the spawn point");
            Assert.Greater(ex.heroes[1].knowledge["death_king"], k0, "the party learns the encounter");
            var next = ex.Begin("test", ex.Enemies(slice, Node("Król Śmierci")));
            Assert.Less(next.DecisionDelay(ex.heroes[1]), new CombatSim(cat, new[] { CombatSim.Hero(HeroRole.Healer, "x") }, new Combatant[0], 1).DecisionDelay(ex.heroes[1]) + 1e-4f,
                        "knowledge shortens decisions");
            Assert.AreEqual(0, ex.loot.Count, "no loot from a wipe");
        }

        [Test]
        public void WholeSliceIsClearedWithRetriesAndLootUpgradesGear()
        {
            var ex = new PartyExpedition(cat, 26);
            foreach (var n in slice.progression.nodes.Where(n => n.groupIds.Count + n.bossIds.Count > 0))
            {
                bool won = false;
                for (int a = 0; a < ex.maxAttempts && !won; a++)
                {
                    var sim = ex.Begin(n.label, ex.Enemies(slice, n), n.kind == NodeKind.Boss);
                    sim.Run();
                    won = sim.outcome == CombatOutcome.Victory;
                    ex.Finish(sim, n.kind == NodeKind.Boss ? 3 : 2, n.kind == NodeKind.Boss, n.kind == NodeKind.Elite);
                }
                Assert.IsTrue(won, $"{n.label} not beaten in {ex.maxAttempts} attempts:\n{string.Join("\n", ex.journal)}");
            }
            Assert.Greater(ex.loot.Count(d => d.equipped), 2);
            Assert.Greater(ex.GearScore, 10f, "gear changed");
        }
    }
}
