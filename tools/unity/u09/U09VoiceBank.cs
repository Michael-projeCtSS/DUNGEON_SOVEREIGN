using System.IO;
using System.Linq;
using DungeonSovereign.Audio.Voice;
using UnityEditor;
using UnityEngine;

/// CP030 AUD-01: builds Resources/Voice/VB_Necropolis.asset from the local (gitignored) voice clips.
/// Keys: DS2_INTRO_01_EN (pack lines, take suffix dropped) and R-DWARF-MALE_combat_EN (U08 race voices).
public static class U09VoiceBank
{
    public static string Run()
    {
        const string path = "Assets/DungeonSovereign/Resources/Voice/VB_Necropolis.asset";
        var bank = AssetDatabase.LoadAssetAtPath<VoiceBank>(path);
        if (!bank) { bank = ScriptableObject.CreateInstance<VoiceBank>(); AssetDatabase.CreateAsset(bank, path); }
        bank.clips.Clear();
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/DungeonSovereign/Audio/Voice/Local" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            var name = Path.GetFileNameWithoutExtension(p);
            string key = name;
            if (name.StartsWith("DS2_")) { var parts = name.Split('_'); key = string.Join("_", parts.Take(4)); }
            var imp = (AudioImporter)AssetImporter.GetAtPath(p);
            var s = imp.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.CompressedInMemory || imp.forceToMono == false)
            { s.loadType = AudioClipLoadType.CompressedInMemory; imp.defaultSampleSettings = s; imp.forceToMono = true; imp.SaveAndReimport(); }
            bank.clips.Add(new VoiceBank.Entry { key = key, clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p) });
        }
        bank.clips.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();
        return string.Join(", ", bank.clips.Select(c => $"{c.key}={(c.clip ? c.clip.length.ToString("0.0") : "null")}"));
    }
}
