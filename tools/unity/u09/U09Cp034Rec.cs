// CP032: 1x recording of the Death King fight with frame-accurate voice and SFX timelines (versioned copy of
// AgentScripts/U09Cp034Rec.cs). Play() -> Arm(dir, "death_king", maxFrames, explore) -> Status(). Exploration runs fast
// and is not recorded. Per frame: voice line starts, every SFX played (SfxDirector.Timeline), the share of frames with a
// living hero inside the bottom HUD band (viewport y < 0.24) and the combat lighting blend; VFX counters at the end.
// Mux: python tools/audio/mux_sfx_timeline.py <dir> <out.mp4>
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Audio.Sfx;
using DungeonSovereign.Audio.Voice;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09Cp034Rec
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string outDir, string boss, int maxFrames, float explore)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>();
        if (!r) return "no runner";
        Application.runInBackground = true;
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);
        var paths = new Dictionary<string, string>();
        var vb = VoiceDirector.Instance ? VoiceDirector.Instance.bank : null;
        if (vb) foreach (var e in vb.clips) if (e.clip) paths["voice:" + e.key] = Path.GetFullPath(AssetDatabase.GetAssetPath(e.clip));
        var sb = SfxDirector.Instance ? SfxDirector.Instance.bank : null;
        if (sb) foreach (var e in sb.entries) foreach (var c in e.clips) if (c) paths["sfx:" + c.name] = Path.GetFullPath(AssetDatabase.GetAssetPath(c));
        new GameObject("Cp034Rec").AddComponent<Cp034RecHost>().Init(r, outDir, boss, maxFrames, explore, paths);
        return $"armed · clips {paths.Count} · sfx {(SfxDirector.Instance ? "on" : "MISSING")} · vfx {(Object.FindAnyObjectByType<CombatVfx>() ? "on" : "MISSING")} · light {(Object.FindAnyObjectByType<CombatLighting>() ? "on" : "MISSING")}";
    }

    public static string Status()
    {
        var go = GameObject.Find("Cp034Rec");   // script-run assemblies are per run: read the host state by reflection
        var st = go ? go.GetComponents<MonoBehaviour>().Select(m => m.GetType().GetField("state")?.GetValue(m) as string).FirstOrDefault(s => s != null) : null;
        var r = Object.FindAnyObjectByType<PartyRunner>();
        var e = r ? r.encounter : null;
        return $"{st ?? "no host"} · node {r?.CurrentNode} · fight {(e && e.Sim != null ? e.Sim.encounterName + " " + e.Sim.outcome + " t" + e.Sim.time.ToString("0") : "-")} · ts {Time.timeScale} · sfx played {(SfxDirector.Instance ? SfxDirector.Instance.Played : -1)}";
    }
}

public sealed class Cp034RecHost : MonoBehaviour
{
    public string state = "waiting";
    PartyRunner r; string dir, boss; int max; float explore; Dictionary<string, string> paths;
    DungeonSovereign.Dev.FrameRecorder rec; bool started, done; VoiceRequest last;
    readonly List<string> voice = new();
    float sfxClock0 = -1; int framesHud, framesTotal; float lightSum; int attempt;
    readonly List<string> lowFrames = new();

    public void Init(PartyRunner runner, string outDir, string b, int m, float ex, Dictionary<string, string> p) { r = runner; dir = outDir; boss = b; max = m; explore = ex; paths = p; }

    void Update()
    {
        if (done) return;
        var e = r.encounter;
        bool f = e && e.Sim != null && e.Sim.outcome == CombatOutcome.Running && e.Sim.Enemies.Any(x => x.isBoss && x.unitId == boss);
        if (!started)
        {
            if (!f) { Time.timeScale = explore; state = "waiting"; return; }
            Time.timeScale = 1f; started = true;
            if (SfxDirector.Instance) { SfxDirector.Instance.recordTimeline = true; SfxDirector.Instance.Timeline.Clear(); SfxDirector.Instance.ShadowTimeline.Clear(); }
            int tail = -1;
            rec = DungeonSovereign.Dev.FrameRecorder.BeginScreen(Path.Combine(dir, "frames"), max, 30, OnFrame, () =>
            {
                if (e.Sim != null && e.Sim.outcome == CombatOutcome.Running) return false;
                if (tail < 0) tail = 75;
                return --tail <= 0;
            });
            state = "recording"; return;
        }
        if (rec && !rec.Done) { state = $"recording {rec.Written}"; return; }
        Finish();
    }

