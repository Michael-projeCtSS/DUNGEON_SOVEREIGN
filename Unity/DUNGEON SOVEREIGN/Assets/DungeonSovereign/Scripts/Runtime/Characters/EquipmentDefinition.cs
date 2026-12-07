using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// One equipment model for one slot. Rigid items follow a single bone; skinned items carry weights for the
    /// shared skeleton and are re-bound to the wearer at runtime. Items are fitted per body (bind space).
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Equipment", fileName = "Item_")]
    public sealed class EquipmentDefinition : ScriptableObject
    {
        [Tooltip("Stable ID, e.g. item.orc.chest.t3.")]
        public string itemId = "item.unknown";
        public string displayNamePl = "";
        public EquipmentSlot slot = EquipmentSlot.Chest;
        [Range(1, 4)] public int tier = 1;
        public AttachmentMode attachment = AttachmentMode.RigidBone;
        [Tooltip("Driving bone for rigid items.")]
        public HumanBodyBones bone = HumanBodyBones.Chest;
        public GameObject prefab;
        [Tooltip("Optional mirrored mesh for paired slots (right pauldron).")]
        public GameObject mirroredPrefab;
        public HumanBodyBones mirroredBone = HumanBodyBones.RightUpperArm;
        public BodyVariantDefinition[] compatibleBodies = new BodyVariantDefinition[0];
        [Tooltip("Appearance regions hidden while worn (helmet hides hair).")]
        public BodyCoverage covers = BodyCoverage.None;
        public string assetId = "";
    }
}
