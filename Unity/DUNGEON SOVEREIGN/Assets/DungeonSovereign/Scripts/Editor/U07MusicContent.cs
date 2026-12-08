using System;
using System.IO;
using DungeonSovereign.Audio;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.EditorTools
{
    /// <summary>U07H: music track data from art/source/music/ost_catalog.json. Clips live in the git-ignored
    /// Audio/Music/Local folder (RIGHTS UNVERIFIED); the data assets are committed and simply have no clip elsewhere.</summary>
    public static class U07MusicContent
    {
        const string DataRoot = "Assets/DungeonSovereign/Data/Audio/";
        const string LocalRoot = "Assets/DungeonSovereign/Audio/Music/Local/";

        [Serializable] class Take { public string take_id, track_id, title; public float duration_s, lufs, gain_db_to_target; public string[] contexts_proposed; }
        [Serializable] class Catalog { public float target_lufs; public Take[] takes; }

        public static string Build()
        {
            var json = File.ReadAllText(Path.Combine(Application.dataPath, "../../../art/source/music/ost_catalog.json"));
            var cat = JsonUtility.FromJson<Catalog>(json);
            Directory.CreateDirectory(DataRoot + "Music");
            AssetDatabase.Refresh();
            var lib = AssetDatabase.LoadAssetAtPath<MusicLibrary>(DataRoot + "MusicLibrary.asset");
            if (lib == null) { lib = ScriptableObject.CreateInstance<MusicLibrary>(); AssetDatabase.CreateAsset(lib, DataRoot + "MusicLibrary.asset"); }
            lib.targetLufs = cat.target_lufs;
            lib.tracks.Clear();
            int clips = 0;
            foreach (var t in cat.takes)
            {
                string clipPath = LocalRoot + t.take_id + ".mp3";
                if (AssetImporter.GetAtPath(clipPath) is AudioImporter imp)
                {
                    var s = imp.defaultSampleSettings;
                    s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.7f;
                    imp.defaultSampleSettings = s; imp.forceToMono = false; imp.loadInBackground = true;
                    imp.SaveAndReimport();
                }
                string p = DataRoot + "Music/MUS_" + t.take_id + ".asset";
                var a = AssetDatabase.LoadAssetAtPath<MusicTrackDefinition>(p);
                if (a == null) { a = ScriptableObject.CreateInstance<MusicTrackDefinition>(); AssetDatabase.CreateAsset(a, p); }
                a.takeId = t.take_id; a.trackId = t.track_id; a.title = t.title; a.gainDb = t.gain_db_to_target; a.measuredLufs = t.lufs;
                a.durationSeconds = t.duration_s; a.rightsStatus = "RIGHTS UNVERIFIED";
                a.tags = MusicTags.None;
                foreach (var c in t.contexts_proposed) a.tags |= (MusicTags)Enum.Parse(typeof(MusicTags), c);
                a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                if (a.clip) clips++;
                EditorUtility.SetDirty(a);
                lib.tracks.Add(a);
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return $"music takes {lib.tracks.Count}, clips found {clips}";
        }
    }
}
