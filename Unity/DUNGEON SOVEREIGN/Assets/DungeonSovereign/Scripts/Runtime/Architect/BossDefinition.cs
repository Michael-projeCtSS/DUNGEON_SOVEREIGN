using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Boss")]
    public class BossDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [Tooltip("Legendary identity (LegendaryCharacterDefinition.id) when the boss is a named character; empty for ordinary bosses.")]
        public string characterId;
        public string raceId;
        public string familyId = "undead";
        public string classId;
        public int level = 10;
        public float health = 10000, power = 100, armor = 50;
        public List<string> equipment = new();
        public List<string> abilities = new();
        public List<string> talents = new();
        public TargetPreference targetPreference;
        public List<BossPhase> phases = new();
        public int mechanicBudget = 6;
        public int threat = 8;
        public string lootTableId;
        public float radius = 0.9f, height = 3f;
        public string prefabPath;
    }
}
