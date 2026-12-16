// CP043 room-by-room lighting board of all ten necropolis rooms (versioned copy: tools/unity/u09/U09RoomBoard.cs).
// Play Mode, U09 world, deterministic (no route timing - CP037's walk missed Plac and Schody): the expedition is
// stopped, the director's camera is held, and for every NecropolisWorld room the game camera takes the gameplay pose
// (pitch 55, yaw 18, distance 26 m) over the room's anchor, the room's atmosphere and streaming apply, the occlusion
// fader focuses there; after `settle` seconds the camera renders (no HUD) to 1600x900: <dir>/<nn>_<room>.png and
// rooms.json (mean luminance, p5/p50/p95, crushed < 0.03, clipped > 0.97). Optional `tag` names the set (before/after).
// Play() -> Arm(dir, settle, tag) -> Status() until "done" -> StopPlay.Run / StopPlay.Save.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09RoomBoard
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir, float settle, string tag)
    {
        Directory.CreateDirectory(dir);
        var go = new GameObject("RoomBoard"); Object.DontDestroyOnLoad(go);
        go.AddComponent<RoomBoardHost>().Init(dir, settle, tag);
        return "armed";
    }

    public static string Status()
    {
        var go = GameObject.Find("RoomBoard");
        var st = go ? go.GetComponents<MonoBehaviour>().Select(m => m.GetType().GetField("state")?.GetValue(m) as string).FirstOrDefault(x => x != null) : null;
        return st ?? "no host";
    }
}

public sealed class RoomBoardHost : MonoBehaviour
{
    public string state = "waiting";
    string dir, tag; float settle;
    public void Init(string d, float s, string t) { dir = d; settle = s; tag = t; StartCoroutine(Run()); }

    IEnumerator Run()
    {
        yield return new WaitForSeconds(2f);
        var director = FindAnyObjectByType<NecropolisDirector>(); var world = FindAnyObjectByType<NecropolisWorld>();
        var runner = FindAnyObjectByType<PartyRunner>();
        if (runner) runner.Stop();
        if (director) director.enabled = false;
        var cam = director && director.cam ? director.cam : Camera.main;
        var focus = new GameObject("BoardFocus").transform;
        var fader = director ? director.fader : null;
        if (fader) fader.focus = focus;
        if (world) world.focus = focus;
        var rows = new List<string>(); var ci = CultureInfo.InvariantCulture; int i = 0;
        foreach (var r in world.rooms)
        {
            i++;
            state = $"room {i}/{world.rooms.Count} {r.name}";
            var p = world.AnchorPoint(r);
            focus.position = p;
            world.ApplyAtmosphereNow(r);
            var rot = Quaternion.Euler(55f, 18f, 0);
            cam.transform.SetPositionAndRotation(p + Vector3.up * 1.2f - rot * Vector3.forward * 26f, rot);
            float t = 0; while (t < settle) { t += Time.unscaledDeltaTime; cam.transform.SetPositionAndRotation(p + Vector3.up * 1.2f - rot * Vector3.forward * 26f, rot); yield return null; }
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            var old = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = old;
            var px = tex.GetPixels32();
            var lum = px.Select(c => (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f).OrderBy(x => x).ToList();
            float Q(float q) => lum[(int)(q * (lum.Count - 1))];
            string safe = new string(r.name.Where(char.IsLetterOrDigit).ToArray());
            File.WriteAllBytes(Path.Combine(dir, $"{i:00}_{safe}.png"), tex.EncodeToPNG());
            rows.Add($"  {{\"i\": {i}, \"room\": \"{r.name}\", \"file\": \"{i:00}_{safe}.png\", \"mean\": {lum.Average().ToString("0.000", ci)}, \"p5\": {Q(0.05f).ToString("0.000", ci)}, \"p50\": {Q(0.5f).ToString("0.000", ci)}, \"p95\": {Q(0.95f).ToString("0.000", ci)}, " +
                     $"\"crushed\": {(lum.Count(x => x < 0.03f) / (float)lum.Count).ToString("0.000", ci)}, \"clipped\": {(lum.Count(x => x > 0.97f) / (float)lum.Count).ToString("0.0000", ci)}}}");
            Destroy(tex); rt.Release(); Destroy(rt);
            File.WriteAllText(Path.Combine(dir, "rooms.json"), $"{{\"tag\": \"{tag}\", \"camera\": \"pitch 55, yaw 18, distance 26 m over the room anchor, 1600x900, no HUD\", \"rooms\": [\n" + string.Join(",\n", rows) + "\n]}\n");
        }
        state = "done";
    }
}
