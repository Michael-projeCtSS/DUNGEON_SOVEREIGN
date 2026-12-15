using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DungeonSovereign.Audio.Voice
{
    /// <summary>Clip lookup for voice lines. Clips may be local-only (licence/review): a missing clip falls back to a
    /// subtitle shown for a reading-time duration, never to a guessed sound.</summary>
    [CreateAssetMenu(menuName = "Dungeon Sovereign/Voice Bank")]
    public sealed class VoiceBank : ScriptableObject
    {
        [Serializable] public struct Entry { public string key; public AudioClip clip; }
        public List<Entry> clips = new();
        public AudioClip Get(string key) => string.IsNullOrEmpty(key) ? null : clips.FirstOrDefault(e => e.key == key).clip;
    }
}
