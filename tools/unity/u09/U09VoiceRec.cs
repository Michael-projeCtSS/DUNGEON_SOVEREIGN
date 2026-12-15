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

/// CP030 AUD-01/AUD-02/UI-01..03: real boss fight at game time 1x with the single DS HUD, talking head and voice.
/// 1) exploration runs fast (not recorded); 2) when the Death King fight starts, JPEG frames are recorded at 30 fps
/// (Time.captureFramerate) and every voice line start is logged with its frame number -> voice_timeline.json (the clips
/// are muxed at exactly those times by tools/audio/mux_voice_timeline.py, so speech and subtitles stay in sync);
/// 3) after the recording, at the next spoken line (or fight end) the game is paused and the same frame is captured
/// with HUD themes A/B/C and without HUD, at 1080p and 1440p.
public static class U09VoiceRec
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
        var clipPaths = new Dictionary<string, string>();
        var bank = VoiceDirector.Instance ? VoiceDirector.Instance.bank : null;
        if (bank) foreach (var e in bank.clips) if (e.clip) clipPaths[e.key] = Path.GetFullPath(AssetDatabase.GetAssetPath(e.clip));
        new GameObject("VoiceRec").AddComponent<VoiceRecHost>().Init(r, outDir, boss, maxFrames, explore, clipPaths);
        return $"armed · clips {clipPaths.Count}";
    }

    public static string Status()
    {
        var r = Object.FindAnyObjectByType<PartyRunner>();
        var e = r ? r.encounter : null;
        var v = VoiceDirector.Instance;
        var host = GameObject.Find("VoiceRec");
        return $"{(host ? host.name + ":" + host.GetComponents<MonoBehaviour>().Select(m => m.GetType().GetField("state")?.GetValue(m)).FirstOrDefault() : "no host")} · node {r?.CurrentNode} · fight {(e && e.Sim != null ? e.Sim.encounterName + " " + e.Sim.outcome + " t" + e.Sim.time.ToString("0") : "-")} · ts {Time.timeScale} · voice {(v && v.Current != null ? v.Current.line.id : "-")} · portraits {(PortraitStudio.Exists ? PortraitStudio.Instance.RigCount + "/" + PortraitStudio.Instance.RenderingCount : "-")}";
    }
}

public sealed class VoiceRecHost : MonoBehaviour
{
    public string state = "waiting";
    PartyRunner r; string dir, boss; int max; float explore; Dictionary<string, string> clips;
    DungeonSovereign.Dev.FrameRecorder rec; bool started, shooting, done; VoiceRequest last;
    readonly List<string> timeline = new();
    readonly List<string> perf = new();
    float lastReal;

    public void Init(PartyRunner runner, string outDir, string b, int m, float ex, Dictionary<string, string> c) { r = runner; dir = outDir; boss = b; max = m; explore = ex; clips = c; }

    void Update()
    {
        if (done || shooting) return;
        var e = r.encounter;
        bool f = e && e.Sim != null && e.Sim.outcome == CombatOutcome.Running && e.Sim.Enemies.Any(x => x.isBoss && x.unitId == boss);
        if (!started)
        {
            if (!f) { Time.timeScale = explore; state = "waiting"; return; }
            Time.timeScale = 1f;
            started = true;
            lastReal = Time.realtimeSinceStartup;
            int tail = -1;
            rec = DungeonSovereign.Dev.FrameRecorder.BeginScreen(Path.Combine(dir, "frames"), max, 30, OnFrame, () =>
            {
                if (e.Sim != null && e.Sim.outcome == CombatOutcome.Running) return false;
                if (tail < 0) tail = 75;
                return --tail <= 0;
            });
            state = "recording";
            return;
        }
        if (rec && !rec.Done) { state = $"recording {rec.Written}"; return; }
        // recording finished: wait for the next spoken line (talking head visible) or the end of the fight
        var v = VoiceDirector.Instance;
        bool talking = v && v.Current != null && v.Progress > 0.25f;
        bool over = !(e && e.Sim != null && e.Sim.outcome == CombatOutcome.Running);
        state = "waiting for a line";
        if (talking || over) { shooting = true; StartCoroutine(Shoot()); }
    }

    void OnFrame(int i)
    {
        var v = VoiceDirector.Instance;
        float now = Time.realtimeSinceStartup;
        if (i > 0) perf.Add(((now - lastReal) * 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
        lastReal = now;
        var cur = v ? v.Current : null;
        if (cur != null && cur != last)
        {
            var key = cur.line.Clip(v.polish);
            clips.TryGetValue(key ?? "", out var path);
            timeline.Add($"{{\"frame\":{i},\"t\":{(i / 30f).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)},\"id\":\"{cur.line.id}\",\"speaker\":\"{cur.line.speakerName}\",\"clip\":{(path != null ? "\"" + path.Replace("\\", "/") + "\"" : "null")},\"subtitle\":\"{v.Subtitle.Replace("\"", "'")}\"}}");
        }
        last = cur;
    }

    IEnumerator Shoot()
    {
        Time.timeScale = 0f;
        var hud = DsHud.Instance;
        var shots = new List<string>();
        foreach (var res in new[] { (1920u, 1080u, "1080"), (2560u, 1440u, "1440") })
        {
            PlayModeWindow.SetCustomRenderingResolution(res.Item1, res.Item2, "DS" + res.Item3);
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
        File.WriteAllText(Path.Combine(dir, "voice_timeline.json"), "[\n" + string.Join(",\n", timeline) + "\n]\n");
        File.WriteAllText(Path.Combine(dir, "frame_ms.txt"), string.Join("\n", perf));
        File.WriteAllText(Path.Combine(dir, "rec.txt"),
            $"frames {rec?.Written}\nshot at: {U09VoiceRec.Status()}\nsubtitle: {(v ? v.Subtitle : "-")}\n" + string.Join("\n", shots) + "\n--- voice log\n" + (v ? string.Join("\n", v.Core.log) : ""));
        state = "done";
        done = true;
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
