using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// CP028: the fantasy HUD in the real game. Play Mode in the necropolis world; exploration runs fast and is NOT
/// recorded; when the chosen fight starts (index: 1 = first fight, a boss name fragment also works), the recorder
/// captures the screen at 1920x1080, 30 fps, game time 1x, until the fight ends (+2 s) or the frame cap.
public static class U09HudRec
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string outDir, string fight, int maxFrames, float explore)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>();
        if (!r) return "no runner";
        Application.runInBackground = true;
        if (System.IO.Directory.Exists(outDir)) System.IO.Directory.Delete(outDir, true);
        System.IO.Directory.CreateDirectory(outDir);
        var host = new GameObject("HudRec").AddComponent<HudRecHost>();
        host.Init(r, outDir, fight, maxFrames, explore);
        return "armed";
    }

    public static string Status()
    {
        var h = Object.FindAnyObjectByType<HudRecHost>();
        var r = Object.FindAnyObjectByType<PartyRunner>();
        var e = r ? r.encounter : null;
        var w = Object.FindAnyObjectByType<WorldSimDriver>();
        return $"{(h ? h.state : "no host")} · run {r?.outcome} node {r?.CurrentNode} · fight {(e && e.Sim != null ? e.Sim.encounterName + " " + e.Sim.outcome + " t" + e.Sim.time.ToString("0") : "-")} · world day {(w && w.Latest != null ? w.Latest.day : -1)} err {w?.Error} · ts {Time.timeScale} · screen {Screen.width}x{Screen.height}";
    }
}

public sealed class HudRecHost : MonoBehaviour
{
    public string state = "waiting";
    PartyRunner r; string dir, fight; int max; float explore; int fights; bool inFight; DungeonSovereign.Dev.FrameRecorder rec;
    public void Init(PartyRunner runner, string outDir, string f, int m, float ex) { r = runner; dir = outDir; fight = f; max = m; explore = ex; }
    void Update()
    {
        if (rec) { state = rec.Done ? $"done {rec.Written}" : $"recording {rec.Written}"; return; }
        var e = r.encounter;
        bool f = e && e.Sim != null && e.Sim.outcome == CombatOutcome.Running;
        if (f && !inFight) { fights++; inFight = true; }
        if (!f) inFight = false;
        bool match = f && (int.TryParse(fight, out var n) ? fights == n : e.Sim.encounterName.Contains(fight));
        if (!match) { Time.timeScale = explore; state = $"waiting · fights {fights}"; return; }
        Time.timeScale = 1f;
        int tail = -1;
        rec = DungeonSovereign.Dev.FrameRecorder.BeginScreen(dir, max, 30, null, () =>
        {
            if (e.Sim != null && e.Sim.outcome == CombatOutcome.Running) return false;
            if (tail < 0) tail = 60;
            return --tail <= 0;
        });
        state = "recording";
    }
}
