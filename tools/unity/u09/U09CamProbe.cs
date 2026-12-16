// CP036 framing probe (versioned copy of AgentScripts/U09CamProbe.cs): plays the Death King fight at 1x (the camera
// follows in real time) with NecropolisDirector.framingV2 on or off and measures, per frame, where the LIVING heroes are
// in the viewport: frames with a hero outside the side margins (x < 0.06 or > 0.94), under the HUD band (y < 0.27),
// over the boss frame (y > 0.86) or off screen; the zoom-out factor. CP036: the controller holds the lowest hero right at
// the band edge, so the headline numbers use a 0.02 tolerance (clear_*); the strict ones stay for reference. Screenshots with HUD at fight seconds 30/60/90/120.
// Play() -> Arm(dir, v2, seconds) -> Status() until "done" -> StopPlay.Run / StopPlay.Save.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09CamProbe
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir, bool v2, float seconds)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>(); if (!r) return "no runner";
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        NecropolisDirector.framingV2 = v2;
        new GameObject("CamProbe").AddComponent<CamProbeHost>().Init(r, dir, seconds, v2);
        return "armed v2=" + v2;
    }

    public static string Status()
    {
        var go = GameObject.Find("CamProbe");
        var st = go ? go.GetComponents<MonoBehaviour>().Select(m => m.GetType().GetField("state")?.GetValue(m) as string).FirstOrDefault(s => s != null) : null;
        return st ?? "no host";
    }
}

public sealed class CamProbeHost : MonoBehaviour
{
    public string state = "waiting";
    PartyRunner r; string dir; float seconds; bool v2;
    int frames, side, low, high, off, any, cSide, cLow, cHigh, cAny, tall; float zoomSum, zoomMax; int shot;
    readonly float[] shots = { 30f, 60f, 90f, 120f };
    readonly List<string> worst = new();

    public void Init(PartyRunner runner, string d, float s, bool framing) { r = runner; dir = d; seconds = s; v2 = framing; }

    void LateUpdate()
    {
        if (state == "done") return;
        var e = r.encounter; var s = e ? e.Sim : null;
        bool f = s != null && s.outcome == CombatOutcome.Running && s.Enemies.Any(x => x.isBoss && x.unitId == "death_king");
        if (!f) { if (frames > 0) Finish(); else Time.timeScale = 8f; return; }
        Time.timeScale = 1f;
        if (s.time > seconds) { Finish(); return; }
        var cam = Camera.main; var nd = FindAnyObjectByType<NecropolisDirector>();
        if (!cam || !nd) return;
        frames++;
        bool bS = false, bL = false, bH = false, bO = false, tS = false, tL = false, tH = false;
        float lo = 1f, hi = 0f; const float tol = 0.02f;
        foreach (var a in e.actors.Values)
        {
            if (!a.t || a.c.side != Side.Party || !a.c.Alive) continue;
            var v = cam.WorldToViewportPoint(a.t.position + Vector3.up);
            if (v.z <= 0 || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) bO = true;
            if (v.x < nd.safeLeft || v.x > nd.safeRight) bS = true;
            if (v.y < nd.safeBottom) bL = true;
            if (v.y > nd.safeTop) bH = true;
            if (v.x < nd.safeLeft - tol || v.x > nd.safeRight + tol) tS = true;
            if (v.y < nd.safeBottom - tol) tL = true;
            if (v.y > nd.safeTop + tol) tH = true;
            lo = Mathf.Min(lo, v.y); hi = Mathf.Max(hi, v.y);
        }
        if (tS) cSide++; if (tL) cLow++; if (tH) cHigh++; if (tS || tL || tH || bO) cAny++;
        if (hi - lo > nd.safeTop - nd.safeBottom - 0.04f) tall++;
        if (bS) side++; if (bL) low++; if (bH) high++; if (bO) off++;
        if (bS || bL || bH || bO) { any++; if (worst.Count < 30 && frames % 15 == 0) worst.Add($"{s.time:0.0}s{(bS ? " side" : "")}{(bL ? " low" : "")}{(bH ? " high" : "")}{(bO ? " OFF" : "")}"); }
        zoomSum += nd.ZoomOut; zoomMax = Mathf.Max(zoomMax, nd.ZoomOut);
        if (shot < shots.Length && s.time >= shots[shot]) { ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"t{shots[shot]:000}.png")); shot++; }
        state = $"measuring t{s.time:0} frames {frames}";
    }

    void Finish()
    {
        var c = System.Globalization.CultureInfo.InvariantCulture;
        string P(int n) => (frames > 0 ? n / (float)frames : 0f).ToString("0.0000", c);
        File.WriteAllText(Path.Combine(dir, "camera_probe.json"), "{" +
            $"\"framingV2\": {(v2 ? "true" : "false")}, \"frames\": {frames}, \"any_outside\": {P(any)}, \"side\": {P(side)}, \"under_hud\": {P(low)}, \"over_boss_frame\": {P(high)}, \"off_screen\": {P(off)}, " +
            $"\"clear_any_outside\": {P(cAny)}, \"clear_side\": {P(cSide)}, \"clear_under_hud\": {P(cLow)}, \"clear_over_boss_frame\": {P(cHigh)}, \"party_taller_than_band\": {P(tall)}, " +
            $"\"zoom_mean\": {(frames > 0 ? zoomSum / frames : 1f).ToString("0.000", c)}, \"zoom_max\": {zoomMax.ToString("0.000", c)}, \"samples\": [{string.Join(", ", worst.Select(w => "\"" + w + "\""))}]}}\n");
        state = "done";
    }
}
