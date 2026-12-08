using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Specialization")]
    public class SpecializationDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public string roomType;
        public int minLevel = 2;
        public List<GameEffect> unlocks = new();
        public List<ResourceAmount> upkeep = new();
        [Tooltip("Specializations that cannot be active in directly connected rooms (e.g. plague next to a sanctuary of life).")]
        public List<string> conflictsWith = new();
    }
}
