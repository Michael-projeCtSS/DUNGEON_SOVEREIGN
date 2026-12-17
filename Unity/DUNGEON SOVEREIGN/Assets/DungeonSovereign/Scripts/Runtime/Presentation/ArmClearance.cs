using UnityEngine;

namespace DungeonSovereign.Presentation
{
    /// <summary>
    /// U09-CP056: keeps a low hanging hand (and the item it holds) clear of the hip gear (Alda's bag) by abducting the
    /// upper arm away from the body after the Animator has posed it. Full effect while the hand is at or below
    /// <see cref="fullBelow"/> above the hips, none above <see cref="noneAbove"/> (attacks, casts: unchanged).
    /// A single rotation of the upper arm about the hero's forward axis: no IK pass needed, works on shared controllers.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(120)]
    public sealed class ArmClearance : MonoBehaviour
    {
        public enum Side { Right, Left }
        public Side side = Side.Right;
        [Tooltip("Abduction at full effect, degrees.")] [Range(0f, 30f)] public float angle = 9f;
        [Tooltip("Hand height above the hips (m) at and below which the full angle applies.")] public float fullBelow = 0.05f;
        [Tooltip("Hand height above the hips (m) from which nothing changes.")] public float noneAbove = 0.3f;
        [Range(0f, 1f)] public float weight = 1f;

        public Transform root, hips, upperArm, hand;
        public float LastAngle { get; private set; }

        void Resolve()
        {
            if (upperArm && hand && hips) return;
            var an = GetComponentInParent<Animator>();
            if (!an) an = GetComponentInChildren<Animator>();
            if (!an || !an.isHuman) return;
            if (!root) root = an.transform;
            if (!hips) hips = an.GetBoneTransform(HumanBodyBones.Hips);
            if (!upperArm) upperArm = an.GetBoneTransform(side == Side.Right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            if (!hand) hand = an.GetBoneTransform(side == Side.Right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        }

        /// <summary>Effect factor for a hand height above the hips: 1 at/below fullBelow, 0 at/above noneAbove (smooth).</summary>
        public float Factor(float handAboveHips)
        {
            if (noneAbove <= fullBelow) return handAboveHips <= fullBelow ? 1f : 0f;
            float t = Mathf.Clamp01((noneAbove - handAboveHips) / (noneAbove - fullBelow));
            return t * t * (3f - 2f * t);
        }

        void LateUpdate() => Step();

        /// <summary>Applies the abduction to the current (animated) pose. Public for tests.</summary>
        public void Step()
        {
            Resolve();
            LastAngle = 0f;
            if (!upperArm || !hand || !hips || weight <= 0f) return;
            var r = root ? root : transform;
            float a = angle * weight * Factor(hand.position.y - hips.position.y);
            if (a <= 1e-3f) return;
            // Unity is left-handed: a positive turn about +forward swings a hanging arm (-up) towards +right
            float signed = side == Side.Right ? a : -a;
            upperArm.rotation = Quaternion.AngleAxis(signed, r.forward) * upperArm.rotation;
            LastAngle = signed;
        }
    }
}