    void OnFrame(int i)
    {
        var sfx = SfxDirector.Instance;
        if (i == 0 && sfx) sfxClock0 = sfx.Clock;
        var v = VoiceDirector.Instance;
        var cur = v ? v.Current : null;
        if (cur != null && cur != last)
        {
            var key = cur.line.Clip(v.polish);
            paths.TryGetValue("voice:" + (key ?? ""), out var p);
            voice.Add($"{{\"frame\":{i},\"t\":{F(i / 30f)},\"id\":\"{cur.line.id}\",\"clip\":{(p != null ? "\"" + p.Replace("\\", "/") + "\"" : "null")},\"subtitle\":\"{v.Subtitle.Replace("\"", "'")}\"}}");
        }
        last = cur;
        // framing: a living hero inside the bottom HUD band
        var cam = Camera.main; var e = r.encounter;
        if (cam && e && e.Sim != null)
        {
            framesTotal++;
            float lo = 1f;
            foreach (var a in e.actors.Values) if (a.t && a.c.side == Side.Party && a.c.Alive) { var vp = cam.WorldToViewportPoint(a.t.position + Vector3.up); if (vp.z > 0) lo = Mathf.Min(lo, vp.y); }
            if (lo < 0.24f) { framesHud++; if (lowFrames.Count < 40) lowFrames.Add($"{i}:{lo:0.00}"); }
        }
        var cl = Object.FindAnyObjectByType<CombatLighting>(); if (cl) lightSum += cl.Blend(0);
    }

    void Finish()
    {
        done = true; state = "writing";
        var sfx = SfxDirector.Instance;
        var lines = new List<string>();
        var shadow = new List<string>();
        if (sfx) { Shots(sfx.Timeline, lines); Shots(sfx.ShadowTimeline, shadow); }
        var duck = new List<string>();
        if (sfx) foreach (var w in sfx.Core.duckLog) { if (w.to < sfxClock0) continue; duck.Add($"{{\"from\":{F(w.from - sfxClock0)},\"to\":{F(w.to - sfxClock0)},\"db\":{F(w.db)}}}"); }
        File.WriteAllText(Path.Combine(dir, "sfx_timeline_v1.json"), "[\n" + string.Join(",\n", shadow) + "\n]\n");
        File.WriteAllText(Path.Combine(dir, "sfx_duck.json"), "[\n" + string.Join(",\n", duck) + "\n]\n");
        string Counters(SfxDirectorCore c) => c == null ? "null" : $"{{\"mixV2\": {(c.mixV2 ? "true" : "false")}, \"requested\": {c.requested}, \"admitted\": {c.accepted}, \"dropped_gap\": {c.droppedGap}, \"dropped_voices\": {c.droppedVoices}, \"dropped_coincident\": {c.droppedCoincident}, \"stolen\": {c.stolen}, \"missing\": {{{string.Join(", ", c.missing.Select(kv => $"\"{kv.Key}\": {kv.Value}"))}}}}}";
        File.WriteAllText(Path.Combine(dir, "director.json"), "{" + $"\"live\": {Counters(sfx ? sfx.Core : null)}, \"shadow\": {Counters(sfx ? sfx.Shadow : null)}, " +
            $"\"cpu_ms_mean\": {(sfx && sfx.CpuFrames > 0 ? (sfx.CpuMs / sfx.CpuFrames).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) : "null")}, \"cpu_ms_max\": {(sfx ? sfx.CpuMaxMs.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) : "null")}, \"cpu_frames\": {(sfx ? sfx.CpuFrames : 0)}, \"note\": \"counters cover the whole session (exploration at speed + the recorded fight)\"}}\n");
        File.WriteAllText(Path.Combine(dir, "voice_timeline.json"), "[\n" + string.Join(",\n", voice) + "\n]\n");
        File.WriteAllText(Path.Combine(dir, "sfx_timeline.json"), "[\n" + string.Join(",\n", lines) + "\n]\n");
        var vfx = Object.FindAnyObjectByType<CombatVfx>();
        var e = r.encounter;
        File.WriteAllText(Path.Combine(dir, "rec.json"), "{" +
            $"\"frames\": {rec?.Written}, \"sfx_cues\": {lines.Count}, \"sfx_admitted\": {(sfx ? sfx.Core.accepted : 0)}, \"sfx_dropped_gap\": {(sfx ? sfx.Core.droppedGap : 0)}, \"sfx_dropped_voices\": {(sfx ? sfx.Core.droppedVoices : 0)}, " +
            $"\"voice_lines\": {voice.Count}, \"frames_hero_in_hud_band\": {framesHud}, \"frames_measured\": {framesTotal}, \"hud_band_share\": {F(framesTotal > 0 ? framesHud / (float)framesTotal : 0)}, " +
            $"\"combat_light_mean_blend\": {F(framesTotal > 0 ? lightSum / framesTotal : 0)}, \"vfx_spears\": {(vfx ? vfx.spears : -1)}, \"vfx_wards\": {(vfx ? vfx.wards : -1)}, \"vfx_prayers\": {(vfx ? vfx.prayers : -1)}, " +
            $"\"outcome\": \"{(e && e.Sim != null ? e.Sim.outcome.ToString() : "-")}\", \"fight_s\": {F(e && e.Sim != null ? e.Sim.time : 0)}, \"interrupts_landed\": {(e && e.Sim != null ? e.Sim.interruptsLanded : -1)}, \"interrupts_late\": {(e && e.Sim != null ? e.Sim.interruptsLate : -1)}, \"low_frames\": \"{string.Join(" ", lowFrames)}\"}}\n");
        if (e && e.Sim != null) File.WriteAllText(Path.Combine(dir, "fight_events.txt"), string.Join("\n", e.Sim.events.Select(x => $"{x.t,7:0.0} {x.kind,-12} {x.text}")));
        if (sfx) sfx.recordTimeline = false;
        state = "done";
    }

    void Shots(List<SfxDirector.Shot> src, List<string> outLines)
    {
        foreach (var s in src)
        {
            float t = s.t - sfxClock0; if (t < 0) continue;
            paths.TryGetValue("sfx:" + s.clip, out var p);
            if (p == null) continue;
            outLines.Add($"{{\"t\":{F(t)},\"key\":\"{s.key}\",\"clip\":\"{p.Replace("\\", "/")}\",\"gain\":{F(s.volume)},\"pan\":{F(s.pan)},\"p\":{s.priority}}}");
        }
    }

    static string F(float v) => v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
}
