// CP035 VFX evidence (versioned copy of AgentScripts/U09Cp035Vfx.cs): in a real Death King fight, waits until a
// telegraphed area is late in its cast (k >= 0.8) while the tank lives, freezes the game (timeScale 0) and renders the
// game camera to 1920x1080 JPGs - one frame, one camera:
//   telegraph_before.jpg / telegraph_after.jpg   (area outline renderers off / on)
//   ward_A.jpg / ward_B.jpg / ward_C.jpg          (CombatVfx.PreviewWard at 1.2 s of a 5 s ward on the tank)
// plus frame.json (tank and area centre in pixels) for crops. HUD (UI Toolkit overlay) is not in camera renders.
// Play() -> Arm(dir) -> Status() until "done" -> Resume().
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09Cp035Vfx
{
    public static string Play()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Arm(string dir)
    {
        var r = Object.FindAnyObjectByType<PartyRunner>(); if (!r) return "no runner";
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        new GameObject("Cp035Vfx").AddComponent<Cp035VfxHost>().Init(r, dir);
        return "armed";
    }

    public static string Status()
    {
        var go = GameObject.Find("Cp035Vfx");
        var st = go ? go.GetComponents<MonoBehaviour>().Select(m => m.GetType().GetField("state")?.GetValue(m) as string).FirstOrDefault(s => s != null) : null;
        var r = Object.FindAnyObjectByType<PartyRunner>(); var e = r ? r.encounter : null;
        return $"{st ?? "no host"} · fight {(e && e.Sim != null ? e.Sim.encounterName + " " + e.Sim.outcome + " t" + e.Sim.time.ToString("0.0") + " areas " + e.Sim.areas.Count : "-")} · ts {Time.timeScale}";
    }
}

public sealed class Cp035VfxHost : MonoBehaviour
{
    public string state = "waiting";
    PartyRunner r; string dir;

    public void Init(PartyRunner runner, string d) { r = runner; dir = d; }

    void Update()
    {
        if (state == "done") return;
        var e = r.encounter; var s = e ? e.Sim : null;
        bool boss = s != null && s.outcome == CombatOutcome.Running && s.Enemies.Any(x => x.isBoss && x.unitId == "death_king");
        if (!boss) { Time.timeScale = 8f; return; }
        Time.timeScale = 1f;
        var tank = s.Party.FirstOrDefault(x => x.role == HeroRole.Tank && x.Alive);
        if (tank == null || s.time < 12f) return;
        var area = s.areas.FirstOrDefault(a => (s.time - a.start) / Mathf.Max(0.1f, a.resolveAt - a.start) >= 0.8f);
        if (area == null) { state = $"waiting area t{s.time:0.0}"; return; }
        Time.timeScale = 0f;
        Capture(e, s, tank, area);
        state = "done";
    }

    void Capture(EncounterView e, CombatSim s, Combatant tank, AreaEffect area)
    {
        var cam = Camera.main;
        var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        void Shot(string name)
        {
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToJPG(92));
        }
        var outlines = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(m => m.name == "Outline" && m.transform.parent && m.transform.parent.name.StartsWith("Area ")).ToList();
        foreach (var o in outlines) o.enabled = false;
        Shot("telegraph_before.jpg");
        foreach (var o in outlines) o.enabled = true;
        Shot("telegraph_after.jpg");
        var vfx = FindAnyObjectByType<CombatVfx>();
        var tankT = e.actors.TryGetValue(tank.id, out var a) ? a.t : null;
        if (vfx && tankT)
            foreach (var style in new[] { CombatVfx.WardStyle.A_Shell, CombatVfx.WardStyle.B_Sigil, CombatVfx.WardStyle.C_Aegis })
            {
                var go = vfx.PreviewWard(tankT, style, 1.2f);
                Shot($"ward_{style.ToString().Substring(0, 1)}.jpg");
                DestroyImmediate(go);
            }
        Vector3 Px(Vector3 w) { var p = cam.WorldToScreenPoint(w); return new Vector3(p.x * 1920f / cam.pixelWidth, 1080f - p.y * 1080f / cam.pixelHeight, p.z); }
        var tp = tankT ? Px(tankT.position + Vector3.up) : Vector3.zero;
        var ac = e.actors.Values.FirstOrDefault(x => x.c.isBoss)?.t;
        var culture = System.Threading.Thread.CurrentThread.CurrentCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        File.WriteAllText(Path.Combine(dir, "frame.json"),
            "{" + $"\"t\": {s.time:0.00}, \"area\": \"{area.ability}\", \"area_radius\": {area.radius:0.0}, \"area_k\": {(s.time - area.start) / Mathf.Max(0.1f, area.resolveAt - area.start):0.00}, \"outlines\": {outlines.Count}, " +
            $"\"tank_px\": [{tp.x:0}, {tp.y:0}], \"tank\": \"{tank.name}\", \"boss_px\": [{(ac ? Px(ac.position).x : 0):0}, {(ac ? Px(ac.position).y : 0):0}], \"ward_variants\": {(vfx && tankT ? 3 : 0)}" + "}\n");
        System.Threading.Thread.CurrentThread.CurrentCulture = culture;
        rt.Release(); Destroy(rt); Destroy(tex);
    }
}

public static class U09Cp035VfxResume
{
    public static string Resume() { Time.timeScale = 1f; return "resumed"; }
}
