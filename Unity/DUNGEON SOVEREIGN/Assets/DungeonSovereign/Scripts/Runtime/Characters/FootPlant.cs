using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Two-bone leg IK after animation (U09 throne): in the listed Animator states each foot is pulled onto the surface
    /// below it (physics raycast, Ignore Raycast layer skipped), e.g. a seated boss whose legs are shorter than the clip's
    /// chair. Runs after GroundContact (90) and before WeaponGrip (100); no Animator IK pass needed.
    /// </summary>
    [DefaultExecutionOrder(95)]
    public sealed class FootPlant : MonoBehaviour
    {
        public List<string> states = new() { "Boss_ThroneSit" };
        /// states in which the feet stay on the root's floor plane (no raycast) until a normalized time, e.g. the first
        /// part of a stand-up whose clip lifts the feet onto a footrest the throne does not have
        [System.Serializable]
        public struct PlaneState { public string state; public float untilNormalized; }
        public List<PlaneState> planeStates = new();
        public LayerMask mask = ~(1 << 2);
        public float maxReach = 0.45f;          // metres a foot may be pulled down or up
        public float soleClearance = 0.01f;
        public float blendSpeed = 8f;
        [Tooltip("Ankle (foot bone) height above the sole in metres; negative: measured from the stored pose at Awake.")]
        public float ankleHeight = -1f;

        public float LeftGap { get; private set; }
        public float RightGap { get; private set; }

        Animator an;
        Transform lu, ll, lf, ru, rl, rf;
        float ankle;
        float w;
        readonly HashSet<int> hashes = new();

        void Awake()
        {
            an = GetComponent<Animator>();
            if (an == null || !an.isHuman) { enabled = false; return; }
            lu = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); ll = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg); lf = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            ru = an.GetBoneTransform(HumanBodyBones.RightUpperLeg); rl = an.GetBoneTransform(HumanBodyBones.RightLowerLeg); rf = an.GetBoneTransform(HumanBodyBones.RightFoot);
            // ankle height above the sole in the stored (bind) pose, in metres
            ankle = ankleHeight >= 0f ? ankleHeight : Mathf.Clamp(Mathf.Min(lf.position.y, rf.position.y) - transform.position.y, 0.02f, 0.4f);
            foreach (var s in states) hashes.Add(Animator.StringToHash(s));
        }

        bool plane;

        bool Active()
        {
            var st = an.IsInTransition(0) ? an.GetNextAnimatorStateInfo(0) : an.GetCurrentAnimatorStateInfo(0);
            plane = false;
            foreach (var p in planeStates)
                if (Animator.StringToHash(p.state) == st.shortNameHash && st.normalizedTime < p.untilNormalized) { plane = true; return true; }
            return hashes.Contains(st.shortNameHash);
        }

        void LateUpdate()
        {
            float target = Active() ? 1f : 0f;
            w = Mathf.MoveTowards(w, target, blendSpeed * Time.deltaTime);
            if (w <= 0f) { LeftGap = RightGap = 0f; return; }
            LeftGap = Plant(lu, ll, lf);
            RightGap = Plant(ru, rl, rf);
        }

        float Plant(Transform a, Transform b, Transform c)
        {
            var p = c.position;
            float floorY;
            if (plane) floorY = transform.position.y;
            else if (Physics.Raycast(p + Vector3.up * maxReach, Vector3.down, out var hit, maxReach * 2f + ankle, mask, QueryTriggerInteraction.Ignore)) floorY = hit.point.y;
            else return 0f;
            float gap = p.y - (floorY + ankle + soleClearance);
            if (Mathf.Abs(gap) < 0.005f || Mathf.Abs(gap) > (plane ? maxReach * 2f : maxReach)) return gap;
            Solve(a, b, c, p - Vector3.up * gap * w);
            return gap;
        }

        static void Solve(Transform a, Transform b, Transform c, Vector3 t)
        {
            float lab = (b.position - a.position).magnitude, lcb = (c.position - b.position).magnitude;
            float lat = Mathf.Clamp((t - a.position).magnitude, Mathf.Abs(lab - lcb) + 1e-3f, lab + lcb - 1e-3f);
            Vector3 ba = a.position - b.position, bc = c.position - b.position;
            var axis = Vector3.Cross(ba, bc);
            if (axis.sqrMagnitude < 1e-8f) axis = a.right;
            axis.Normalize();
            float k0 = Vector3.Angle(ba, bc);
            float k1 = Mathf.Acos(Mathf.Clamp((lab * lab + lcb * lcb - lat * lat) / (2f * lab * lcb), -1f, 1f)) * Mathf.Rad2Deg;
            var footRot = c.rotation;
            b.rotation = Quaternion.AngleAxis(k1 - k0, axis) * b.rotation;
            a.rotation = Quaternion.FromToRotation(c.position - a.position, t - a.position) * a.rotation;
            c.rotation = footRot;                                     // keep the sole's orientation
        }
    }
}
