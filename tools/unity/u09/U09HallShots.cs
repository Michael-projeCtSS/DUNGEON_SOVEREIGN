using System.Collections;
using System.IO;
using DungeonSovereign.Architect.View;
using UnityEngine;

/// CP029: model-hall stills from the gameplay camera (fader active, graphics profile applied), Play Mode at the
/// Game view resolution. Pose list: focus x,y,z, distance, yaw, pitch.
public static class U09HallShots
{
    public static string Run(string outDir, string poses)
    {
        new GameObject("HallShots").AddComponent<HallShotHost>().Init(outDir, poses);
        return "shots";
    }
}

public sealed class HallShotHost : MonoBehaviour
{
    string dir; string[] poses;
    public void Init(string d, string p) { dir = d; poses = p.Split(';'); Directory.CreateDirectory(d); }
    IEnumerator Start()
    {
        var director = FindAnyObjectByType<NecropolisDirector>(); director.enabled = false;
        var hud = FindAnyObjectByType<FantasyHud>(); if (hud) hud.visible = false;
        var cam = Camera.main; var focus = director.Focus; var world = FindAnyObjectByType<NecropolisWorld>();
        int k = 0;
        foreach (var p in poses)
        {
            var v = System.Array.ConvertAll(p.Split(' '), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
            var f = new Vector3(v[0], v[1], v[2]);
            for (int i = 0; i < 45; i++)
            {
                focus.position = f; var rot = Quaternion.Euler(v[5], v[4], 0);
                cam.transform.SetPositionAndRotation(f + Vector3.up * 1.2f - rot * Vector3.forward * v[3], rot);
                if (i == 0 && world) { var r = world.RoomAt(f); if (r != null) { world.Stream(r); world.ApplyAtmosphereNow(r); } }
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, $"hall_{k++:00}.png"), tex.EncodeToPNG()); Destroy(tex);
        }
        File.WriteAllText(Path.Combine(dir, "done.txt"), "ok");
    }
}
