using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Architect/Synergy")]
    public class SynergyDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public List<RoomRequirement> rooms = new();
        public SynergyRelation relation = SynergyRelation.Connected;
        [Tooltip("WithinDistance: max centre distance in cells.")]
        public float maxDistance = 6;
        [Tooltip("Connected: number of corridor rooms a link may pass through.")]
        public int maxCorridorHops = 2;
        public bool requireSameCulture;
        public string requiredLordId;
        public string requiredTechId;
        public List<ResourceAmount> requiredResources = new();
        public List<GameEffect> effects = new();
        [Tooltip("Disjoint matches counted; beyond this they add nothing.")]
        public int maxStacks = 1;
        [Tooltip("Strength of the k-th stack = diminishing^k.")]
        [Range(0, 1)] public float diminishing = 0.5f;
        [Tooltip("Only the highest-priority active synergy of a group stays active.")]
        public string exclusiveGroup;
        public int priority;
        public int threatCost = 1;
        public List<ResourceAmount> upkeep = new();
        public List<CounterplayDefinition> counters = new();
        [Tooltip("A multi-room complex (e.g. necropolis) rather than a pair bonus.")]
        public bool isComplex;
    }
}
