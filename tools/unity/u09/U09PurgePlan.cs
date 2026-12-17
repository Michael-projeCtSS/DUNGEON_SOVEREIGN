// CP052 Legacy Purge · exclusive dependency set of a purge batch (Claude).
// Input: text file with candidate asset paths (prefabs, scenes, loose assets), one per line.
// Keep roots = every other prefab, every other scene, Resources, Data and Reconstruction candidates.
// Output: the candidates' dependencies that NO keep root reaches (safe to archive + delete together), and the
// candidates' dependencies that are still shared (stay in the project).
// Run: unity command --project-path . script run --file AgentScripts/U09PurgePlan.cs --entry U09PurgePlan.Run --args '["<cand.txt>","<out.txt>"]'
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

public static class U09PurgePlan
{
    const string DS = "Assets/DungeonSovereign/";

    public static string Run(string candFile, string outFile)
    {
        var cand = new HashSet<string>(File.ReadAllLines(candFile).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")));
        var missing = cand.Where(c => string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(c))).ToList();
        var all = AssetDatabase.GetAllAssetPaths();
        var keepRoots = all.Where(p => !cand.Contains(p) && (
            (p.StartsWith(DS + "Prefabs/") && p.EndsWith(".prefab")) || p.EndsWith(".unity") || p.Contains("/Resources/")
            || p.StartsWith(DS + "Data/") || p.Contains("/Reconstruction/"))).ToArray();
        var keep = new HashSet<string>(AssetDatabase.GetDependencies(keepRoots, true));
        var deps = AssetDatabase.GetDependencies(cand.Where(c => !missing.Contains(c)).ToArray(), true);
        bool InScope(string p) => p.StartsWith(DS + "Art/") || p.StartsWith(DS + "Prefabs/") || p.StartsWith(DS + "Animation/") || p.StartsWith(DS + "Scenes/");
        var excl = deps.Where(p => InScope(p) && !keep.Contains(p)).Union(cand.Where(c => !missing.Contains(c))).Distinct().OrderBy(p => p).ToList();
        var shared = deps.Where(p => InScope(p) && keep.Contains(p) && !cand.Contains(p)).OrderBy(p => p).ToList();
        File.WriteAllLines(outFile, new[] { "#exclusive" }.Concat(excl).Concat(new[] { "#shared" }).Concat(shared).Concat(new[] { "#missing" }).Concat(missing));
        return $"candidates {cand.Count}, exclusive {excl.Count}, shared {shared.Count}, missing {missing.Count}";
    }
}
