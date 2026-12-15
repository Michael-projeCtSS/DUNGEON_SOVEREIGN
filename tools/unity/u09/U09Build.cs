using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// CP028: standalone Windows build of the necropolis world (playable; -dsPerf runs the performance harness).
public static class U09Build
{
    const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity";

    /// The slice's production heroes must be in the prefab registry to reach a player build (the editor falls back to AssetDatabase).
    public static string Register()
    {
        var reg = AssetDatabase.LoadAssetAtPath<ArchitectPrefabs>("Assets/DungeonSovereign/Data/Architect/ArchitectPrefabs.asset");
        int added = 0;
        foreach (var key in PartyRunner.SliceHeroes.Concat(PartyRunner.DefaultHeroes))
        {
            if (reg.entries.Any(e => e.key == key && e.prefab)) continue;
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/DungeonSovereign/Prefabs/{key}.prefab");
            if (!p) continue;
            reg.entries.RemoveAll(e => e.key == key);
            reg.entries.Add(new ArchitectPrefabs.Entry { key = key, prefab = p }); added++;
        }
        EditorUtility.SetDirty(reg); AssetDatabase.SaveAssets();
        return $"registry +{added} ({reg.entries.Count})";
    }

    public static string Windows(string outDir, bool development)
    {
        Register();
        bool timing = PlayerSettings.enableFrameTimingStats;
        PlayerSettings.enableFrameTimingStats = true;
        try
        {
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { Scene }, target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone,
                locationPathName = Path.Combine(outDir, "DungeonSovereign.exe"),
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            var r = BuildPipeline.BuildPlayer(opts);
            var s = r.summary;
            return $"{s.result} {s.totalTime.TotalSeconds:0}s {s.totalSize / 1048576.0:0} MB errors {s.totalErrors} warnings {s.totalWarnings} → {opts.locationPathName}";
        }
        finally { PlayerSettings.enableFrameTimingStats = timing; AssetDatabase.SaveAssets(); }
    }

    /// Editor trial of the harness (short): writes the arguments file and enters Play Mode in the world scene.
    public static string Trial(int heroes, float seconds, string outPath)
    {
        Register();
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene);
        File.WriteAllText(Path.Combine(Application.dataPath, "../Temp/ds_perf_args.txt"), $"-dsPerf {heroes} -dsSeconds {seconds} -dsOut {outPath}");
        EditorApplication.isPlaying = true;
        return "play";
    }
}
