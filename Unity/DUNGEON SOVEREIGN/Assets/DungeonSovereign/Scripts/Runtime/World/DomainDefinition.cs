using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.World
{
    /// <summary>A lord's domain: their dungeons and raids, armies, unique rooms, research and synergies.
    /// Legendary lords really own dungeons and raids, built with the same Architect data as the player's.</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/World/Domain")]
    public class DomainDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public string lordCharacterId;
        public string cultureId;
        [TextArea] public string description;
        [Tooltip("Dungeon layouts (Architect save JSON) belonging to the domain; raids are layouts with InstanceType.Raid.")]
        public List<TextAsset> layouts = new();
        public List<string> unitFamilies = new();
        public List<string> uniqueRoomTemplates = new();
        public List<string> uniqueSynergies = new();
        public List<string> research = new();
        public List<string> subordinateBosses = new();
        public List<string> resources = new();
    }
}
