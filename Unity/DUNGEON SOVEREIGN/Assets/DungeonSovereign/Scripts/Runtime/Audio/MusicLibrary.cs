using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Audio
{
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Audio/Music Library")]
    public class MusicLibrary : ScriptableObject
    {
        public float targetLufs = -18f;
        [Tooltip("Seconds of equal-power crossfade between takes and on context changes.")]
        public float crossfadeSeconds = 3f;
        [Tooltip("Shorter crossfade when a boss or cinematic takes over.")]
        public float urgentCrossfadeSeconds = 1.2f;
        public List<MusicTrackDefinition> tracks = new();
    }
}
