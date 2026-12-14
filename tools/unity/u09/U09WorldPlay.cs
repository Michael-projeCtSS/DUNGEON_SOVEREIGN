using System.Linq;
using System.Text;
using DungeonSovereign.Architect.View;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09WorldPlay
{
    public static string Open() { EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity"); return "opened"; }

    public static string Speed(float ts) { Time.timeScale = ts; return "ts " + ts; }

    public static string Status()
    {
        var r = Object.FindAnyObjectByType<PartyRunner>();
        if (!r) return "no runner";
        var sb = new StringBuilder($"{r.outcome} {r.Elapsed:0}s node {r.CurrentNode} ts {Time.timeScale} fps {1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):0}\n");
        var e = r.encounter;
        if (e && e.Sim != null) sb.AppendLine($"fight '{e.Sim.encounterName}' t={e.Sim.time:0} {e.Sim.outcome} areas {e.Sim.areas.Count} arena {(e.Arena != null ? e.Arena.WalkableCells.ToString() : "-")}");
        sb.AppendLine("heroes: " + string.Join(" | ", r.heroes.Where(a => a).Select(a => $"{a.name.Split('·').Last().Trim()} {a.transform.position:F0}")));
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        if (w) sb.AppendLine($"room {w.Current?.name} gates " + string.Join(",", w.gates.Select(g => g.roomB + (g.closed && g.closed.activeSelf ? ":closed" : ":open"))));
        foreach (var l in r.log.Skip(System.Math.Max(0, r.log.Count - 14))) sb.AppendLine("  " + l);
        return sb.ToString();
    }
}
public static class U09WorldRecord
{
    /// Whole expedition as 1920x1080 screen frames (HUD included): exploration at 4x, fights at 1.5x; chapters.txt.
    public static string Record(string outDir, float explore, float fight)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>();
        if (!r) return "no runner";
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        if (System.IO.Directory.Exists(outDir)) System.IO.Directory.Delete(outDir, true);
        var chapters = new StringBuilder(); string last = null; int tail = -1;
        var dir = Object.FindAnyObjectByType<NecropolisDirector>();
        dir.CancelInvoke();
        DungeonSovereign.Dev.FrameRecorder.BeginScreen(outDir, 9999, 30, i =>
        {
            if (i == 45) dir.Begin();
            var e = r.encounter;
            bool f = e && e.Sim != null && e.Sim.outcome == DungeonSovereign.Combat.CombatOutcome.Running;
            Time.timeScale = f ? fight : explore;
            var w = Object.FindAnyObjectByType<NecropolisWorld>();
            string label = f ? e.Sim.encounterName + (e.Attempt > 1 ? $" (próba {e.Attempt})" : "") : (w && w.Current != null ? w.Current.name : "Eksploracja");
            if (label != last) { chapters.AppendLine($"{i / 30f:0.0}\t{label}"); last = label; }
        }, () =>
        {
            if (r.outcome == PartyRunner.Outcome.Running || r.outcome == PartyRunner.Outcome.NotRun) return false;
            Time.timeScale = 1f;
            if (tail < 0) { tail = 60; chapters.AppendLine($"END\t{r.outcome} {r.Elapsed:0.0}s"); System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "chapters.txt"), chapters.ToString()); }
            return --tail <= 0;
        });
        return $"recording -> {outDir} screen {Screen.width}x{Screen.height}";
    }
}
