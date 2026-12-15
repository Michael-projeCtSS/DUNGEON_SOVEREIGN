using UnityEngine;

namespace DungeonSovereign.Cameras
{
    /// <summary>What a piece of architecture is, for the camera occlusion. Walkable classes are never hidden.</summary>
    public enum OcclusionKind { Auto, Floor, Stairs, WalkablePlatform, Bridge, Wall, Roof, Ceiling, Pillar, Decoration }

    /// <summary>
    /// CP029: explicit occlusion class for a renderer (or every renderer below this transform). Overrides the
    /// name/geometry classification of <see cref="OcclusionFader"/> — use it on modules whose name says nothing.
    /// </summary>
    public sealed class OcclusionClass : MonoBehaviour
    {
        public OcclusionKind kind = OcclusionKind.Auto;

        public static bool AlwaysVisible(OcclusionKind k) =>
            k == OcclusionKind.Floor || k == OcclusionKind.Stairs || k == OcclusionKind.WalkablePlatform || k == OcclusionKind.Bridge;
    }
}
