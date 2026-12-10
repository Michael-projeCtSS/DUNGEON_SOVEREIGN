using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Cape V3, option B (U09 animation correction): Unity's built-in Cloth (PhysX cloth, module com.unity.modules.cloth)
    /// on the cape's SkinnedMeshRenderer. The skinned cape (bones at rest under the chest) is the constraint origin: the top
    /// band is pinned (max distance 0), the rest may move up to maxDistance (growing toward the hem). Body capsules are
    /// CapsuleColliders created on humanoid bones at start. Set up at runtime because Cloth particles exist only once the
    /// component is initialised.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class CapeClothRig : MonoBehaviour
    {
        public SkinnedMeshRenderer cape;
        public float pinBand = 0.14f;          // metres below the top of the cape that stay on the shoulders
        public float maxDistance = 0.55f;      // free travel at the hem
        public bool armColliders = true;       // cloak worn with an open front: arms push the front panels aside
        public float upperArmRadius = 0.11f, foreArmRadius = 0.085f;
        public bool fitLimbs = true;           // shrink limb capsules so the resting cloth is never inside one
        public float limbClearance = 0.02f;
        public bool pinFromVertexColor = true; // mesh colour R = freedom (0 pinned .. 1 hem), authored by the fitting tool
        [HideInInspector] public float[] freedom; // the same values per cloth particle (welded unique positions, first-occurrence
                                                  // order), baked in the editor: runtime meshes are not readable
        [HideInInspector] public Vector3[] freedomPos; // mesh-space particle positions of the bake (order check)
        public float stretching = 0.95f, bending = 0.12f, damping = 0.12f, friction = 0.4f;
        public Vector3 wind = new(0.4f, 0f, -1.2f);
        public float randomWind = 0.6f;
        public float worldVelocityScale = 0.6f, worldAccelerationScale = 0.8f;

        public bool fitTorso = true;           // fit torso capsules to the resting cape (just inside it)
        public float torsoClearance = 0.03f;
        public float maxTorsoRadius = 0.7f;

        [Tooltip("Floor collision: Unity Cloth has no plane collider, so a large sphere under the root stands in for the floor (cape lying on the ground at Death instead of sinking).")]
        public bool groundCollision = true;
        public float groundRadius = 50f;
        public float groundOffset = 0.02f;     // metres above the root, so the hem rests on the floor, not in it
        [Tooltip("Scene capsules the cape also collides with (throne seat, pillars).")]
        public System.Collections.Generic.List<CapsuleCollider> extraCapsules = new();

        public Cloth Cloth { get; private set; }
        public float BakeOrderError { get; private set; } = -1f;   // max distance particle vs baked position at Setup

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector3.Distance(p, a + ab * t);
        }

        void Start() => Setup();

        public void Setup()
        {
            if (!cape) foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.name.Contains("Cape")) cape = r;
            if (!cape) return;
            Cloth = cape.GetComponent<Cloth>();
            if (!Cloth) Cloth = cape.gameObject.AddComponent<Cloth>();
            Cloth.stretchingStiffness = stretching; Cloth.bendingStiffness = bending; Cloth.damping = damping; Cloth.friction = friction;
            Cloth.externalAcceleration = wind; Cloth.randomAcceleration = Vector3.one * randomWind;
            Cloth.worldVelocityScale = worldVelocityScale; Cloth.worldAccelerationScale = worldAccelerationScale;
            Cloth.useGravity = true; Cloth.useTethers = true; Cloth.clothSolverFrequency = 180;

            var verts = Cloth.vertices;
            // before the first simulation step the particles are still the mesh vertices (renderer space); once simulated
            // they are reported in the root bone's space (U09 V4: wrong pin band when mixed up)
            var to = cape.transform;
            var wp = new Vector3[verts.Length];
            float top = float.MinValue, bottom = float.MaxValue;
            var wy = new float[verts.Length];
            for (int i = 0; i < verts.Length; i++) { wp[i] = to.TransformPoint(verts[i]); wy[i] = wp[i].y; top = Mathf.Max(top, wy[i]); bottom = Mathf.Min(bottom, wy[i]); }
            var co = new ClothSkinningCoefficient[verts.Length];
            var fr0 = pinFromVertexColor ? freedom : null;
            if (pinFromVertexColor && (fr0 == null || fr0.Length != verts.Length) && cape.sharedMesh.isReadable)
                fr0 = System.Array.ConvertAll(cape.sharedMesh.colors, c => c.r);
            bool useCol = fr0 != null && fr0.Length == verts.Length;
            BakeOrderError = -1f;
            if (useCol && freedomPos != null && freedomPos.Length == verts.Length)
            {
                BakeOrderError = 0f;
                for (int i = 0; i < verts.Length; i++) BakeOrderError = Mathf.Max(BakeOrderError, (verts[i] - freedomPos[i]).magnitude);
            }
            for (int i = 0; i < verts.Length; i++)
            {
                if (useCol)
                {
                    float fr = Mathf.Clamp01(fr0[i]);
                    co[i].maxDistance = fr < 0.005f ? 0f : Mathf.Lerp(0.03f, maxDistance, Mathf.Sqrt(fr));
                    co[i].collisionSphereDistance = 0.02f;
                    continue;
                }
                float below = top - wy[i];
                float f = Mathf.Clamp01((below - pinBand) / Mathf.Max(0.01f, top - bottom - pinBand));
                co[i].maxDistance = below <= pinBand ? 0f : Mathf.Lerp(0.04f, maxDistance, Mathf.Sqrt(f));
                co[i].collisionSphereDistance = 0.02f;
            }
            Cloth.coefficients = co;

            var an = GetComponent<Animator>();
            if (an && an.isHuman)
            {
                var list = new System.Collections.Generic.List<CapsuleCollider>();
                var caps = CapeChain.DefaultBody();
                if (armColliders)
                {
                    caps.Add(new() { from = HumanBodyBones.LeftUpperArm, to = HumanBodyBones.LeftLowerArm, radius = upperArmRadius });
                    caps.Add(new() { from = HumanBodyBones.RightUpperArm, to = HumanBodyBones.RightLowerArm, radius = upperArmRadius });
                    caps.Add(new() { from = HumanBodyBones.LeftLowerArm, to = HumanBodyBones.LeftHand, radius = foreArmRadius });
                    caps.Add(new() { from = HumanBodyBones.RightLowerArm, to = HumanBodyBones.RightHand, radius = foreArmRadius });
                }
                foreach (var c in caps)
                {
                    var a = an.GetBoneTransform(c.from); var b = an.GetBoneTransform(c.to);
                    if (!a || !b) continue;
                    var go = new GameObject($"ClothCol_{c.from}");
                    go.transform.SetParent(a, false);
                    var cc = go.AddComponent<CapsuleCollider>();
                    Vector3 lb = a.InverseTransformPoint(b.position);
                    float scale = a.lossyScale.x;
                    float r = c.radius;
                    if (fitTorso && (c.from == HumanBodyBones.Hips || c.from == HumanBodyBones.Spine || c.from == HumanBodyBones.Chest))
                    {
                        // a torso capsule must stay inside the resting cape: otherwise it pokes through the slightly free
                        // particles under the pinned band (U09 V4 test B)
                        float min = float.MaxValue;
                        for (int i = 0; i < wp.Length; i++)
                            if (co[i].maxDistance > 0f) min = Mathf.Min(min, SegDist(wp[i], a.position, b.position));
                        // grow or shrink: the capsule fills the armour volume under the cape (pushes cloth over bumps that
                        // move with the spine) but never reaches the resting cape
                        if (min < float.MaxValue) r = Mathf.Clamp(min - torsoClearance, 0.05f, maxTorsoRadius);
                    }
                    else if (fitLimbs)
                    {
                        // limb capsules may only shrink: a resting free particle inside a capsule is ejected every step
                        // and the solver explodes (U09 cape refit: open-front cloak panels hang beside the thighs and arms)
                        float min = float.MaxValue;
                        for (int i = 0; i < wp.Length; i++)
                            if (co[i].maxDistance > 0f) min = Mathf.Min(min, SegDist(wp[i], a.position, b.position));
                        if (min < float.MaxValue) r = Mathf.Clamp(Mathf.Min(r, min - limbClearance), 0.03f, r);
                    }
                    cc.direction = 1; cc.radius = r / scale; cc.height = lb.magnitude + 2 * r / scale;
                    go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, lb.normalized);
                    go.transform.localPosition = lb * 0.5f;
                    go.layer = 2;                                          // Ignore Raycast: cloth only
                    list.Add(cc);
                }
                foreach (var e in extraCapsules) if (e) list.Add(e);
                Cloth.capsuleColliders = list.ToArray();
            }
            if (groundCollision)
            {
                var gt = transform.Find("ClothGround");                           // Unity objects: no ?? / ?. (editor fake null)
                var g = gt != null ? gt.gameObject : new GameObject("ClothGround");
                g.transform.SetParent(transform, false);
                float sc = Mathf.Max(1e-4f, transform.lossyScale.y);
                g.transform.localPosition = Vector3.down * ((groundRadius - groundOffset) / sc);
                g.layer = 2;
                var sp = g.GetComponent<SphereCollider>(); if (sp == null) sp = g.AddComponent<SphereCollider>();
                sp.radius = groundRadius / sc; sp.isTrigger = false;                 // Cloth ignores trigger colliders; Ignore Raycast layer
                Cloth.sphereColliders = new[] { new ClothSphereColliderPair(sp) };
            }
        }
    }
}
