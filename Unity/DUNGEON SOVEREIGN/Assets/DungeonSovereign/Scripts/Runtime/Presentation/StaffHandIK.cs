using UnityEngine;

namespace DungeonSovereign.Presentation
{
    /// <summary>
    /// U09-CP054: the staff hand of a caster. Library clips let the off hand hang (fingers down, knuckle line level),
    /// which cannot hold an upright staff. Humanoid IK brings the fist to a carry point in front of the hip (elbow bent,
    /// forearm forward), keeps a share of the animated hand motion for life, and a wrist pass after the Animator turns
    /// the grip axis (little -> index knuckle) up and the palm toward the body, limited to a natural wrist range.
    /// Needs the Animator layer's IK Pass. Presentation only: no clip, timing or root motion change.
    /// </summary>
    [DefaultExecutionOrder(150)]   // after HandGrip (0), before StaffBalance (200)
    [DisallowMultipleComponent]
    public sealed class StaffHandIK : MonoBehaviour
    {
        public HandGrip.Side side = HandGrip.Side.Left;
        [Tooltip("Carry point of the fist in the hero root frame, for the LEFT hand (x is mirrored for the right).")]
        public Vector3 carryLeft = new Vector3(-0.24f, 1.0f, 0.22f);
        [Tooltip("Elbow hint in the hero root frame, for the LEFT hand (x mirrored).")]
        public Vector3 elbowLeft = new Vector3(-0.42f, 1.15f, -0.18f);
        [Tooltip("Share of the animated hand motion kept on top of the carry point (0 = locked, 1 = clip only).")]
        [Range(0f, 1f)] public float follow = 0.2f;
        [Range(0f, 1f)] public float weight = 1f;
        [Tooltip("Hand-local grip axis, toward the staff head (little -> index knuckle).")]
        public Vector3 gripAxisHand = Vector3.up;
        [Tooltip("Hand-local palm normal.")]
        public Vector3 palmHand = Vector3.forward;
        [Range(0f, 120f)] public float maxWrist = 75f;

        Animator an;
        Vector3 restAnimLocal;
        bool haveRest;

        public Quaternion WristCorrection { get; private set; } = Quaternion.identity;

        Vector3 Mirror(Vector3 v) => side == HandGrip.Side.Left ? v : new Vector3(-v.x, v.y, v.z);
        AvatarIKGoal Goal => side == HandGrip.Side.Left ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
        AvatarIKHint Hint => side == HandGrip.Side.Left ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow;
        HumanBodyBones HandBone => side == HandGrip.Side.Left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand;

        void OnEnable() { an = GetComponent<Animator>(); haveRest = false; }

        /// <summary>Carry target for an animated hand position (root frame): the carry point plus a share of the clip's motion.</summary>
        public Vector3 Target(Vector3 animatedLocal)
        {
            if (!haveRest) { restAnimLocal = animatedLocal; haveRest = true; }
            return Mirror(carryLeft) + (animatedLocal - restAnimLocal) * follow;
        }

        void OnAnimatorIK(int layer)
        {
            if (!an || weight <= 0f) return;
            var root = an.transform;
            var animated = root.InverseTransformPoint(an.GetIKPosition(Goal));
            an.SetIKPositionWeight(Goal, weight);
            an.SetIKPosition(Goal, root.TransformPoint(Target(animated)));
            an.SetIKHintPositionWeight(Hint, weight * 0.7f);
            an.SetIKHintPosition(Hint, root.TransformPoint(Mirror(elbowLeft)));
        }

        void LateUpdate()
        {
            if (!an || weight <= 0f) return;
            var hand = an.GetBoneTransform(HandBone);
            if (!hand) return;
            var root = an.transform;
            var towardBody = side == HandGrip.Side.Left ? root.right : -root.right;
            var want = Quaternion.LookRotation(root.up, towardBody) * Quaternion.Inverse(Quaternion.LookRotation(gripAxisHand, palmHand));
            var limited = Quaternion.RotateTowards(hand.rotation, want, maxWrist);
            var final = Quaternion.Slerp(hand.rotation, limited, weight);
            WristCorrection = final * Quaternion.Inverse(hand.rotation);
            hand.rotation = final;
        }
    }
}
