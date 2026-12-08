using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Unit")]
    public class UnitDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public string familyId = "undead";
        public UnitRole role;
        public AnatomyFamily anatomy;
        public int threat = 1;
        public float radius = 0.4f;
        public float height = 1.8f;
        [Tooltip("Prefab path under Assets/DungeonSovereign/Prefabs (visual stand-in until the unit is produced).")]
        public string prefabPath;
        [Tooltip("Empty = always available; otherwise an effect id (UnlockUnit/UnlockElite) that must be active.")]
        public string requiresUnlock;
        public List<string> abilities = new();
    }
}
