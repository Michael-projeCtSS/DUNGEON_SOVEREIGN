// CP032 ENV: throne room lighting audit/fix in U09_Necropolis_World (versioned copy tools/unity/u09/U09ThroneLight.cs)
using System.Linq;
using System.Text;
using DungeonSovereign.Architect.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09ThroneLight
{
    const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity";
    public static string Dump()
    {
        var sc = EditorSceneManager.OpenScene(Scene);
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        var sb = new StringBuilder();
        foreach (var r in w.rooms) sb.AppendLine($"ROOM {r.name} anchor {(r.anchor ? r.anchor.position.ToString("F0") : "-")} size {r.size} amb {r.ambient} fog {r.fog} d {r.fogDensity}");
        var throne = w.rooms.FirstOrDefault(r => r.name.ToLower().Contains("tron")) ?? w.rooms.Last();
        var c = throne.anchor.position;
        var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => Vector3.Distance(l.transform.position, c) < 40f).ToList();
        sb.AppendLine($"THRONE {throne.name}: {lights.Count} lights within 40 m");
        foreach (var l in lights.OrderBy(l => l.name)) sb.AppendLine($"  {l.name} {l.type} I {l.intensity:0.00} R {l.range:0} col {l.color} sh {l.shadows} act {l.gameObject.activeInHierarchy} pos {l.transform.position:F1} path {Path(l.transform)}");
        foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine($"VOLUME {v.name} global {v.isGlobal} w {v.weight} prof {(v.sharedProfile ? v.sharedProfile.name : "-")}");
        return sb.ToString();
    }
    static string Path(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}

public static class U09ThroneShot
{
    const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity";
    static Transform Find(string path)
    {
        var p = path.Split('/');
        foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (r.name == p[0]) { var t = r.transform; for (int i = 1; i < p.Length && t; i++) t = t.Find(p[i]); return t; }
        return null;
    }
    /// mode: before | after. Renders the strategic game framing of the throne arena to outPath (1920x1080).
    public static string Shot(string mode, string outPath, float ar, float ag, float ab)
    {
        EditorSceneManager.OpenScene(Scene);
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        var room = w.rooms.First(r => r.name == "Sala Tronowa");
        w.ApplyAtmosphereNow(room);
        if (mode == "after") { var amb = new Color(ar, ag, ab); RenderSettings.ambientSkyColor = amb; RenderSettings.ambientEquatorColor = amb * 0.7f; RenderSettings.ambientGroundColor = amb * 0.35f; }
        var roof = Find("W_Throne/Roof"); 
        var b = Find("W_Throne/Lights_B_Combat"); bool wasB = b && b.gameObject.activeSelf;
        if (b) b.gameObject.SetActive(mode == "after");
        var cam = Camera.main; var keepPos = cam.transform.position; var keepRot = cam.transform.rotation;
        var f = room.encounter ? room.encounter.position : room.anchor.position;
        var rot = Quaternion.Euler(55f, 18f, 0f);
        cam.transform.SetPositionAndRotation(f + Vector3.up * 1.2f - rot * Vector3.forward * 26f, rot);
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
        cam.Render(); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        float lum = 0; var px = tex.GetPixels(); foreach (var c in px) lum += 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b; lum /= px.Length;
        System.IO.File.WriteAllBytes(outPath, tex.EncodeToJPG(92));
        cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
        cam.transform.SetPositionAndRotation(keepPos, keepRot);
        if (b) b.gameObject.SetActive(wasB);
        EditorSceneManager.OpenScene(Scene);   // discard (no save)
        return $"{mode} mean luminance {lum:0.000} focus {f:F1} -> {outPath}";
    }

    public static string SaveAmbient(float r, float g, float b)
    {
        var sc = EditorSceneManager.OpenScene(Scene);
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        var room = w.rooms.First(x => x.name == "Sala Tronowa");
        var old = room.ambient; room.ambient = new Color(r, g, b);
        EditorUtility.SetDirty(w); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        return $"Sala Tronowa ambient {old} -> {room.ambient}";
    }
}
