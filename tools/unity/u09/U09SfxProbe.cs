// CP038 audio-event gate in the real game (versioned copy: tools/unity/u09/U09SfxProbe.cs): the Death King fight at 1x
// (exploration fast, not measured), SfxDirector timeline on; 5 s after the fight ends writes <dir>/sfx_probe.json - plays
// per contract key, keys the bank lacked (fallback used or silent), requested/accepted, outcome and fight length.
// Play() -> Arm(dir, explore) -> Status() until "done" -> StopPlay.Run / StopPlay.Save.
using System.Globalization;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Audio.Sfx;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09SfxProbe
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir, float explore)
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        var go = new GameObject("SfxProbe"); Object.DontDestroyOnLoad(go);
        go.AddComponent<SfxProbeHost>().Init(dir, explore);
        return "armed";
    }

    public static string Status()
    {
        var go = GameObject.Find("SfxProbe");
        var st = go ? go.GetComponents<MonoBehaviour>().Select(m => m.GetType().GetField("state")?.GetValue(m) as string).FirstOrDefault(x => x != null) : null;
        return st ?? "no host";
    }
}

public sealed class SfxProbeHost : MonoBehaviour
{
    public string state = "waiting";
    string dir; float explore, after = -1f, fightLen; int t0; CombatSim boss; string outcome;

    public void Init(string d, float ex) { dir = d; explore = ex; }

    void Update()
    {
        if (state == "done") return;
        var r = FindAnyObjectByType<PartyRunner>(); var sd = SfxDirector.Instance;
        if (!r || !sd) { state = "waiting for runner"; return; }
        var s = r.encounter ? r.encounter.Sim : null;
        bool dk = s != null && s.Enemies.Any(x => x.isBoss && x.unitId == "death_king");
        if (boss == null)
        {
            if (dk) { boss = s; Time.timeScale = 1f; sd.recordTimeline = true; t0 = sd.Timeline.Count; state = "fight"; }
            else { Time.timeScale = explore; state = $"exploring · node {r.CurrentNode}"; }
            return;
        }
        if (after < 0f)
        {
            if (boss.outcome == CombatOutcome.Running) { state = $"fight t{boss.time:0}"; return; }
            after = 0f; fightLen = boss.time; outcome = boss.outcome.ToString();
        }
        after += Time.unscaledDeltaTime;
        if (after < 5f) { state = "after fight"; return; }
        var ci = CultureInfo.InvariantCulture;
        var plays = sd.Timeline.Skip(t0).GroupBy(x => x.key).OrderByDescending(g => g.Count()).Select(g => $"\"{g.Key}\": {g.Count()}");
        var miss = sd.Core.missing.OrderByDescending(kv => kv.Value).Select(kv => $"\"{kv.Key}\": {kv.Value}");
        File.WriteAllText(Path.Combine(dir, "sfx_probe.json"), "{" +
            $"\"fight\": \"Król Śmierci\", \"speed\": 1, \"outcome\": \"{outcome}\", \"fight_s\": {fightLen.ToString("0.0", ci)}, \"requested\": {sd.Core.requested}, \"accepted\": {sd.Core.accepted}, " +
            $"\"plays\": {{{string.Join(", ", plays)}}}, \"missing_in_bank\": {{{string.Join(", ", miss)}}}}}\n");
        sd.recordTimeline = false; Time.timeScale = 1f; state = "done";
    }
}
