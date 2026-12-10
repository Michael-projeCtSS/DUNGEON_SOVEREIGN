using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U09 CP022 · HeadPosture keeps a retargeted head within the natural pitch range.</summary>
    public class U09HeadPostureTests
    {
        GameObject root; Transform neck, head; HeadPosture posture;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Root");
            neck = new GameObject("Neck").transform; neck.SetParent(root.transform, false); neck.localPosition = new Vector3(0, 1.5f, 0);
            head = new GameObject("Head").transform; head.SetParent(neck, false); head.localPosition = new Vector3(0, 0.1f, 0);
            posture = root.AddComponent<HeadPosture>();
            posture.head = head; posture.neck = neck; posture.maxDown = 12f; posture.maxUp = 20f;
            posture.Bind();
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void ExcessDownwardPitchIsClampedToTheLimit()
        {
            head.rotation = Quaternion.AngleAxis(40f, root.transform.right) * head.rotation; // looking 40 deg down
            Assert.AreEqual(40f, posture.Pitch(), 0.1f);
            posture.Apply();
            Assert.AreEqual(12f, posture.Pitch(), 0.1f);
            Assert.AreEqual(40f, posture.LastPitchIn, 0.1f);
        }

        [Test]
        public void PitchInsideTheRangeIsLeftUntouched()
        {
            head.rotation = Quaternion.AngleAxis(8f, root.transform.right) * head.rotation;
            var before = head.rotation; var neckBefore = neck.rotation;
            posture.Apply();
            Assert.AreEqual(0f, Quaternion.Angle(before, head.rotation), 1e-3f);
            Assert.AreEqual(0f, Quaternion.Angle(neckBefore, neck.rotation), 1e-3f);
        }

        [Test]
        public void ExcessUpwardPitchIsClampedAndTheCorrectionIsSplitWithTheNeck()
        {
            head.rotation = Quaternion.AngleAxis(-35f, root.transform.right) * head.rotation; // looking 35 deg up
            var neckBefore = neck.rotation;
            posture.Apply();
            Assert.AreEqual(-20f, posture.Pitch(), 0.1f);
            Assert.AreEqual(15f * posture.neckShare, Quaternion.Angle(neckBefore, neck.rotation), 0.2f);
        }

        [Test]
        public void YawIsKeptWhileThePitchIsCorrected()
        {
            head.rotation = Quaternion.AngleAxis(50f, Vector3.up) * head.rotation;
            var f0 = head.rotation * Vector3.forward;
            var right = Vector3.Cross(Vector3.up, f0).normalized;
            head.rotation = Quaternion.AngleAxis(45f, right) * head.rotation; // turned 50 deg and looking 45 deg down
            posture.Apply();
            var f = head.rotation * Vector3.forward; f.y = 0;
            Assert.AreEqual(50f, Vector3.SignedAngle(Vector3.forward, f, Vector3.up), 0.5f);
            Assert.AreEqual(12f, posture.Pitch(), 0.2f);
        }
    }
}
