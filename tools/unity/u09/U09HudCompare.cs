using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Audio.Voice;
using DungeonSovereign.Combat;
using DungeonSovereign.UI.Hud;
using DungeonSovereign.UI.Portraits;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// CP030 UI-01/UI-02/UI-03/AUD-02: identical real gameplay frame with HUD themes A/B/C (+ no HUD), at 1080p and 1440p.
/// Exploration runs fast (not captured); when the chosen fight has run `delay` seconds of game time at 1x, the game is
/// paused (timeScale 0: simulation, voice and subtitle freeze) and each theme is captured from the same frame.
public static class U09HudCompare
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string outDir, string fight, float delay, float explore)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>();
        if (!r) return "no runner";
        Application.runInBackground = true;
        Directory.CreateDirectory(outDir);
        new GameObject("HudCompare").AddComponent<HudCompareHost>().Init(r, outDir, fight, delay, explore);
        return "armed";
    }

    public static string Status()
    {
        var h = Object.FindAnyObjectByType<HudCompareHost>();
        var r = Object.FindAnyObjectByType<PartyRunner>();
        var e = r ? r.encounter : null;
        var v = VoiceDirector.Instance;
        return $"{(h ? h.state : "no host")} · node {r?.CurrentNode} · fight {(e && e.Sim != null ? e.Sim.encounterName + " " + e.Sim.outcome + " t" + e.Sim.time.ToString("0") : "-")} · ts {Time.timeScale} · voice {(v && v.Current != null ? v.Current.line.id : "-")} · huds {Object.FindObjectsByType<FantasyHud>().Count(f => f.enabled)} imgui / {Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>().Length} uitk · portraits {(PortraitStudio.Exists ? PortraitStudio.Instance.RigCount + "/" + PortraitStudio.Instance.RenderingCount : "-")}";
    }

    public static string VoiceLog() => VoiceDirector.Instance ? string.Join("\n", VoiceDirector.Instance.Core.log) : "no director";
}

public sealed class HudCompareHost : MonoBehaviour
{
    public string state = "waiting";
    PartyRunner r; string dir, fight; float delay, explore; int fights; bool inFight, busy;

    public void Init(PartyRunner runner, string outDir, string f, float d, float ex) { r = runner; dir = outDir; fight = f; delay = d; explore = ex; }

    bool Matches(CombatSim s) =>
        fight.StartsWith("boss:") ? s.Enemies.Any(x => x.isBoss && x.unitId == fight.Substring(5)) :
        int.TryParse(fight, out var n) ? fights == n : s.encounterName.Contains(fight);

    void Update()
    {
        if (busy) return;
        var e = r.encounter;
        bool f = e && e.Sim != null && e.Sim.outcome == CombatOutcome.Running;
        if (f && !inFight) fights++;
        inFight = f;
        if (!f || !Matches(e.Sim)) { Time.timeScale = explore; state = $"waiting · fights {fights}"; return; }
        Time.timeScale = 1f;
        if (e.Sim.time < delay) { state = $"fight t{e.Sim.time:0.0}"; return; }
        busy = true;
        StartCoroutine(Shoot());
    }

    IEnumerator Shoot()
    {
        Time.timeScale = 0f;
        state = "capturing";
        var hud = DsHud.Instance;
        var shots = new List<string>();
        foreach (var res in new[] { (1920, 1080, "1080"), (2560, 1440, "1440") })
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)res.Item1, (uint)res.Item2, "DS" + res.Item3);
            for (int i = 0; i < 12; i++) yield return null;
            hud.visible = false;
            for (int i = 0; i < 4; i++) yield return null;
            yield return Grab($"hud_none_{res.Item3}.png", shots);
            hud.visible = true;
            foreach (var t in DsHud.Themes)
            {
                hud.SetTheme(t);
                for (int i = 0; i < 8; i++) yield return null;
                yield return Grab($"hud_{t}_{res.Item3}.png", shots);
            }
        }
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        hud.SetTheme("A");
        var v = VoiceDirector.Instance;
        File.WriteAllText(Path.Combine(dir, "hud_compare.txt"),
            $"{U09HudCompare.Status()}\nvoice: {(v && v.Current != null ? v.Current.line.id + " · " + v.Subtitle : "-")}\n" + string.Join("\n", shots) + "\n--- voice log\n" + U09HudCompare.VoiceLog());
        state = "done " + shots.Count;
        Time.timeScale = 1f;
    }

    IEnumerator Grab(string name, List<string> shots)
    {
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG());
        shots.Add($"{name} {tex.width}x{tex.height}");
        Destroy(tex);
    }
}
