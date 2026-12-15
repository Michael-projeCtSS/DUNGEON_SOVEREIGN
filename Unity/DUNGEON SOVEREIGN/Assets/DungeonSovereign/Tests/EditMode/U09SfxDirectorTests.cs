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
                                      "sfx.spell.cast.shadow", "sfx.heal.holy", "sfx.spell.interrupt", "sfx.tank.taunt" })
                Assert.IsTrue(keys.Contains(k), $"{k} is triggered by a real fight (got: {string.Join(", ", keys.OrderBy(x => x))})");
            Assert.IsTrue(keys.Any(k => k.StartsWith("sfx.death.")), "deaths are heard");
        }

        [Test]
        public void BudgetLimitsVoicesAndRespectsPriority()
        {
            var core = new SfxDirectorCore();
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
    }
}
