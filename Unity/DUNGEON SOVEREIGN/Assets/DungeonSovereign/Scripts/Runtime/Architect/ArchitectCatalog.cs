using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    /// <summary>Every definition the Dungeon Architect can offer. Layout state refers to entries by id only.</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Catalog")]
    public class ArchitectCatalog : ScriptableObject
    {
        public List<RoomTemplateDefinition> rooms = new();
        public List<SpecializationDefinition> specializations = new();
        public List<SynergyDefinition> synergies = new();
        public List<UnitDefinition> units = new();
        public List<AbilityDefinition> abilities = new();
        public List<BossDefinition> bosses = new();
        public List<PlaceableDefinition> placeables = new();
        public List<CultureDefinition> cultures = new();
        public List<LootTableDefinition> lootTables = new();

        public RoomTemplateDefinition Room(string id) => Find(rooms, id, r => r.id);
        public SpecializationDefinition Specialization(string id) => Find(specializations, id, r => r.id);
        public SynergyDefinition Synergy(string id) => Find(synergies, id, r => r.id);
        public UnitDefinition Unit(string id) => Find(units, id, r => r.id);
        public AbilityDefinition Ability(string id) => Find(abilities, id, r => r.id);
        public BossDefinition Boss(string id) => Find(bosses, id, r => r.id);
        public PlaceableDefinition Placeable(string id) => Find(placeables, id, r => r.id);
        public CultureDefinition Culture(string id) => Find(cultures, id, r => r.id);

        static T Find<T>(List<T> list, string id, System.Func<T, string> key) where T : Object
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var x in list) if (x != null && key(x) == id) return x;
            return null;
        }
    }
}
