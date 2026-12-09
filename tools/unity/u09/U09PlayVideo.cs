using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using DungeonSovereign.Dev;

/// Real Play Mode animation video (U09): Stage() builds an untitled stage in Edit Mode, the CLI enters Play Mode,
/// Record() starts DungeonSovereign.Dev.FrameRecorder (Time.captureFramerate = 30, so animation time is exact),
/// Status() polls. The Animator runs on its own game update (no manual sampling). ffmpeg joins the frames.
public static class U09PlayVideo
{
    const string Uni = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";

    public static string Stage(string prefab)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.36f, 0.38f, 0.44f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.23f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.6f; key.transform.eulerAngles = new Vector3(38, -30, 0); key.shadows = LightShadows.Soft;
        var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 1.1f; rim.color = new Color(0.65f, 0.8f, 1f); rim.transform.eulerAngles = new Vector3(20, 160, 0);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Ground"; ground.transform.localScale = Vector3.one * 4;
        var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.13f, 0.135f, 0.145f)); ground.GetComponent<Renderer>().sharedMaterial = gm;
        // a grid of thin lines so foot sliding and knee direction are readable
        for (int i = -10; i <= 10; i++)
            foreach (bool x in new[] { true, false })
            {
                var l = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(l.GetComponent<Collider>());
                l.transform.position = x ? new Vector3(i, 0.002f, 0) : new Vector3(0, 0.002f, i); l.transform.localScale = x ? new Vector3(0.015f, 0.002f, 20) : new Vector3(20, 0.002f, 0.015f);
                var lm = new Material(gm); lm.SetColor("_BaseColor", new Color(0.24f, 0.25f, 0.28f)); l.GetComponent<Renderer>().sharedMaterial = lm;
            }
        var hero = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Uni + prefab + ".prefab"));
        hero.name = "Subject";
        var cam = new GameObject("RecCam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f); cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 28;
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cam.transform.position = new Vector3(0, 1.2f, 6); cam.transform.LookAt(new Vector3(0, 1, 0));
        return "stage " + prefab;
    }

    /// Idle 1 s, Walk 4 s, Run 4 s, Walk 2 s, Idle 1 s; camera: side (knees in profile) -> front -> 3/4 -> back.
    public static string Record(string outDir) => Run(outDir, false);

    /// Combat reel: Idle 1 s, Walk 3 s, Idle 1 s, Attack, Cast, Hit, Idle; camera 3/4 front -> side.
    public static string RecordCombat(string outDir) => Run(outDir, true);

    static string Run(string outDir, bool combat)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        var hero = GameObject.Find("Subject"); var cam = GameObject.Find("RecCam").GetComponent<Camera>();
        var an = hero.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var hips = an.GetBoneTransform(HumanBodyBones.Hips);
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        const int fps = 30; int frames = 12 * fps;
        FrameRecorder.Begin(cam, outDir, frames, fps, 1280, 720, i =>
        {
            float t = i / (float)fps;
            if (combat)
            {
                an.SetFloat("Speed", t >= 1 && t < 4 ? 1.5f : 0f);
                if (i == 5 * fps) an.CrossFade("Attack", 0.12f, 0, 0f);
                if (i == 7 * fps) an.CrossFade("Cast", 0.12f, 0, 0f);
                if (i == 9 * fps + 15) an.CrossFade("Hit", 0.1f, 0, 0f);
                float cy = t < 5 ? 30f : t < 9 ? Mathf.Lerp(30, 70, (t - 5) / 4) : 70f;
                var cc = new Vector3(hips.position.x, 1.5f, hips.position.z);
                var cf = cc + Quaternion.Euler(0, cy, 0) * new Vector3(0, 0.5f, 9.0f);
                cam.transform.SetPositionAndRotation(cf, Quaternion.LookRotation(cc - cf));
                return;
            }
            an.SetFloat("Speed", t < 1 ? 0f : t < 5 ? 1.5f : t < 9 ? 4.5f : t < 11 ? 1.5f : 0f);
            float yaw = t < 3 ? 90f : t < 5 ? Mathf.Lerp(90, 0, (t - 3) / 2) : t < 7 ? 0 : t < 9 ? Mathf.Lerp(0, -90, (t - 7) / 2) : t < 11 ? Mathf.Lerp(-90, -180, (t - 9) / 2) : -180;
            var c = new Vector3(hips.position.x, 1.0f, hips.position.z);
            var from = c + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.35f, 6.2f);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
        });
        return $"recording {frames} frames -> {outDir}";
    }


    /// Boss reel (U09 dedicated DS clips): throne sit -> stand -> speech -> march -> planted rest -> raise -> guard ->
    /// two attacks -> summon -> ice -> soul -> aura -> victory -> defeat. Writes chapters.txt (start s, clip) for labels.
    public static readonly (string st, float len)[] BossSeq =
    {
        ("Boss_ThroneSit", 3.0f), ("Boss_ThroneStand", 3.2f), ("Boss_Speech", 5.0f), ("Boss_Locomotion", 4.0f), ("Boss_RestSword", 3.0f),
        ("Boss_RaiseSword", 3.0f), ("Boss_CombatStance", 2.6f), ("Boss_Attack2H_Overhead", 2.2f), ("Boss_Attack2H_Sweep", 2.2f),
        ("Boss_Summon", 3.2f), ("Boss_CastIce", 2.4f), ("Boss_CastSoul", 2.6f), ("Boss_Aura", 3.0f), ("Boss_Victory", 3.0f), ("Boss_Defeat", 3.6f),
    };

    public static string StageThrone()
    {
        var seat = GameObject.CreatePrimitive(PrimitiveType.Cube); seat.name = "Seat";
        seat.transform.position = new Vector3(0, 0.45f, -0.45f); seat.transform.localScale = new Vector3(1.7f, 0.9f, 1.1f);
        var back = GameObject.CreatePrimitive(PrimitiveType.Cube); back.name = "SeatBack";
        back.transform.position = new Vector3(0, 1.9f, -1.05f); back.transform.localScale = new Vector3(1.9f, 3.8f, 0.25f);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", new Color(0.22f, 0.25f, 0.3f));
        seat.GetComponent<Renderer>().sharedMaterial = m; back.GetComponent<Renderer>().sharedMaterial = m;
        return "throne block";
    }

    public static string RecordBoss(string outDir)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        var hero = GameObject.Find("Subject"); var cam = GameObject.Find("RecCam").GetComponent<Camera>();
        var an = hero.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var hips = an.GetBoneTransform(HumanBodyBones.Hips);
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);
        const int fps = 30;
        var starts = new List<int>(); int acc = 0;
        foreach (var (st, len) in BossSeq) { starts.Add(acc); acc += Mathf.RoundToInt(len * fps); }
        int frames = acc + fps;
        File.WriteAllLines(Path.Combine(outDir, "..", "chapters.txt"), BossSeq.Select((b, i) => $"{starts[i] / (float)fps:0.00} {b.st}"));
        an.Play(BossSeq[0].st, 0, 0f);
        FrameRecorder.Begin(cam, outDir, frames, fps, 1280, 720, i =>
        {
            float t = i / (float)fps;
            int k = starts.FindLastIndex(x => x <= i);
            if (k > 0 && i == starts[k]) an.CrossFade(BossSeq[k].st, BossSeq[k].st == "Boss_ThroneStand" ? 0.05f : 0.25f, 0, 0f);
            bool march = k >= 0 && k < BossSeq.Length && BossSeq[k].st == "Boss_Locomotion";
            float lt = k >= 0 ? (i - starts[k]) / (float)fps : 0;
            float speed = march ? (lt < 3.2f ? 1.1f : 0f) : 0f;
            an.SetFloat("Speed", speed);
            if (speed > 0) hero.transform.position += hero.transform.forward * speed / fps;
            float yaw = Mathf.Lerp(20f, 55f, Mathf.PingPong(t / 22f, 1f));
            var cc = new Vector3(hips.position.x, 1.55f, hips.position.z);
            var cf = cc + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.6f, 10.5f);
            cam.transform.SetPositionAndRotation(cf, Quaternion.LookRotation(cc - cf));
        });
        return $"recording {frames} frames -> {outDir}";
    }

    public static string Status()
    {
        var r = Object.FindAnyObjectByType<FrameRecorder>();
        return r == null ? "done" : $"written {r.Written}";
    }
}
