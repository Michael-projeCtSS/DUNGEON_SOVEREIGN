using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Keeps the head of a retargeted character within a natural pitch range. Shared clips carry the head pitch of their
    /// source actor, which on another body reads as a drooping head. After the Animator (LateUpdate) this measures the facing
    /// of the head against the facing it had in the model's bind pose (the sculpted face looks straight ahead) and removes
    /// only the excess beyond <see cref="maxDown"/> / <see cref="maxUp"/>, split between neck and head. Motion inside the
    /// range (nods, strikes, hits) is kept; the rig, weights and clips stay untouched.
    /// CP023 (GD review CP022, P0-5): the correction never blocks legitimate head motion. A <see cref="HeadPostureProfile"/> sets the limits per
    /// archetype; in its free states (attack, cast, hit, death) and while dialogue or interaction calls <see cref="Hold"/> / <see cref="Release"/>,
    /// the correction fades to zero, and fades back in afterwards.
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
        [Tooltip("Archetype limits and free states; when set, it overrides the fields above.")]
        public HeadPostureProfile profile;

        Vector3 headFacingLocal;
        bool bound;
        Animator animator;
        float fade = 1f, releaseUntil = -1f;
        int holds;

        /// <summary>Weight actually applied in the last frame (weight x profile weight x fade).</summary>
        public float EffectiveWeight { get; private set; }

        /// <summary>Dialogue, interaction or look-at systems: free the head while held (calls are counted; pair each Hold(true) with Hold(false)).</summary>
        public void Hold(bool free) { holds = Mathf.Max(0, holds + (free ? 1 : -1)); }

        /// <summary>Free the head for the given time (a scripted glance, a reaction).</summary>
        public void Release(float seconds) { releaseUntil = Mathf.Max(releaseUntil, Time.time + seconds); }

        /// <summary>True when the current or next Animator state of layer 0 is a free state of the profile.</summary>
        public bool InFreeState()
        {
            if (!profile || !animator || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return false;
            var cur = animator.GetCurrentAnimatorStateInfo(0);
            if (IsFree(cur)) return true;
            return animator.IsInTransition(0) && IsFree(animator.GetNextAnimatorStateInfo(0));
        }

        bool IsFree(AnimatorStateInfo s)
        {
            if (!string.IsNullOrEmpty(profile.freeTag) && s.IsTag(profile.freeTag)) return true;
            foreach (var n in profile.freeStates) if (!string.IsNullOrEmpty(n) && (s.IsName(n) || s.IsName("Base Layer." + n))) return true;
            return false;
        }

        /// <summary>Pitch of the last evaluated pose before / after the correction (+ = looking down).</summary>
        public float LastPitchIn { get; private set; }
        public float LastPitchOut { get; private set; }

        void Awake() => Bind();

        /// <summary>Captures the bind facing. Call while the character is in its bind pose (Awake of a fresh instance).</summary>
        public void Bind()
        {
            var an = GetComponent<Animator>(); animator = an;
            if (profile) { maxDown = profile.maxDown; maxUp = profile.maxUp; neckShare = profile.neckShare; }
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

        void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>One frame: fades the correction towards zero while the head is free, back to one otherwise, then applies it.</summary>
        public void Tick(float dt)
        {
            bool free = holds > 0 || Time.time < releaseUntil || InFreeState();
            float ft = profile ? Mathf.Max(0.01f, profile.fadeTime) : 0.2f;
            fade = Mathf.MoveTowards(fade, free ? 0f : 1f, dt / ft);
            Apply();
        }

        /// <summary>Applies the correction once with the current fade (edit-mode tools and tests call it directly).</summary>
        public void Apply()
        {
            float w = weight * (profile ? profile.weight : 1f) * fade;
            EffectiveWeight = w;
            if (!bound || w <= 0f) return;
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
                float a = -excess * w;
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
