// CP039 full 1x playthrough probe (versioned copy: tools/unity/u09/U09Playthrough.cs): the U09 world plays its whole
// expedition at timeScale 1 (no fast-forward), in the editor's Play Mode at 1920x1080. Records per room: time spent and
// frame time (avg, p95, p99, worst) from unscaled delta; every fight: name, outcome, length, party deaths, Lord actions;
// console errors/warnings/exceptions (first messages kept); GC memory; the runner's final outcome and elapsed time.
// Writes <dir>/playthrough.json every 10 s (partial results survive) and at the end.
// Play() -> Arm(dir, maxMinutes) -> Status() until "done" -> StopPlay.Run / StopPlay.Save.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09Playthrough
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir, float maxMinutes)
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        var go = new GameObject("Playthrough"); Object.DontDestroyOnLoad(go);
        go.AddComponent<PlaythroughHost>().Init(dir, maxMinutes);
        return "armed";
    }

    public static string Status()
    {
        var go = GameObject.Find("Playthrough");
        var st = go ? go.GetComponents<MonoBehaviour>().Select(m => m.GetType().GetField("state")?.GetValue(m) as string).FirstOrDefault(x => x != null) : null;
        return st ?? "no host";
    }
}

public sealed class PlaythroughHost : MonoBehaviour
{
    public string state = "waiting";
    string dir; float maxSeconds, t, lastWrite;
    sealed class Room { public string name; public float seconds; public List<float> ft = new(); }
    readonly Dictionary<string, Room> rooms = new(); readonly List<string> order = new();
    readonly List<string> fights = new(); CombatSim cur; float curStart;
    int errors, warnings, exceptions; readonly List<string> firstErrors = new();
    long gcMax; string finalOutcome = "-"; bool ended;

    public void Init(string d, float maxMinutes)
    {
        dir = d; maxSeconds = maxMinutes * 60f;
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy() { Application.logMessageReceived -= OnLog; }

    void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Warning) { warnings++; return; }
        if (type == LogType.Log) return;
        if (type == LogType.Exception) exceptions++; else errors++;
        if (firstErrors.Count < 12) firstErrors.Add($"{type}: {msg.Split('\n')[0].Replace("\"", "'").Replace("\\", "/")}");
    }

    void Update()
    {
        if (state == "done") return;
        var r = FindAnyObjectByType<PartyRunner>();
        if (!r || !r.world) { state = "waiting for runner"; return; }
        Time.timeScale = 1f;
        float dt = Time.unscaledDeltaTime; t += dt;
        var room = r.world.Current?.name ?? "(poza salą)";
        if (!rooms.TryGetValue(room, out var rr)) { rr = rooms[room] = new Room { name = room }; order.Add(room); }
        rr.seconds += dt; if (t > 2f) rr.ft.Add(dt * 1000f);
        gcMax = System.Math.Max(gcMax, System.GC.GetTotalMemory(false));
        var s = r.encounter ? r.encounter.Sim : null;
        if (s != cur)
        {
            if (cur != null) Close(cur);
            cur = s; curStart = t;
        }
        if (cur != null && cur.outcome != CombatOutcome.Running && !closed.Contains(cur)) Close(cur);
        bool finished = r.outcome is PartyRunner.Outcome.Cleared or PartyRunner.Outcome.Stuck or PartyRunner.Outcome.Timeout;
        if (finished || t > maxSeconds) { finalOutcome = finished ? r.outcome.ToString() : $"probe limit {maxSeconds / 60f:0} min ({r.outcome})"; ended = true; }
        state = $"t{t:0}s · {room} · node {r.CurrentNode} · fights {fights.Count} · err {errors + exceptions}";
        if (ended || t - lastWrite > 10f) { lastWrite = t; Write(r); }
        if (ended) state = "done";
    }

    readonly HashSet<CombatSim> closed = new();
    void Close(CombatSim s)
    {
        if (!closed.Add(s)) return;
        int dead = s.Party.Count(h => !h.Alive);
        int lord = s.events.Count(e => e.kind == CombatEventKind.Lord);
        var ci = CultureInfo.InvariantCulture;
        fights.Add($"{{\"name\": \"{s.encounterName}\", \"outcome\": \"{s.outcome}\", \"sim_s\": {s.time.ToString("0.0", ci)}, \"real_s\": {(t - curStart).ToString("0.0", ci)}, \"party_dead\": {dead}, \"lord_events\": {lord}}}");
    }

    void Write(PartyRunner r)
    {
        var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder("{\n");
        sb.Append($" \"speed\": 1, \"real_s\": {t.ToString("0.0", ci)}, \"outcome\": \"{finalOutcome}\", \"runner_elapsed_s\": {r.Elapsed.ToString("0.0", ci)}, \"gc_max_mb\": {(gcMax / 1048576.0).ToString("0.0", ci)},\n");
        sb.Append($" \"console\": {{\"errors\": {errors}, \"exceptions\": {exceptions}, \"warnings\": {warnings}, \"first\": [{string.Join(", ", firstErrors.Select(e => "\"" + e + "\""))}]}},\n");
        sb.Append(" \"fights\": [\n  " + string.Join(",\n  ", fights) + "\n ],\n \"rooms\": [\n");
        sb.Append(string.Join(",\n", order.Select(n =>
        {
            var x = rooms[n]; var f = x.ft.OrderBy(v => v).ToList();
            float Q(float q) => f.Count == 0 ? 0 : f[(int)(q * (f.Count - 1))];
            return $"  {{\"room\": \"{n}\", \"seconds\": {x.seconds.ToString("0.0", ci)}, \"frames\": {f.Count}, \"ft_avg_ms\": {(f.Count > 0 ? f.Average() : 0).ToString("0.00", ci)}, \"ft_p95_ms\": {Q(0.95f).ToString("0.00", ci)}, \"ft_p99_ms\": {Q(0.99f).ToString("0.00", ci)}, \"ft_max_ms\": {(f.Count > 0 ? f[^1] : 0).ToString("0.0", ci)}}}";
        })));
        sb.Append("\n ]\n}\n");
        File.WriteAllText(Path.Combine(dir, "playthrough.json"), sb.ToString());
    }
}
