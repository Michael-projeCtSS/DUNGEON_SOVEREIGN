// AUD-07 ambience (U09 CP037): builds Resources/Audio/AMB_Necropolis.asset from the gated local loops
// Assets/DungeonSovereign/Audio/Ambience/Local/<key>.wav (copied by tools/audio/amb_gate.py; gitignored).
// Import: long stereo loops -> Streaming, Vorbis q 0.6, 48 kHz kept, no preload.
// Run: unity command script run --file AgentScripts/U09AmbienceBank.cs --entry U09AmbienceBank.Build
using System.IO;
using System.Linq;
using DungeonSovereign.Audio.Ambience;
using UnityEditor;
using UnityEngine;

public static class U09AmbienceBank
{
    const string Local = "Assets/DungeonSovereign/Audio/Ambience/Local";
    const string BankPath = "Assets/DungeonSovereign/Resources/Audio/AMB_Necropolis.asset";

    public static string Build()
    {
        AssetDatabase.Refresh();
        if (!AssetDatabase.IsValidFolder(Local)) return "no local ambience (run tools/audio/amb_gate.py first)";
        // A partial recovery must never wipe the other seven entries.
        var missing = AmbienceProfiles.Keys.Where(k => !(AssetImporter.GetAtPath($"{Local}/{k}.wav") is AudioImporter) ||
            !AssetDatabase.LoadAssetAtPath<AudioClip>($"{Local}/{k}.wav")).ToArray();
        if (missing.Length != 0) return "Incomplete ambience input: " + string.Join(", ", missing);
        var bank = AssetDatabase.LoadAssetAtPath<AmbienceBank>(BankPath);
        if (!bank) { bank = ScriptableObject.CreateInstance<AmbienceBank>(); AssetDatabase.CreateAsset(bank, BankPath); }
        bank.entries.Clear();
        var s = "";
        foreach (var key in AmbienceProfiles.Keys)
        {
            var path = $"{Local}/{key}.wav";
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (!imp) { s += $"{key}: MISSING\n"; continue; }
            var st = imp.defaultSampleSettings;
            st.loadType = AudioClipLoadType.Streaming; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = 0.6f;
            st.preloadAudioData = false; st.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            imp.defaultSampleSettings = st; imp.loadInBackground = true; imp.forceToMono = false;
            imp.SaveAndReimport();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            bank.entries.Add(new AmbienceBank.Entry { key = key, clip = clip, volume = key == AmbienceProfiles.Throne ? 0.9f : 0.75f });
            s += $"{key}: {clip.length:0.0}s {clip.channels}ch {clip.frequency}Hz\n";
        }
        EditorUtility.SetDirty(bank); AssetDatabase.SaveAssets();
        return s + $"bank {bank.entries.Count} entries";
    }
}
