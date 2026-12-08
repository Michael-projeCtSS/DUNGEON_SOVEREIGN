using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    // Content definitions (what the game offers). Layout state refers to them only by id. Numbers are working values
    // for balancing, not design commitments.

    [Serializable]
    public class RoomTier
    {
        public int level = 2;
        public string label;
        [Tooltip("Wings, niches and platforms added by this tier (template-local cells).")]
        public List<CellSpec> extraCells = new();
        public List<DoorwaySpec> extraDoorways = new();
        public int unitSlots, trapSlots, decorSlots;
        public List<GameEffect> unlocks = new();
        public List<ResourceAmount> cost = new();
    }

    public enum SynergyRelation { Adjacent, Connected, Channel, WithinDistance, Anywhere }

    [Serializable]
    public class RoomRequirement
    {
        public string roomType;
        public int count = 1;
        public int minLevel = 1;
        public string specializationId;
        public RoomRequirement() { }
        public RoomRequirement(string type, int count = 1, int minLevel = 1, string spec = null) { roomType = type; this.count = count; this.minLevel = minLevel; specializationId = spec; }
    }

    public enum CounterKind { DestroyObject, InterruptRitual, DisableDevice, KillUnit, BreakLink }

    [Serializable]
    public class CounterplayDefinition
    {
        public CounterKind kind;
        public string targetId;
        public string label;
    }

    public enum UnitRole { Warrior, Guard, Mage, Healer, Ranged, Assassin, Summoner, Elite, Beast, Support }
    public enum AnatomyFamily { StandardHumanoid, HeavyHumanoid, ShortHumanoid, SlenderHumanoid, HunchedHumanoid, BeastHumanoid }

    public enum AbilityFamily
    {
        BasicAttack, Cleave, ConeAoE, AreaSpell, Summon, Curse, Debuff, Buff, CrowdControl, Dodgeable, Interruptible,
        DestroyObject, Reposition, Ritual, Resurrection, Transformation, Enrage, Environmental,
    }

    public enum PhaseTrigger { Start, HealthBelow, TimeElapsed, ObjectDestroyed, UnitDied, RitualCompleted, RoomState, PartyBehaviour, SynergyActive, LordIntervention }

    [Serializable]
    public class BossPhase
    {
        public string name;
        public PhaseTrigger trigger;
        public float value;
        public string targetId;
        public List<string> abilities = new();
    }

    public enum TargetPreference { Threat, LowestHealth, Healer, Caster, Random, Farthest }

    public enum PlaceableKind { Trap, Decoration, Obstacle, Mechanism, Crystal, RitualCircle, Treasure }

    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    [Serializable]
    public class LootEntry
    {
        public string itemId;
        public Rarity rarity;
        [Range(0, 1)] public float dropChance = 0.1f;
        public List<string> classTags = new();
        public bool bestInSlotCandidate;
    }

}
