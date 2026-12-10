using UnityEngine;

namespace DungeonSovereign.Characters
{
    /// <summary>
    /// Per-archetype head posture limits (GD review CP022, P0-5): HeadPosture removes only the droop that retargeted clips carry, and must not
    /// block head motion that belongs to combat, dialogue or interaction. Each archetype (humanoid hero, small folk, brute, boss, creature)
    /// gets its own limits and the Animator states in which the correction fades out completely.
    /// </summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Characters/Head Posture Profile", fileName = "HPP_")]
    public sealed class HeadPostureProfile : ScriptableObject
    {
        public string id = "humanoid";
        [Tooltip("0 disables the correction for this archetype (creatures and bosses with their own authored clips).")]
        [Range(0, 1)] public float weight = 1f;
        [Tooltip("Largest downward head pitch kept from the animation, degrees.")] public float maxDown = 12f;
        [Tooltip("Largest upward head pitch kept from the animation, degrees.")] public float maxUp = 20f;
        [Range(0, 1)] public float neckShare = 0.4f;
        [Tooltip("Animator states (name or Layer.Name) in which the head moves freely: attacks, casts, hits, deaths, emotes.")]
        public string[] freeStates = { "Attack", "Cast", "Hit", "Death" };
        [Tooltip("States with this Animator tag also release the head (for new controllers).")]
        public string freeTag = "HeadFree";
        [Tooltip("Seconds to fade the correction in and out (no pop when a strike starts or ends).")]
        public float fadeTime = 0.2f;
    }
}
