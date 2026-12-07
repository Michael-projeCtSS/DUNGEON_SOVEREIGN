using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Marks the root of a race base body prefab. Later layers (appearance, class, equipment slots)
    /// attach beside the body, never inside its mesh.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RaceBaseInstance : MonoBehaviour
    {
        public RaceBaseDefinition definition;

        public string RaceId => definition != null ? definition.raceId : string.Empty;

        /// <summary>World-space bounds of all renderers under this body.</summary>
        public Bounds CalculateBounds()
        {
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }
    }
}
