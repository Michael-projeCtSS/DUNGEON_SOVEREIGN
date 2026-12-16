using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using DungeonSovereign.UI.Hud;
using DungeonSovereign.UI.Portraits;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// VIS-02/03 (U09, OPERATION VISUAL OVERHAUL): one identical real gameplay frame of the Death King fight with the legacy
/// HUD, no HUD and the three V2 prototypes (A Classic Strategy, B Dungeon Overlord, C Sovereign Tactical) in the crypt
/// theme at 1080p and 1440p, plus each layout in the kingdoms and tribes themes at 1080p. Game paused (timeScale 0) while
/// capturing so every shot shows the same state.
///   Play() → Arm(dir, "boss:death_king", delay, explore) → Status() until "done" → StopPlay
public static class U09VisHud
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
        new GameObject("VisHud").AddComponent<VisHudHost>().Init(r, outDir, fight, delay, explore);
        return "armed";
    }

    public static string Status()
    {
        var h = Object.FindAnyObjectByType<VisHudHost>();
        var r = Object.FindAnyObjectByType<PartyRunner>();
        var e = r ? r.encounter : null;
        var v = SovHud.Instance;
        return $"{(h ? h.state : "no host")} · node {r?.CurrentNode} · fight {(e && e.Sim != null ? e.Sim.encounterName + " " + e.Sim.outcome + " t" + e.Sim.time.ToString("0") : "-")} · ts {Time.timeScale} · v2 {(v ? v.layout + "/" + v.faction : "none")} · portraits {(PortraitStudio.Exists ? PortraitStudio.Instance.RigCount + "/" + PortraitStudio.Instance.RenderingCount : "-")}";
    }
}

public sealed class VisHudHost : MonoBehaviour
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
        var v2 = SovHud.Instance ? SovHud.Instance : FindAnyObjectByType<NecropolisDirector>().gameObject.AddComponent<SovHud>();
        var shots = new List<string>();
        var timing = new List<string>();
        foreach (var res in new[] { (1920, 1080, "1080"), (2560, 1440, "1440") })
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)res.Item1, (uint)res.Item2, "DS" + res.Item3);
            for (int i = 0; i < 12; i++) yield return null;
            v2.SetLayout("");
            hud.visible = false;
            for (int i = 0; i < 4; i++) yield return null;
            yield return Grab($"none_{res.Item3}.png", shots);
            hud.visible = true;
            hud.SetTheme("A");
            for (int i = 0; i < 8; i++) yield return null;
            yield return Grab($"legacy_{res.Item3}.png", shots);
            foreach (var fac in SovHud.Factions)
            {
                if (fac != "crypt" && res.Item3 != "1080") continue;
                foreach (var l in SovHud.Layouts)
                {
                    v2.SetLayout(l, fac);
                    for (int i = 0; i < 14; i++) yield return null;   // portraits render, transitions settle
                    var t0 = Time.realtimeSinceStartup;
                    for (int i = 0; i < 30; i++) yield return null;
                    timing.Add($"{l}/{fac}/{res.Item3}: {(Time.realtimeSinceStartup - t0) / 30 * 1000:0.00} ms/frame (paused game, editor)");
                    yield return Grab($"v2_{l}_{fac}_{res.Item3}.png", shots);
                }
            }
        }
        v2.SetLayout("");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        File.WriteAllText(Path.Combine(dir, "vis_hud.txt"), U09VisHud.Status() + "\n" + string.Join("\n", shots) + "\n--- frame time\n" + string.Join("\n", timing));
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
