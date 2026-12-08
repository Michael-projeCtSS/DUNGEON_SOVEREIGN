using System.Linq;
using UnityEngine;

namespace DungeonSovereign.Audio
{
    /// <summary>Plays the music library on two AudioSources: shuffle bag per context, no immediate repeats, equal-power
    /// crossfades, priorities (cinematic, boss, throne, dialogue, dungeon, exploration, menu), ducking under dialogue and
    /// the Music bus level. Takes whose clip is missing (local-only files absent) are skipped.</summary>
    public class MusicDirector : MonoBehaviour
    {
        public static MusicDirector Instance { get; private set; }

        public MusicLibrary library;
        public ulong seed = 7007;
        [Tooltip("Context requested on start by this component itself (owner \"scene\").")]
        public MusicContext startContext = MusicContext.Silence;

        public MusicDirectorCore Core { get; private set; }
        readonly AudioSource[] voices = new AudioSource[2];
        int cur;

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < 2; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.loop = false; s.spatialBlend = 0f; s.priority = 0; s.volume = 0f;
                voices[i] = s;
            }
            var tracks = library != null ? library.tracks : new System.Collections.Generic.List<MusicTrackDefinition>();
            Core = new MusicDirectorCore(tracks.Select(t => new MusicDirectorCore.Take(
                t ? t.tags : MusicTags.None, t ? t.gainDb : 0f, t && t.clip ? t.clip.length : 0f, t && t.clip)), seed);
            if (library != null) { Core.crossfadeSeconds = library.crossfadeSeconds; Core.urgentCrossfadeSeconds = library.urgentCrossfadeSeconds; }
            if (startContext != MusicContext.Silence) Core.Request("scene", startContext);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Request(string owner, MusicContext ctx, int priority = int.MinValue) => Core.Request(owner, ctx, priority);
        public void Release(string owner) => Core.Release(owner);
        public void PushDuck() => Core.PushDuck();
        public void PopDuck() => Core.PopDuck();

        public string NowPlaying => Core.Current >= 0 ? library.tracks[Core.Current].takeId : "-";

        void Update()
        {
            var v = voices[cur];
            if (Core.Tick(Time.unscaledDeltaTime, v.isPlaying ? v.time : 0f))
            {
                cur = 1 - cur;
                var n = voices[cur];
                n.Stop();
                if (Core.Current >= 0) { n.clip = library.tracks[Core.Current].clip; n.time = 0f; n.Play(); }
            }
            var levels = AudioMix.Levels;
            voices[cur].volume = Core.CurrentGain(levels);
            voices[1 - cur].volume = Core.PreviousGain(levels);
            if (Core.Previous < 0 && voices[1 - cur].isPlaying) voices[1 - cur].Stop();
        }
    }
}
