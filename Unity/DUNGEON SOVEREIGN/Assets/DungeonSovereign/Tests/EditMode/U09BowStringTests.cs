using DungeonSovereign.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests
{
    /// <summary>U09-CP053: the live bow string follows the draw hand only (presentation; no combat timing is read):
    /// quiver reach takes an arrow, the hand on the string nocks it, the string follows to full draw, a hold followed
    /// by the recoil releases it, and a hand that never reaches the quiver leaves the bow at rest.</summary>
    public class U09BowStringTests
    {
        GameObject root, arrow;
        Transform hand;
        BowString bs;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("hero");
            var bow = new GameObject("bow").transform; bow.SetParent(root.transform, false); bow.localPosition = new Vector3(0, 1.4f, 0.7f);
            Transform Nock(string n, float y) { var t = new GameObject(n).transform; t.SetParent(bow, false); t.localPosition = new Vector3(0, y, -0.12f); return t; }
            var fore = new GameObject("fore").transform; fore.SetParent(root.transform, false);
            hand = new GameObject("hand").transform; hand.SetParent(fore, false);
            arrow = new GameObject("arrow");
            bs = bow.gameObject.AddComponent<BowString>();
            bs.nockTop = Nock("NOCK_TOP", 0.68f); bs.nockBottom = Nock("NOCK_BOTTOM", -0.68f);
            bs.drawHand = hand; bs.arrowPrefab = arrow; bs.pinch = 0.07f; bs.catchRadius = 0.32f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root); Object.DestroyImmediate(arrow);
            foreach (var g in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
                if (g && g.name.ToLowerInvariant().StartsWith("arrow")) Object.DestroyImmediate(g);
        }

        /// <summary>Place the pinch point (hand + 7 cm along forearm->hand, here straight up) at p.</summary>
        void Pinch(Vector3 p, float dt = 0.05f)
        {
            hand.parent.position = p - Vector3.up * 0.17f; hand.position = p - Vector3.up * 0.07f;
            bs.Step(dt);
        }

        [Test]
        public void FullShotGoesRestHoldingDrawnReleasedRest()
        {
            Pinch(new Vector3(0.15f, 1.07f, -0.49f));                         // archer idle hand: at rest
            Assert.AreEqual(BowString.Phase.Rest, bs.phase);
            Pinch(new Vector3(0.2f, 1.37f, -0.52f));                          // over the shoulder to the back quiver
            Assert.AreEqual(BowString.Phase.Holding, bs.phase);
            Pinch(new Vector3(0.0f, 1.42f, 0.62f));                           // onto the string: nocked
            Assert.AreEqual(BowString.Phase.Drawn, bs.phase);
            for (int i = 1; i <= 10; i++) Pinch(new Vector3(0, 1.45f, 0.58f - 0.058f * i));   // draw to the face
            for (int i = 0; i < 8; i++) Pinch(new Vector3(0, 1.45f, 0.0f));                     // hold at anchor
            Assert.AreEqual(BowString.Phase.Drawn, bs.phase);
            Assert.That(bs.drawMetres, Is.EqualTo(0.58f).Within(0.03f), "string pulled to the anchor");
            var line = bs.GetComponent<LineRenderer>();
            Assert.That((line.GetPosition(1) - new Vector3(0, 1.45f, 0)).magnitude, Is.LessThan(0.01f), "string bends at the fingers");
            Pinch(new Vector3(0.05f, 1.43f, -0.15f));                          // recoil after the loose
            Assert.AreEqual(BowString.Phase.Released, bs.phase);
            for (int i = 0; i < 11; i++) Pinch(new Vector3(0.1f, 1.1f, -0.4f));
            Assert.AreEqual(BowString.Phase.Rest, bs.phase);
            Assert.That((line.GetPosition(1) - (bs.nockTop.position + bs.nockBottom.position) * 0.5f).magnitude, Is.LessThan(1e-4f), "string straight again");
        }

        [Test]
        public void MeleeSwingNeverDrawsTheString()
        {
            // a sword-swing style path in front of the body and over the head front: never behind the back
            for (int i = 0; i < 40; i++)
            {
                float t = i / 39f;
                Pinch(new Vector3(Mathf.Lerp(0.4f, -0.3f, t), 1.0f + Mathf.Sin(t * Mathf.PI) * 0.8f, 0.35f + 0.2f * Mathf.Sin(t * 3f)));
                Assert.AreNotEqual(BowString.Phase.Drawn, bs.phase);
                Assert.AreNotEqual(BowString.Phase.Holding, bs.phase);
            }
            Assert.AreEqual(0f, bs.drawMetres);
        }
    }
}
