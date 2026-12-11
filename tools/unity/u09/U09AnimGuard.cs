using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// CP026 Animation Factory guard (GD CP025 §4): no production controller may use a clip the audit rejected (FAIL);
// WARN clips are listed for review. Joins every controller / override controller with reports/U09/data/anim_qa/anim_qa.csv.
public static class U09AnimGuard
{
    public static string Run(string csv, string outJson)
    {
        var verdict = new Dictionary<string, (string v, string issues)>();
        foreach (var line in File.ReadAllLines(csv).Skip(1))
        {
            var c = line.Split(';');
            if (c.Length >= 15) verdict[c[0]] = (c[13], c[14]);
        }
        var sb = new StringBuilder("{\n \"generated_by\": \"tools/unity/u09/U09AnimGuard.cs\",\n \"rule\": \"FAIL clips are forbidden in production controllers; WARN clips need review\",\n \"controllers\": [\n");
        int fails = 0, warns = 0, n = 0;
        var rows = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController t:AnimatorOverrideController", new[] { "Assets/DungeonSovereign" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var rac = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
            if (rac == null) continue;
            var clips = rac.animationClips.Where(x => x).Select(x => x.name).Distinct().ToList();
            var f = clips.Where(x => verdict.TryGetValue(x, out var v) && v.v == "FAIL").ToList();
            var w = clips.Where(x => verdict.TryGetValue(x, out var v) && v.v == "WARN").ToList();
            int audited = clips.Count(verdict.ContainsKey);
            fails += f.Count; warns += w.Count; n++;
            string J(IEnumerable<string> l) => "[" + string.Join(", ", l.Select(x => "\"" + x.Replace("\"", "'") + "\"")) + "]";
            rows.Add($"  {{\"path\": \"{path}\", \"clips\": {clips.Count}, \"audited\": {audited}, \"fail\": {J(f)}, \"warn\": {J(w.Select(x => x + " – " + verdict[x].issues))}}}");
        }
        sb.Append(string.Join(",\n", rows)).Append($"\n ],\n \"summary\": {{\"controllers\": {n}, \"fail_uses\": {fails}, \"warn_uses\": {warns}}}\n}}\n");
        File.WriteAllText(outJson, sb.ToString());
        return $"controllers {n}, FAIL uses {fails}, WARN uses {warns} -> {outJson}";
    }
}
