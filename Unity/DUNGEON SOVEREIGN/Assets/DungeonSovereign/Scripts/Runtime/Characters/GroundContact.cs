using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Keeps a lying or kneeling body on the floor (U09): retargeted clips such as Death leave the body floating above
    /// or sunk below the floor, because the source skeleton's proportions differ from the character's armour volume.
    /// At start a fixed sample of body vertices (every n-th, with their four bone weights and bind poses) is taken from
    /// the skinned mesh; in LateUpdate, only in the listed Animator states, those samples are skinned on the CPU (a few
    /// hundred points, no BakeMesh) and the hips are shifted vertically so the lowest sample rests on the floor
    /// (character root height + floorOffset). Runs before WeaponGrip (order 100), so hand IK and the weapon follow.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public sealed class GroundContact : MonoBehaviour
    {
        public SkinnedMeshRenderer body;
        public List<string> states = new() { "Death" };
        public int samples = 2400;
        public float floorOffset = 0.015f;
        public float maxCorrection = 1.2f;      // metres
        public float blendSpeed = 6f;

        /// fixed hip lift for staged poses (throne seat higher than the clip's chair): full height until fadeFrom
        /// (normalized state time), then down to 0 at fadeTo
        [System.Serializable]
        public struct Lift
        {
            public string state; public float height; public float fadeFrom; public float fadeTo;
            [Tooltip("After the fade the hips follow the feet: the lower foot is kept at ankle height above the root.")]
            public bool footLockAfter;
        }
        public List<Lift> lifts = new();
        public float LiftNow { get; private set; }
        [Tooltip("Ankle (foot bone) height above the sole in metres; negative: measured from the stored pose at Awake.")]
        public float ankleHeight = -1f;
        float ankle;
        Transform lf, rf;

        public float Offset { get; private set; }
        public float LowestSurface { get; private set; }

        Animator an;
        Transform hips;
        Transform[] bones;
        Matrix4x4[] bind;
        Vector3[] pts;
        BoneWeight[] w;
        Matrix4x4[] skin;
        readonly HashSet<int> hashes = new();

        void Awake()
        {
            an = GetComponent<Animator>();
            hips = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (!body)
            {
                int best = -1;
                foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
                    if (r.sharedMesh && !r.GetComponent<Cloth>() && r.sharedMesh.vertexCount > best) { best = r.sharedMesh.vertexCount; body = r; }
            }
            foreach (var s in states) hashes.Add(Animator.StringToHash(s));
            if (an && an.isHuman)
            {
                lf = an.GetBoneTransform(HumanBodyBones.LeftFoot); rf = an.GetBoneTransform(HumanBodyBones.RightFoot);
                if (lf && rf) ankle = ankleHeight >= 0f ? ankleHeight : Mathf.Clamp(Mathf.Min(lf.position.y, rf.position.y) - transform.position.y, 0.02f, 0.4f);
            }
            // runtime instances of non-readable meshes (DSM body) cannot be sampled: the contact falls back to the feet
            if (body && body.sharedMesh && body.sharedMesh.isReadable) Sample();
        }

        void Sample()
        {
            var mesh = body.sharedMesh; bones = body.bones; bind = mesh.bindposes;
            var v = mesh.vertices; var bw = mesh.boneWeights;
            int n = Mathf.Min(samples, v.Length), step = Mathf.Max(1, v.Length / Mathf.Max(1, n));
            var p = new List<Vector3>(n); var ww = new List<BoneWeight>(n);
            for (int i = 0; i < v.Length && i < bw.Length; i += step) { p.Add(v[i]); ww.Add(bw[i]); }
            pts = p.ToArray(); w = ww.ToArray(); skin = new Matrix4x4[bones.Length];
        }

        bool Active()
        {
            if (an == null) return false;
            var st = an.IsInTransition(0) ? an.GetNextAnimatorStateInfo(0) : an.GetCurrentAnimatorStateInfo(0);
            return hashes.Contains(st.shortNameHash);
        }

        /// lowest skinned sample (world y) for the current pose
        public float Lowest()
        {
            if (pts == null) return transform.position.y;
            for (int b = 0; b < bones.Length; b++) if (bones[b]) skin[b] = bones[b].localToWorldMatrix * bind[b];
            float low = float.MaxValue;
            for (int i = 0; i < pts.Length; i++)
            {
                var bw = w[i]; Vector3 v = pts[i];
                float y = bw.weight0 * skin[bw.boneIndex0].MultiplyPoint3x4(v).y + bw.weight1 * skin[bw.boneIndex1].MultiplyPoint3x4(v).y
                        + bw.weight2 * skin[bw.boneIndex2].MultiplyPoint3x4(v).y + bw.weight3 * skin[bw.boneIndex3].MultiplyPoint3x4(v).y;
                if (y < low) low = y;
            }
            return low;
        }

        float LiftFor(AnimatorStateInfo st)
        {
            foreach (var l in lifts)
                if (Animator.StringToHash(l.state) == st.shortNameHash)
                {
                    if (l.fadeTo <= l.fadeFrom) return l.height;                         // no fade: whole state
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(l.fadeFrom, l.fadeTo, st.normalizedTime));
                    float end = l.footLockAfter && lf && rf ? transform.position.y + ankle - Mathf.Min(lf.position.y, rf.position.y) : 0f;
                    return Mathf.Lerp(l.height, Mathf.Clamp(end, -maxCorrection, maxCorrection), k);
                }
            return 0f;
        }

        void LateUpdate()
        {
            if (hips == null) return;
            if (lifts.Count > 0 && an != null)
            {
                float a = LiftFor(an.GetCurrentAnimatorStateInfo(0));
                if (an.IsInTransition(0))
                {
                    float b = LiftFor(an.GetNextAnimatorStateInfo(0)), k = an.GetAnimatorTransitionInfo(0).normalizedTime;
                    a = Mathf.Lerp(a, b, k);
                }
                LiftNow = a;
                if (Mathf.Abs(a) > 1e-4f) hips.position += Vector3.up * a;
            }
            if (pts == null) return;
            float want = 0f;
            if (Active())
            {
                LowestSurface = Lowest();
                want = Mathf.Clamp(transform.position.y + floorOffset - LowestSurface, -maxCorrection, maxCorrection);
            }
            Offset = Mathf.Lerp(Offset, want, 1f - Mathf.Exp(-blendSpeed * Time.deltaTime));
            if (Mathf.Abs(Offset) > 1e-4f) hips.position += Vector3.up * Offset;
        }
    }
}
