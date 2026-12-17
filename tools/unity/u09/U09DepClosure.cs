// CP052 Legacy Purge · dependency audit (Claude). Reads root sets from a text file and writes, per root set, the full
// AssetDatabase dependency closure (recursive). The classification (what may be purged) is done by
// tools/report/dep_audit.py; this script only asks Unity what each root really depends on.
// Run: unity command --project-path . script run --file AgentScripts/U09DepClosure.cs --entry U09DepClosure.Run --args '["<roots.json>","<out.json>"]'
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class U09DepClosure
{
    public static string Run(string rootsJson, string outJson)
    {
        // roots file: lines "#kind" followed by one asset path per line (written by dep_audit.py roots)
        var sets = new List<KeyValuePair<string, List<string>>>();
        foreach (var line in File.ReadAllLines(rootsJson))
        {
            if (line.StartsWith("#")) sets.Add(new KeyValuePair<string, List<string>>(line.Substring(1), new List<string>()));
            else if (line.Length > 0 && sets.Count > 0) sets[sets.Count - 1].Value.Add(line);
        }
        var sb = new StringBuilder("{\n");
        int n = 0;
        foreach (var kv in sets)
        {
            var valid = kv.Value.Where(p => !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(p))).ToArray();
            var deps = valid.Length == 0 ? new string[0] : AssetDatabase.GetDependencies(valid, true);
            var set = new HashSet<string>(deps);
            foreach (var p in valid) set.Add(p);
            if (n++ > 0) sb.Append(",\n");
            sb.Append("\"").Append(kv.Key).Append("\": [");
            sb.Append(string.Join(",", set.OrderBy(x => x).Select(x => "\"" + x.Replace("\\", "/").Replace("\"", "\\\"") + "\"")));
            sb.Append("]");
        }
        sb.Append("\n}\n");
        File.WriteAllText(outJson, sb.ToString());
        return $"sets {sets.Count}, written {outJson}";
    }
}
