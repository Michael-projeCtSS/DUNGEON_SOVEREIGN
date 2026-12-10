using System.Linq;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Characters with several heads (LDR-OGRE, GD review CP022): the humanoid Head bone sits between the heads, so an animated head turn
    /// swung both heads around one pivot like a wall. The rig gets one bone per head (tools/blender/u09_rig_head_fix.py "twin" mode).
    /// After the Animator (and HeadPosture), the shared Head keeps only keepOnMain of the animated rotation; each head bone receives the
    /// rest around its own pivot plus a slow independent yaw / pitch, so the heads look around on their own while the world orientation of
    /// every head still follows the animation.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class MultiHeadRig : MonoBehaviour
    {
        public Transform mainHead;
        public Transform[] heads;
        [Range(0, 1)] public float keepOnMain = 0.25f;
        public float desyncYaw = 10f, desyncPitch = 5f, desyncSpeed = 0.35f;
        Quaternion mainBind; Quaternion[] headBind; bool bound;

        void Awake() => Bind();

        public void Bind()
        {
            if (!mainHead)
            {
                var an = GetComponentInChildren<Animator>();
                mainHead = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            }
            if (!mainHead) return;
            if (heads == null || heads.Length == 0) heads = mainHead.Cast<Transform>().Where(t => t.name.EndsWith("_twin")).ToArray();
            mainBind = mainHead.localRotation;
            headBind = heads.Select(h => h.localRotation).ToArray();
            bound = heads.Length > 0;
        }

        void LateUpdate() => Apply(Time.time);

        public void Apply(float time)
        {
            if (!bound) return;
            var q = Quaternion.Inverse(mainBind) * mainHead.localRotation;            // animated delta in the bind frame of the shared head
            var keep = Quaternion.Slerp(Quaternion.identity, q, keepOnMain);
            var rest = Quaternion.Inverse(keep) * q;                                   // q = keep * rest
            mainHead.localRotation = mainBind * keep;
            for (int i = 0; i < heads.Length; i++)
            {
                float s = i * 17.3f;
                var n = Quaternion.Euler((Mathf.PerlinNoise(s, time * desyncSpeed) * 2 - 1) * desyncPitch,
                                         (Mathf.PerlinNoise(s + 5.1f, time * desyncSpeed) * 2 - 1) * desyncYaw, 0);
                heads[i].localRotation = n * rest * headBind[i];
            }
        }
    }
}
