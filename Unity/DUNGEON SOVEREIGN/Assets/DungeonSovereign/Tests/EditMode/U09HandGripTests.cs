using DungeonSovereign.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests
{
    /// <summary>U09-CP054: the staff-hand grip touches only that hand's finger muscles and closes them.</summary>
    public class U09HandGripTests
    {
        [Test]
        public void RightGripSelectsOnlyRightFingerMuscles()
        {
            var right = HandGrip.HandMuscles(HandGrip.Side.Right);
            Assert.AreEqual(20, right.Count, "5 fingers x (3 Stretched + 1 Spread)");
            foreach (var (i, _, _) in right) StringAssert.StartsWith("Right ", HumanTrait.MuscleName[i]);
            var left = HandGrip.HandMuscles(HandGrip.Side.Left);
            Assert.AreEqual(20, left.Count);
            foreach (var (i, _, _) in left) StringAssert.StartsWith("Left ", HumanTrait.MuscleName[i]);
        }

        [Test]
        public void ApplyClosesFingersAndLeavesTheBodyAlone()
        {
            var go = new GameObject("grip");
            var g = go.AddComponent<HandGrip>(); g.curl = -0.6f; g.thumbCurl = -0.2f; g.weight = 1f;
            var m = new float[HumanTrait.MuscleCount];
            for (int i = 0; i < m.Length; i++) m[i] = 0.8f;                       // wide-open casting hand
            g.Apply(m);
            int touched = 0;
            for (int i = 0; i < m.Length; i++)
            {
                var n = HumanTrait.MuscleName[i];
                bool rightFinger = n.StartsWith("Right ") && (n.EndsWith("Stretched") || n.EndsWith("Spread")) &&
                                   (n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little"));
                if (!rightFinger) { Assert.AreEqual(0.8f, m[i], 1e-5f, n + " must stay"); continue; }
                touched++;
                if (n.EndsWith("Stretched")) Assert.AreEqual(n.Contains("Thumb") ? -0.2f : -0.6f, m[i], 1e-5f, n);
            }
            Assert.AreEqual(20, touched);
            Object.DestroyImmediate(go);
        }
    }
}
