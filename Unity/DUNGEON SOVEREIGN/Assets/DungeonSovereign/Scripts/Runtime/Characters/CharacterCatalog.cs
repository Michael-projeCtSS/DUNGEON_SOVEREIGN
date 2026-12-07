using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>All character building blocks known to the game. Lookup by stable ID only (saves never hold refs).</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Character Catalog", fileName = "CharacterCatalog")]
    public sealed class CharacterCatalog : ScriptableObject
    {
        public RaceBaseDefinition[] races = new RaceBaseDefinition[0];
        public BodyVariantDefinition[] bodies = new BodyVariantDefinition[0];
        public AppearancePartDefinition[] parts = new AppearancePartDefinition[0];
        public EquipmentDefinition[] equipment = new EquipmentDefinition[0];

        public RaceBaseDefinition Race(string id) => Find(races, r => r.raceId == id);
        public BodyVariantDefinition Body(string id) => Find(bodies, b => b.bodyVariantId == id);
        public AppearancePartDefinition Part(string id) => Find(parts, p => p.partId == id);
        public EquipmentDefinition Item(string id) => Find(equipment, e => e.itemId == id);

        public List<BodyVariantDefinition> BodiesOf(string raceId)
        {
            var list = new List<BodyVariantDefinition>();
            foreach (var b in bodies)
                if (b != null && b.race != null && b.race.raceId == raceId && b.riggedPrefab != null) list.Add(b);
            return list;
        }

        public List<AppearancePartDefinition> PartsFor(BodyVariantDefinition body, AppearanceKind kind)
        {
            var list = new List<AppearancePartDefinition>();
            foreach (var p in parts)
                if (p != null && p.kind == kind && System.Array.IndexOf(p.compatibleBodies, body) >= 0) list.Add(p);
            return list;
        }

        public List<EquipmentDefinition> ItemsFor(BodyVariantDefinition body, EquipmentSlot slot)
        {
            var list = new List<EquipmentDefinition>();
            foreach (var e in equipment)
                if (e != null && e.slot == slot && System.Array.IndexOf(e.compatibleBodies, body) >= 0) list.Add(e);
            return list;
        }

        static T Find<T>(T[] items, System.Predicate<T> match) where T : Object
        {
            foreach (var i in items)
                if (i != null && match(i)) return i;
            return null;
        }
    }
}
