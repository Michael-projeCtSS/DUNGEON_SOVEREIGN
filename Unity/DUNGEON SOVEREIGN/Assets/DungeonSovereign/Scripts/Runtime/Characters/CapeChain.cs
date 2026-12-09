using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Cape V3, option A (U09 animation correction): physical bone-chain cloth for capes rigged as parallel chains
    /// Cape_C{chain}_{segment}. Replaces CapeSpring's pull toward a chest-locked pose (the "glued cape" rejected by the
    /// owner) with local behaviour only:
    ///  - fixed-rate substeps (frame-rate independent), gravity, air drag, gusting wind that pushes against the velocity;
    ///  - inextensible segments, a bending constraint relative to the previous simulated segment (the cloth keeps its
    ///    drape shape but swings, lags and settles as a whole), only the first segment is held on the back;
    ///  - width constraints between neighbouring chains on every row (the sheet neither stretches nor collapses);
    ///  - body capsules from humanoid bones, floor and extra colliders.
    /// Runs in LateUpdate after the Animator and the weapon grip.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class CapeChain : MonoBehaviour
    {
        [Serializable]
        public struct ExtraCollider
        {
            public Transform a, b;      // capsule ends (b = null: sphere at a)
            public float radius;
        }

        public string chainPrefix = "Cape_C";
        [Tooltip("Simulation rate (Hz); substeps per frame follow from the frame time.")]
        public float rate = 90f;
        [Tooltip("Hold of the first segment on the back (fraction corrected per second).")]
        public float rootHold = 90f;
        [Tooltip("Bending stiffness per second at the top / at the hem (keeps the drape shape relative to the segment above).")]
        public float bendTop = 36f, bendHem = 10f;
        [Tooltip("Air drag per second (velocity loss).")]
        public float drag = 4.0f;
        [Tooltip("Share of the root's world motion carried by the whole cloth (0 = pure lag, 1 = rigid).")]
        [Range(0f, 1f)] public float inertia = 0.35f;
        [Tooltip("Largest swing of a segment away from its rest drape (degrees): heavy cloth never flies horizontal.")]
        public float maxSwing = 42f;
        public Vector3 gravity = new(0, -9.81f, 0);
        public Vector3 windDirection = new(0.3f, 0f, -1f);
        public float windSpeed = 0.8f;              // m/s, with gusts
        public float windResponse = 0.22f;           // how strongly the cloth follows the air velocity (1/s)
        public float collisionMargin = 0.03f;
        public int iterations = 3;
        public bool floor = true;
        public List<CapeSpring.BodyCapsule> body = new();
        public List<ExtraCollider> extra = new();

        sealed class Chain
        {
            public Transform[] bones;
            public Vector3[] x, xp;            // particles: heads of every bone + tail of the last
            public float[] len;
            public Vector3[] restDirChest;     // rest direction of every segment in the chest frame
            public Vector3[] restW;            // ... in world space for the current substep
            public Vector3 tailLocal;
        }

        readonly List<Chain> chains = new();
        Animator an;
        Transform chest;
        float[,] width;
        Vector3 lastRoot;
        float acc, t;
        bool ready;

        void Awake() => Build();
        void OnEnable() { if (ready) ResetPose(); }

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
                chest ??= bones[0].parent;
                var ch = new Chain { bones = bones, x = new Vector3[bones.Length + 1], xp = new Vector3[bones.Length + 1],
                                     len = new float[bones.Length], restDirChest = new Vector3[bones.Length], restW = new Vector3[bones.Length] };
                var last = bones[^1];
                ch.tailLocal = last.InverseTransformPoint(last.position + (last.position - bones[^2].position));
                for (int i = 0; i < bones.Length; i++) ch.x[i] = bones[i].position;
                ch.x[^1] = last.TransformPoint(ch.tailLocal);
                for (int i = 0; i < bones.Length; i++)
                {
                    Vector3 d = ch.x[i + 1] - ch.x[i];
                    ch.len[i] = d.magnitude;
                    ch.restDirChest[i] = chest.InverseTransformDirection(d.normalized);
                }
                Array.Copy(ch.x, ch.xp, ch.x.Length);
                chains.Add(ch);
            }
            int rows = 0;
            foreach (var ch in chains) rows = Mathf.Max(rows, ch.x.Length);
            width = new float[Mathf.Max(0, chains.Count - 1), rows];
            for (int c = 0; c + 1 < chains.Count; c++)
                for (int i = 0; i < Mathf.Min(chains[c].x.Length, chains[c + 1].x.Length); i++)
                    width[c, i] = Vector3.Distance(chains[c].x[i], chains[c + 1].x[i]);
            if (body.Count == 0) body = DefaultBody();
            foreach (var ch in chains) foreach (var b in ch.bones) RestLocal(b);
            ready = chains.Count > 0 && chest;
            lastRoot = chest ? chest.position : transform.position;
        }

        /// <summary>Body capsules for a heavy armoured humanoid; the back capsule keeps the cape off the spine.</summary>
        public static List<CapeSpring.BodyCapsule> DefaultBody() => new()
        {
            new() { from = HumanBodyBones.Hips, to = HumanBodyBones.Spine, radius = 0.30f },
            new() { from = HumanBodyBones.Spine, to = HumanBodyBones.Chest, radius = 0.32f },
            new() { from = HumanBodyBones.Chest, to = HumanBodyBones.Neck, radius = 0.30f },
            new() { from = HumanBodyBones.LeftUpperLeg, to = HumanBodyBones.LeftLowerLeg, radius = 0.19f },
            new() { from = HumanBodyBones.RightUpperLeg, to = HumanBodyBones.RightLowerLeg, radius = 0.19f },
            new() { from = HumanBodyBones.LeftLowerLeg, to = HumanBodyBones.LeftFoot, radius = 0.15f },
            new() { from = HumanBodyBones.RightLowerLeg, to = HumanBodyBones.RightFoot, radius = 0.15f },
        };

        /// <summary>Puts every particle on the animated rest drape (teleports, editor stills).</summary>
        public void ResetPose()
        {
            if (!ready) Build();
            if (!ready) return;
            foreach (var ch in chains)
            {
                foreach (var b in ch.bones) b.localRotation = RestLocal(b);
                for (int i = 0; i < ch.bones.Length; i++) ch.x[i] = ch.bones[i].position;
                ch.x[^1] = ch.bones[^1].TransformPoint(ch.tailLocal);
                Array.Copy(ch.x, ch.xp, ch.x.Length);
            }
            lastRoot = chest.position;
            acc = 0;
        }

        void LateUpdate() => Step(Time.deltaTime);

        public void Step(float dt)
        {
            if (!ready || dt <= 0f) return;
            dt = Mathf.Min(dt, 0.1f);
            foreach (var ch in chains)
                foreach (var b in ch.bones) b.localRotation = RestLocal(b);
            // inertia: carry a share of the root motion of this frame into every free particle
            Vector3 rootMove = chest.position - lastRoot; lastRoot = chest.position;
            if (rootMove.sqrMagnitude > 4f) { ResetPose(); return; }              // teleport
            if (inertia > 0f)
                foreach (var ch in chains)
                    for (int i = 1; i < ch.x.Length; i++) { ch.x[i] += rootMove * inertia; ch.xp[i] += rootMove * inertia; }

            float h = 1f / Mathf.Max(30f, rate);
            acc += dt;
            int steps = 0;
            var caps = Capsules();
            while (acc >= h && steps < 12) { Sub(h, caps); acc -= h; steps++; }
            if (steps == 12) acc = 0;
            Write();
        }

        void Sub(float h, List<(Vector3 a, Vector3 b, float r)> caps)
        {
            t += h;
            float gust = 0.65f + 0.35f * Mathf.Sin(t * 0.9f) + 0.2f * Mathf.Sin(t * 2.3f + 1.3f);
            Vector3 air = windDirection.sqrMagnitude > 0 ? windDirection.normalized * windSpeed * gust : Vector3.zero;
            float keep = Mathf.Exp(-drag * h);
            foreach (var ch in chains)
            {
                for (int i = 0; i < ch.restW.Length; i++) ch.restW[i] = chest.TransformDirection(ch.restDirChest[i]);
                ch.x[0] = ch.xp[0] = ch.bones[0].position;
                for (int i = 1; i < ch.x.Length; i++)
                {
                    Vector3 v = (ch.x[i] - ch.xp[i]) / h;
                    v = v * keep + (gravity + (air - v) * windResponse) * h;
                    ch.xp[i] = ch.x[i];
                    ch.x[i] += v * h;
                }
            }
            for (int it = 0; it < iterations; it++)
            {
                foreach (var ch in chains)
                {
                    int n = ch.bones.Length;
                    for (int i = 0; i < n; i++)
                    {
                        // bending: segment i toward its rest direction relative to segment i-1 (first: relative to the chest)
                        Vector3 restI = ch.restW[i];
                        Vector3 want = restI;
                        if (i > 0)
                        {
                            Vector3 prevNow = ch.x[i] - ch.x[i - 1];
                            if (prevNow.sqrMagnitude > 1e-10f)
                                want = Quaternion.FromToRotation(ch.restW[i - 1], prevNow) * restI;
                        }
                        float k = i == 0 ? rootHold : Mathf.Lerp(bendTop, bendHem, (i - 1f) / Mathf.Max(1f, n - 2f));
                        float a = 1f - Mathf.Exp(-k * h / iterations);
                        Vector3 target = ch.x[i] + want * ch.len[i];
                        ch.x[i + 1] += (target - ch.x[i + 1]) * a;
                        // swing limit against the rest drape in the chest frame
                        Vector3 seg = ch.x[i + 1] - ch.x[i];
                        float ang = Vector3.Angle(seg, restI);
                        if (ang > maxSwing && seg.sqrMagnitude > 1e-10f)
                            ch.x[i + 1] = ch.x[i] + Vector3.Slerp(restI, seg.normalized, maxSwing / ang) * seg.magnitude;
                        // inextensible
                        Vector3 d = ch.x[i + 1] - ch.x[i]; float l = d.magnitude;
                        if (l > 1e-6f) ch.x[i + 1] = ch.x[i] + d / l * ch.len[i];
                    }
                }
                for (int c = 0; c + 1 < chains.Count; c++)
                {
                    var A = chains[c]; var B = chains[c + 1];
                    int n = Mathf.Min(A.x.Length, B.x.Length);
                    for (int i = 1; i < n; i++)
                    {
                        Vector3 d = B.x[i] - A.x[i]; float l = d.magnitude, r = width[c, i];
                        if (l < 1e-6f) continue;
                        float e = (l - Mathf.Clamp(l, r * 0.7f, r * 1.08f)) * 0.5f;
                        A.x[i] += d / l * e; B.x[i] -= d / l * e;
                    }
                }
                foreach (var ch in chains)
                    for (int i = 1; i < ch.x.Length; i++) ch.x[i] = Collide(ch.x[i], caps);
            }
        }

        void Write()
        {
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
