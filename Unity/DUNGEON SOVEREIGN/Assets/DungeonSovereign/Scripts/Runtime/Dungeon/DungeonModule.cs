using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Dungeon
{
    public enum ModuleCategory { Floor, Wall, Corner, Pilaster, Column, Arch, Passage, Portal, Door, Gate, Stairs, Dais, WallProp, Prop, Trap }

    /// <summary>
    /// One kit piece of the U04 crypt set. Standard: metres, grid cell 2 m, pivot at floor level, local +Z = room side.
    /// Floors/props/traps snap to cell centres, walls/passages/portals to cell edges, corners and pilasters to grid vertices.
    /// </summary>
    [ExecuteAlways]
    public sealed class DungeonModule : MonoBehaviour
    {
        public string assetId;
        public ModuleCategory category;
        [Tooltip("Cells spanned along local X and Z (walls: edges along X).")]
        public Vector2Int footprint = Vector2Int.one;
        [Tooltip("Hidden (shadows only) by the camera cutaway when it stands between the camera and the room.")]
        public bool occluder;

        public static readonly List<DungeonModule> Occluders = new List<DungeonModule>();

        void OnEnable() { if (occluder) Occluders.Add(this); }
        void OnDisable() { Occluders.Remove(this); }

        public bool IsEdgePiece => category is ModuleCategory.Wall or ModuleCategory.Passage or ModuleCategory.Portal
            or ModuleCategory.Arch or ModuleCategory.Door or ModuleCategory.Gate;
        public bool IsVertexPiece => category is ModuleCategory.Corner or ModuleCategory.Pilaster;
    }

    /// <summary>Grid rules shared by the editor builder, future player building and tests.</summary>
    public static class DungeonGrid
    {
        public const float Cell = 2f;

        /// <summary>Yaw snapped to 90 degrees.</summary>
        public static float SnapYaw(float yaw) => Mathf.Round(yaw / 90f) * 90f;

        /// <summary>Snap a pivot: an axis with an odd span sits on a cell centre (even metres), an even span on a cell
        /// edge (odd metres). Edge pieces sit on an edge across their thickness; vertex pieces on both odd axes.</summary>
        public static Vector3 Snap(Vector3 p, float yaw, ModuleCategory category, Vector2Int footprint)
        {
            bool rotated = Mathf.Abs(Mathf.DeltaAngle(SnapYaw(yaw), 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(SnapYaw(yaw), 270f)) < 1f;
            int spanX, spanZ;
            switch (category)
            {
                case ModuleCategory.Corner:
                case ModuleCategory.Pilaster:
                    return new Vector3(SnapParity(p.x, true), p.y, SnapParity(p.z, true));
                case ModuleCategory.Wall: case ModuleCategory.Passage: case ModuleCategory.Portal:
                case ModuleCategory.Arch: case ModuleCategory.Door: case ModuleCategory.Gate:
                    spanX = Mathf.Max(1, footprint.x); spanZ = 0; break;   // edge: across = odd coordinate
                case ModuleCategory.WallProp:
                    return p;                                               // mounted freely on a wall face
                default:
                    spanX = Mathf.Max(1, footprint.x); spanZ = Mathf.Max(1, footprint.y); break;
            }
            if (rotated) (spanX, spanZ) = (spanZ, spanX);
            return new Vector3(SnapSpan(p.x, spanX), p.y, SnapSpan(p.z, spanZ));
        }

        static float SnapSpan(float v, int span) => span == 0 ? SnapParity(v, true) : SnapParity(v, span % 2 == 0);
        static float SnapParity(float v, bool odd) => odd ? Mathf.Round((v - 1f) / Cell) * Cell + 1f : Mathf.Round(v / Cell) * Cell;

        public static bool IsSnapped(Transform t, DungeonModule m, float tol = 0.001f)
        {
            if (m.category == ModuleCategory.WallProp) return true;
            var s = Snap(t.position, t.eulerAngles.y, m.category, m.footprint);
            return Vector3.Distance(new Vector3(s.x, 0, s.z), new Vector3(t.position.x, 0, t.position.z)) < tol
                   && Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, SnapYaw(t.eulerAngles.y))) < 0.01f;
        }
    }
}
