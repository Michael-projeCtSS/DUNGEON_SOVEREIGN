using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Loot Table")]
    public class LootTableDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public List<LootEntry> entries = new();
    }
}
