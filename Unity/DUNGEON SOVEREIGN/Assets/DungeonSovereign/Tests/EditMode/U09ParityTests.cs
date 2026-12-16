using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP033 Death King parity and positioning (reports/U09/data/parity_diag_cp033_*.json, ai_behavior_cp033_keepout_*.json;
    /// healer inside the nova while the tank lives: 9.9% -> 5.2% of the time, Mythic ilvl 20, 6 seeds):
    /// ranged heroes and the healer stay out of the Death Nova radius on the arena; with the candidate simplified-level
    /// parity rules (CombatTuning.simplifiedParity, PD-009) both levels agree on Heroic with paired seeds (was 10% vs 43%).</summary>
    public class U09ParityTests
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

        [TearDown] public void TearDown() => CombatTuning.Reset();

        ProgressionNode King => slice.progression.nodes.First(n => n.label == "Król Śmierci");
        static ArenaGrid Arena() => ArenaGrid.Open(Vector2.zero, 20f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) });

        CombatSim Fight(int seed, Difficulty d, int ilvl, bool detailed)
        {
            var plan = LordPlan.Preset("balanced"); plan.difficulty = d;
            var ex = new PartyExpedition(cat, (ulong)(seed * 37 + ilvl), plan);
            foreach (var h in ex.heroes) { h.skill = 0.6f; h.reaction = Mathf.Clamp01(0.6f + (h.role == HeroRole.Tank ? 0.05f : 0f)); foreach (var s in CombatSim.Slots) h.gear[s] = ilvl; LootRules.Recompute(h); h.hp = h.maxHp; }
            var sim = ex.Begin("Król Śmierci", ex.Enemies(slice, King), true);
            if (detailed) sim.UseArena(Arena(), new Vector2(0, -12), new Vector2(0, 5));
            return sim;
        }

        /// <summary>Share of healer time inside the Death Nova radius after the first nova, while the tank holds the boss.</summary>
        float HealerInsideNova(bool keepOut)
        {
            CombatTuning.pointBlankAwareness = keepOut;
            int samples = 0, inside = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var sim = Fight(seed, Difficulty.Mythic, 20, true);
                var boss = sim.LiveEnemies.First(e => e.isBoss);
                var tank = sim.Party.First(x => x.role == HeroRole.Tank);
                var healer = sim.Party.First(x => x.role == HeroRole.Healer);
                int seen = 0; bool open = false;
                while (sim.outcome == CombatOutcome.Running)
                {
                    sim.Step();
                    for (; seen < sim.events.Count; seen++) if (sim.events[seen].kind == CombatEventKind.Telegraph && (sim.events[seen].text ?? "").Contains("Nowa śmierci")) open = true;
                    if (!open || !boss.Alive || !tank.Alive || !healer.Alive) continue;
                    samples++;
                    if (Vector2.Distance(boss.pos, healer.pos) < CombatSim.NovaRadius + healer.bodyRadius) inside++;
                }
            }
            CombatTuning.Reset();
            Assert.Greater(samples, 1000);
            return inside / (float)samples;
        }

        [Test]
        public void TheHealerKeepsOutOfTheDeathNova()
        {
            float before = HealerInsideNova(false), after = HealerInsideNova(true);
            Assert.Less(after, 0.07f, $"healer inside the nova radius {after:P1} of the time (pre-CP033 positioning {before:P1})");
            Assert.Less(after, before * 0.7f, $"keep-out did not move the healer out: {before:P1} -> {after:P1}");
        }

        [Test]
        public void TheCandidateParityRulesAlignTheHeroicDeathKing()
        {
            CombatTuning.simplifiedParity = true;            // PD-009 candidate (off by default until the GD decides)
            int seeds = 120, s = 0, d = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var a = Fight(seed, Difficulty.Heroic, 15, false); a.Run(); if (a.outcome == CombatOutcome.Victory) s++;
                var b = Fight(seed, Difficulty.Heroic, 15, true); b.Run(); if (b.outcome == CombatOutcome.Victory) d++;
            }
            Assert.Less(Mathf.Abs(s - d) / (float)seeds, 0.12f, $"simplified {s}/{seeds} vs detailed {d}/{seeds} (CP032: 10% vs 43%)");
            Assert.Greater(d, seeds / 5, "the Heroic Death King stays winnable at the recommended gear");
        }
    }
}
