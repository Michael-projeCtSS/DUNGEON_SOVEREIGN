using UnityEngine;

namespace DungeonSovereign.Presentation
{
    /// <summary>
    /// U09-CP054: a staff carried in a loose fist. The staff is parented to the hand (socket), so it follows the wrist,
    /// but while the hand hangs (idle, walk, run) the shaft pivots inside the fist toward the vertical, as a real staff
    /// does under its own weight. Once the hand is raised for a cast the shaft follows the wrist again, so the cast
    /// still points the staff. Rotation is about the grip point; nothing but this transform is changed. Presentation only.
    /// </summary>
    [DefaultExecutionOrder(200)]   // after the Animator and after HandGrip
    [DisallowMultipleComponent]
    public sealed class StaffBalance : MonoBehaviour
    {
        [Tooltip("Shaft direction in this transform's local space, foot -> head.")]
        public Vector3 shaftLocal = Vector3.forward;
        [Tooltip("Grip point in this transform's local space (centre of the fist).")]
        public Vector3 gripLocal = Vector3.zero;
        [Tooltip("Tilt from the vertical that is left as is (the hand still reads as holding the staff).")]
        [Range(0f, 45f)] public float freeTilt = 12f;
        [Tooltip("Hand height above the character root (m) up to which the staff is balanced fully.")]
        public float balancedBelow = 1.15f;
        [Tooltip("Hand height above the root (m) from which the staff follows the wrist (cast).")]
        public float followAbove = 1.45f;
        [Range(0f, 1f)] public float weight = 1f;

        Vector3 baseLocalPos;
        Quaternion baseLocalRot;
        Transform root;
        public float LastTilt { get; private set; }
        public float LastWeight { get; private set; }

        void Awake() => Rebase();

        /// <summary>Takes the current local pose as the socket pose (call after moving the staff in the hand).</summary>
        public void Rebase()
        {
            baseLocalPos = transform.localPosition;
            baseLocalRot = transform.localRotation;
            var an = GetComponentInParent<Animator>();
            root = an ? an.transform : transform.root;
        }

        void LateUpdate() => Step();

        /// <summary>Restores the socket pose and tilts the shaft toward the vertical about the grip point.</summary>
        public void Step()
        {
            transform.localPosition = baseLocalPos;
            transform.localRotation = baseLocalRot;
            if (!root) root = transform.root;
            var up = root.up;
            var grip = transform.TransformPoint(gripLocal);
            float h = Vector3.Dot(grip - root.position, up);
            float w = weight * (1f - Mathf.Clamp01((h - balancedBelow) / Mathf.Max(0.01f, followAbove - balancedBelow)));
            var shaft = transform.TransformDirection(shaftLocal).normalized;
            float tilt = Vector3.Angle(shaft, up);
            LastTilt = tilt; LastWeight = w;
            if (w <= 0f || tilt <= freeTilt) return;
            // the head end goes up; a staff held upside down (tilt > 90) is turned only to the horizontal limit
            var target = Vector3.Slerp(up, shaft, freeTilt / tilt).normalized;
            var full = Quaternion.FromToRotation(shaft, target);
            var q = Quaternion.Slerp(Quaternion.identity, full, w);
            transform.rotation = q * transform.rotation;
            transform.position = grip + q * (transform.position - grip);
            LastTilt = Vector3.Angle(transform.TransformDirection(shaftLocal), up);
        }
    }
}
