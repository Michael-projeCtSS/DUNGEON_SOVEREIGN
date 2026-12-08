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

        [Header("U07F · modular sets, loot and best-in-slot")]
        public ArmorWeight armorWeight = ArmorWeight.None;
        public WeaponKind weaponKind = WeaponKind.None;
        public Handedness handedness = Handedness.None;
        public ItemRarity rarity = ItemRarity.Common;
        [Min(0)] public int itemLevel = 1;
        public System.Collections.Generic.List<StatValue> stats = new System.Collections.Generic.List<StatValue>();
        [Tooltip("EquipmentSetDefinition.setId this piece belongs to, empty if none.")]
        public string setId = "";
        [Tooltip("Socket used while wielded. None keeps the U02 bind-space fit on `bone`.")]
        public AttachmentPoint equipPoint = AttachmentPoint.None;
        [Tooltip("Socket used while stowed (sheathed sword, bow on the back).")]
        public AttachmentPoint stowPoint = AttachmentPoint.None;
        [Tooltip("Empty means any archetype may use it.")]
        public System.Collections.Generic.List<ClassArchetype> archetypes = new System.Collections.Generic.List<ClassArchetype>();

        public float Stat(StatId id)
        {
            float v = 0f;
            foreach (var s in stats) if (s.stat == id) v += s.value;
            return v;
        }
    }
}
