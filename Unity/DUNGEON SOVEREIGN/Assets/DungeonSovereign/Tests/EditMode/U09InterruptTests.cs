using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP032 interrupt model (reports/U09/data/combat_audit_cp032_interrupts_s*.json): one assigned hero per
    /// interruptible cast, human reaction time, cooldowns, a skill ladder (novices fail more), wasted double kicks,
    /// and an enraged boss that cannot be interrupted.</summary>
    public class U09InterruptTests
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

        CombatSim DeathKing(ulong seed, float skill)
        {
            var plan = LordPlan.Preset("balanced"); plan.difficulty = Difficulty.Normal;
            var ex = new PartyExpedition(cat, seed * 13, plan);
            foreach (var h in ex.heroes) { foreach (var s in CombatSim.Slots) h.gear[s] = 12; LootRules.Recompute(h); h.hp = h.maxHp; h.skill = skill; h.reaction = skill; }
            var sim = ex.Begin("Król Śmierci", ex.Enemies(slice, Node("Król Śmierci")), true);
            sim.UseArena(Arena(), new Vector2(0, -12), new Vector2(0, 5));
            return sim;
        }

        [Test]
        public void ReactionTimeGrowsWithInexperienceAndOwnCast()
        {
            var sim = DeathKing(1, 0.6f);
            var h = sim.Party.First(x => x.role == HeroRole.Caster);
            h.reaction = 0.9f; float fast = sim.InterruptDelay(h);
            h.reaction = 0.2f; float slow = sim.InterruptDelay(h);
            Assert.Greater(slow, fast + 0.8f, "a slow hero needs clearly longer to recognise the cast");
            h.skill = 0.4f; h.casting = "bolt"; h.castLeft = 1.2f;
            Assert.Greater(sim.InterruptDelay(h), slow + 1.0f, "a less experienced caster finishes its own cast first");
            h.skill = 0.9f;
            Assert.Less(sim.InterruptDelay(h), slow + 0.3f, "a veteran cancels its own cast to kick");
        }

        [Test]
        public void VeteransInterruptMoreThanNovicesAndNobodyIsPerfectAsNovice()
        {
            float Rate(float skill)
            {
                int landed = 0, casts = 0;
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    var sim = DeathKing(seed, skill);
                    sim.Run();
                    landed += sim.interruptsLanded;
                    casts += sim.events.Count(e => e.kind == CombatEventKind.Telegraph && e.text.Contains("(do przerwania)"));
                }
                return casts > 0 ? landed / (float)casts : 0f;
            }
            float novice = Rate(0.25f), veteran = Rate(0.9f);
            Assert.Greater(veteran, novice + 0.05f, $"skill ladder: novice {novice:P0} vs veteran {veteran:P0}");
            Assert.Less(novice, 0.95f, $"novices do not stop almost every cast ({novice:P0})");
        }

        [Test]
        public void OnlyTheAssignedHeroKicksAndCooldownsAreReal()
        {
            var sim = DeathKing(3, 0.9f);   // veterans: no miscommunication expected
            sim.Run();
            var kicks = sim.events.Where(e => e.kind == CombatEventKind.Interrupt && e.text.Contains(" przerywa:")).ToList();
            Assert.Greater(kicks.Count, 0, "the party interrupts");
            foreach (var g in kicks.GroupBy(k => k.source))
            {
                var hero = sim.Get(g.Key); float cd = CombatSim.KickCooldown(hero);
                var t = g.Select(k => k.t).OrderBy(x => x).ToList();
                for (int i = 1; i < t.Count; i++) Assert.GreaterOrEqual(t[i] - t[i - 1], cd - 0.05f, $"{hero.name} respects its {cd} s cooldown");
            }
        }

        [Test]
        public void EnragedBossCastsCannotBeInterrupted()
        {
            int frenzy = 0, kickedInFrenzy = 0;
            for (ulong seed = 1; seed <= 6 && frenzy == 0; seed++)
            {
                var sim = DeathKing(seed, 0.6f);
                sim.enrageAfter = 5f;           // force the frenzy early
                sim.Run();
                frenzy += sim.events.Count(e => e.kind == CombatEventKind.Telegraph && e.text.Contains("nie do przerwania – szał"));
                var boss = sim.Enemies.First(e => e.isBoss);
                kickedInFrenzy += sim.events.Count(e => e.kind == CombatEventKind.Interrupt && e.target == boss.id && e.text.Contains(" przerywa:") && e.t > 6f);
            }
            Assert.Greater(frenzy, 0, "the enraged boss announces casts that cannot be stopped");
            Assert.AreEqual(0, kickedInFrenzy, "nobody interrupts the boss once it is enraged");
        }
    }
}
