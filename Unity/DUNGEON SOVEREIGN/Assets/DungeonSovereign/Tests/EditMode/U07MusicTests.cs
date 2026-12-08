using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Audio;
using NUnit.Framework;
using UnityEditor;

namespace DungeonSovereign.Tests
{
    public class U07MusicTests
    {
        static MusicDirectorCore Core(ulong seed = 1)
        {
            var t = new List<MusicDirectorCore.Take>
            {
                new(MusicTags.Exploration | MusicTags.Menu, -2f, 120f, true),
                new(MusicTags.Exploration, -1f, 100f, true),
                new(MusicTags.Exploration | MusicTags.Dungeon, 0f, 90f, true),
                new(MusicTags.Boss, -3f, 130f, true),
                new(MusicTags.Boss | MusicTags.Throne, -3f, 130f, true),
                new(MusicTags.Cinematic, 0f, 60f, false),           // missing clip: never chosen
            };
            return new MusicDirectorCore(t, seed) { crossfadeSeconds = 3f, urgentCrossfadeSeconds = 1f };
        }

        [Test]
        public void ShuffleBagNeverRepeatsImmediatelyAndCoversEveryItem()
        {
            foreach (int n in new[] { 2, 3, 4, 7 })
            {
                var bag = new ShuffleBag(n, 42, n / 2);
                int last = -1;
                var firstCycle = new HashSet<int>();
                for (int i = 0; i < 2000; i++)
                {
                    int x = bag.Next();
                    Assert.AreNotEqual(last, x, $"n={n} repeat at {i}");
                    if (i < n) firstCycle.Add(x);
                    last = x;
                }
                Assert.AreEqual(n, firstCycle.Count, $"n={n} first cycle");
            }
        }

        [Test]
        public void ShuffleBagIsDeterministic()
        {
            var a = new ShuffleBag(5, 99, 2); var b = new ShuffleBag(5, 99, 2);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.Next(), b.Next());
        }

        [Test]
        public void HigherPriorityWinsAndReleaseReturns()
        {
            var c = Core();
            c.Request("world", MusicContext.Exploration);
            c.Tick(0.1f, 0f);
            Assert.AreEqual(MusicContext.Exploration, c.Active);
            Assert.IsTrue((c[c.Current].tags & MusicTags.Exploration) != 0);
            c.Request("boss", MusicContext.Boss);
            Assert.IsTrue(c.Tick(0.1f, 5f));
            Assert.AreEqual(MusicContext.Boss, c.Active);
            Assert.IsTrue((c[c.Current].tags & MusicTags.Boss) != 0);
            c.Request("dialogue", MusicContext.Dialogue);
            c.Tick(0.1f, 5f);
            Assert.AreEqual(MusicContext.Boss, c.Active, "dialogue must not interrupt boss music");
            c.Release("boss"); c.Release("dialogue");
            c.Tick(0.1f, 5f);
            Assert.AreEqual(MusicContext.Exploration, c.Active);
        }

        [Test]
        public void AdvancesBeforeTheEndWithoutRepeatingAndSkipsMissingClips()
        {
            var c = Core(3);
            c.Request("world", MusicContext.Exploration);
            c.Tick(0.1f, 0f);
            for (int i = 0; i < 40; i++)
            {
                for (int k = 0; k < 40; k++) c.Tick(0.1f, 0f);           // finish the crossfade
                Assert.IsTrue(c.Tick(0.1f, c[c.Current].duration - 2f), "near the end a new take starts");
            }
            for (int i = 1; i < c.History.Count; i++) Assert.AreNotEqual(c.History[i - 1], c.History[i]);
            Assert.IsFalse(c.History.Contains(5));
            Assert.AreEqual(3, c.History.Distinct().Count());
        }

        [Test]
        public void CrossfadeIsEqualPowerAndDuckingDipsUnderDialogue()
        {
            var levels = new AudioBusLevels { masterDb = 0, musicDb = 0, headroomDb = 0 };
            var c = Core();
            c.Request("world", MusicContext.Exploration); c.Tick(0.01f, 0f);
            for (int k = 0; k < 400; k++) c.Tick(0.01f, 0f);
            c.Request("boss", MusicContext.Boss); c.Tick(0.5f, 10f);   // half of the urgent 1 s crossfade
            float a = c.CurrentGain(levels) / AudioBusLevels.DbToLinear(c[c.Current].gainDb);
            float b = c.PreviousGain(levels) / AudioBusLevels.DbToLinear(c[c.Previous].gainDb);
            Assert.AreEqual(1f, a * a + b * b, 1e-3f);
            c.PushDuck();
            for (int k = 0; k < 30; k++) c.Tick(0.01f, 10f);
            Assert.AreEqual(c.duckDepthDb, c.DuckDb, 1e-3f);
            c.PopDuck();
            for (int k = 0; k < 100; k++) c.Tick(0.01f, 10f);
            Assert.AreEqual(0f, c.DuckDb, 1e-3f);
        }

        [Test]
        public void BusesKeepHeadroom()
        {
            var l = new AudioBusLevels();
            foreach (AudioBus bus in System.Enum.GetValues(typeof(AudioBus))) Assert.LessOrEqual(l.Linear(bus), 1f);
            Assert.AreEqual(0f, new AudioBusLevels { musicDb = -80 }.Linear(AudioBus.Music));
        }

        [Test]
        public void LibraryCoversEveryGameplayContextWithMeasuredGain()
        {
            var lib = AssetDatabase.LoadAssetAtPath<MusicLibrary>("Assets/DungeonSovereign/Data/Audio/MusicLibrary.asset");
            Assert.IsNotNull(lib);
            Assert.GreaterOrEqual(lib.tracks.Count, 8);
            foreach (var tag in new[] { MusicTags.Menu, MusicTags.Exploration, MusicTags.Dungeon, MusicTags.Dialogue, MusicTags.Throne, MusicTags.Boss, MusicTags.Cinematic })
                Assert.IsTrue(lib.tracks.Any(t => (t.tags & tag) != 0), tag.ToString());
            foreach (var t in lib.tracks)
            {
                Assert.AreEqual(lib.targetLufs, t.measuredLufs + t.gainDb, 0.05f, t.takeId);
                Assert.AreEqual("RIGHTS UNVERIFIED", t.rightsStatus);
            }
        }
    }
}
