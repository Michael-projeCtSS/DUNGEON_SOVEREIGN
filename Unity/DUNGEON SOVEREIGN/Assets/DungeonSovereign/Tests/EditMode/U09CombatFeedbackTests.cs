using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using DungeonSovereign.Architect;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Audio.Sfx;
using DungeonSovereign.Combat;
using DungeonSovereign.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP035 combat feedback: the bone spear hit sounds when the projectile lands; the combat view types can be
    /// initialised (a MaterialPropertyBlock built in a static field initializer broke EncounterView in Play Mode).</summary>
    public class U09CombatFeedbackTests
    {
        [Test]
        public void TheBoneSpearHitSoundsWhenTheProjectileLands()
        {
            CombatTuning.Reset();
            var cat = U05ArchitectContent.Load();
            var slice = ArchitectDemoLayouts.VerticalSlice(cat);
            var ex = new PartyExpedition(cat, 19, LordPlan.Preset("balanced"));
            var sim = ex.Begin("Król Śmierci", ex.Enemies(slice, slice.progression.nodes.First(n => n.label == "Król Śmierci")), true);
            var boss = sim.Enemies.First(e => e.isBoss); var hero = sim.Party.First();
            var cues = new List<SfxCue>();
            SfxDirectorCore.Map(new CombatEvent { kind = CombatEventKind.Attack, source = boss.id, target = hero.id, amount = 40, text = $"{boss.name} → {hero.name}: Kościana włócznia" }, boss, hero, cues);
            var throwCue = cues.Single(c => c.key == "sfx.boss.bone_spear"); var hit = cues.Single(c => c.key == "sfx.boss.bone_spear.hit");
            Assert.AreEqual(0f, throwCue.delay, 1e-6f, "the throw sounds at once");
            Assert.AreEqual(SfxDirectorCore.SpearFlight, hit.delay, 1e-6f, "the hit waits for the projectile (CombatVfx flight)");
            Assert.AreEqual(hero.id, hit.at, "and sounds at the target");
        }

        [Test]
        public void CombatViewTypesInitialise()
        {
            foreach (var t in new[] { typeof(EncounterView), typeof(CombatVfx), typeof(SfxDirector) })
                Assert.DoesNotThrow(() => RuntimeHelpers.RunClassConstructor(t.TypeHandle), t.Name);
            Assert.AreEqual(3, System.Enum.GetValues(typeof(CombatVfx.WardStyle)).Length, "three Faith Ward variants for the owner's choice");
            var ring = CombatVfx.Annulus(1f, 1.2f, 32);
            Assert.AreEqual(66, ring.vertexCount);
            Assert.AreEqual(1.2f, ring.bounds.extents.x, 1e-3f);
            Object.DestroyImmediate(ring);
        }
    }
}
