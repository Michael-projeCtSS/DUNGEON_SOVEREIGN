using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Audio.Voice;
using DungeonSovereign.UI.Hud;
using DungeonSovereign.UI.Portraits;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>CP030 · AUD-01 voice arbitration (fake clock), UI-01 HUD exclusivity, UI-03 portrait rig isolation.</summary>
    public class U09VoiceHudTests
    {
        static VoiceLine L(string id, VoiceEvent ev, int prio, Interrupt intr = Interrupt.Never, float ttl = 4, float cd = 20, string speaker = "boss") =>
            new VoiceLine { id = id, speaker = speaker, speakerName = speaker, trigger = ev, priority = prio, interrupt = intr, ttl = ttl, cooldown = cd, en = id, pl = id };

        static VoiceDirectorCore Core() => new(new[]
        {
            L("intro", VoiceEvent.EncounterStart, 5, Interrupt.Never, 8, 600),
            L("phase", VoiceEvent.BossPhase, 4, Interrupt.ByHigherPriority, 12, 90),
            L("summon", VoiceEvent.BossSummon, 3, Interrupt.ByHigherPriority, 4, 45),
            L("defeat", VoiceEvent.Victory, 6, Interrupt.Never, 10, 600),
            L("hero", VoiceEvent.EncounterStart, 2, Interrupt.Never, 3, 40, "borin"),
        });

        [Test]
        public void StartEventPlaysIntroOnceAndDeduplicates()
        {
            var c = Core(); c.BeginEncounter(0);
            Assert.NotNull(c.Raise(VoiceEvent.EncounterStart, "boss", 0));
            Assert.IsNull(c.Raise(VoiceEvent.EncounterStart, "boss", 0.1f), "same event in the same encounter is deduplicated");
            Assert.AreEqual("intro", c.Next(0.1f).line.id);
        }

        [Test]
        public void LowerPriorityWaitsAndNeverCutsTheCurrentLine()
        {
            var c = Core(); c.BeginEncounter(0);
            c.Raise(VoiceEvent.EncounterStart, "boss", 0); c.Next(0);
            c.Raise(VoiceEvent.BossSummon, "boss", 1, -1, "s1");
            Assert.IsFalse(c.ShouldInterrupt(1.5f), "intro is never cut");
            Assert.AreEqual("intro", c.Current.line.id, "the playback layer asks for the next line only when the channel is free");
            c.Finished(3f);
            Assert.IsNull(c.Next(3.5f), "same speaker gap (1.5 s) respected");
            Assert.AreEqual("summon", c.Next(4.6f)?.line.id ?? "expired-before-gap");
        }

        [Test]
        public void HigherPriorityCutsOnlyByExplicitPolicy()
        {
            var c = Core(); c.BeginEncounter(0);
            c.Raise(VoiceEvent.BossSummon, "boss", 0); c.Next(0);
            c.Raise(VoiceEvent.BossPhase, "boss", 1, 1);
            Assert.IsTrue(c.ShouldInterrupt(1), "summon declares ByHigherPriority, phase has higher priority");
            c.Finished(1, interrupted: true);
            Assert.AreEqual("phase", c.Next(1).line.id, "a cut line leaves no speaker gap");
            c.Raise(VoiceEvent.Victory, "boss", 2);
            Assert.IsTrue(c.ShouldInterrupt(2), "phase allows a higher-priority cut");

            var n = Core(); n.BeginEncounter(0);
            n.Raise(VoiceEvent.EncounterStart, "boss", 0); n.Next(0);
            n.Raise(VoiceEvent.Victory, "boss", 1);
            Assert.IsFalse(n.ShouldInterrupt(1), "intro (Never) is not cut even by the highest priority");
        }

        [Test]
        public void ExpiredAndStaleRequestsAreDropped()
        {
            var c = Core(); c.BeginEncounter(0);
            c.Raise(VoiceEvent.EncounterStart, "boss", 0); c.Next(0);
            c.Raise(VoiceEvent.BossSummon, "boss", 1, -1, "s");   // ttl 4 -> expires at 5
            c.Finished(9.4f);
            Assert.IsNull(c.Next(11f), "summon outlived its TTL while the intro played");

            c.Raise(VoiceEvent.BossPhase, "boss", 12, 1);
            c.BeginEncounter(12.5f);                                // restart / next fight
            Assert.IsNull(c.Next(13f), "lines of the previous encounter are not played in the new one");
        }

        [Test]
        public void LineCooldownSurvivesRestartButDedupResets()
        {
            var c = Core(); c.BeginEncounter(0);
            c.Raise(VoiceEvent.BossSummon, "boss", 0); c.Next(0); c.Finished(2);
            c.BeginEncounter(5);
            Assert.IsNull(c.Raise(VoiceEvent.BossSummon, "boss", 10), "45 s line cooldown");
            Assert.NotNull(c.Raise(VoiceEvent.BossSummon, "boss", 46));
        }

        [Test]
        public void CompetingSpeakersQueueByPriority()
        {
            var c = Core(); c.BeginEncounter(0);
            c.Raise(VoiceEvent.EncounterStart, "borin", 0);
            c.Raise(VoiceEvent.EncounterStart, "boss", 0);
            Assert.AreEqual("intro", c.Next(0).line.id, "boss intro (p5) before the hero bark (p2)");
            Assert.AreEqual(1, c.QueueCount);
            c.Finished(2);
            Assert.AreEqual("hero", c.Next(2.1f).line.id, "other speaker has no gap; still within its 3 s TTL");
        }

        [Test]
        public void NecropolisLineDataParses()
        {
            var json = Resources.Load<TextAsset>("Voice/necropolis_lines");
            Assert.NotNull(json, "Resources/Voice/necropolis_lines.json");
            var go = new GameObject("vd");
            try
            {
                var vd = go.AddComponent<VoiceDirector>();
                vd.Load(json.text);
                Assert.AreEqual("boss_orthan", vd.SpeakerForUnit("death_king"));
                Assert.AreEqual("hero_borin", vd.SpeakerForHero("Borin (Wojownik)"));
                vd.Core.BeginEncounter(0);
                Assert.NotNull(vd.Core.Raise(VoiceEvent.EncounterStart, "boss_orthan", 0));
                Assert.NotNull(vd.Core.Raise(VoiceEvent.BossPhase, "boss_orthan", 0, 1));
                Assert.NotNull(vd.Core.Raise(VoiceEvent.BossSummon, "boss_orthan", 0));
                Assert.NotNull(vd.Core.Raise(VoiceEvent.Wipe, "boss_orthan", 0));
                var r = vd.Core.Next(0);
                Assert.IsFalse(string.IsNullOrEmpty(r.line.pl), "PL subtitle");
                Assert.IsFalse(string.IsNullOrEmpty(r.line.en), "EN subtitle");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void DsHudSwitchesOtherHudsOff()
        {
            var go = new GameObject("old huds");
            try
            {
                var f = go.AddComponent<FantasyHud>();
                var d = go.AddComponent<Dungeon.DungeonDemoHud>();
                Assert.IsTrue(f.enabled && d.enabled);
                Assert.GreaterOrEqual(DsHud.ExclusiveHud(null), 2);
                Assert.IsFalse(f.enabled, "IMGUI FantasyHud off");
                Assert.IsFalse(d.enabled, "DungeonDemoHud off");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void HudThemesAndStylesExist()
        {
            Assert.NotNull(Resources.Load<UnityEngine.UIElements.ThemeStyleSheet>("UI/DsRuntimeTheme"));
            Assert.NotNull(Resources.Load<UnityEngine.UIElements.StyleSheet>("UI/DsHud_Common"));
            foreach (var t in DsHud.Themes)
            {
                Assert.NotNull(Resources.Load<UnityEngine.UIElements.StyleSheet>($"UI/Themes/DsHud_Theme{t}"), t);
                foreach (var tex in new[] { "panel", "portrait", "bar", "console" })
                    Assert.NotNull(Resources.Load<Texture2D>($"UI/Themes/{t}/{tex}"), $"{t}/{tex}");
            }
            var ps = DsHud.CreatePanelSettings();
            Assert.AreEqual(new Vector2Int(1920, 1080), ps.referenceResolution);
            Object.DestroyImmediate(ps);
        }

        [Test]
        public void PortraitRigClonesActorInIsolation()
        {
            var actor = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            actor.name = "Actor";
            var head = new GameObject("Head").transform; head.SetParent(actor.transform, false); head.localPosition = Vector3.up * 0.8f;
            actor.AddComponent<AudioSource>();
            PortraitIdentity.Tag(actor, null, "test", PortraitFamily.Hero);
            var studio = PortraitStudio.Instance;
            try
            {
                var h = studio.Acquire(actor.transform, 128);
                Assert.IsTrue(h.Valid);
                Assert.AreEqual(128, h.Texture.width);
                var rigRoot = studio.transform.GetChild(0);
                var clone = rigRoot.Find("Clone");
                Assert.NotNull(clone);
                Assert.IsTrue(clone.GetComponentsInChildren<Transform>(true).All(t => t.gameObject.layer == PortraitStudio.Layer));
                Assert.IsEmpty(clone.GetComponentsInChildren<Collider>(true), "no colliders on the copy");
                Assert.IsEmpty(clone.GetComponentsInChildren<AudioSource>(true), "no audio on the copy");
                Assert.IsEmpty(clone.GetComponentsInChildren<MonoBehaviour>(true), "no gameplay scripts on the copy");
                Assert.AreEqual(0, actor.layer, "world actor untouched");
                Assert.NotNull(actor.GetComponent<Collider>(), "world actor untouched");
                var cam = rigRoot.GetComponentInChildren<Camera>();
                Assert.AreEqual(1 << PortraitStudio.Layer, cam.cullingMask);

                h.Priority = PortraitPriority.Hidden; studio.Step();
                Assert.IsFalse(cam.enabled, "hidden portrait does not render");
                h.Priority = PortraitPriority.High; studio.Step();
                Assert.IsTrue(cam.enabled, "speaker/selected renders every frame");
                h.Priority = PortraitPriority.Normal; studio.Step(); bool a = cam.enabled; studio.Step(); bool b = cam.enabled;
                Assert.AreNotEqual(a, b, "normal portraits render every second frame");

                var h2 = studio.Acquire(actor.transform, 128);
                Assert.AreEqual(1, studio.RigCount, "one rig per actor, shared");
                studio.Release(h);
                Assert.AreEqual(1, studio.RigCount);
                studio.Release(h2);
                Assert.AreEqual(0, studio.RigCount, "rig freed with its last owner");
            }
            finally
            {
                Object.DestroyImmediate(studio.gameObject);
                Object.DestroyImmediate(actor);
            }
        }
    }
}
