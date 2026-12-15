using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Cameras;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// CP029: anti-aliasing / render-scale comparison in the Great Hall, same camera for every configuration.
/// Per config: apply → 20 settle frames → 60-frame slow pan (TAA history, motion) → 20 static frames saved as PNG
/// (temporal stability is measured offline on them) + the last pan frame. Editor frame times are recorded but are
/// ESTIMATES (editor overhead); the build measurement is the reference.
public static class U09AARec
{
    public static string Play(int w, int h)
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, $"DS{h}");
        Application.runInBackground = true;
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Run(string outDir, string configs)
    {
        new GameObject("AARec").AddComponent<AAHost>().Init(outDir, configs);
        return "running " + configs;
    }

    public static string Stop() { GraphicsProfile.RestoreShared(); EditorApplication.isPlaying = false; return "stop"; }
}

public sealed class AAHost : MonoBehaviour
{
    string dir; List<(AaMode m, float s)> cfg;
    public void Init(string d, string configs)
    {
        dir = d; Directory.CreateDirectory(d);
        cfg = configs.Split(',').Select(c => { var p = c.Split(':'); return ((AaMode)System.Enum.Parse(typeof(AaMode), p[0]), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture)); }).ToList();
    }

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var director = FindAnyObjectByType<NecropolisDirector>(); director.enabled = false;
        var hud = FindAnyObjectByType<FantasyHud>(); if (hud) hud.visible = false;
        var cam = Camera.main; var focus = director.Focus;
        var world = FindAnyObjectByType<NecropolisWorld>();
        var gp = cam.GetComponent<GraphicsProfile>() ?? cam.gameObject.AddComponent<GraphicsProfile>();
        gp.applyOnStart = false;
        Time.captureFramerate = 0;
        var log = new StringBuilder("config,width,height,median_ms,p95_ms\n");
        Vector3 a = new(0, 9.6f, 84), b = new(0, 9.6f, 90);
        void Pose(Vector3 f) { focus.position = f; var rot = Quaternion.Euler(52f, 24f, 0); cam.transform.SetPositionAndRotation(f + Vector3.up * 1.2f - rot * Vector3.forward * 28f, rot); }
        Pose(a); if (world) { world.Stream(world.RoomAt(a)); world.ApplyAtmosphereNow(world.RoomAt(a)); }
        for (int i = 0; i < 60; i++) yield return null;
        foreach (var (m, s) in cfg)
        {
            gp.Apply(m, s);
            var name = $"{m}_{s.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}".Replace('.', 'p');
            for (int i = 0; i < 20; i++) { Pose(a); yield return null; }
            var ms = new List<float>();
            for (int i = 0; i < 60; i++) { Pose(Vector3.Lerp(a, b, i / 59f)); yield return new WaitForEndOfFrame(); ms.Add(Time.unscaledDeltaTime * 1000f); }
            Save(Path.Combine(dir, $"{name}_pan.png"));
            for (int i = 0; i < 20; i++) { Pose(b); yield return new WaitForEndOfFrame(); Save(Path.Combine(dir, $"{name}_s{i:00}.png")); ms.Add(Time.unscaledDeltaTime * 1000f); }
            ms.Sort();
            log.AppendLine($"{name},{Screen.width},{Screen.height},{ms[ms.Count / 2]:0.00},{ms[(int)(ms.Count * 0.95f)]:0.00}");
        }
        GraphicsProfile.RestoreShared();
        File.WriteAllText(Path.Combine(dir, "timings.csv"), log.ToString());
        File.WriteAllText(Path.Combine(dir, "done.txt"), "ok");
    }

    static void Save(string path)
    {
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(path, tex.EncodeToPNG()); Destroy(tex);
    }
}
