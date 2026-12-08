using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>How much one specialization values each stat. Simulated heroes rank loot with this to chase
    /// best-in-slot items; the weights are data so balancing never touches code.</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Stat Weights", fileName = "Weights_")]
    public sealed class StatWeightsDefinition : ScriptableObject
    {
        public string specId = "spec.unknown";
        public ClassArchetype archetype;
        public CombatRole role;
        public ArmorWeight preferredArmor = ArmorWeight.Plate;
        public List<StatValue> weights = new();

        public float Weight(StatId id)
        {
            foreach (var w in weights) if (w.stat == id) return w.value;
            return 0f;
        }
    }

    public static class ItemScoring
    {
        /// <summary>Weighted stat sum. Armour that is not the spec's preferred weight scores half; items limited to other
        /// archetypes score nothing.</summary>
        public static float Score(EquipmentDefinition item, StatWeightsDefinition w)
        {
            if (item == null || w == null) return 0f;
            if (item.archetypes != null && item.archetypes.Count > 0 && !item.archetypes.Contains(w.archetype)) return 0f;
            float s = 0f;
            foreach (var v in item.stats) s += v.value * w.Weight(v.stat);
            if (item.armorWeight != ArmorWeight.None && item.armorWeight != w.preferredArmor) s *= 0.5f;
            return s;
        }

        /// <summary>Best item for a slot; ties go to the lower itemId so every machine picks the same one.</summary>
        public static EquipmentDefinition BestInSlot(IEnumerable<EquipmentDefinition> items, EquipmentSlot slot, StatWeightsDefinition w)
        {
            EquipmentDefinition best = null; float bestScore = float.NegativeInfinity;
            foreach (var it in items)
            {
                if (it == null || it.slot != slot) continue;
                float s = Score(it, w);
                if (s > bestScore || (Mathf.Approximately(s, bestScore) && best != null && string.CompareOrdinal(it.itemId, best.itemId) < 0))
                { best = it; bestScore = s; }
            }
            return best;
        }
    }
}
