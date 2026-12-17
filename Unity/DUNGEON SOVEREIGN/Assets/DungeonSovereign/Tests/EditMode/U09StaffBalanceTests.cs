using DungeonSovereign.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests
{
    /// <summary>U09-CP054: a staff in a hanging hand settles near the vertical about the fist; a raised hand keeps the wrist pose.</summary>
    public class U09StaffBalanceTests
    {
        GameObject hero;
        Transform hand, staff;
        StaffBalance sb;

        [SetUp]
        public void Make()
        {
            hero = new GameObject("hero");
            hand = new GameObject("hand").transform; hand.SetParent(hero.transform, false);
            staff = new GameObject("staff").transform; staff.SetParent(hand, false);
            sb = staff.gameObject.AddComponent<StaffBalance>();
            sb.shaftLocal = Vector3.forward; sb.gripLocal = Vector3.zero; sb.freeTilt = 12f; sb.balancedBelow = 1.15f; sb.followAbove = 1.45f;
        }

        [TearDown]
        public void Clean() => Object.DestroyImmediate(hero);

        void Pose(float handHeight, float tiltDeg)
        {
            hand.localPosition = new Vector3(0.3f, handHeight, 0f);
            // shaft (staff local +Z) tilted from the vertical by tiltDeg about the hero X axis
            hand.localRotation = Quaternion.AngleAxis(-90f + tiltDeg, Vector3.right);
            staff.localPosition = Vector3.zero; staff.localRotation = Quaternion.identity;
            sb.Rebase();
        }

        [Test]
        public void HangingHandBringsTheShaftToTheFreeTilt()
        {
            Pose(0.95f, 44f);
            var grip0 = staff.position;
            sb.Step();
            Assert.AreEqual(1f, sb.LastWeight, 1e-4f);
            Assert.AreEqual(12f, sb.LastTilt, 0.5f, "shaft settles at the free tilt");
            Assert.Less((staff.position - grip0).magnitude, 1e-4f, "rotation is about the fist");
            sb.Step();                                    // idempotent: restored from the socket pose every frame
            Assert.AreEqual(12f, sb.LastTilt, 0.5f);
        }

        [Test]
        public void RaisedCastHandFollowsTheWrist()
        {
            Pose(1.6f, 60f);
            sb.Step();
            Assert.AreEqual(0f, sb.LastWeight, 1e-4f);
            Assert.AreEqual(60f, sb.LastTilt, 0.5f, "cast pose is untouched");
        }

        [Test]
        public void SmallTiltIsLeftAlone()
        {
            Pose(0.95f, 8f);
            var r0 = staff.rotation;
            sb.Step();
            Assert.Less(Quaternion.Angle(r0, staff.rotation), 0.01f);
        }
    }
}
