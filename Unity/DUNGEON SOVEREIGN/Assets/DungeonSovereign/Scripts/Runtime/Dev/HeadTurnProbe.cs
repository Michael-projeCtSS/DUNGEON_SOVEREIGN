using UnityEngine;

namespace DungeonSovereign.Dev
{
    /// <summary>
    /// QA (EQ-GATE): layers a head-turn / nod / tilt program on top of the animated pose, after the Animator, so the
    /// same motion can be compared on several characters (rigid helmet vs helmet fused into the head mesh).
    /// The neck takes <see cref="neckShare"/> of the motion, the head the rest.
    /// </summary>
    public sealed class HeadTurnProbe : MonoBehaviour
    {
        public Transform head, neck;
        public float yaw = 50f, pitch = 25f, roll = 14f;
        [Range(0, 1)] public float neckShare = 0.35f;
        [Range(0, 1)] public float weight = 1f;
        [Tooltip("Blend the animated head and neck towards their bind (rest) orientation relative to the character root, in world space (upright even when the clip hunches the spine): the same neutral start for every compared character.")]
        [Range(0, 1)] public float restBase = 0f;
        float t;
        Quaternion neckBase, headBase, neckOut, headOut, neckBind, headBind;
        bool applied;

        void Awake()
        {
            var a = GetComponentInChildren<Animator>();
            if (a != null && a.isHuman)
            {
                if (head == null) head = a.GetBoneTransform(HumanBodyBones.Head);
                if (neck == null) neck = a.GetBoneTransform(HumanBodyBones.Neck);
            }
            var inv = Quaternion.Inverse(transform.rotation);
            if (head != null) headBind = inv * head.rotation;
            if (neck != null) neckBind = inv * neck.rotation;
        }

        void LateUpdate()
        {
            t += Time.deltaTime;
            if (head == null) return;
            // a clip without head/neck curves leaves last frame's result on the bones: start again from the base pose
            if (applied && Quaternion.Angle(head.localRotation, headOut) < 0.01f && (neck == null || Quaternion.Angle(neck.localRotation, neckOut) < 0.01f))
            {
                head.localRotation = headBase;
                if (neck != null) neck.localRotation = neckBase;
            }
            headBase = head.localRotation;
            if (neck != null) neckBase = neck.localRotation;
            applied = false;
            if (restBase > 0f)
            {
                if (neck != null) neck.rotation = Quaternion.Slerp(neck.rotation, transform.rotation * neckBind, restBase);
                head.rotation = Quaternion.Slerp(head.rotation, transform.rotation * headBind, restBase);
                headOut = head.localRotation;
                if (neck != null) neckOut = neck.localRotation;
                applied = true;
            }
            if (weight <= 0f) return;
            float y = yaw * Mathf.Sin(t * 2f * Mathf.PI / 3.6f);
            float p = pitch * Mathf.Sin(t * 2f * Mathf.PI / 2.4f + 0.7f);
            float r = roll * Mathf.Sin(t * 2f * Mathf.PI / 4.4f + 1.9f);
            var q = Quaternion.AngleAxis(y * weight, transform.up) * Quaternion.AngleAxis(p * weight, transform.right)
                  * Quaternion.AngleAxis(r * weight, transform.forward);
            if (neck != null)
            {
                var qn = Quaternion.Slerp(Quaternion.identity, q, neckShare);
                neck.rotation = qn * neck.rotation;   // carries the head; the head adds its own share
                head.rotation = Quaternion.Slerp(Quaternion.identity, q, 1f - neckShare) * head.rotation;
            }
            else head.rotation = q * head.rotation;
            headOut = head.localRotation;
            if (neck != null) neckOut = neck.localRotation;
            applied = true;
        }
    }
}
