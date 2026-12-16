// CP042 (ISS-007) hitch analysis of the binary Unity Profiler logs a standalone build wrote with -dsWalk -dsProfile
// (WalkPerf.cs: 3 s windows after every room change and fight start). For each .raw file, every frame whose main thread
// took longer than `hitchMs`: frame time and, for every thread, the markers with the largest self time (with their
// parent path), so a hitch is attributed to the code or engine work that caused it.
// Run: unity command ... script run --file AgentScripts/U09ProfileHitches.cs --entry U09ProfileHitches.Run --args '["<dir>", 25]'
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.Profiling;
using UnityEditorInternal;

public static class U09ProfileHitches
{
    public static string Run(string dir, float hitchMs)
    {
        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        int files = 0, hitches = 0;
        foreach (var raw in Directory.GetFiles(dir, "*.raw").OrderBy(f => f))
        {
            files++;
            if (!ProfilerDriver.LoadProfile(raw, false)) { sb.AppendLine($"{Path.GetFileName(raw)}: cannot load"); continue; }
            int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex;
            var times = new List<float>();
            for (int f = first; f <= last; f++)
            {
                using var main = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (!main.valid) continue;
                times.Add(main.frameTimeMs);
                if (main.frameTimeMs < hitchMs) continue;
                hitches++;
                sb.AppendLine($"{Path.GetFileName(raw)} frame {f - first}/{last - first}: {main.frameTimeMs.ToString("0.0", ci)} ms");
                for (int th = 0; th < 96; th++)
                {
                    using var v = ProfilerDriver.GetHierarchyFrameDataView(f, th, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnSelfTime, false);
                    if (!v.valid) { if (th > 0) break; continue; }
                    var items = new List<(string path, float self, float total)>();
                    Walk(v, v.GetRootItemID(), "", 0, items);
                    var top = items.Where(x => x.self >= 1f).OrderByDescending(x => x.self).Take(8).ToList();
                    if (top.Count == 0) continue;
                    sb.AppendLine($"   [{v.threadName}] " + string.Join(" | ", top.Select(x => $"{x.path} self {x.self.ToString("0.0", ci)} (tot {x.total.ToString("0.0", ci)})")));
                }
            }
            if (times.Count > 0)
            {
                times.Sort();
                sb.AppendLine($"{Path.GetFileName(raw)}: {times.Count} frames, median {times[times.Count / 2].ToString("0.0", ci)} ms, max {times[^1].ToString("0.0", ci)} ms");
            }
        }
        ProfilerDriver.ClearAllFrames();
        return $"files {files}, hitch frames {hitches}\n" + sb;
    }

    static void Walk(HierarchyFrameDataView v, int id, string path, int depth, List<(string, float, float)> outp)
    {
        var kids = new List<int>();
        v.GetItemChildren(id, kids);
        foreach (var k in kids)
        {
            string name = v.GetItemName(k);
            string p = depth < 1 ? name : (path.Length > 0 ? path.Split('>').Last() + ">" : "") + name;
            outp.Add((p, v.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnSelfTime), v.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnTotalTime)));
            if (depth < 40) Walk(v, k, p, depth + 1, outp);
        }
    }
}
