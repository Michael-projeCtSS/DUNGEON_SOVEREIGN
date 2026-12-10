using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    public enum WeaponGripMode { OneHand, TwoHand, Planted, Free, Curve, Rest, PlantedOneHand }

    /// <summary>
    /// Holds a rigid weapon in a humanoid's hands (U09): the weapon hangs on a socket under the main hand bone and the
    /// other hand reaches the weapon's second grip with an analytic two-bone IK solved in LateUpdate, after the
    /// Animator wrote this frame's pose (no one-frame lag, no extra package). The grip changes with the animation:
    /// a per-state table picks OneHand / TwoHand / Planted / Free, or Curve: the clip itself drives the grip through
    /// the Animator floats "OffHandIK" (off hand on the second grip) and "WeaponPlant" (weapon on the planted anchor,
    /// main hand on the main grip), so one clip can lift a planted sword into a two-handed guard. Planted moves the weapon to an anchor under the character root
    /// (sword resting on the floor) and puts both hands on the grips. The weapon root is never skinned, so the blade
    /// cannot deform; it can be animated independently through its own local transform under the socket.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class WeaponGrip : MonoBehaviour
    {
        [Serializable]
        public struct StateGrip
        {
            public string state;
            public WeaponGripMode mode;
            [Tooltip("Curve mode: off-hand weight by normalized state time (0..1). Empty: the Animator float OffHandIK drives it.")]
            public AnimationCurve offHand;
        }

        [Header("Weapon")]
        public Transform weapon;
        public Transform mainSocket;
        public Transform mainGrip;
        public Transform offGrip;
        [Tooltip("Weapon pose while planted (under the character root).")]
        public Transform plantedAnchor;
        [Tooltip("Rest: weapon left standing in the floor beside the character, both hands free (speech, commands, summons).")]
        public Transform restAnchor;
        [Tooltip("Weapon tip and pommel, for the floor guard.")]
        public Transform tip;
        public Transform pommel;

        [Header("Hands")]
        public HumanBodyBones mainHand = HumanBodyBones.LeftHand;
        public HumanBodyBones offHand = HumanBodyBones.RightHand;
        [Tooltip("Distance from the wrist joint to the centre of the closed hand, metres.")]
        public float palmOffset = 0.10f;

        [Header("Grip by animation state (layer 0)")]
        public WeaponGripMode defaultMode = WeaponGripMode.OneHand;
        public List<StateGrip> states = new();
        public float blendSpeed = 8f;
        [Tooltip("Planting / lifting speed (1/s). Lower than blendSpeed: the main hand carries the weapon to the anchor and back, " +
                 "so a plant reads as a motion instead of a jump. 0 = blendSpeed.")]
        public float plantBlendSpeed = 0f;
        [Tooltip("While the weapon travels between the hand socket and the planted anchor the main hand stays on the grip " +
                 "(the hand carries the weapon). Off: the hand IK weight follows the plant weight, the weapon slides out of the hand.")]
        public bool plantHandLock = true;
        public bool floorGuard = true;
        [Tooltip("A planted weapon keeps its world pose while the character root moves (stepping off a throne).")]
        public bool plantWorldLock;
        [Tooltip("The planted anchor follows the knees horizontally: it keeps its offset from the knees midpoint instead of the root " +
                 "(seated on a throne the legs reach far in front of the root, the sword stands between the knees within reach).")]
        public bool plantFollowKnees;
        [Tooltip("Knees midpoint in the root's local space for the pose the anchor was placed in (standing).")]
        public Vector3 plantKneeRef;
        [Tooltip("Planted (both hands on the pommel): offset of the weapon in the root's local space.")]
        public Vector3 plantOffset;
        [Tooltip("PlantedOneHand: offset in the root's local space (beside the main hand, so the blade does not cover the face).")]
        public Vector3 plantOneHandOffset;

        public WeaponGripMode Mode { get; private set; }
        public float OffWeight => wOff;
        public float RestWeight => wRest;

        Animator an;
        Transform mU, mL, mH, oU, oL, oH, kL, kR;
        Vector3 offNow; bool offInit;
        readonly Dictionary<int, WeaponGripMode> byHash = new();
        readonly Dictionary<int, AnimationCurve> curveByHash = new();
        float wOff, wPlant, wRest;
        bool plantLocked; Vector3 plantPos; Quaternion plantRot;
        bool hasOff, hasPlant;
        static readonly int OffHandIK = Animator.StringToHash("OffHandIK");
        static readonly int WeaponPlant = Animator.StringToHash("WeaponPlant");

        void Awake()
        {
            an = GetComponent<Animator>();
            mH = an.GetBoneTransform(mainHand);
            oH = an.GetBoneTransform(offHand);
            mL = mH ? mH.parent : null; mU = mL ? mL.parent : null;
            oL = oH ? oH.parent : null; oU = oL ? oL.parent : null;
            kL = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg); kR = an.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            foreach (var s in states)
            {
                int h = Animator.StringToHash(s.state);
                byHash[h] = s.mode;
                if (s.offHand != null && s.offHand.length > 0) curveByHash[h] = s.offHand;
            }
            foreach (var p in an.parameters)
            {
                if (p.type != AnimatorControllerParameterType.Float) continue;
                if (p.nameHash == OffHandIK) hasOff = true;
                if (p.nameHash == WeaponPlant) hasPlant = true;
            }
        }

        AnimatorStateInfo GripState() => an.IsInTransition(0) ? an.GetNextAnimatorStateInfo(0) : an.GetCurrentAnimatorStateInfo(0);

        WeaponGripMode StateMode()
        {
            var st = GripState();
            return byHash.TryGetValue(st.shortNameHash, out var m) ? m : defaultMode;
        }

        bool started;
        // the first frame starts in the grip of the current state (a boss placed seated with a planted sword does not plant it on camera)
        void LateUpdate() { Step(started ? Time.deltaTime : 10f); started = true; }
        /// <summary>The next update snaps the grip to the current state (cuts, staged starts).</summary>
        public void Snap() => started = false;

        /// <summary>One grip update after the Animator pose of this frame (editor tools call it after Animator.Update).
        /// A large <paramref name="dt"/> snaps the weights to the current state.</summary>
        public void Step(float dt)
        {
            if (an == null) Awake();
            if (weapon == null || mainSocket == null || an == null || oH == null) return;
            Mode = StateMode();
            float k = 1f - Mathf.Exp(-blendSpeed * dt);
            float offT = Mode == WeaponGripMode.TwoHand || Mode == WeaponGripMode.Planted ? 1f : 0f;
            // PlantedOneHand: weapon standing on the planted anchor, main hand resting on the grip, off hand free (speech, command)
            float plantT = Mode == WeaponGripMode.Planted || Mode == WeaponGripMode.PlantedOneHand ? 1f : 0f;
            float kPlant = plantBlendSpeed > 0f ? 1f - Mathf.Exp(-plantBlendSpeed * dt) : k;
            if (Mode == WeaponGripMode.Curve)
            {
                // the clip curve is already blended by the Animator: follow it directly (no extra lag)
                var st = GripState();
                if (curveByHash.TryGetValue(st.shortNameHash, out var cv))
                    offT = Mathf.Clamp01(cv.Evaluate(st.loop ? Mathf.Repeat(st.normalizedTime, 1f) : Mathf.Clamp01(st.normalizedTime)));
                else offT = hasOff ? Mathf.Clamp01(an.GetFloat(OffHandIK)) : 0f;
                plantT = hasPlant ? Mathf.Clamp01(an.GetFloat(WeaponPlant)) : 0f;
                k = Mathf.Max(k, 0.5f);
            }
            wOff = Mathf.Lerp(wOff, offT, k);
            wPlant = Mathf.Lerp(wPlant, plantedAnchor ? plantT : 0f, Mode == WeaponGripMode.Curve ? k : kPlant);
            if (Mode == WeaponGripMode.Planted || Mode == WeaponGripMode.PlantedOneHand)
            {
                var want = Mode == WeaponGripMode.Planted ? plantOffset : plantOneHandOffset;
                offNow = offInit && dt < 1f ? Vector3.Lerp(offNow, want, kPlant) : want; offInit = true;
            }
            if (plantWorldLock && plantedAnchor)
            {
                if (plantT < 0.5f) plantLocked = false;
                else if (!plantLocked && wPlant > 0.95f) { plantLocked = true; plantPos = AnchorPos(); plantRot = plantedAnchor.rotation; }
            }
            wRest = Mathf.Lerp(wRest, restAnchor && Mode == WeaponGripMode.Rest ? 1f : 0f, k);
            Apply();
        }

        /// <summary>Places the weapon and solves the hands for the current weights (also callable from editor tools).</summary>
        public void Apply()
        {
            // weapon pose: main-hand socket, blended toward the planted anchor
            Vector3 p = mainSocket.position; Quaternion r = mainSocket.rotation;
            if (wPlant > 0.001f)
            {
                Vector3 ap = plantLocked ? plantPos : AnchorPos(); Quaternion ar = plantLocked ? plantRot : plantedAnchor.rotation;
                p = Vector3.Lerp(p, ap, wPlant); r = Quaternion.Slerp(r, ar, wPlant);
            }
            if (wRest > 0.001f) { p = Vector3.Lerp(p, restAnchor.position, wRest); r = Quaternion.Slerp(r, restAnchor.rotation, wRest); }
            weapon.SetPositionAndRotation(p, r);
            if (floorGuard && wPlant < 0.5f && wRest < 0.5f) GuardFloor();

            if (wPlant > 0.001f && mainGrip != null)
            {
                // the weapon hangs under the main hand: the hand IK would drag it off the anchor, so restore its pose
                Vector3 wp = weapon.position; Quaternion wr = weapon.rotation;
                // near the socket the grip is where the hand already is, so a full weight there is continuous
                Reach(mU, mL, mH, mainGrip.position, plantHandLock ? Mathf.Clamp01(wPlant * 8f) : wPlant);
                weapon.SetPositionAndRotation(wp, wr);
            }
            if (wOff > 0.001f && offGrip != null) Reach(oU, oL, oH, offGrip.position, wOff);
        }

        /// <summary>Planted anchor position: anchor + mode offset; with <see cref="plantFollowKnees"/> shifted horizontally with the knees.</summary>
        public Vector3 AnchorPos()
        {
            var p = plantedAnchor.position + transform.TransformVector(offNow);
            if (!plantFollowKnees || kL == null || kR == null) return p;
            Vector3 d = (kL.position + kR.position) * 0.5f - transform.TransformPoint(plantKneeRef); d.y = 0f;
            return p + d;
        }

        void GuardFloor()
        {
            float floor = transform.position.y + 0.02f;
            foreach (var e in new[] { tip, pommel })
            {
                if (e == null || e.position.y >= floor) continue;
                // swing the weapon about the main grip just enough to lift this end above the floor
                Vector3 g = weapon.position, d = e.position - g;
                Vector3 want = new Vector3(d.x, floor - g.y, d.z);
                if (floor - g.y < -d.magnitude) continue;
                float horiz = Mathf.Sqrt(Mathf.Max(d.sqrMagnitude - want.y * want.y, 1e-6f));
                Vector3 h = new Vector3(d.x, 0, d.z); h = h.sqrMagnitude > 1e-6f ? h.normalized : transform.forward;
                want = h * horiz + Vector3.up * want.y;
                weapon.rotation = Quaternion.FromToRotation(d, want) * weapon.rotation;
            }
        }

        /// <summary>Analytic two-bone IK: the hand's palm centre (wrist + palmOffset along the forearm) reaches the target.</summary>
        void Reach(Transform u, Transform l, Transform h, Vector3 grip, float w)
        {
            if (u == null || l == null || h == null) return;
            Vector3 a = u.position;
            Vector3 dir = (grip - a); float dl = dir.magnitude; if (dl < 1e-4f) return;
            Vector3 target = grip - dir / dl * palmOffset;               // wrist goal
            target = Vector3.Lerp(h.position, target, w);
            Vector3 b = l.position, c = h.position;
            float lab = (b - a).magnitude, lcb = (c - b).magnitude;
            float lat = Mathf.Clamp((target - a).magnitude, 1e-4f, lab + lcb - 1e-4f);
            float ac_ab0 = Ang(c - a, b - a), ba_bc0 = Ang(a - b, c - b), ac_at0 = Ang(c - a, target - a);
            float ac_ab1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2f * lab * lat), -1f, 1f));
            float ba_bc1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2f * lab * lcb), -1f, 1f));
            Vector3 ax0 = Vector3.Cross(c - a, b - a);
            if (ax0.sqrMagnitude < 1e-8f) ax0 = Vector3.Cross(c - a, transform.up);
            ax0.Normalize();
            Vector3 ax1 = Vector3.Cross(c - a, target - a);
            u.rotation = Quaternion.AngleAxis((ac_ab1 - ac_ab0) * Mathf.Rad2Deg, ax0) * u.rotation;
            l.rotation = Quaternion.AngleAxis((ba_bc1 - ba_bc0) * Mathf.Rad2Deg, ax0) * l.rotation;
            if (ax1.sqrMagnitude > 1e-8f) u.rotation = Quaternion.AngleAxis(ac_at0 * Mathf.Rad2Deg, ax1.normalized) * u.rotation;
            // the wrist keeps its animated orientation relative to the forearm (the DS hands have no finger bones)
        }

        static float Ang(Vector3 x, Vector3 y)
        {
            float d = x.magnitude * y.magnitude;
            return d < 1e-8f ? 0f : Mathf.Acos(Mathf.Clamp(Vector3.Dot(x, y) / d, -1f, 1f));
        }
    }
}
