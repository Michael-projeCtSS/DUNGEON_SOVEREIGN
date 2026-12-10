using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Keeps the head of a retargeted character within a natural pitch range. Shared clips carry the head pitch of their
    /// source actor, which on another body reads as a drooping head. After the Animator (LateUpdate) this measures the facing
    /// of the head against the facing it had in the model's bind pose (the sculpted face looks straight ahead) and removes
    /// only the excess beyond <see cref="maxDown"/> / <see cref="maxUp"/>, split between neck and head. Motion inside the
    /// range (nods, strikes, hits) is kept; the rig, weights and clips stay untouched.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class HeadPosture : MonoBehaviour
    {
        public Transform head, neck;
        [Tooltip("Largest downward head pitch kept from the animation, degrees.")]
        public float maxDown = 12f;
        [Tooltip("Largest upward head pitch kept from the animation, degrees.")]
        public float maxUp = 20f;
        [Range(0, 1)] public float weight = 1f;
        [Tooltip("Share of the correction taken by the neck (the rest by the head).")]
        [Range(0, 1)] public float neckShare = 0.4f;

        Vector3 headFacingLocal;
        bool bound;

        /// <summary>Pitch of the last evaluated pose before / after the correction (+ = looking down).</summary>
        public float LastPitchIn { get; private set; }
        public float LastPitchOut { get; private set; }

        void Awake() => Bind();

        /// <summary>Captures the bind facing. Call while the character is in its bind pose (Awake of a fresh instance).</summary>
        public void Bind()
        {
            var an = GetComponent<Animator>();
            if (!head && an && an.isHuman) head = an.GetBoneTransform(HumanBodyBones.Head);
            if (!neck && an && an.isHuman) neck = an.GetBoneTransform(HumanBodyBones.Neck);
            if (!head) return;
            headFacingLocal = Quaternion.Inverse(head.rotation) * transform.forward;
            bound = true;
        }

        /// <summary>Head pitch relative to the bind facing, degrees, + = looking down.</summary>
        public float Pitch()
        {
            var f = head.rotation * headFacingLocal;
            return -Mathf.Asin(Mathf.Clamp(Vector3.Dot(f.normalized, transform.up), -1f, 1f)) * Mathf.Rad2Deg;
        }

        void LateUpdate() => Apply();

        public void Apply()
        {
            if (!bound || weight <= 0f) return;
            float p = Pitch();
            LastPitchIn = p;
            float excess = p > maxDown ? p - maxDown : p < -maxUp ? p + maxUp : 0f;
            if (excess != 0f)
            {
                // rotate about the horizontal axis to the right of the current facing (pure pitch even when the head is
                // turned); a positive angle about it turns the face downward
                var f = head.rotation * headFacingLocal;
                var axis = Vector3.Cross(transform.up, f);
                axis = axis.sqrMagnitude > 1e-6f ? axis.normalized : transform.right;
                float a = -excess * weight;
                if (neck)
                {
                    var r = Quaternion.AngleAxis(a * neckShare, axis);
                    neck.rotation = r * neck.rotation;
                    head.rotation = Quaternion.AngleAxis(a * (1f - neckShare), axis) * head.rotation;
                }
                else head.rotation = Quaternion.AngleAxis(a, axis) * head.rotation;
            }
            LastPitchOut = Pitch();
        }
    }
}
