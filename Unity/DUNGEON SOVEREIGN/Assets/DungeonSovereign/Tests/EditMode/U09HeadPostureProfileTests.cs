using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// <summary>U09 CP023 · HeadPosture must not block legitimate head motion (GD review CP022, P0-5).</summary>
    public class U09HeadPostureProfileTests
    {
        GameObject root; Transform neck, head; HeadPosture posture; HeadPostureProfile profile;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Root");
            neck = new GameObject("Neck").transform; neck.SetParent(root.transform, false); neck.localPosition = new Vector3(0, 1.5f, 0);
            head = new GameObject("Head").transform; head.SetParent(neck, false); head.localPosition = new Vector3(0, 0.1f, 0);
            profile = ScriptableObject.CreateInstance<HeadPostureProfile>(); profile.maxDown = 15f; profile.maxUp = 25f; profile.fadeTime = 0.2f;
            posture = root.AddComponent<HeadPosture>(); posture.head = head; posture.neck = neck; posture.profile = profile;
            posture.Bind();
        }

        [TearDown] public void TearDown() { Object.DestroyImmediate(root); Object.DestroyImmediate(profile); }

        void LookDown(float deg) => head.rotation = Quaternion.AngleAxis(deg, root.transform.right) * head.rotation;

        [Test]
        public void ProfileLimitsReplaceTheComponentDefaults()
        {
            Assert.AreEqual(15f, posture.maxDown); Assert.AreEqual(25f, posture.maxUp);
            LookDown(40f); posture.Tick(0.016f);
            Assert.AreEqual(15f, posture.Pitch(), 0.1f);
        }

        [Test]
        public void HeldHeadKeepsTheFullAnimatedPitchAndFadesBackAfterwards()
        {
            posture.Hold(true);
            LookDown(40f); posture.Tick(1f);                      // dialogue / interaction: the animation owns the head
            Assert.AreEqual(0f, posture.EffectiveWeight, 1e-4f);
            Assert.AreEqual(40f, posture.Pitch(), 0.1f);
            posture.Hold(false);
            posture.Tick(0.1f);                                   // half of the fade: partial correction, no pop
            Assert.AreEqual(0.5f, posture.EffectiveWeight, 1e-3f);
            Assert.Less(posture.Pitch(), 40f - 0.1f); Assert.Greater(posture.Pitch(), 15f + 0.1f);
        }

        [Test]
        public void ArchetypeWithWeightZeroIsNeverCorrected()
        {
            profile.weight = 0f;
            LookDown(40f); posture.Tick(0.016f);
            Assert.AreEqual(40f, posture.Pitch(), 0.1f);
        }
    }
}
