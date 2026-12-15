// AUD-07 (U09 CP032): builds Resources/Audio/SFX_Necropolis.asset from the gated local files
// Assets/DungeonSovereign/Audio/Sfx/Local/<key>/*.wav (copied by tools/audio/sfx_gate.py; gitignored).
// Import: mono effects keep 48 kHz, Decompress On Load (short), no preload; volumes per family.
// Run: unity command script run --file AgentScripts/U09SfxBank.cs --entry U09SfxBank.Build
using System.IO;
using System.Linq;
using DungeonSovereign.Audio.Sfx;
using UnityEditor;
using UnityEngine;

public static class U09SfxBank
{
    const string Local = "Assets/DungeonSovereign/Audio/Sfx/Local";
    const string BankPath = "Assets/DungeonSovereign/Resources/Audio/SFX_Necropolis.asset";

    static float VolumeFor(string key) =>
        key.StartsWith("sfx.foot.") ? 0.35f : key.StartsWith("sfx.weapon.swing") ? 0.5f : key.StartsWith("sfx.weapon.impact") || key == "sfx.shield.block" ? 0.55f
        : key.StartsWith("sfx.heal.holy") ? 0.45f : key.StartsWith("sfx.death") ? 0.7f : key.StartsWith("sfx.boss") || key == "sfx.spell.interrupt" ? 0.85f : 0.65f;

    public static string Build()
    {
        AssetDatabase.Refresh();
        if (!AssetDatabase.IsValidFolder(Local)) return "no local SFX (run tools/audio/sfx_gate.py first)";
        Directory.CreateDirectory(Path.GetDirectoryName(BankPath));
        var bank = AssetDatabase.LoadAssetAtPath<SfxBank>(BankPath);
        if (!bank) { bank = ScriptableObject.CreateInstance<SfxBank>(); AssetDatabase.CreateAsset(bank, BankPath); }
        bank.entries.Clear();
        int clips = 0;
        foreach (var dir in AssetDatabase.GetSubFolders(Local).OrderBy(x => x))
        {
            string key = Path.GetFileName(dir);
            var e = new SfxBank.Entry { key = key, volume = VolumeFor(key), jitter = key.StartsWith("sfx.foot.") || key.StartsWith("sfx.weapon.") || key == "sfx.shield.block" };
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { dir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is AudioImporter imp)
                {
                    var s = imp.defaultSampleSettings;
                    s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.85f; s.preloadAudioData = true;
                    imp.defaultSampleSettings = s; imp.forceToMono = false; imp.SaveAndReimport();
                }
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip) { e.clips.Add(clip); clips++; }
            }
            if (e.clips.Count > 0) bank.entries.Add(e);
        }
        EditorUtility.SetDirty(bank); AssetDatabase.SaveAssets();
        return $"SfxBank: {bank.entries.Count} keys, {clips} clips -> {BankPath}";
    }
}
