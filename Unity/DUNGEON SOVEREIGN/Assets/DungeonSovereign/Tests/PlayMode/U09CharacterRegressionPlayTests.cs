using System.Collections;
using System.Collections.Generic;
using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DungeonSovereign.Tests.PlayMode
{
    /// <summary>
    /// U09 regression on the real game path (Animator + controller in Play Mode, no editor sampling):
    /// HumanMale idle / walk / run keep the knees bending forward, sane knee angles, feet above the floor and
    /// alternating steps (the U08 "bent right leg" was an editor-sampling artefact; this guards the good rig).
    /// Death Sovereign v2: the boss march passes the same leg checks, the royal guard keeps both fists on the hilt and
    /// the planted sword rests its tip on the floor without going through it.
    /// </summary>
    public class U09CharacterRegressionPlayTests
    {
        const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/";
        readonly List<GameObject> spawned = new();

        [TearDown]
        public void Clean()
        {
            foreach (var g in spawned) if (g) Object.Destroy(g);
            spawned.Clear();
        }

        GameObject Spawn(string path)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, "missing prefab " + path);
            var go = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            spawned.Add(go);
            var an = go.GetComponentInChildren<Animator>();
            Assert.IsNotNull(an, "no Animator on " + path);
            Assert.IsTrue(an.isHuman, "avatar is not Humanoid on " + path);
            Assert.IsNotNull(an.runtimeAnimatorController, "no controller on " + path);
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;           // tests have no camera
            return go;
#else
            Assert.Ignore("prefab loading needs the editor");
            return null;
#endif
        }

        sealed class LegStats
        {
            public int frames, backwardKnee, sharpKnee, belowFloor, alternations;
            public float minKneeAngle = 180f, worstBackward;
            float lastSign;

            public void Sample(Animator an)
            {
                var root = an.transform;
                frames++;
                foreach (var side in new[] { 0, 1 })
                {
                    var hip = an.GetBoneTransform(side == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg).position;
                    var knee = an.GetBoneTransform(side == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg).position;
                    var ankle = an.GetBoneTransform(side == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
                    float ang = Vector3.Angle(hip - knee, ankle - knee);
                    minKneeAngle = Mathf.Min(minKneeAngle, ang);
                    if (ang < 55f) sharpKnee++;
                    // knee offset from the hip-ankle line, measured along the character's forward axis
                    Vector3 ha = ankle - hip; float t = Mathf.Clamp01(Vector3.Dot(knee - hip, ha) / Mathf.Max(ha.sqrMagnitude, 1e-6f));
                    Vector3 off = knee - (hip + ha * t);
                    float fwd = Vector3.Dot(off, root.forward), lat = Mathf.Abs(Vector3.Dot(off, root.right));
                    // only judge a visibly bent knee (straight legs have no meaningful bend direction)
                    if (ang < 165f && off.magnitude > 0.02f && (fwd < -0.02f || lat > Mathf.Max(0.05f, 1.5f * Mathf.Abs(fwd))))
                    {
                        backwardKnee++;
                        worstBackward = Mathf.Max(worstBackward, off.magnitude);
                    }
                    var toe = an.GetBoneTransform(side == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                    float y = Mathf.Min(ankle.y, toe ? toe.position.y : ankle.y) - root.position.y;
                    if (y < -0.06f) belowFloor++;
                }
                var l = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var r = an.GetBoneTransform(HumanBodyBones.RightFoot).position;
                float d = Vector3.Dot(l - r, root.forward);
                if (Mathf.Abs(d) > 0.08f)
                {
                    float s = Mathf.Sign(d);
                    if (lastSign != 0 && s != lastSign) alternations++;
                    lastSign = s;
                }
            }

            public override string ToString() =>
                $"frames {frames}, backward/sideways knee {backwardKnee} (worst {worstBackward:0.000} m), knee<55deg {sharpKnee} (min {minKneeAngle:0}), below floor {belowFloor}, step alternations {alternations}";
        }

        IEnumerator Run(Animator an, string state, float speed, float seconds, LegStats st)
        {
            an.SetFloat("Speed", speed);
            if (state != null) an.Play(state, 0, 0f);
            yield return null;
            float t = 0;
            while (t < seconds)
            {
                yield return new WaitForEndOfFrame();     // after Animator and LateUpdate (IK, cloth)
                st.Sample(an);
                t += Time.deltaTime;
            }
        }

        static void AssertLegs(string what, LegStats st, bool moving)
        {
            TestContext.WriteLine($"{what}: {st}");
            Assert.Greater(st.frames, 10, what + ": too few frames");
            Assert.LessOrEqual(st.backwardKnee, st.frames / 20, what + ": knee bends backward/sideways — " + st);
            Assert.AreEqual(0, st.sharpKnee, what + ": knee collapses — " + st);
            Assert.LessOrEqual(st.belowFloor, st.frames / 20, what + ": foot under the floor — " + st);
            if (moving) Assert.GreaterOrEqual(st.alternations, 2, what + ": feet do not alternate — " + st);
        }

        [UnityTest]
        public IEnumerator HumanMale_IdleWalkRun_LegsStayCorrect()
        {
            foreach (var path in new[] { Pf + "U03F/PF_U03F_HumanMale.prefab", Pf + "Unique/PF_U08_HeroTank_v1_Rig.prefab" })
            {
                var go = Spawn(path); var an = go.GetComponentInChildren<Animator>();
                foreach (var (name, speed) in new[] { ("idle", 0f), ("walk", 1.5f), ("run", 4.5f) })
                {
                    var st = new LegStats();
                    yield return Run(an, null, speed, 2.2f, st);
                    AssertLegs($"{System.IO.Path.GetFileNameWithoutExtension(path)} {name}", st, speed > 0);
                }
                Object.Destroy(go);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator DeathSovereign_BossMarchGuardAndPlantedSword()
        {
            var go = Spawn(Pf + "Unique/PF_U09_DeathSovereign_v2.prefab");
            var an = go.GetComponent<Animator>(); var grip = go.GetComponent<WeaponGrip>();
            Assert.IsNotNull(grip, "WeaponGrip missing");
            Assert.IsNotNull(go.GetComponent<CapeSpring>(), "CapeSpring missing");

            var march = new LegStats();
            yield return Run(an, "Boss_Locomotion", 1.1f, 2.4f, march);
            AssertLegs("DS Boss_March", march, true);

            // royal guard: both fists on the hilt (palm centre within a fist's reach of each grip)
            an.SetFloat("Speed", 0f); an.Play("Boss_CombatStance", 0, 0f);
            for (int i = 0; i < 20; i++) yield return new WaitForEndOfFrame();
            Assert.AreEqual(WeaponGripMode.Curve, grip.Mode);
            Assert.Greater(grip.OffWeight, 0.95f, "off hand not on the second grip");
            float offD = Vector3.Distance(an.GetBoneTransform(HumanBodyBones.RightHand).position, grip.offGrip.position);
            float mainD = Vector3.Distance(an.GetBoneTransform(HumanBodyBones.LeftHand).position, grip.mainGrip.position);
            TestContext.WriteLine($"guard: off-hand wrist to grip {offD:0.000} m, main wrist to grip {mainD:0.000} m");
            Assert.Less(offD, grip.palmOffset + 0.12f, "off hand far from the grip");
            Assert.Less(mainD, grip.palmOffset + 0.20f, "main hand far from the grip");

            // planted: tip on the floor, never through it; blade rigid (grip-tip length unchanged)
            float len0 = Vector3.Distance(grip.mainGrip.position, grip.tip.position);
            an.Play("Boss_RestSword", 0, 0f);
            float minTip = 9f, maxTip = -9f;
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForEndOfFrame();
                if (i < 10) continue;
                float y = grip.tip.position.y - go.transform.position.y;
                minTip = Mathf.Min(minTip, y); maxTip = Mathf.Max(maxTip, y);
            }
            float len1 = Vector3.Distance(grip.mainGrip.position, grip.tip.position);
            var anc = grip.plantedAnchor;
            TestContext.WriteLine($"anchor {anc.localPosition} {anc.eulerAngles} weapon {grip.weapon.position} grip {grip.mainGrip.position} tip {grip.tip.position} plant={an.GetFloat("WeaponPlant"):0.00} mode={grip.Mode}");
            TestContext.WriteLine($"planted tip height {minTip:0.000}..{maxTip:0.000} m, blade {len0:0.000} -> {len1:0.000} m");
            Assert.Greater(minTip, -0.03f, "sword tip goes through the floor");
            Assert.Less(maxTip, 0.15f, "planted sword does not reach the floor");
            Assert.AreEqual(len0, len1, 0.002f, "blade length changed: weapon is deforming");
        }
    }
}
