using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Room Template")]
    public class RoomTemplateDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public RoomFamily family;
        [Tooltip("Functional type used by synergies: crypt, sanctuary, boss_arena, corridor…")]
        public string roomType;
        public string cultureId = "crypt";
        [Tooltip("False = back-of-house room the expedition party does not enter.")]
        public bool heroAccessible = true;
        public bool isEntrance;
        [Tooltip("Corridor: the shape comes from the instance and every boundary edge may connect.")]
        public bool freeform;
        public List<CellSpec> cells = new();
        public List<DoorwaySpec> doorways = new();
        public List<RoomTier> tiers = new();
        public int unitSlots = 4, trapSlots = 2, decorSlots = 8;
        public int threat = 1;
        public List<ResourceAmount> cost = new();
        public List<ResourceAmount> upkeep = new();
        public List<string> variants = new() { "standard" };
        public List<string> specializations = new();
        public int specializationMinLevel = 2;
        public List<GameEffect> unlocks = new();

        public int MaxLevel => 1 + tiers.Count;
    }
}
