using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Builds one hero from a <see cref="CharacterAppearance"/>: spawns the rigged body, swaps the skin texture,
    /// sets the face blend shape, attaches hair and equipment. Rigid meshes are authored in the body's bind space
    /// and parented to a bone through the bind pose; skinned items are re-bound to the body skeleton by bone name.
    /// Rebuilding never bakes a combination into a new asset.
    /// </summary>
    public sealed class CharacterInstance : MonoBehaviour
    {
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public CharacterCatalog catalog;
        public CharacterAppearance appearance = new CharacterAppearance();
        [Tooltip("Build on Start from the serialized appearance.")]
        public bool buildOnStart = true;

        public GameObject Body { get; private set; }
        public Animator Animator { get; private set; }
        public BodyVariantDefinition BodyDefinition { get; private set; }
        public IReadOnlyList<GameObject> Attachments => attachments;
        public event Action Rebuilt;

        readonly List<GameObject> attachments = new List<GameObject>();
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        SkinnedMeshRenderer[] bodyRenderers = new SkinnedMeshRenderer[0];
        MaterialPropertyBlock block;

        void Start()
        {
            if (buildOnStart && catalog != null && !string.IsNullOrEmpty(appearance.bodyVariantId)) Rebuild();
        }

        public void Apply(CharacterAppearance next)
        {
            appearance = next.Clone();
            Rebuild();
        }

        public void Rebuild()
        {
            block ??= new MaterialPropertyBlock();
            var body = catalog != null ? catalog.Body(appearance.bodyVariantId) : null;
            ClearAttachments();
            if (body == null || body.riggedPrefab == null)
            {
                DestroyBody();
                return;
            }
            if (Body == null || BodyDefinition != body) SpawnBody(body);
            ApplySkin(body);
            ApplyFace(body);

            var covered = BodyCoverage.None;
            foreach (var e in appearance.equipment)
            {
                var item = catalog.Item(e.itemId);
                if (item != null) covered |= item.covers;
            }
            var hairColor = PickColor(body.race.hairColors, appearance.hairColor, Color.white);
            AttachPart(appearance.hairId, (covered & BodyCoverage.Hair) == 0, hairColor);
            AttachPart(appearance.facialHairId, (covered & BodyCoverage.FacialHair) == 0, hairColor);
            foreach (var e in appearance.equipment) AttachItem(catalog.Item(e.itemId));
            Rebuilt?.Invoke();
        }

        void SpawnBody(BodyVariantDefinition body)
        {
            RuntimeAnimatorController controller = Animator != null ? Animator.runtimeAnimatorController : null;
            DestroyBody();
            BodyDefinition = body;
            Body = Instantiate(body.riggedPrefab, transform, false);
            Body.name = body.riggedPrefab.name;
            Animator = Body.GetComponentInChildren<Animator>();
            if (Animator != null && controller != null && Animator.runtimeAnimatorController == null)
                Animator.runtimeAnimatorController = controller;
            bodyRenderers = Body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Array.Sort(bodyRenderers, (a, b) => string.CompareOrdinal(a.name, b.name));   // LOD0 first
            bones.Clear();
            foreach (var t in Body.GetComponentsInChildren<Transform>(true))
                if (!bones.ContainsKey(t.name)) bones.Add(t.name, t);
        }

        void DestroyBody()
        {
            if (Body != null) DestroyNow(Body);
            Body = null;
            Animator = null;
            BodyDefinition = null;
            bodyRenderers = new SkinnedMeshRenderer[0];
            bones.Clear();
        }

        void ApplySkin(BodyVariantDefinition body)
        {
            Texture2D map = null;
            if (body.skinTones.Length > 0)
                map = body.skinTones[Mathf.Clamp(appearance.skinTone, 0, body.skinTones.Length - 1)].baseMap;
            foreach (var r in bodyRenderers)
            {
                r.GetPropertyBlock(block);
                if (map != null) block.SetTexture(BaseMapId, map);
                else block.Clear();
                r.SetPropertyBlock(block);
            }
        }

        void ApplyFace(BodyVariantDefinition body)
        {
            if (body.faceBlendShapes.Length == 0) return;
            foreach (var r in bodyRenderers)
            {
                var mesh = r.sharedMesh;
                for (int i = 0; i < body.faceBlendShapes.Length; i++)
                {
                    int index = mesh.GetBlendShapeIndex(body.faceBlendShapes[i]);
                    if (index >= 0) r.SetBlendShapeWeight(index, i == 0 ? appearance.faceVariant * 100f : 0f);
                }
            }
        }

        void AttachPart(string partId, bool visible, Color tint)
        {
            if (string.IsNullOrEmpty(partId) || !visible) return;
            var part = catalog.Part(partId);
            if (part == null || part.prefab == null) return;
            var go = AttachRigid(part.prefab, part.bone);
            if (go != null && part.tintWithHairColor) Tint(go, tint);
        }

        void AttachItem(EquipmentDefinition item)
        {
            if (item == null || item.prefab == null) return;
            if (item.equipPoint != AttachmentPoint.None) AttachToSocket(item.prefab, item.equipPoint);
            else if (item.attachment == AttachmentMode.Skinned) AttachSkinned(item.prefab);
            else AttachRigid(item.prefab, item.bone);
            if (item.mirroredPrefab != null)
            {
                if (item.equipPoint != AttachmentPoint.None) AttachToSocket(item.mirroredPrefab, AttachmentSockets.Mirror(item.equipPoint));
                else AttachRigid(item.mirroredPrefab, item.mirroredBone);
            }
        }

        /// <summary>U07F: weapons, shields and quivers modelled at their own grip origin attach to a named socket.</summary>
        GameObject AttachToSocket(GameObject prefab, AttachmentPoint point)
        {
            if (Body == null) return null;
            var sockets = Body.GetComponent<AttachmentSockets>();
            if (sockets == null) sockets = Body.AddComponent<AttachmentSockets>();
            var socket = sockets.Get(point, BoneOf);
            if (socket == null) return null;
            var go = Instantiate(prefab, socket, false);
            attachments.Add(go);
            return go;
        }

        public Transform BoneOf(HumanBodyBones humanBone)
        {
            var bone = Animator != null && Animator.isHuman ? Animator.GetBoneTransform(humanBone) : null;
            if (bone == null) bones.TryGetValue(HumanBoneName(humanBone), out bone);
            return bone;
        }

        /// <summary>Parent a bind-space mesh to a bone: rendererWorld = bone * bindpose (exact at bind pose).</summary>
        GameObject AttachRigid(GameObject prefab, HumanBodyBones humanBone)
        {
            var bone = Animator != null && Animator.isHuman ? Animator.GetBoneTransform(humanBone) : null;
            if (bone == null) bones.TryGetValue(HumanBoneName(humanBone), out bone);
            if (bone == null || bodyRenderers.Length == 0) return null;
            var skin = bodyRenderers[0];
            int index = Array.IndexOf(skin.bones, bone);
            Matrix4x4 bind = index >= 0 ? skin.sharedMesh.bindposes[index]
                                        : bone.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            var go = Instantiate(prefab, bone, false);
            var renderer = go.GetComponentInChildren<Renderer>();
            Matrix4x4 inner = renderer != null ? go.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix : Matrix4x4.identity;
            SetLocal(go.transform, bind * inner.inverse);
            attachments.Add(go);
            return go;
        }

        GameObject AttachSkinned(GameObject prefab)
        {
            var go = Instantiate(prefab, Body.transform, false);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mapped = new Transform[smr.bones.Length];
                for (int i = 0; i < mapped.Length; i++)
                    mapped[i] = smr.bones[i] != null && bones.TryGetValue(smr.bones[i].name, out var t) ? t : Body.transform;
                smr.bones = mapped;
                if (smr.rootBone != null && bones.TryGetValue(smr.rootBone.name, out var root)) smr.rootBone = root;
                if (bodyRenderers.Length > 0) smr.localBounds = bodyRenderers[0].localBounds;
                smr.transform.SetParent(go.transform, false);
            }
            // the item's own copy of the skeleton is no longer used
            var unused = new List<GameObject>();
            foreach (Transform child in go.transform)
                if (child.GetComponent<SkinnedMeshRenderer>() == null) unused.Add(child.gameObject);
            foreach (var u in unused) DestroyNow(u);
            attachments.Add(go);
            return go;
        }

        void Tint(GameObject go, Color color)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, color);
                r.SetPropertyBlock(block);
                block.Clear();
            }
        }

        void ClearAttachments()
        {
            foreach (var a in attachments)
                if (a != null) DestroyNow(a);
            attachments.Clear();
        }

        static void SetLocal(Transform t, Matrix4x4 m)
        {
            t.localPosition = m.GetColumn(3);
            t.localRotation = m.rotation;
            t.localScale = m.lossyScale;
        }

        static Color PickColor(Color[] colors, int index, Color fallback) =>
            colors == null || colors.Length == 0 ? fallback : colors[Mathf.Clamp(index, 0, colors.Length - 1)];

        /// <summary>Bone names used by the DS humanoid rig (tools/blender/u02_rig.py) for non-Humanoid bodies.</summary>
        public static string HumanBoneName(HumanBodyBones b) => b switch
        {
            HumanBodyBones.Hips => "Hips",
            HumanBodyBones.Spine => "Spine",
            HumanBodyBones.Chest => "Spine1",
            HumanBodyBones.UpperChest => "Spine2",
            HumanBodyBones.Neck => "Neck",
            HumanBodyBones.Head => "Head",
            HumanBodyBones.LeftShoulder => "LeftShoulder",
            HumanBodyBones.LeftUpperArm => "LeftArm",
            HumanBodyBones.LeftLowerArm => "LeftForeArm",
            HumanBodyBones.LeftHand => "LeftHand",
            HumanBodyBones.RightShoulder => "RightShoulder",
            HumanBodyBones.RightUpperArm => "RightArm",
            HumanBodyBones.RightLowerArm => "RightForeArm",
            HumanBodyBones.RightHand => "RightHand",
            HumanBodyBones.LeftUpperLeg => "LeftUpLeg",
            HumanBodyBones.LeftLowerLeg => "LeftLeg",
            HumanBodyBones.LeftFoot => "LeftFoot",
            HumanBodyBones.LeftToes => "LeftToeBase",
            HumanBodyBones.RightUpperLeg => "RightUpLeg",
            HumanBodyBones.RightLowerLeg => "RightLeg",
            HumanBodyBones.RightFoot => "RightFoot",
            HumanBodyBones.RightToes => "RightToeBase",
            _ => b.ToString(),
        };

        static void DestroyNow(GameObject go)
        {
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }
    }
}
