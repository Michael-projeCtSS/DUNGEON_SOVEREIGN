using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Audio
{
    /// <summary>What the game is doing, for music. Higher default priority wins when several systems ask at once.</summary>
    public enum MusicContext { Silence = 0, Menu = 1, Exploration = 2, Dungeon = 3, Dialogue = 4, Throne = 5, Boss = 6, Cinematic = 7 }

    [Flags]
    public enum MusicTags
    {
        None = 0, Menu = 1 << 1, Exploration = 1 << 2, Dungeon = 1 << 3, Dialogue = 1 << 4, Throne = 1 << 5, Boss = 1 << 6, Cinematic = 1 << 7,
    }

    public static class MusicContexts
    {
        public static MusicTags Tag(MusicContext c) => c == MusicContext.Silence ? MusicTags.None : (MusicTags)(1 << (int)c);

        /// <summary>Cinematic &gt; boss &gt; throne &gt; dialogue &gt; dungeon &gt; exploration &gt; menu.</summary>
        public static int DefaultPriority(MusicContext c) => c switch
        {
            MusicContext.Cinematic => 100,
            MusicContext.Boss => 80,
            MusicContext.Throne => 70,
            MusicContext.Dialogue => 60,
            MusicContext.Dungeon => 40,
            MusicContext.Exploration => 20,
            MusicContext.Menu => 10,
            _ => 0,
        };
    }
}
