using System;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>A skin texture option for one body variant (texture swap, not a separate model).</summary>
    [Serializable]
    public struct SkinToneOption
    {
        public string id;
        public string displayNamePl;
        public Texture2D baseMap;
    }

    /// <summary>
    /// One rigged body of a race: sex and build. Holds the skinned prefab (neutral body, no hair or equipment),
    /// skin options and face blend shapes. Appearance parts and equipment attach to this body's skeleton.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Body Variant", fileName = "Body_")]
    public sealed class BodyVariantDefinition : ScriptableObject
    {
        [Tooltip("Stable ID, e.g. body.orc.male.")]
        public string bodyVariantId = "body.unknown";
        public RaceBaseDefinition race;
        public BodySex sex = BodySex.Male;
        public AnatomyFamily anatomyFamily = AnatomyFamily.Humanoid;
        [Min(0.3f)] public float heightMeters = 1.85f;
        public string assetId = "";
        public int assetVersion = 1;

        [Tooltip("Skinned body prefab with Animator (and LODGroup when available).")]
        public GameObject riggedPrefab;

        [Tooltip("Unity Humanoid avatar is valid for this body (clips retarget). False for beast rigs.")]
        public bool humanoid;

        public SkinToneOption[] skinTones = new SkinToneOption[0];

        [Tooltip("Blend shape names usable as face variants (weight 0..100).")]
        public string[] faceBlendShapes = new string[0];

        public bool rigReady;
        public bool ownerApproved;
        [TextArea(2, 6)] public string productionNotes = "";
    }
}
