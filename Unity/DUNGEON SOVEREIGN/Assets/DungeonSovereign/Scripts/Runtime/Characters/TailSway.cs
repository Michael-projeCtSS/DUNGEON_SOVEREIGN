using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Secondary motion for a modular tail chain (Tail1..TailN on the body's Hips): a damped spring per bone driven by
    /// the acceleration of its parent, applied after the Animator. Same model as the Blender tail test (U03F-TAIL).
    /// </summary>
    public sealed class TailSway : MonoBehaviour
    {
        public Transform[] bones = new Transform[0];
        public float stiffness = 60f, damping = 9f, gain = 0.012f, maxAngle = 35f, idleSway = 3f;
        Quaternion[] rest;
        Vector2[] angle, velocity;
        Vector3 lastPos, lastVel;
        bool primed;

        void Awake()
        {
            rest = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) rest[i] = bones[i] != null ? bones[i].localRotation : Quaternion.identity;
            angle = new Vector2[bones.Length]; velocity = new Vector2[bones.Length];
        }

        void LateUpdate()
        {
            if (bones.Length == 0 || bones[0] == null) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            var root = bones[0].parent;
            Vector3 p = root.position;
            Vector3 v = primed ? (p - lastPos) / dt : Vector3.zero;
            Vector3 a = primed ? (v - lastVel) / dt : Vector3.zero;
            lastPos = p; lastVel = v; primed = true;
            Vector3 local = root.InverseTransformDirection(a);
            float idle = idleSway * Mathf.Sin(Time.time * 2f * Mathf.PI * 0.6f);
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null) continue;
                var drive = new Vector2(-local.z, local.x) * gain * Mathf.Rad2Deg * (1f + 0.3f * i) + new Vector2(0f, idle);
                var acc = -stiffness * angle[i] - damping * velocity[i] + drive * stiffness;
                velocity[i] += acc * dt; angle[i] += velocity[i] * dt;
                angle[i] = Vector2.ClampMagnitude(angle[i], maxAngle);
                bones[i].localRotation = rest[i] * Quaternion.Euler(angle[i].x, 0f, angle[i].y);
            }
        }
    }
}
