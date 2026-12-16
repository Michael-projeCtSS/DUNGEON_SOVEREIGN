// CP037 room-by-room lighting audit in the real game (versioned copy: tools/unity/u09/U09RoomWalk.cs). Play Mode, U09
// world: the party walks its route (timeScale 4 outside fights); for every NecropolisWorld room the party enters, after
// `settle` seconds of game time inside it, the game camera (occlusion fading, runtime lights, room atmosphere, post) is
// rendered without HUD to 1600x900: <dir>/<nn>.png and rooms.json (mean luminance, p5/p50/p95, crushed < 0.03,
// clipped > 0.97, combat or not). Rooms the route never enters are listed as not visited.
// CP037 A/B: in rooms touched by U09RoomLightTune the same frame is rendered twice - as built (after) and with the
// pre-CP037 light values and ambient restored for that one render (before) - <nn>_before.png / <nn>.png.
// Play() -> Arm(dir, settle) -> Status() until "done" -> StopPlay.Run / StopPlay.Save.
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

public static class U09RoomWalk
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir, float settle)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>(); if (!r || !r.world) return "no runner/world";
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        new GameObject("RoomWalk").AddComponent<RoomWalkHost>().Init(r, dir, settle);
        return "armed";
    }

    public static string Status()
    {
        // the host's type lives in the Arm run's assembly: find it by name, read `state` by reflection
        var go = GameObject.Find("RoomWalk");
        var st = go ? go.GetComponents<MonoBehaviour>().Select(m => m.GetType().GetField("state")?.GetValue(m) as string).FirstOrDefault(x => x != null) : null;
        return st ?? "no host";
    }
}

public sealed class RoomWalkHost : MonoBehaviour
{
    public string state = "walking";
    PartyRunner r; string dir; float settle, inRoom; NecropolisWorld.Room room;
    readonly List<string> rows = new(); readonly HashSet<string> done = new();
    RenderTexture rt; Texture2D tex;

    public void Init(PartyRunner runner, string d, float s) { r = runner; dir = d; settle = s; DontDestroyOnLoad(gameObject); }

    void Update()
    {
        if (state == "done") return;
        if (!r || !r.world) { r = FindAnyObjectByType<PartyRunner>(); if (!r || !r.world) { state = "waiting for runner"; return; } }
        var e = r.encounter; bool fight = e && e.Sim != null && e.Sim.outcome == CombatOutcome.Running;
        Time.timeScale = fight ? 2f : 4f;
        var cur = r.world.Current;
        if (cur != room) { room = cur; inRoom = 0; }
        inRoom += Time.deltaTime;
        if (room != null && !done.Contains(room.name) && inRoom >= settle) Capture(room, fight);
        bool finished = r.outcome is PartyRunner.Outcome.Cleared or PartyRunner.Outcome.Stuck or PartyRunner.Outcome.Timeout;
        state = $"room {room?.name ?? "-"} · captured {done.Count}/{r.world.rooms.Count} · outcome {r.outcome}";
        if (done.Count == r.world.rooms.Count || finished) Finish();
    }

    public void Finish() { Write(); Time.timeScale = 1f; state = "done"; }

    void Write()
    {
        var sb = new StringBuilder("[\n");
        sb.Append(string.Join(",\n", rows));
        foreach (var x in r.world.rooms.Where(x => !done.Contains(x.name))) sb.Append($",\n  {{\"room\": \"{x.name}\", \"visited\": false}}");
        File.WriteAllText(Path.Combine(dir, "rooms.json"), sb.Append("\n]\n").ToString());
    }

