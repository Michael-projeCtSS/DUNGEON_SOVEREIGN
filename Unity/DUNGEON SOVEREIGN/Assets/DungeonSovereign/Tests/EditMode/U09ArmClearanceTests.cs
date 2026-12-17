using DungeonSovereign.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U09-CP056: ArmClearance moves a low hand away from the hip, leaves a raised hand alone.</summary>
    public sealed class U09ArmClearanceTests
    {
        GameObject root;
        ArmClearance ac;
        Transform hips, upper, hand;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("hero");
            hips = new GameObject("hips").transform; hips.SetParent(root.transform, false); hips.localPosition = new Vector3(0, 1.0f, 0);
            upper = new GameObject("upperArmR").transform; upper.SetParent(root.transform, false); upper.localPosition = new Vector3(0.18f, 1.45f, 0);
            hand = new GameObject("handR").transform; hand.SetParent(upper, false); hand.localPosition = new Vector3(0, -0.5f, 0);   // hanging: 0.05 below hips
            ac = root.AddComponent<ArmClearance>();
            ac.root = root.transform; ac.hips = hips; ac.upperArm = upper; ac.hand = hand; ac.side = ArmClearance.Side.Right; ac.angle = 9f;
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void LowHand_MovesOutward_AwayFromBody()
        {
            float x0 = hand.position.x;               // root faces +Z, so the hero's right is +X
            ac.Step();
            Assert.That(Mathf.Abs(ac.LastAngle), Is.EqualTo(9f).Within(1e-3f));
            // the right arm hangs at x = +0.18: away from the body = larger x (0.5 m * sin 9 deg = 7.8 cm)
            Assert.That(hand.position.x, Is.GreaterThan(x0 + 0.06f), "hand must move ~8 cm away from the hip");
        }

        [Test]
        public void RaisedHand_IsUnchanged()
        {
            upper.localRotation = Quaternion.Euler(0, 0, 150f);                    // arm up (cast / attack)
            var before = upper.rotation;
            ac.Step();
            Assert.That(ac.LastAngle, Is.EqualTo(0f));
            Assert.That(Quaternion.Angle(before, upper.rotation), Is.LessThan(1e-3f));
        }

        [Test]
        public void Factor_IsSmooth_BetweenThresholds()
        {
            Assert.That(ac.Factor(-0.2f), Is.EqualTo(1f));
            Assert.That(ac.Factor(0.5f), Is.EqualTo(0f));
            float mid = ac.Factor((ac.fullBelow + ac.noneAbove) * 0.5f);
            Assert.That(mid, Is.EqualTo(0.5f).Within(1e-4f));
        }
    }
}
