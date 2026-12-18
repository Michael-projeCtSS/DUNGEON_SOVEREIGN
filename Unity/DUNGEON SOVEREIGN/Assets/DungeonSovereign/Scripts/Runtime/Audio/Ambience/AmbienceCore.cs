using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Audio.Ambience
{
    /// <summary>AUD-07 ambience (U09 CP037): which ambience layers each necropolis room plays (contract AUDIO_EVENTS 7.3b).
    /// Keys are the Audio Factory loops (AUDIO-CP035): amb.necropolis.throne and the hall / bridge layers. Rooms are matched
    /// by their NecropolisWorld display name; gains are linear, before the Ambient bus.</summary>
    public static class AmbienceProfiles
    {
        public const string Ritual = "amb.necropolis.ritual";
        public const string Throne = "amb.necropolis.throne";
        public const string HallWind = "amb.necropolis.hall.wind", HallDrip = "amb.necropolis.hall.drip", HallStone = "amb.necropolis.hall.stone";
        public const string BridgeWind = "amb.necropolis.bridge.wind", BridgeChain = "amb.necropolis.bridge.chain", BridgeWater = "amb.necropolis.bridge.water";
        public static readonly string[] Keys = { Throne, HallWind, HallDrip, HallStone, BridgeWind, BridgeChain, BridgeWater, Ritual };

        static readonly (string match, (string key, float gain)[] layers)[] Table =
        {
            ("tron",          new[] { (Throne, 1.0f), (HallStone, 0.35f) }),
            ("krypta pana",   new[] { (Throne, 0.8f), (HallDrip, 0.4f), (HallStone, 0.4f) }),
            ("most",          new[] { (BridgeWind, 0.9f), (BridgeWater, 0.7f), (BridgeChain, 0.5f) }),
            ("ossuar",        new[] { (HallDrip, 0.8f), (HallStone, 0.6f), (HallWind, 0.25f) }),
            ("przedsion",     new[] { (HallDrip, 0.7f), (HallStone, 0.6f), (HallWind, 0.3f) }),
            ("sanktu",        new[] { (HallDrip, 0.6f), (HallStone, 0.5f), (Throne, 0.3f), (Ritual, 0.35f) }),
            ("hala",          new[] { (HallWind, 0.7f), (HallDrip, 0.6f), (HallStone, 0.5f) }),
            ("schody",        new[] { (HallWind, 0.6f), (HallDrip, 0.5f), (HallStone, 0.5f) }),
            ("brama",         new[] { (HallWind, 0.8f), (BridgeWind, 0.4f), (HallStone, 0.35f) }),
            ("plac",          new[] { (HallWind, 0.9f), (BridgeWind, 0.5f), (HallStone, 0.3f) }),
        };
        static readonly (string key, float gain)[] Default = { (HallWind, 0.5f), (HallStone, 0.4f) };

        /// <summary>Layer gains for a room (null or unknown room: the default corridor bed).</summary>
        public static (string key, float gain)[] For(string room)
        {
            if (!string.IsNullOrEmpty(room))
            {
                var n = room.ToLowerInvariant();
                foreach (var (match, layers) in Table) if (n.Contains(match)) return layers;
            }
            return Default;
        }
    }

    /// <summary>Pure ambience mixer: per-layer gains that glide towards the active room's profile, ducked under combat,
    /// and the equal-power crossfade that hides a loop's seam (two sources overlap for <see cref="crossfade"/> s).</summary>
    public sealed class AmbienceCore
    {
        public float fadeSeconds = 2.5f;
        public float combatDuckDb = -5f;
        public float crossfade = 1.5f;
        readonly Dictionary<string, float> gains = new();
        public IReadOnlyDictionary<string, float> Gains => gains;
        (string key, float gain)[] profile;
        public string Room { get; private set; }

        public void Step(string room, bool combat, float dt)
        {
            if (profile == null || Room != room)
            {
                Room = room;
                profile = AmbienceProfiles.For(room);
            }
            float duck = combat ? Mathf.Pow(10f, combatDuckDb / 20f) : 1f;
            float step = fadeSeconds <= 0 ? 1f : Mathf.Clamp01(dt / fadeSeconds);
            foreach (var k in AmbienceProfiles.Keys)
            {
                gains.TryGetValue(k, out var g);
                float t = 0f;
                foreach (var entry in profile)
                    if (entry.key == k) { t = entry.gain * duck; break; }
                gains[k] = Mathf.MoveTowards(g, t, step);
            }
        }

        public float Gain(string key) => gains.TryGetValue(key, out var g) ? g : 0f;

        /// <summary>Gains of the outgoing and incoming source when the outgoing one is at <paramref name="t"/> s of a clip of
        /// <paramref name="length"/> s: 1/0 before the overlap, equal-power cos/sin through the last <paramref name="xf"/> s.</summary>
        public static (float outgoing, float incoming) LoopCrossfade(float t, float length, float xf)
        {
            xf = Math.Min(xf, length * 0.5f);
            float start = length - xf;
            if (xf <= 0 || t <= start) return (1f, 0f);
            float k = Mathf.Clamp01((t - start) / xf) * Mathf.PI * 0.5f;
            return (Mathf.Cos(k), Mathf.Sin(k));
        }
    }
}
