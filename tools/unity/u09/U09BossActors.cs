using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using DungeonSovereign.UI.Portraits;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// CHARACTER RECONSTRUCTION A1/A2: which prefab each boss and hero actually uses in the necropolis world, plus a
/// game-camera frame of every boss fight (1920x1080, HUD hidden). Play() -> Arm(dir) -> wait for actors.txt -> StopPlay
public static class U09BossActors
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>();
        if (!r) return "no runner";
        Directory.CreateDirectory(dir);
        new GameObject("BossActorsProbe").AddComponent<BossActorsHost>().Init(r, dir);
        return "armed";
    }
}

public sealed class BossActorsHost : MonoBehaviour
{
    PartyRunner r; string dir; readonly List<string> log = new(); readonly HashSet<string> seen = new(); bool busy; float t0;
    public void Init(PartyRunner runner, string d) { r = runner; dir = d; t0 = Time.realtimeSinceStartup; }

    static string Src(GameObject g)
    {
        var id = g.GetComponentInParent<PortraitIdentity>();
        return id && id.sourcePrefab ? id.sourcePrefab.name : "(no identity)";
    }

    void Update()
    {
        if (busy) return;
        if (Time.realtimeSinceStartup - t0 > 900) { Finish("timeout"); return; }
        var e = r.encounter;
        bool f = e && e.Sim != null && e.Sim.outcome == CombatOutcome.Running;
        if (!f) { Time.timeScale = 6f; if (seen.Contains("death_king") && (e == null || e.Sim == null || e.Sim.outcome != CombatOutcome.Running)) Finish("done"); return; }
        var boss = e.Sim.Enemies.FirstOrDefault(x => x.isBoss);
        if (boss == null || seen.Contains(boss.unitId)) { Time.timeScale = 6f; return; }
        Time.timeScale = 1f;
        if (e.Sim.time < 4f) return;
        busy = true;
        StartCoroutine(Shoot(boss.unitId));
    }

    IEnumerator Shoot(string id)
    {
        seen.Add(id);
        Time.timeScale = 0f;
        foreach (var c in r.encounter.Sim.Enemies) log.Add($"{id}: enemy {c.unitId} boss={c.isBoss} prefabPath={c.prefabPath}");
        foreach (var pi in FindObjectsByType<PortraitIdentity>(FindObjectsSortMode.None).OrderBy(p => p.family).ThenBy(p => p.name))
            log.Add($"{id}: {pi.family} {pi.name} <- {(pi.sourcePrefab ? pi.sourcePrefab.name : "?")} id={pi.heroId} pos={pi.transform.position}");
        var hud = DungeonSovereign.UI.Hud.DsHud.Instance; if (hud) hud.visible = false;
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        for (int i = 0; i < 12; i++) yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        // also the SovHud is off by default (legacy HUD hidden above)
        File.WriteAllBytes(Path.Combine(dir, $"game_{id}.png"), tex.EncodeToPNG()); Destroy(tex);
        if (hud) hud.visible = true;
        Time.timeScale = 1f;
        busy = false;
    }

    void Finish(string why)
    {
        busy = true;
        log.Add("end: " + why + " seen " + string.Join(",", seen));
        File.WriteAllText(Path.Combine(dir, "actors.txt"), string.Join("\n", log));
        Time.timeScale = 1f;
    }
}
