using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    // Saved state of a dungeon built by the player. Plain [Serializable] data (JsonUtility), ids only, no scene
    // references: the Unity scene is a view rebuilt from this. Separated as the brief asks:
    //   template (RoomTemplateDefinition) → instance + upgrade data (RoomInstance) → architecture (resolved by
    //   LayoutGeometry, never stored) → content (PlacementInstance) → encounter configuration (MobGroup, BossInstance,
    //   ProgressionGraph) → expedition state (ExpeditionState, not part of the layout).

    public enum InstanceType { Dungeon, Raid }

    [Serializable]
    public class PlacementInstance
    {
        public string id;
        public string defId;
        [Tooltip("Room-local position in metres (template frame), so content follows room rotation.")]
        public Vector2 local;
        public float yaw;
    }

    [Serializable]
    public class RoomInstance
    {
        public string id;
        public string templateId;
        public Vector2Int origin;
        [Range(0, 3)] public int rotation;
        public int level = 1;
        public string specializationId;
        public string variantId = "standard";
        public string displayName;
        [Tooltip("Freeform (corridor) cells, template-local.")]
        public List<Vector2Int> customCells = new();
        [Tooltip("Entrances the player added (template-local).")]
        public List<DoorwaySpec> extraDoorways = new();
        [Tooltip("Template doorways the player walled up (template-local cell + side).")]
        public List<DoorwaySpec> disabledDoorways = new();
        public List<PlacementInstance> placements = new();
    }

    public enum Formation { Cluster, Line, Wedge, Ring, Guard }

    [Serializable]
    public class GroupMember
    {
        public string unitId;
        public int level = 1;
        public Vector2 offset;
    }

    [Serializable]
    public class MobGroup
    {
        public string id;
        public string roomId;
        public string label;
        public Vector2 local;
        public Formation formation;
        public List<GroupMember> members = new();
        public float aggroRadius = 6f;
        [Tooltip("Room-local patrol points; empty = stationary.")]
        public List<Vector2> patrol = new();
        public List<string> linkedGroups = new();
        public Condition reinforcementTrigger = new();
    }

    [Serializable]
    public class BossInstance
    {
        public string id;
        public string bossId;
        public string roomId;
        public Vector2 local;
        public float yaw;
        [Tooltip("Chosen abilities (subset of definition + unlocked); the mechanic budget caps them.")]
        public List<string> abilities = new();
        public string lootTableId;
    }

    public enum ConditionKind { Always, NodeDone, AllNodesDone, AnyNodeDone, MechanismActive, Never }

    [Serializable]
    public class Condition
    {
        public ConditionKind kind = ConditionKind.Always;
        public List<string> ids = new();
        public Condition() { }
        public Condition(ConditionKind k, params string[] ids) { kind = k; this.ids = new List<string>(ids); }
        public static Condition Always => new();
    }

    public enum NodeKind { Entrance, MobGroups, Elite, MiniBoss, Boss, Puzzle, Mechanism, Event, Wave, Defend, Ritual, Treasure, End }

    [Serializable]
    public class ProgressionNode
    {
        public string id;
        public NodeKind kind;
        public string roomId;
        public string label;
        [Tooltip("Must be completed for the dungeon to count as cleared.")]
        public bool required = true;
        public bool hidden;
        [Tooltip("Logical precondition (e.g. puzzle solved) besides being able to reach the room.")]
        public Condition unlock = new();
        public List<string> groupIds = new();
        [Tooltip("Several = council or simultaneous bosses (raid foundation).")]
        public List<string> bossIds = new();
        [Tooltip("Mechanism ids this node switches on when completed (levers, crystals, rituals).")]
        public List<string> activates = new();
        public bool isFinal;
    }

    /// <summary>Logical lock on a physical connection. A passage exists in the architecture; whether the party may use
    /// it is decided by the condition (a closed gate, a sealed door, a secret wall).</summary>
    [Serializable]
    public class PassageLock
    {
        public string id;
        public string roomA, roomB;
        public Condition condition = new();
        public DoorwayKind visual = DoorwayKind.Gate;
    }

    [Serializable]
    public class ProgressionGraph
    {
        public List<ProgressionNode> nodes = new();
        public List<PassageLock> locks = new();
    }

    [Serializable]
    public class ChannelLink
    {
        public string roomA, roomB;
        public string kind = "soul_channel";
    }

    [Serializable]
    public class RaidWing
    {
        public string id;
        public string label;
        public List<string> roomIds = new();
    }

    public enum DifficultyProfile { Normal, Heroic, Mythic }

    [Serializable]
    public class DifficultyOffer
    {
        public DifficultyProfile profile;
        public bool unlocked;
        public bool offered;
    }

    [Serializable]
    public class LootAssignment
    {
        public string nodeId;
        public string lootTableId;
    }

    [Serializable]
    public class DungeonLayout
    {
        public string id = "dungeon_001";
        public string displayName = "Nowy loch";
        public string cultureId = "crypt";
        public string ownerLordId = "player";
        public InstanceType instanceType = InstanceType.Dungeon;
        [Tooltip("Party size the dungeon is designed for (5 = standard group; raids later).")]
        public int partySize = 5;
        public int threatBudget = 60;
        [Tooltip("How many synergies may be active at once (grows with the lord's power).")]
        public int synergyLimit = 4;
        public List<string> technologies = new();
        public List<ResourceAmount> resources = new();
        public List<RoomInstance> rooms = new();
        public List<ChannelLink> channels = new();
        public List<MobGroup> groups = new();
        public List<BossInstance> bosses = new();
        public ProgressionGraph progression = new();
        public List<RaidWing> wings = new();
        public List<DifficultyOffer> difficulties = new() { new DifficultyOffer { profile = DifficultyProfile.Normal, unlocked = true, offered = true } };
        public List<LootAssignment> loot = new();

        public RoomInstance Room(string id) => rooms.Find(r => r.id == id);
        public ProgressionNode Node(string id) => progression.nodes.Find(n => n.id == id);
        public MobGroup Group(string id) => groups.Find(g => g.id == id);
        public BossInstance Boss(string id) => bosses.Find(b => b.id == id);
    }

    /// <summary>Runtime state of one expedition (not saved with the layout).</summary>
    [Serializable]
    public class ExpeditionState
    {
        public List<string> completedNodes = new();
        public List<string> activeMechanisms = new();
        public string currentRoomId;
        public float elapsed;
    }
}
