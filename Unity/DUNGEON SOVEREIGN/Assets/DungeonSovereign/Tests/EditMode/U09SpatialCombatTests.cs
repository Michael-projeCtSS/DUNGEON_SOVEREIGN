using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP027: the detailed (spatial) level of the combat simulation, classes and loot, the lord's plan.</summary>
    public class U09SpatialCombatTests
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

        static ArenaGrid Arena(bool pillars = true) => ArenaGrid.Open(Vector2.zero, 22f, 0.5f,
            pillars ? new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f), (new Vector2(0f, -9f), 1.2f) } : null);

        CombatSim BossFight(ulong seed, out PartyExpedition ex, LordPlan plan = null)
        {
            ex = new PartyExpedition(cat, seed, plan);
            var sim = ex.Begin("Pan Kości", ex.Enemies(slice, Node("Pan Kości")), true);
            sim.UseArena(Arena(), new Vector2(0, -14), new Vector2(0, 6));
            return sim;
        }

        [Test]
        public void ArenaPathfindingAndSight()
        {
            var g = Arena();
            Assert.IsFalse(g.LineOfSight(new Vector2(-7, -3), new Vector2(-7, 7)), "a pillar blocks sight");
            Assert.IsTrue(g.LineOfSight(new Vector2(-3, -3), new Vector2(-3, 7)));
            var path = g.Path(new Vector2(-7, -3), new Vector2(-7, 7));
            Assert.IsNotNull(path, "a way around the pillar");
            for (int i = 0; i < path.Count; i++) Assert.IsTrue(g.Walkable(path[i]));
            Assert.IsNull(g.Path(Vector2.zero, new Vector2(40, 40)), "outside the arena is unreachable (snapped endpoints beyond 3 m)");
        }

        [Test]
        public void SpatialFightIsDeterministicAndWon()
        {
            string Run(out CombatOutcome o)
            {
                var sim = BossFight(26, out _);
                o = sim.Run();
                return string.Join("|", sim.events.Select(e => e.ToString())) + string.Join(";", sim.all.Select(c => c.pos.ToString("F3")));
            }
            var a = Run(out var oa); var b = Run(out _);
            Assert.AreEqual(a, b, "same seed, same fight, same positions");
            Assert.AreNotEqual(CombatOutcome.Timeout, oa);
        }

        [Test]
        public void HeroesLeaveTelegraphedAreasPhysically()
        {
            int checkedDodges = 0, hitsInside = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var sim = BossFight(seed, out _);
                var circles = new Dictionary<int, CombatEvent>();
                sim.OnEvent += e =>
                {
                    if (e.kind == CombatEventKind.Telegraph && e.radius > 0 && e.angle >= 179f && e.source >= 0) circles[e.source] = e;
                    // the dodge must belong to that circle (same ability name): a boss also casts cones in between
                    if (e.kind == CombatEventKind.Dodge && e.target >= 0 && circles.TryGetValue(e.target, out var c) && e.text.Contains("unika: ")
                        && c.text.Contains(e.text.Substring(e.text.IndexOf("unika: ") + 7)))
                    {
                        var h = sim.Get(e.source);
                        Assert.Greater((h.pos - c.at).magnitude, c.radius - h.bodyRadius * 0.5f, $"{h.name} dodged by standing outside ({e.text})");
                        checkedDodges++;
                    }
                    if (e.kind == CombatEventKind.MechanicHit && e.text.Contains("Wybuch")) hitsInside++;
                };
                sim.Run();
            }
            Assert.Greater(checkedDodges, 0, "telegraph dodges happen by walking out of the circle");
        }

        [Test]
        public void TankTurnsTheBossRogueStaysBehindRangedKeepDistance()
        {
            var sim = BossFight(26, out _);
            var boss = sim.Enemies.First(e => e.isBoss);
            var rogue = sim.Party.First(h => h.role == HeroRole.Melee);
            var hunter = sim.Party.First(h => h.role == HeroRole.Ranged);
            int behind = 0, samples = 0; float hunterDist = 0; int rangedHits = 0, rangedNoSight = 0;
            sim.OnEvent += e =>
            {
                if (e.kind == CombatEventKind.Attack && e.source == hunter.id && e.target >= 0)
                { rangedHits++; if (!sim.arena.LineOfSight(hunter.pos, sim.Get(e.target).pos)) rangedNoSight++; }
            };
            while (sim.outcome == CombatOutcome.Running)
            {
                sim.Step();
                if (!boss.Alive || !rogue.Alive || sim.time < 8f) continue;
                samples++;
                if (Vector2.Angle(boss.facing, rogue.pos - boss.pos) > 100f) behind++;
                hunterDist += (hunter.pos - boss.pos).magnitude;
            }
            Assert.Greater(samples, 50);
            Assert.Greater(behind / (float)samples, 0.6f, "the rogue fights from behind the boss");
            Assert.Greater(hunterDist / samples, 8f, "the hunter keeps distance");
            Assert.Greater(rangedHits, 5);
            Assert.AreEqual(0, rangedNoSight, "ranged attacks need line of sight");
            var cleaveOnRogue = sim.events.Count(e => e.kind == CombatEventKind.Attack && e.source == boss.id && e.target == rogue.id);
            var cleaveOnTank = sim.events.Count(e => e.kind == CombatEventKind.Attack && e.source == boss.id && e.target == sim.Party.First(h => h.role == HeroRole.Tank).id);
            Assert.Greater(cleaveOnTank, cleaveOnRogue * 3, "boss hits land on the tank in front, not on the rogue behind");
        }

        [Test]
        public void BlockedApproachMakesFightersReposition()
        {
            // a wall of pillars splits the arena: the party must walk around it and report the blocked path
            var pillars = new List<(Vector2, float)>();
            for (float x = -20; x <= 12; x += 1f) pillars.Add((new Vector2(x, 0), 0.7f));
            var g = ArenaGrid.Open(Vector2.zero, 22f, 0.5f, pillars);
            var ex = new PartyExpedition(cat, 9);
            var sim = ex.Begin("Straż", ex.Enemies(slice, Node("Straż Wielkiej Hali")));
            sim.UseArena(g, new Vector2(-6, -8), new Vector2(-6, 8));
            Assert.AreEqual(CombatOutcome.Victory, sim.Run());
            var tank = sim.Party.First(h => h.role == HeroRole.Tank);
            Assert.Greater(sim.events.Count(e => e.kind == CombatEventKind.Attack && e.source == tank.id), 3, "the tank reached the enemies around the wall");
        }

        [Test]
        public void SimplifiedAndDetailedLevelsAgreeOnTheOutcome()
        {
            int detailedWins = 0, simpleWins = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                if (BossFight(seed, out _).Run() == CombatOutcome.Victory) detailedWins++;
                var ex = new PartyExpedition(cat, seed);
                if (ex.Begin("Pan Kości", ex.Enemies(slice, Node("Pan Kości")), true).Run() == CombatOutcome.Victory) simpleWins++;
            }
            Assert.LessOrEqual(Mathf.Abs(detailedWins - simpleWins), 3, $"detailed {detailedWins}/6, simplified {simpleWins}/6");
        }

        [Test]
        public void NineClassesWithSpecsAndLootRespectsTheBuild()
        {
            Assert.AreEqual(9, HeroClasses.Classes.Count());
            foreach (var c in HeroClasses.Classes) Assert.GreaterOrEqual(HeroClasses.Specs.Count(s => s.classId == c), 2, c);
            foreach (HeroRole r in System.Enum.GetValues(typeof(HeroRole))) Assert.IsTrue(HeroClasses.ForRole(r).Any(), r.ToString());
            var ex = new PartyExpedition(cat, 26);
            foreach (var n in slice.progression.nodes.Where(n => n.groupIds.Count + n.bossIds.Count > 0))
                for (int a = 0; a < ex.maxAttempts; a++)
                {
                    var sim = ex.Begin(n.label, ex.Enemies(slice, n), n.kind == NodeKind.Boss);
                    sim.Run();
                    ex.Finish(sim, n.kind == NodeKind.Boss ? 3 : 2, n.kind == NodeKind.Boss, n.kind == NodeKind.Elite);
                    if (sim.outcome == CombatOutcome.Victory) break;
                }
            Assert.Greater(ex.loot.Count, 2);
            foreach (var d in ex.loot.Where(d => d.equipped))
            {
                var h = ex.heroes.First(x => x.name == d.hero);
                Assert.IsTrue(LootCatalog.Usable(h.profile.spec, LootCatalog.Item(d.itemId)), $"{d.item} on {h.profile}");
            }
            foreach (var h in ex.heroes) Assert.AreEqual(6, h.profile.bis.Count, $"{h.profile} has a BiS target for every slot");
        }

        [Test]
        public void LordPlanShapesTheDungeonAndIsScored()
        {
            var traps = LordPlan.Preset("traps");
            var exA = new PartyExpedition(cat, 4, traps);
            var exB = new PartyExpedition(cat, 4, LordPlan.Preset("passive"));
            var n = Node("Straż Wielkiej Hali");
            Assert.AreEqual(exB.Enemies(slice, n).Count + 1, exA.Enemies(slice, n).Count, "an extra defender");
            var sim = exA.Begin(n.label, exA.Enemies(slice, n));
            sim.Run();
            Assert.IsTrue(sim.events.Any(e => e.text.Contains("Uzbrojona pułapka")), "the armed trap fires");
            Assert.Greater(traps.Cost, LordPlan.Preset("passive").Cost);
            exA.Finish(sim, 2, false, false);
            var rep = LordReport.From(exA, false, sim.time);
            Assert.AreEqual(traps.Cost, rep.cost);
        }
    }
}
