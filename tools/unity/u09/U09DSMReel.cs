using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using DungeonSovereign.Characters;
using DungeonSovereign.Dev;

/// U09 · DSM animation review reel (GD CP19 critical fix): the final selected clips on the neutral stage (U09DSN.Stage),
/// one 3/4 camera, real Play Mode path (Animator + WeaponGrip + GroundContact + FootPlant + Cloth). The throne part
/// (seated, stand-up) comes from the throne intro recording.
public static class U09DSMReel
{
    public static readonly (string st, float len, float speed, string label)[] Seq =
    {
        ("Boss_Idle", 3.0f, 0, "IDLE ARMED"), ("Boss_Locomotion", 4.2f, 1.64f, "WALK"), ("Boss_CombatStance", 1.2f, 0, "COMBAT STANCE"),
        ("Boss_Attack2H_Overhead", 2.0f, 0, "ATTACK · OVERHEAD"), ("Boss_HeavyStrike", 2.4f, 0, "ATTACK · HEAVY STRIKE"),
        ("Boss_Attack2H_Sweep", 1.6f, 0, "ATTACK · SWEEP"), ("Boss_Block", 1.4f, 0, "BLOCK"), ("Boss_CombatStance", 0.8f, 0, "COMBAT STANCE"),
        ("Death", 3.8f, 0, "DEATH"),
    };

    public static string Record(string outDir, float dist, float lookH, float azimuth)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        var hero = GameObject.Find("Subject"); var an = hero.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var s in hero.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
        var hips = an.GetBoneTransform(HumanBodyBones.Hips);
        var cam = new GameObject("ReelCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 30; cam.nearClipPlane = 0.1f; cam.farClipPlane = 80;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true); Directory.CreateDirectory(outDir);
        const int fps = 30; var starts = new List<int>(); int total = 0;
        foreach (var s in Seq) { starts.Add(total); total += Mathf.RoundToInt(s.len * fps); }
        File.WriteAllLines(Path.Combine(outDir, "..", Path.GetFileName(outDir) + "_chapters.txt"),
            Seq.Select((b, i) => System.FormattableString.Invariant($"{starts[i] / (float)fps:0.00}|{b.st}|{b.label}")));
        an.Play(Seq[0].st, 0, 0f); float spd = 0; Vector3 smooth = new Vector3(hips.position.x, 0, hips.position.z);
        FrameRecorder.Begin(new[] { cam }, outDir, total, fps, 1280, 720, i =>
        {
            int k = starts.FindLastIndex(x => x <= i);
            if (k > 0 && i == starts[k] && Seq[k].st != Seq[k - 1].st) an.CrossFade(Seq[k].st, 0.25f, 0, 0f);
            spd = Mathf.MoveTowards(spd, Seq[k].speed, 12f / fps); if (Seq[k].st != "Boss_Locomotion") spd = 0;
            an.SetFloat("Speed", spd); hero.transform.position += hero.transform.forward * spd / fps;
            // the camera follows the root (smoothed), orbits slowly from the front 3/4
            var target = new Vector3(hero.transform.position.x, 0, hero.transform.position.z); smooth = Vector3.Lerp(smooth, target, 0.12f);
            float az = azimuth + 18f * Mathf.Sin(i / (float)total * Mathf.PI);
            var q = Quaternion.Euler(0, hero.transform.eulerAngles.y + az, 0);
            var o = q * Vector3.forward * dist + Vector3.up * (lookH + 0.35f);
            cam.transform.SetPositionAndRotation(smooth + o, Quaternion.LookRotation(smooth + Vector3.up * lookH - (smooth + o)));
        });
        return $"recording {total} frames -> {outDir}";
    }

    public static string Status() { var r = Object.FindAnyObjectByType<FrameRecorder>(); return r == null ? "done" : $"written {r.Written}"; }
}
