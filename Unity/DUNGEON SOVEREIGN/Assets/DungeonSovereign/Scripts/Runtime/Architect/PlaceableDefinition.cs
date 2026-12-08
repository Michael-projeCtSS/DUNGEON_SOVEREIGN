using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Placeable")]
    public class PlaceableDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public PlaceableKind kind;
        [Tooltip("Occupies its cell for movement (validator checks routes).")]
        public bool blocksCell;
        public int threat;
        public List<ResourceAmount> cost = new();
        public string prefabPath;
        public string requiresUnlock;
    }
}
