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
        public float stretching = 0.95f, bending = 0.12f, damping = 0.12f, friction = 0.4f;
        public Vector3 wind = new(0.4f, 0f, -1.2f);
        public float randomWind = 0.6f;
        public float worldVelocityScale = 0.6f, worldAccelerationScale = 0.8f;

        public Cloth Cloth { get; private set; }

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
            var to = cape.transform;
            float top = float.MinValue, bottom = float.MaxValue;
            var wy = new float[verts.Length];
            for (int i = 0; i < verts.Length; i++) { wy[i] = to.TransformPoint(verts[i]).y; top = Mathf.Max(top, wy[i]); bottom = Mathf.Min(bottom, wy[i]); }
            var co = new ClothSkinningCoefficient[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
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
                foreach (var c in CapeChain.DefaultBody())
                {
                    var a = an.GetBoneTransform(c.from); var b = an.GetBoneTransform(c.to);
                    if (!a || !b) continue;
                    var go = new GameObject($"ClothCol_{c.from}");
                    go.transform.SetParent(a, false);
                    var cc = go.AddComponent<CapsuleCollider>();
                    Vector3 lb = a.InverseTransformPoint(b.position);
                    float scale = a.lossyScale.x;
                    cc.direction = 1; cc.radius = c.radius / scale; cc.height = lb.magnitude + 2 * c.radius / scale;
                    go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, lb.normalized);
                    go.transform.localPosition = lb * 0.5f;
                    go.layer = 2;                                          // Ignore Raycast: cloth only
                    list.Add(cc);
                }
                Cloth.capsuleColliders = list.ToArray();
            }
        }
    }
}
