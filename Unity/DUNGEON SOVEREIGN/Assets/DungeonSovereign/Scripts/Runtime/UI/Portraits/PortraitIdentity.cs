using UnityEngine;

namespace DungeonSovereign.UI.Portraits
{
    public enum PortraitFamily { Hero, Boss, Creature }

    /// <summary>
    /// Portrait contract on a world actor (docs/production/contracts/PORTRAIT_CONTRACT.md): which prefab the actor was
    /// spawned from, its scale and stable identity. The portrait studio clones the same prefab, so the frame always shows
    /// the real character (same model, materials and equipment); the gameplay actor itself is never moved or animated by
    /// the UI. Optional overrides cover models whose humanoid avatar lacks a head, jaw or eyes.
    /// </summary>
    public sealed class PortraitIdentity : MonoBehaviour
    {
        public string heroId;
        public PortraitFamily family = PortraitFamily.Hero;
        public GameObject sourcePrefab;
        public float scale = 1f;
        [Tooltip("Optional: transform path of the head bone when the avatar does not map one.")]
        public string headPath;
        [Tooltip("Optional: blendshape name for blinking (blink only when present).")]
        public string blinkShape;
        [Tooltip("Extra vertical framing offset (metres) for helmets, crowns, tall headgear.")]
        public float headroom = 0.12f;
        [Tooltip("Presentation setting (CP048): show the head-slot equipment (helmet) in the portrait. The world actor keeps its equipment either way.")]
        public bool portraitHelmet = true;

        public static PortraitIdentity Tag(GameObject actor, GameObject prefab, string id, PortraitFamily family, float scale = 1f)
        {
            if (!actor) return null;
            var p = actor.GetComponent<PortraitIdentity>() ?? actor.AddComponent<PortraitIdentity>();
            p.sourcePrefab = prefab; p.heroId = id; p.family = family; p.scale = scale;
            if (family == PortraitFamily.Boss) p.headroom = 0.35f;
            return p;
        }
    }
}
