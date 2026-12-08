using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.World
{
    /// <summary>
    /// Identity of a legendary character: who they are, independent of what they currently do in the game.
    /// The same identity can be a lord, a boss, a commander, an ally, a prisoner or a faction leader over the campaign
    /// (CharacterRoleAssignment in WorldState); no duplicate characters per system.
    /// Names and lore are working drafts until the world bible is written (owner approval).
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/World/Legendary Character")]
    public class LegendaryCharacterDefinition : ScriptableObject
    {
        public string id;
        [Tooltip("Working archetype label (e.g. 'Król Śmierci'); not a final name.")]
        public string archetype;
        public string workingName;
        public string raceId;
        public string cultureId;
        public string factionId;
        [Tooltip("U08: side of the conflict (Alliance/Horde equivalent, Crypt Lords or an independent border lord); separate from the role.")]
        public ConflictSide side = ConflictSide.Unaligned;
        [Tooltip("U08: legendary characters are produced as complete authored models by default.")]
        public CharacterProductionCategory production = CharacterProductionCategory.UniqueFixed;
        [TextArea] public string summary;
        public List<string> personality = new();
        public List<string> goals = new();
        public List<string> beliefs = new();
        public List<string> signatureEquipment = new();
        public List<string> signatureAbilities = new();
        [Range(0, 10)] public int politicalWeight = 5;
        [Range(0, 10)] public int militaryWeight = 5;
        [Tooltip("Visual identity notes for concept art: silhouette, palette, aura, symbols.")]
        [TextArea] public string visualIdentity;
        [Tooltip("Boss definition used when the character fights as a boss (Architect BossDefinition.id).")]
        public string bossDefinitionId;
        public string domainId;
        public bool conceptApproved;
    }
}