    // pre-CP037 values (U09RoomLightTune log): room, light path, intensity, range; ambient divisor per room
    static readonly (string room, string path, float i, float range)[] Before =
    {
        ("Ossuarium", "W_Lights/Oss_Circle", 22.1f, 26f), ("Ossuarium", "W_Lights/Oss_Stair", 14f, 16f),
        ("Przedsionek krypty", "W_Lights/Brazier", 48f, 11.2f),
        ("Sanktuarium pieczęci", "W_Lights/San_Crystal", 30f, 30f), ("Sanktuarium pieczęci", "W_Lights/San_Dome", 10.2f, 30f),
        ("Krypta Pana Kości", "W_Krypta/Rotunda_Lights/Crystal_Core", 675f, 38f), ("Krypta Pana Kości", "W_Krypta/Rotunda_Lights/Altar_Key", 442f, 30f),
    };
    static readonly string[] AmbientRooms = { "Ossuarium", "Przedsionek krypty", "Sanktuarium pieczęci" };
    static string LightPath(Transform t) => t.parent ? LightPath(t.parent) + "/" + t.name : t.name;

    string Render(Camera cam, string file, out float[] lum)
    {
        var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
        lum = tex.GetPixels32().Select(c => (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f).OrderBy(v => v).ToArray();
        var l = lum; float Q(float q) => l[(int)(q * (l.Length - 1))];
        var ci = CultureInfo.InvariantCulture;
        return $"\"mean\": {lum.Average().ToString("0.000", ci)}, \"p5\": {Q(0.05f).ToString("0.000", ci)}, \"p50\": {Q(0.5f).ToString("0.000", ci)}, \"p95\": {Q(0.95f).ToString("0.000", ci)}, \"crushed\": {(lum.Count(v => v < 0.03f) / (float)lum.Length).ToString("0.000", ci)}, \"clipped\": {(lum.Count(v => v > 0.97f) / (float)lum.Length).ToString("0.0000", ci)}";
    }

    void Capture(NecropolisWorld.Room x, bool fight)
    {
        var cam = Camera.main; if (!cam) return;
        rt ??= new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        tex ??= new Texture2D(1600, 900, TextureFormat.RGB24, false);
        int i = r.world.rooms.IndexOf(x) + 1;
        var ci = CultureInfo.InvariantCulture;
        string after = Render(cam, $"{i:00}.png", out _), before = null;
        var touched = Before.Where(b => b.room == x.name).ToList();
        if (touched.Count > 0)
        {
            var all = FindObjectsByType<Light>(FindObjectsInactive.Include);
            var saved = new List<(Light l, float i, float r)>();
            foreach (var b in touched)
                foreach (var l in all.Where(l => r.world.RoomAt(l.transform.position) == x && LightPath(l.transform) == b.path))
                { saved.Add((l, l.intensity, l.range)); l.intensity = b.i; l.range = b.range; }
            var (sky, eq, gr) = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
            if (AmbientRooms.Contains(x.name)) { RenderSettings.ambientSkyColor = sky / 1.3f; RenderSettings.ambientEquatorColor = eq / 1.3f; RenderSettings.ambientGroundColor = gr / 1.3f; }
            before = Render(cam, $"{i:00}_before.png", out _);
            foreach (var (l, li, lr) in saved) { l.intensity = li; l.range = lr; }
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = eq; RenderSettings.ambientGroundColor = gr;
        }
        rows.Add($"  {{\"i\": {i}, \"room\": \"{x.name}\", \"visited\": true, \"fight\": {(fight ? "true" : "false")}, \"node\": \"{r.CurrentNode}\", {after}{(before != null ? ", \"before\": {" + before + "}" : "")}{Amb(ci)}}}");
        done.Add(x.name);
        Write();                                           // partial results survive a stopped run
    }

    // CP037: ambience state at the capture (layers playing, loop handovers so far, gains of the audible layers)
    static string Amb(CultureInfo ci)
    {
        var a = DungeonSovereign.Audio.Ambience.AmbienceDirector.Instance;
        if (!a) return ", \"ambience\": null";
        var g = string.Join(", ", a.core.Gains.Where(kv => kv.Value > 0.01f).Select(kv => $"\"{kv.Key}\": {kv.Value.ToString("0.00", ci)}"));
        return $", \"ambience\": {{\"room\": \"{a.core.Room}\", \"playing\": {a.Playing}, \"handovers\": {a.Handovers}, \"gains\": {{{g}}}}}";
    }
}
