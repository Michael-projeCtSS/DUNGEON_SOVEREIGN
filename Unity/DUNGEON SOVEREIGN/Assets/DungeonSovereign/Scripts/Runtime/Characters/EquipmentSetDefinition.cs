using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>A modular equipment set for one archetype. <see cref="planned"/> lists every piece the set needs
    /// (slot, weapon kind, ID); <see cref="pieces"/> holds the items that already have a model. Pieces stay separate
    /// meshes: a set never bakes armour into a body.</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Equipment Set", fileName = "Set_")]
    public sealed class EquipmentSetDefinition : ScriptableObject
    {
        [Serializable]
        public struct PieceSpec
        {
            public string itemId;
            public EquipmentSlot slot;
            public WeaponKind weaponKind;
            public Handedness handedness;
            public AttachmentPoint equipPoint;
            public AttachmentPoint stowPoint;
            [TextArea] public string designNote;
        }

        [Serializable]
        public struct SetBonus
        {
            [Min(2)] public int piecesRequired;
            public List<StatValue> stats;
            public string descriptionPl;
        }

        public string setId = "set.unknown";
        public string displayNamePl = "";
        public ClassArchetype archetype;
        public List<CombatRole> roles = new();
        public ArmorWeight armorWeight = ArmorWeight.Plate;
        [TextArea] public string visualBrief = "";
        public List<PieceSpec> planned = new();
        public List<EquipmentDefinition> pieces = new();
        public List<SetBonus> bonuses = new();
        [Tooltip("PLANNED, TECHNICAL PLACEHOLDER, ART REVIEW REQUIRED, ACCEPT_ART (owner only).")]
        public string status = "PLANNED";
    }
}
