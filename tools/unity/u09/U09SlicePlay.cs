using System.Linq;
using DungeonSovereign.Architect.View;
using UnityEditor.SceneManagement;
using UnityEngine;

// CP026: drive the vertical slice in Play Mode (open scene → play → Begin → poll Status).
public static class U09SlicePlay
{
    public static string Open()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U05_DungeonArchitect.unity");
        return "opened";
    }

    public static string Begin(float timeScale, bool hud)
    {
        var c = Object.FindAnyObjectByType<ArchitectController>();
        if (!c) return "no controller";
        c.showUi = false;
        c.LoadDemo("slice");
        Time.timeScale = timeScale;
        c.StartExpedition();
        if (c.party.encounter) c.party.encounter.showHud = hud;
        return $"mode {c.CurrentMode} msg {c.LastMessage} combat {c.party.simulateCombat}";
    }

    /// <summary>Whole expedition at time scale ts as screen frames (HUD included), follow camera, chapters.txt.</summary>
    public static string Record(string outDir, float ts)
    {
        var c = Object.FindAnyObjectByType<ArchitectController>();
        if (!c) return "no controller";
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1600, 900, "DS1600");
        if (System.IO.Directory.Exists(outDir)) System.IO.Directory.Delete(outDir, true);
        c.showUi = false;
        c.LoadDemo("slice");
        var cam = Camera.main;
        foreach (var mb in cam.GetComponents<MonoBehaviour>()) if (mb.GetType().Name == "StrategyCameraController") mb.enabled = false;
        var focus = new GameObject("SliceFocus").transform;
        var cut = cam.GetComponent<DungeonSovereign.Dungeon.WallCutaway>();
        if (cut) cut.focus = focus;
        c.StartExpedition();
        Time.timeScale = ts;
        var chapters = new System.Text.StringBuilder();
        string last = null; Vector3 f = Vector3.zero; int tail = -1;
        DungeonSovereign.Dev.FrameRecorder.BeginScreen(outDir, 4000, 30, i =>
        {
            var p = c.party; var e = p.encounter;
            var heroes = p.heroes.Where(a => a).Select(a => a.transform.position).ToList();
            if (heroes.Count == 0) return;
            var pc = heroes.Aggregate(Vector3.zero, (s, v) => s + v) / heroes.Count;
            var desired = pc;
            bool fight = e && e.Sim != null && e.Sim.outcome == DungeonSovereign.Combat.CombatOutcome.Running;
            if (fight)
            {
                var foes = e.actors.Values.Where(a => a.t && a.c.side == DungeonSovereign.Combat.Side.Dungeon && a.c.Alive).Select(a => a.t.position).ToList();
                if (foes.Count > 0) desired = (pc + foes.Aggregate(Vector3.zero, (s, v) => s + v) / foes.Count) * 0.5f;
            }
            f = i == 0 ? desired : Vector3.Lerp(f, desired, 0.08f);
            focus.position = f;
            var from = f + Quaternion.Euler(0, 18, 0) * new Vector3(0, 15.5f, -8.5f);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(f + Vector3.up - from));
            string label = fight ? e.Sim.encounterName + (e.Attempt > 1 ? $" (próba {e.Attempt})" : "") : "Eksploracja";
            if (label != last) { chapters.AppendLine($"{i / 30f:0.0}\t{label}"); last = label; }
        }, () =>
        {
            if (c.party.outcome == PartyRunner.Outcome.Running || c.party.outcome == PartyRunner.Outcome.NotRun) return false;
            if (tail < 0) { tail = 45; chapters.AppendLine($"END\t{c.party.outcome} {c.party.Elapsed:0.0}s"); System.IO.File.WriteAllText(System.IO.Path.Combine(outDir, "chapters.txt"), chapters.ToString()); }
            return --tail <= 0;
        });
        return $"recording -> {outDir} screen {Screen.width}x{Screen.height}";
    }

    public static string Status()
    {
        var c = Object.FindAnyObjectByType<ArchitectController>();
        if (!c) return "no controller";
        var p = c.party;
        var e = p.encounter;
        string fight = e && e.Sim != null ? $"fight '{e.Sim.encounterName}' t={e.Sim.time:0} {e.Sim.outcome} party {string.Join(",", e.Sim.Party.Select(h => $"{h.Pct:0.00}"))} enemies {e.Sim.LiveEnemies.Count()}" : "-";
        var heroes = string.Join(" | ", p.heroes.Select(a => a ? a.name.Split('·').Last().Trim() + (a.GetComponentInChildren<Animator>() ? "" : "(noanim)") : "null"));
        return $"{p.outcome} {p.Elapsed:0}s node {p.CurrentNode} ts {Time.timeScale} fps {1f / Time.smoothDeltaTime:0}\n{fight}\n{heroes}\nlog:\n{string.Join("\n", p.log.Skip(System.Math.Max(0, p.log.Count - 14)))}";
    }
}
