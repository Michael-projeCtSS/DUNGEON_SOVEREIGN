using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Movable visor of a helmet: separate rigid geometry rotating about its own hinge pivot (the transform this
    /// component sits on, placed at the rivets). The visor never deforms; only its hinge angle changes.
    /// </summary>
    public sealed class VisorHinge : MonoBehaviour
    {
        [Tooltip("Hinge axis in the pivot's local space (rivet to rivet).")]
        public Vector3 axis = Vector3.right;
        [Tooltip("Angle in degrees when fully open (raised).")]
        public float openAngle = -70f;
        [Range(0, 1)] public float open;
        [Tooltip("Open/close speed in full strokes per second.")]
        public float speed = 2.5f;

        float target;
        Quaternion closedRotation;
        bool captured;

        void Awake() => Capture();

        void Capture()
        {
            if (captured) return;
            closedRotation = transform.localRotation;
            captured = true;
            target = open;
        }

        public void Open() { Capture(); target = 1f; }
        public void Close() { Capture(); target = 0f; }
        public void Toggle() { Capture(); target = target > 0.5f ? 0f : 1f; }
        public bool IsOpen => open > 0.5f;

        /// <summary>Set the hinge immediately (cutscenes, tests).</summary>
        public void SetOpen(float value)
        {
            Capture();
            open = target = Mathf.Clamp01(value);
            Apply();
        }

        void LateUpdate()
        {
            if (Mathf.Approximately(open, target)) return;
            open = Mathf.MoveTowards(open, target, speed * Time.deltaTime);
            Apply();
        }

        void Apply() => transform.localRotation = closedRotation * Quaternion.AngleAxis(openAngle * open, axis.normalized);
    }
}
