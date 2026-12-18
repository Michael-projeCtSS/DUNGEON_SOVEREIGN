using System.Linq;
using DungeonSovereign.Audio.Ambience;
using NUnit.Framework;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>AUD-07 ambience (U09 CP037): room ambience profiles, the glide between rooms, the combat duck and the loop overlap.</summary>
    public class U09AmbienceTests
    {
        static readonly string[] Rooms = { "Plac nekropolii", "Brama nekropolii", "Wielka Hala", "Schody w głąb", "Most nad otchłanią",
            "Ossuarium", "Przedsionek krypty", "Sanktuarium pieczęci", "Krypta Pana Kości", "Sala Tronowa" };

        [Test]
        public void EveryNecropolisRoomHasItsOwnKnownLayers()
        {
            foreach (var r in Rooms)
            {
                var l = AmbienceProfiles.For(r);
                Assert.IsNotEmpty(l, r);
                Assert.IsTrue(l.All(x => AmbienceProfiles.Keys.Contains(x.key) && x.gain > 0f && x.gain <= 1f), r);
            }
            Assert.AreEqual(AmbienceProfiles.Throne, AmbienceProfiles.For("Sala Tronowa")[0].key);
            Assert.IsTrue(AmbienceProfiles.For("Most nad otchłanią").Any(x => x.key == AmbienceProfiles.BridgeWater));
            Assert.IsNotEmpty(AmbienceProfiles.For(null));
        }

        [Test]
        public void RitualOnlyInSanctuaryAndDucksDuringCombat()
        {
            var c = new AmbienceCore { fadeSeconds = 0 };
            c.Step(null, false, 1);
            Assert.AreEqual(0, c.Gain(AmbienceProfiles.Ritual));
            c.Step("Sanktuarium pieczęci", false, 1);
            float gain = c.Gain(AmbienceProfiles.Ritual);
            Assert.Greater(gain, 0);
            c.Step("Sanktuarium pieczęci", true, 1);
            Assert.AreEqual(gain * UnityEngine.Mathf.Pow(10f, -5f / 20f), c.Gain(AmbienceProfiles.Ritual), 1e-5f);
            c.Step("Sala Tronowa", false, 1);
            Assert.AreEqual(0, c.Gain(AmbienceProfiles.Ritual));
        }

        [Test]
        public void LayersGlideBetweenRoomsAndDuckUnderAFight()
        {
            var c = new AmbienceCore { fadeSeconds = 2f };
            for (int i = 0; i < 300; i++) c.Step("Most nad otchłanią", false, 1f / 60f);
            Assert.AreEqual(0.9f, c.Gain(AmbienceProfiles.BridgeWind), 1e-3f);
            Assert.AreEqual(0f, c.Gain(AmbienceProfiles.Throne), 1e-6f);
            c.Step("Sala Tronowa", false, 0.5f);                  // a quarter of the fade: no jump
            Assert.AreEqual(0.25f, c.Gain(AmbienceProfiles.Throne), 1e-3f);
            Assert.AreEqual(0.65f, c.Gain(AmbienceProfiles.BridgeWind), 1e-3f);
            for (int i = 0; i < 300; i++) c.Step("Sala Tronowa", true, 1f / 60f);
            Assert.AreEqual(UnityEngine.Mathf.Pow(10f, -5f / 20f), c.Gain(AmbienceProfiles.Throne), 1e-3f);
            Assert.AreEqual(0f, c.Gain(AmbienceProfiles.BridgeWind), 1e-6f);
        }

        [Test]
        public void TheLoopOverlapKeepsConstantPower()
        {
            Assert.AreEqual((1f, 0f), AmbienceCore.LoopCrossfade(5f, 18.2f, 1.5f));
            for (float t = 16.7f; t <= 18.2f; t += 0.05f)
            {
                var (o, i) = AmbienceCore.LoopCrossfade(t, 18.2f, 1.5f);
                Assert.AreEqual(1f, o * o + i * i, 1e-4f, $"t {t}");
            }
            var end = AmbienceCore.LoopCrossfade(18.2f, 18.2f, 1.5f);
            Assert.AreEqual(0f, end.outgoing, 1e-4f); Assert.AreEqual(1f, end.incoming, 1e-4f);
        }
    }
}
