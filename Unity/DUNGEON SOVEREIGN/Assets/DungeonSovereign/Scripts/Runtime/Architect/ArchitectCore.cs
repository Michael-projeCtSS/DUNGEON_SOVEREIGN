using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    /// <summary>Grid directions. N = +Z (the U04 standard), clockwise seen from above.</summary>
    public enum Dir { N = 0, E = 1, S = 2, W = 3 }

    public enum CellKind { Floor = 0, Raised = 1, Chasm = 2, Bridge = 3 }

    public enum DoorwayKind { Open = 0, Door = 1, Gate = 2, Secret = 3, Portal = 4 }

    public enum RoomFamily { Combat, Ritual, Economy, Special, Connector }

    /// <summary>What a definition or synergy unlocks. Kept as data so new kinds do not need new classes.</summary>
    public enum EffectKind
    {
        UnlockUnit, UnlockElite, BossAbility, BossPhase, Reinforcements, Mechanic, Upgrade,
        ResourceProduction, UniqueItem, Hazard, UnitSlots, TrapSlots, StatModifier,
    }

    public enum EffectScope { Rooms, Dungeon }

    [Serializable]
    public struct ResourceAmount
    {
        public string resource;
        public int amount;
        public ResourceAmount(string r, int a) { resource = r; amount = a; }
        public override string ToString() => $"{amount} {resource}";
    }

    [Serializable]
    public class GameEffect
    {
        public EffectKind kind;
        public string id;
        public float amount = 1f;
        public EffectScope scope = EffectScope.Rooms;
        public string label;

        public GameEffect() { }
        public GameEffect(EffectKind k, string id, float amount = 1f, EffectScope scope = EffectScope.Rooms, string label = null)
        { kind = k; this.id = id; this.amount = amount; this.scope = scope; this.label = label; }
        public string Key => $"{kind}:{id}";
    }

    [Serializable]
    public class CellSpec
    {
        public Vector2Int cell;
        public CellKind kind;
        public CellSpec() { }
        public CellSpec(int x, int z, CellKind k = CellKind.Floor) { cell = new Vector2Int(x, z); kind = k; }
        public bool Walkable => kind != CellKind.Chasm;
    }

    /// <summary>A connection point on one boundary edge of a cell. The view merges two neighbouring open edges into
    /// one U04 PASSAGE (3.0 m opening); a lone open edge becomes an arch.</summary>
    [Serializable]
    public class DoorwaySpec
    {
        public Vector2Int cell;
        public Dir side;
        public DoorwayKind kind;
        public DoorwaySpec() { }
        public DoorwaySpec(int x, int z, Dir side, DoorwayKind kind = DoorwayKind.Open) { cell = new Vector2Int(x, z); this.side = side; this.kind = kind; }
    }

    public static class GridMath
    {
        public const float Cell = 2f;
        public const float LevelHeight = 1.2f;      // FLOOR_RAISED / STAIRS standard (docs/ENVIRONMENT.md)

        static readonly Vector2Int[] Steps = { new(0, 1), new(1, 0), new(0, -1), new(-1, 0) };

        public static Vector2Int Step(Dir d) => Steps[(int)d];
        /// <summary>Direction along a wall facing d (clockwise tangent): N → +X, E → −Z, S → −X, W → +Z.</summary>
        public static Vector2Int Tangent(Dir d) => Steps[((int)d + 1) & 3];
        public static Dir Opposite(Dir d) => (Dir)(((int)d + 2) & 3);
        public static Dir Rotate(Dir d, int quarterTurns) => (Dir)((((int)d + quarterTurns) % 4 + 4) % 4);

        /// <summary>Rotate a template-local cell clockwise (N → E) by quarter turns.</summary>
        public static Vector2Int Rotate(Vector2Int c, int quarterTurns)
        {
            for (int i = 0, n = ((quarterTurns % 4) + 4) % 4; i < n; i++) c = new Vector2Int(c.y, -c.x);
            return c;
        }

        /// <summary>Rotate a template-local position in metres clockwise.</summary>
        public static Vector2 Rotate(Vector2 p, int quarterTurns)
        {
            for (int i = 0, n = ((quarterTurns % 4) + 4) % 4; i < n; i++) p = new Vector2(p.y, -p.x);
            return p;
        }

        public static Vector3 CellCenter(Vector2Int c, int level = 0) => new(c.x * Cell, level * LevelHeight, c.y * Cell);

        /// <summary>Centre of the edge between a cell and its neighbour in direction d (where U04 walls stand).</summary>
        public static Vector3 EdgeCenter(Vector2Int c, Dir d)
        {
            var s = Step(d);
            return new Vector3(c.x * Cell + s.x, 0, c.y * Cell + s.y);
        }

        /// <summary>Yaw of a U04 edge piece whose room side (+Z local) faces into cell c from its side d.</summary>
        public static float EdgeYawFacingInto(Dir d) => d switch { Dir.N => 180f, Dir.E => 270f, Dir.S => 0f, _ => 90f };

        public static Vector2Int WorldToCell(Vector3 p) => new(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.z / Cell));

        /// <summary>Stable undirected edge key.</summary>
        public static (Vector2Int, Dir) CanonicalEdge(Vector2Int c, Dir d)
            => d is Dir.N or Dir.E ? (c, d) : (c + Step(d), Opposite(d));
    }

    /// <summary>Deterministic short ids for layout objects.</summary>
    public static class LayoutIds
    {
        public static string Next(string prefix, IEnumerable<string> existing)
        {
            int max = 0;
            foreach (var e in existing)
                if (e != null && e.StartsWith(prefix + "_") && int.TryParse(e.Substring(prefix.Length + 1), out var n) && n > max) max = n;
            return $"{prefix}_{max + 1:D3}";
        }
    }
}
