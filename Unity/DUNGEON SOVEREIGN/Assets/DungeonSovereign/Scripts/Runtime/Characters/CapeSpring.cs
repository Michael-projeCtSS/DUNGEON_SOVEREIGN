using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Bone-based cloth for capes (U09): parallel bone chains (default prefix "Cape_C", named Cape_C{chain}_{segment})
    /// hang from a chest bone and are simulated as Verlet particles in LateUpdate, after the Animator and the weapon grip.
    /// Each particle is pulled toward its animated (rest-relative) position, falls with gravity, keeps its segment length,
    /// keeps a soft distance to the neighbouring chain (the sheet keeps its width and chains do not cross), and is pushed
    /// out of body capsules built from humanoid bones, the floor and optional extra colliders (throne seat, walls).
    /// Cheap enough for gameplay (7 x 6 particles); a cloth simulation can replace it for cinematics.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class CapeSpring : MonoBehaviour
    {
        [Serializable]
        public struct BodyCapsule
        {
            public HumanBodyBones from, to;
            public float radius;
        }

        [Serializable]
        public struct ExtraCollider
        {
            public Transform a, b;      // capsule ends (b = null: sphere at a)
            public float radius;
        }

        public string chainPrefix = "Cape_C";
        [Range(0f, 1f)] public float stiffness = 0.06f;          // pull toward the animated pose per step (2nd particle)
        [Range(0f, 1f)] public float hemStiffness = 0.008f;      // ... falling along the chain to this at the hem (gravity rules)
        [Range(0f, 1f)] public float rootStiffness = 0.6f;       // first segment: stays close to the back
        [Range(0.8f, 1f)] public float damping = 0.94f;
        public Vector3 gravity = new(0, -9.81f, 0);
        public float windStrength = 0.25f;
        public float collisionMargin = 0.03f;
        public int iterations = 4;
        public bool floor = true;
        public List<BodyCapsule> body = new();
        public List<ExtraCollider> extra = new();

        sealed class Chain
        {
            public Transform[] bones;                // segment bones (head = particle k)
            public Vector3[] x, xp;                  // particles: heads of every bone + tail of the last
            public float[] len;
            public Vector3 tailLocal;                // tail of the last bone in its local space
        }

        readonly List<Chain> chains = new();
        Animator an;
        float[] widthRest;
        bool ready;
        float t;

        void Awake() => Build();

        public void Build()
        {
            chains.Clear();
            an = GetComponent<Animator>();
            var map = new SortedDictionary<int, SortedDictionary<int, Transform>>();
            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                if (!tr.name.StartsWith(chainPrefix)) continue;
                var parts = tr.name.Substring(chainPrefix.Length).Split('_');
                if (parts.Length != 2 || !int.TryParse(parts[0], out int c) || !int.TryParse(parts[1], out int k)) continue;
                if (!map.TryGetValue(c, out var seg)) map[c] = seg = new SortedDictionary<int, Transform>();
                seg[k] = tr;
            }
            foreach (var kv in map)
            {
                var bones = new List<Transform>(kv.Value.Values).ToArray();
                if (bones.Length < 2) continue;
                var ch = new Chain { bones = bones, x = new Vector3[bones.Length + 1], xp = new Vector3[bones.Length + 1], len = new float[bones.Length] };
                // tail of the last bone: continue the previous segment's direction and length
                var last = bones[^1]; var prev = bones[^2];
                Vector3 dir = last.position - prev.position;
                ch.tailLocal = last.InverseTransformPoint(last.position + dir);
                for (int i = 0; i < bones.Length; i++) ch.x[i] = ch.xp[i] = bones[i].position;
                ch.x[^1] = ch.xp[^1] = last.TransformPoint(ch.tailLocal);
                for (int i = 0; i < bones.Length; i++) ch.len[i] = Vector3.Distance(ch.x[i], ch.x[i + 1]);
                chains.Add(ch);
            }
            widthRest = new float[Mathf.Max(0, chains.Count - 1) * 8];
            for (int c = 0; c + 1 < chains.Count; c++)
                for (int i = 0; i < Mathf.Min(8, Mathf.Min(chains[c].x.Length, chains[c + 1].x.Length)); i++)
                    widthRest[c * 8 + i] = Vector3.Distance(chains[c].x[i], chains[c + 1].x[i]);
            if (body.Count == 0) body = DefaultBody();
            ready = chains.Count > 0;
        }

        public static List<BodyCapsule> DefaultBody() => new()
        {
            new() { from = HumanBodyBones.Hips, to = HumanBodyBones.Spine, radius = 0.30f },
            new() { from = HumanBodyBones.Spine, to = HumanBodyBones.Chest, radius = 0.32f },
            new() { from = HumanBodyBones.LeftUpperLeg, to = HumanBodyBones.LeftLowerLeg, radius = 0.20f },
            new() { from = HumanBodyBones.RightUpperLeg, to = HumanBodyBones.RightLowerLeg, radius = 0.20f },
            new() { from = HumanBodyBones.LeftLowerLeg, to = HumanBodyBones.LeftFoot, radius = 0.16f },
            new() { from = HumanBodyBones.RightLowerLeg, to = HumanBodyBones.RightFoot, radius = 0.16f },
        };

        /// <summary>Puts every particle back on the animated pose (teleports, editor stills).</summary>
        public void ResetPose()
        {
            if (!ready) Build();
            foreach (var ch in chains)
            {
                for (int i = 0; i < ch.bones.Length; i++) ch.x[i] = ch.xp[i] = Target(ch, i);
                ch.x[^1] = ch.xp[^1] = Target(ch, ch.bones.Length);
            }
        }

        void LateUpdate() => Step(Time.deltaTime);

        // animated (rest-relative) position of particle i: bones keep their bind local rotation under the chest
        static Vector3 Target(Chain ch, int i) => i < ch.bones.Length ? ch.bones[i].position : ch.bones[^1].TransformPoint(ch.tailLocal);

        public void Step(float dt)
        {
            if (!ready || dt <= 0f) return;
            dt = Mathf.Min(dt, 1f / 20f);
            t += dt;
            // restore the animated local pose first (the previous frame's simulated rotations are still on the bones)
            foreach (var ch in chains)
                foreach (var b in ch.bones) b.localRotation = RestLocal(b);
            Vector3 wind = new Vector3(Mathf.Sin(t * 0.7f) * 0.6f + Mathf.Sin(t * 1.9f) * 0.3f, 0, Mathf.Cos(t * 0.5f) * 0.4f) * windStrength;
            var caps = Capsules();
            foreach (var ch in chains)
            {
                ch.x[0] = ch.xp[0] = ch.bones[0].position;                 // pinned under the chest
                for (int i = 1; i < ch.x.Length; i++)
                {
                    Vector3 v = (ch.x[i] - ch.xp[i]) * damping;
                    ch.xp[i] = ch.x[i];
                    float k = i == 1 ? rootStiffness : Mathf.Lerp(stiffness, hemStiffness, (i - 2f) / Mathf.Max(1f, ch.x.Length - 3f));
                    ch.x[i] += v + (gravity + wind) * (dt * dt) + (Target(ch, i) - ch.x[i]) * k;
                }
            }
            for (int it = 0; it < iterations; it++)
            {
                foreach (var ch in chains)
                    for (int i = 1; i < ch.x.Length; i++)
                    {
                        Vector3 d = ch.x[i] - ch.x[i - 1]; float l = d.magnitude;
                        if (l > 1e-6f) ch.x[i] = ch.x[i - 1] + d / l * ch.len[i - 1];
                    }
                for (int c = 0; c + 1 < chains.Count; c++)       // soft width between neighbouring chains
                {
                    var A = chains[c]; var B = chains[c + 1];
                    int n = Mathf.Min(8, Mathf.Min(A.x.Length, B.x.Length));
                    for (int i = 1; i < n; i++)
                    {
                        Vector3 d = B.x[i] - A.x[i]; float l = d.magnitude, r = widthRest[c * 8 + i];
                        if (l < 1e-6f) continue;
                        float e = (l - Mathf.Clamp(l, r * 0.55f, r * 1.25f)) * 0.5f;
                        A.x[i] += d / l * e; B.x[i] -= d / l * e;
                    }
                }
                foreach (var ch in chains)
                    for (int i = 1; i < ch.x.Length; i++) ch.x[i] = Collide(ch.x[i], caps);
            }
            // write rotations parent -> child: each bone points at the next particle
            foreach (var ch in chains)
                for (int i = 0; i < ch.bones.Length; i++)
                {
                    var b = ch.bones[i];
                    Vector3 cur = (i + 1 < ch.bones.Length ? ch.bones[i + 1].position : b.TransformPoint(ch.tailLocal)) - b.position;
                    Vector3 want = ch.x[i + 1] - ch.x[i];
                    if (cur.sqrMagnitude > 1e-8f && want.sqrMagnitude > 1e-8f) b.rotation = Quaternion.FromToRotation(cur, want) * b.rotation;
                }
        }

        readonly Dictionary<Transform, Quaternion> rest = new();
        Quaternion RestLocal(Transform b)
        {
            if (!rest.TryGetValue(b, out var q)) rest[b] = q = b.localRotation;
            return q;
        }

        readonly List<(Vector3 a, Vector3 b, float r)> capList = new();
        List<(Vector3 a, Vector3 b, float r)> Capsules()
        {
            capList.Clear();
            if (an != null && an.isHuman)
                foreach (var c in body)
                {
                    var a = an.GetBoneTransform(c.from); var b = an.GetBoneTransform(c.to);
                    if (a && b) capList.Add((a.position, b.position, c.radius));
                }
            foreach (var e in extra)
                if (e.a) capList.Add((e.a.position, e.b ? e.b.position : e.a.position, e.radius));
            return capList;
        }

        Vector3 Collide(Vector3 p, List<(Vector3 a, Vector3 b, float r)> caps)
        {
            foreach (var (a, b, r) in caps)
            {
                Vector3 ab = b - a; float tt = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                Vector3 c = a + ab * tt, d = p - c; float l = d.magnitude, rr = r + collisionMargin;
                if (l < rr && l > 1e-6f) p = c + d / l * rr;
            }
            if (floor)
            {
                float y = transform.position.y + 0.02f;
                if (p.y < y) p.y = y;
            }
            return p;
        }
    }
}
