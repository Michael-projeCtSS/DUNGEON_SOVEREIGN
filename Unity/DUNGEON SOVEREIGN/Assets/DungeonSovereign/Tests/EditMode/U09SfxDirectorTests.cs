using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Audio.Sfx;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP032 AUD-07: real combat events map to the contract keys of AUDIO_EVENTS_CONTRACT v1.1 and the playback
    /// budget holds (voices per key, 32 in total, retrigger gap, priority stealing).</summary>
    public class U09SfxDirectorTests
    {
        [Test]
        public void ARealBossFightProducesEveryRequiredSoundFamily()
        {
            CombatTuning.Reset();
            var cat = U05ArchitectContent.Load();
            var slice = ArchitectDemoLayouts.VerticalSlice(cat);
            var keys = new HashSet<string>();
            for (ulong seed = 1; seed <= 3; seed++)
            {
                var ex = new PartyExpedition(cat, seed * 19, LordPlan.Preset("balanced"));
                var node = slice.progression.nodes.First(n => n.label == "Król Śmierci");
                var sim = ex.Begin("Król Śmierci", ex.Enemies(slice, node), true);
                sim.UseArena(ArenaGrid.Open(Vector2.zero, 20f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                sim.Run();
                var cues = new List<SfxCue>();
                foreach (var e in sim.events) SfxDirectorCore.Map(e, sim.Get(e.source), sim.Get(e.target), cues);
                foreach (var c in cues) keys.Add(c.key);
            }
            // swing, impact, block, cast, heal, interrupt, death (the view adds footsteps and the encounter start)
            foreach (var k in new[] { "sfx.weapon.swing.heavy", "sfx.weapon.swing.dagger", "sfx.bow.release", "sfx.shield.block", "sfx.weapon.impact.bone",
                                      "sfx.telegraph.warn", "sfx.heal.holy", "sfx.spell.interrupt", "sfx.tank.taunt" })
                Assert.IsTrue(keys.Contains(k), $"{k} is triggered by a real fight (got: {string.Join(", ", keys.OrderBy(x => x))})");
            Assert.IsTrue(keys.Any(k => k.StartsWith("sfx.death.")), "deaths are heard");
        }

        [Test]
        public void AudioFactoryBatch2KeysComeFromRealFightEvents()
        {
            // CP038: the batch 2 keys (AUDIO-CP035) are driven by simulation events, not by a timer
            var cat = U05ArchitectContent.Load();
            var slice = ArchitectDemoLayouts.VerticalSlice(cat);
            var keys = new HashSet<string>();
            for (ulong seed = 1; seed <= 3; seed++)
            {
                var ex = new PartyExpedition(cat, seed * 19, LordPlan.Preset("balanced"));
                var node = slice.progression.nodes.First(n => n.label == "Król Śmierci");
                var sim = ex.Begin("Król Śmierci", ex.Enemies(slice, node), true);
                sim.UseArena(ArenaGrid.Open(Vector2.zero, 20f, 0.5f, new[] { (new Vector2(-7f, 2f), 1.4f), (new Vector2(7f, 2f), 1.4f) }), new Vector2(0, -12), new Vector2(0, 5));
                sim.Run();
                var cues = new List<SfxCue>();
                foreach (var e in sim.events) SfxDirectorCore.Map(e, sim.Get(e.source), sim.Get(e.target), cues);
                foreach (var c in cues) keys.Add(c.key);
            }
            foreach (var k in new[] { "sfx.arrow.impact", "sfx.weapon.impact.flesh", "sfx.boss.phase", "sfx.summon.rise" })
                Assert.IsTrue(keys.Contains(k), $"{k} is triggered by a real fight (got: {string.Join(", ", keys.OrderBy(x => x))})");
            Assert.IsTrue(keys.Contains("sfx.stinger.victory") || keys.Contains("sfx.stinger.wipe"), "the fight's end is heard");
            Assert.IsFalse(keys.Contains("sfx.creature.skeleton.aggro"), "summons use the new key (old one is only a fallback)");
        }

        [Test]
        public void Batch2KeysFallBackToBatch1AndStepsFollowTheBody()
        {
            Assert.AreEqual("sfx.foot.light.stone", SfxDirectorCore.Fallback("sfx.foot.bone.stone"));
            Assert.AreEqual("sfx.weapon.impact.metal", SfxDirectorCore.Fallback("sfx.weapon.impact.flesh"));
            Assert.AreEqual("sfx.creature.skeleton.aggro", SfxDirectorCore.Fallback("sfx.summon.rise"));
            Assert.IsNull(SfxDirectorCore.Fallback("sfx.stinger.victory"), "a missing stinger stays silent");
            var skeleton = new Combatant { side = Side.Dungeon };
            var boss = new Combatant { side = Side.Dungeon, isBoss = true };
            var healer = new Combatant { side = Side.Party, role = HeroRole.Healer };
            var tank = new Combatant { side = Side.Party, role = HeroRole.Tank };
            Assert.AreEqual("sfx.foot.bone.stone", SfxDirectorCore.FootFor(skeleton));
            Assert.AreEqual("sfx.foot.heavy.stone", SfxDirectorCore.FootFor(boss));
            Assert.AreEqual("sfx.foot.light.stone", SfxDirectorCore.FootFor(healer));
            Assert.AreEqual("sfx.weapon.impact.flesh", SfxDirectorCore.HitOnHero(healer));
            Assert.AreEqual("sfx.shield.block", SfxDirectorCore.HitOnHero(tank));
            Assert.IsTrue(SfxDirectorCore.IsHeadline("sfx.stinger.wipe") && SfxDirectorCore.IsHeadline("sfx.boss.phase"));
        }

        [Test]
        public void BudgetLimitsVoicesAndRespectsPriority()
        {
            var core = new SfxDirectorCore { mixV2 = false };          // CP032 budget; V2 additions in MixV2* below
            Assert.IsTrue(core.Admit(new SfxCue("sfx.foot.light.stone", 1, SfxDirectorCore.PFoot), 0f, 0.2f));
            Assert.IsFalse(core.Admit(new SfxCue("sfx.foot.light.stone", 1, SfxDirectorCore.PFoot), 0.05f, 0.2f), "same key from the same source is gated");
            int swings = 0;
            for (int i = 0; i < 10; i++) if (core.Admit(new SfxCue("sfx.weapon.swing.sword", 100 + i, SfxDirectorCore.PWeapon), 1f, 0.3f)) swings++;
            Assert.AreEqual(6, swings, "six swing voices at once");
            var fill = new SfxDirectorCore();
            for (int i = 0; i < SfxDirectorCore.MaxVoices; i++) fill.Admit(new SfxCue("sfx.foot.k" + i, i, SfxDirectorCore.PFoot), 0f, 5f);
            Assert.AreEqual(SfxDirectorCore.MaxVoices, fill.Playing(0.1f));
            Assert.IsFalse(fill.Admit(new SfxCue("sfx.foot.extra", 99, SfxDirectorCore.PFoot), 0.1f, 1f), "no room for an equal priority");
            Assert.IsTrue(fill.Admit(new SfxCue("sfx.spell.interrupt", 99, SfxDirectorCore.PBoss), 0.1f, 1f), "a boss/interrupt cue steals a footstep voice");
            Assert.AreEqual(SfxDirectorCore.MaxVoices, fill.Playing(0.1f));
        }

        [Test]
        public void MixV2DucksWeaponsUnderABossWarningAndDialogue()
        {
            var core = new SfxDirectorCore();
            Assert.AreEqual(0f, core.DuckDb(1f, SfxDirectorCore.PWeapon), 1e-4f, "no duck before any warning");
            Assert.IsTrue(core.Admit(new SfxCue("sfx.telegraph.warn", 7, SfxDirectorCore.PBoss), 1f, 0.6f));
            Assert.AreEqual(SfxDirectorCore.DuckHeadlineDb, core.DuckDb(1.2f, SfxDirectorCore.PWeapon), 1e-4f, "weapons duck under the warning");
            Assert.AreEqual(SfxDirectorCore.DuckHeadlineDb, core.DuckDb(1.2f, SfxDirectorCore.PFoot), 1e-4f, "steps too");
            Assert.AreEqual(0f, core.DuckDb(1.2f, SfxDirectorCore.PSpell), 1e-4f, "heals and spells keep their level");
            Assert.AreEqual(SfxDirectorCore.DuckHeadlineDb / 2f, core.DuckDb(1.6f + SfxDirectorCore.DuckRelease / 2f, SfxDirectorCore.PWeapon), 0.05f, "release");
            Assert.AreEqual(0f, core.DuckDb(2f, SfxDirectorCore.PWeapon), 1e-4f, "back to full level");
            core.Voice(true, 3f);
            Assert.AreEqual(SfxDirectorCore.DuckVoiceDb, core.DuckDb(3.5f, SfxDirectorCore.PCreature), 1e-4f, "dialogue ducks creatures");
            core.Voice(false, 5f);
            Assert.AreEqual(0f, core.DuckDb(5f + SfxDirectorCore.DuckRelease + 0.01f, SfxDirectorCore.PCreature), 1e-4f);
            Assert.AreEqual(2, core.duckLog.Count, "both windows are logged for the offline mix");
            var v1 = new SfxDirectorCore { mixV2 = false };
            v1.Admit(new SfxCue("sfx.telegraph.warn", 7, SfxDirectorCore.PBoss), 1f, 0.6f);
            Assert.AreEqual(0f, v1.DuckDb(1.2f, SfxDirectorCore.PWeapon), 1e-4f, "V1 has no duck");
            Assert.AreEqual(1f, v1.Trim(new SfxCue("sfx.foot.light.stone", 1, SfxDirectorCore.PFoot)), 1e-5f, "V1 has no trims");
        }

        [Test]
        public void MixV2TrimsTheDenseFamiliesAndLiftsWarnings()
        {
            Assert.Greater(SfxDirectorCore.TrimDb(new SfxCue("sfx.spell.interrupt", 1, SfxDirectorCore.PBoss)), 0f);
            Assert.Greater(SfxDirectorCore.TrimDb(new SfxCue("sfx.telegraph.warn", 1, SfxDirectorCore.PBoss)), 0f);
            Assert.Less(SfxDirectorCore.TrimDb(new SfxCue("sfx.foot.light.stone", 1, SfxDirectorCore.PFoot)), -3f);
            Assert.Less(SfxDirectorCore.TrimDb(new SfxCue("sfx.weapon.impact.bone", 1, SfxDirectorCore.PWeapon)), 0f);
            Assert.Less(SfxDirectorCore.TrimDb(new SfxCue("sfx.weapon.swing.dagger", 1, SfxDirectorCore.PWeapon)), 0f);
            Assert.AreEqual(0f, SfxDirectorCore.TrimDb(new SfxCue("sfx.weapon.swing.heavy", 1, SfxDirectorCore.PBoss)), 1e-5f, "the boss swing stays");
            Assert.AreEqual("sfx.spell.cast.shadow", SfxDirectorCore.Fallback("sfx.telegraph.warn"), "warning falls back until batch 2");
            Assert.IsNull(SfxDirectorCore.Fallback("sfx.weapon.impact.bone"));
        }

        [Test]
        public void MixV2StaggersAndCapsTheSameKeyStartedInOneTick()
        {
            var core = new SfxDirectorCore();
            int ok = 0; var delays = new List<float>();
            for (int i = 0; i < 6; i++)
                if (core.Admit(new SfxCue("sfx.weapon.impact.bone", 100 + i, SfxDirectorCore.PWeapon), 2f, 0.4f)) { ok++; delays.Add(core.LastDelay); }
            Assert.AreEqual(SfxDirectorCore.CoincidenceMax, ok, "one tick: at most two starts of a key");
            Assert.AreEqual(0f, delays[0], 1e-6f);
            Assert.AreEqual(SfxDirectorCore.CoincidenceDelay, delays[1], 1e-6f, "the second one starts late (no phase-locked sum)");
            Assert.AreEqual(4, core.droppedCoincident);
            Assert.IsTrue(core.Admit(new SfxCue("sfx.weapon.impact.bone", 200, SfxDirectorCore.PWeapon), 2.1f, 0.4f), "next tick plays again");
            Assert.AreEqual(7, core.requested);
        }
    }
}
