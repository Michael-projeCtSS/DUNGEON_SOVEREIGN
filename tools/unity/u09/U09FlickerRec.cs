using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Cameras;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// CP029: identical camera paths for BEFORE/AFTER of texture flicker and occlusion on stairs. Play Mode in the world
/// scene, game paused for the party (director stopped), a fixed capture rate (30 fps) so every run renders the same
/// camera poses. Clips: "floor" (slow pan over the Great Hall floor + zoom out/in), "stairs" (the gate stairs up and
/// down along the NavMesh path, camera following at gameplay distance and orbiting a little), "throne" (stairs of the
/// throne hall). Frames to outDir/<clip>/f_####.jpg at the Game view resolution (1920x1080).
public static class U09FlickerRec
{
    public static string Play()
    {
        Application.runInBackground = true;
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "DS1080");
        EditorApplication.isPlaying = true;
        return "play";
    }

    public static string Rec(string outDir, string clips)
    {
        var host = new GameObject("FlickerRec").AddComponent<FlickerHost>();
        host.Init(outDir, clips.Split(','));
        return "recording " + clips;
    }

    public static string Stop() { EditorApplication.isPlaying = false; return "stop"; }
}

public sealed class FlickerHost : MonoBehaviour
{
    public string state = "init"; bool recording;
    string dir; Queue<string> clips; Camera cam; NecropolisDirector director; Transform focus; NecropolisWorld world; OcclusionFader fader;
    List<(Vector3 f, float dist, float yaw)> poses; DungeonSovereign.Dev.FrameRecorder rec;

    public void Init(string outDir, string[] c) { dir = outDir; clips = new Queue<string>(c); }

    void Start()
    {
        Application.runInBackground = true;
        director = FindAnyObjectByType<NecropolisDirector>();
        director.CancelInvoke(); director.enabled = false;
        var hud = FindAnyObjectByType<FantasyHud>(); if (hud) hud.visible = false;
        cam = Camera.main; focus = director.Focus; world = FindAnyObjectByType<NecropolisWorld>(); fader = cam.GetComponent<OcclusionFader>();
        Time.captureFramerate = 30;
        Next();
    }

    void Next()
    {
        if (clips.Count == 0) { state = "done"; Time.captureFramerate = 0; File.WriteAllText(System.IO.Path.Combine(dir, "done.txt"), "ok"); return; }
        var clip = clips.Dequeue();
        poses = Route(clip);
        var d = Path_(clip); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d);
        Pose(0);
        if (world) world.ApplyAtmosphereNow(world.RoomAt(poses[0].f));
        int n = poses.Count;
        rec = DungeonSovereign.Dev.FrameRecorder.BeginScreen(d, n, 30, k => Pose(Mathf.Min(k, n - 1)), null);
        state = "rec " + clip; recording = true;
    }

    string Path_(string clip) => System.IO.Path.Combine(dir, clip);

    void Update()
    {
        if (recording && (!rec || rec.Done)) { recording = false; rec = null; Next(); }
    }

    void Pose(int k)
    {
        var (f, dist, yaw) = poses[k];
        focus.position = f;
        var rot = Quaternion.Euler(55f, yaw, 0);
        cam.transform.SetPositionAndRotation(f + Vector3.up * 1.2f - rot * Vector3.forward * dist, rot);
        if (world) { var r = world.RoomAt(f); if (r != null && r != world.Current) world.Stream(r); }
    }

    static List<(Vector3, float, float)> Route(string clip)
    {
        var l = new List<(Vector3, float, float)>();
        if (clip == "floor")
        {
            // 12 s pan along the Great Hall nave at 2.5 m/s, then 8 s zoom 20 → 38 → 20 standing
            var a = new Vector3(0, 9.6f, 58); var b = new Vector3(0, 9.6f, 88);
            for (int k = 0; k < 360; k++) l.Add((Vector3.Lerp(a, b, k / 359f), 20f, 18f));
            for (int k = 0; k < 240; k++) { float t = k / 239f; l.Add((b, Mathf.Lerp(20, 38, Mathf.Sin(t * Mathf.PI)), 18f + 25f * t)); }
        }
        else
        {
            Vector3 from, to;
            if (clip == "stairs") { from = new Vector3(0, 0, -16); to = new Vector3(0, 9.6f, 32); }
            else { from = new Vector3(118, 4.8f, 426.7f); to = new Vector3(156, 12.6f, 426.7f); }
            var pts = Nav(from, to);
            var back = new List<Vector3>(pts); back.Reverse();
            var all = pts.Concat(back).ToList();
            float speed = 4.5f / 30f, s = 0; int seg = 0; var p = all[0];
            float yaw0 = clip == "stairs" ? 18f : 108f;
            int f = 0;
            while (seg < all.Count - 1)
            {
                var q = all[seg + 1]; var dv = q - p; float d = dv.magnitude;
                if (d <= speed) { p = q; seg++; continue; }
                p += dv / d * speed; s += speed;
                l.Add((p + Vector3.up * 0f, 20f, yaw0 + 20f * Mathf.Sin(f++ / 90f)));
            }
        }
        return l;
    }

    static List<Vector3> Nav(Vector3 a, Vector3 b)
    {
        NavMesh.SamplePosition(a, out var ha, 4, NavMesh.AllAreas); NavMesh.SamplePosition(b, out var hb, 4, NavMesh.AllAreas);
        var path = new NavMeshPath();
        NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path);
        return path.corners.ToList();
    }
}
