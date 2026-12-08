using System;
using UnityEngine;

namespace DungeonSovereign.Audio
{
    public enum AudioBus { Music, Dialogue, Sfx, Ambient }

    /// <summary>Separate volumes for music, dialogue, effects and ambience, in decibels, plus a fixed headroom so that
    /// summed buses do not clip. Code-based buses: an AudioMixer asset cannot be created from scripts, and these levels
    /// are plain data that a settings menu or a save can hold.</summary>
    [Serializable]
    public class AudioBusLevels
    {
        [Range(-80, 0)] public float masterDb = 0f;
        [Range(-80, 6)] public float musicDb = -2f;
        [Range(-80, 6)] public float dialogueDb = 0f;
        [Range(-80, 6)] public float sfxDb = -1f;
        [Range(-80, 6)] public float ambientDb = -6f;
        [Tooltip("Applied to every bus; keeps the mix below 0 dBFS when music, voice and effects coincide.")]
        [Range(-12, 0)] public float headroomDb = -3f;

        public float BusDb(AudioBus bus) => bus switch
        {
            AudioBus.Music => musicDb,
            AudioBus.Dialogue => dialogueDb,
            AudioBus.Sfx => sfxDb,
            _ => ambientDb,
        };

        public float Linear(AudioBus bus) => DbToLinear(masterDb + BusDb(bus) + headroomDb);

        public static float DbToLinear(float db) => db <= -79.9f ? 0f : Mathf.Pow(10f, db / 20f);
    }

    /// <summary>Global mix levels for the running game.</summary>
    public static class AudioMix
    {
        public static AudioBusLevels Levels { get; set; } = new AudioBusLevels();
    }

    /// <summary>Puts an AudioSource on a bus: its volume follows the bus level times its own base volume.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioBusMember : MonoBehaviour
    {
        public AudioBus bus = AudioBus.Sfx;
        [Range(0, 1)] public float baseVolume = 1f;
        AudioSource source;

        void Awake() { source = GetComponent<AudioSource>(); }
        void LateUpdate() { source.volume = baseVolume * AudioMix.Levels.Linear(bus); }
    }
}
