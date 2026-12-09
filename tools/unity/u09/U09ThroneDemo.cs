using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09ThroneDemo
{
    public const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U09_ThroneOfEternalWinter.unity";

    public static string Measure()
    {
        EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        var th = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t => t.name.Contains("NecroThrone"));
        var rs = th.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var cols = new List<MeshCollider>();
        foreach (var mf in th.GetComponentsInChildren<MeshFilter>()) { var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; cols.Add(c); }
        Physics.SyncTransforms();
        var sb = new System.Text.StringBuilder($"throne {th.position} rot {th.eulerAngles.y} bounds min {b.min} max {b.max} | ");
        for (float z = b.min.z; z <= b.max.z; z += 0.25f)
        {
            if (Physics.Raycast(new Vector3(0, b.max.y + 1, z), Vector3.down, out var hit, 40f)) sb.Append($"z{z:0.00}:y{hit.point.y:0.00} ");
        }
        foreach (var c in cols) Object.DestroyImmediate(c);
        return sb.ToString();
    }
}

public static class U09ThroneDemoSetup
{
    const string Uni = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    const string Voice = "Assets/DungeonSovereign/Audio/Voice/Local/";
    const string Music = "Assets/DungeonSovereign/Audio/Music/Local/OST-003_A.mp3";

    /// Throne scene: DS v2 seated on the throne + BossIntroSequence (stand-up, line, power, music) + seat collider for the cape.
    public static string Setup()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene(U09ThroneDemo.Scene, OpenSceneMode.Single);
        var all = Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Transform parent = null; int removed = 0;
        foreach (var a in all)
            if (a && a.gameObject.name.StartsWith("PF_U09_DeathSovereign")) { parent = a.transform.parent; Object.DestroyImmediate(a.gameObject); removed++; }
        var old = GameObject.Find("BossIntro"); if (old) Object.DestroyImmediate(old);
        var ds = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Uni + "PF_U09_DeathSovereign_v2.prefab"), scene);
        if (parent) ds.transform.SetParent(parent, true);
        ds.transform.SetPositionAndRotation(new Vector3(0, 11.83f, 53.6f), Quaternion.Euler(0, 180, 0));
        var an = ds.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.Rebind(); an.Play("Boss_ThroneSit", 0, 0.1f); an.Update(0f); ds.GetComponent<DungeonSovereign.Characters.WeaponGrip>()?.Step(10f);
        foreach (var smr in ds.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;

        var root = new GameObject("BossIntro");
        // the throne seat as a capsule for the cape (seat top y 12.69, between the arm rests)
        var sa = new GameObject("SeatCollider_A").transform; sa.SetParent(root.transform); sa.position = new Vector3(-0.75f, 12.30f, 54.05f);
        var sb = new GameObject("SeatCollider_B").transform; sb.SetParent(root.transform); sb.position = new Vector3(0.75f, 12.30f, 54.05f);
        var cs = ds.GetComponent<DungeonSovereign.Characters.CapeSpring>();
        cs.extra.Clear(); cs.extra.Add(new DungeonSovereign.Characters.CapeSpring.ExtraCollider { a = sa, b = sb, radius = 0.38f });
        PrefabUtility.RecordPrefabInstancePropertyModifications(cs);

        var light = new GameObject("DS_Aura_Surge").AddComponent<Light>(); light.transform.SetParent(root.transform);
        light.type = LightType.Point; light.color = new Color(0.45f, 0.62f, 1f); light.range = 26f; light.intensity = 0f; light.shadows = LightShadows.None;
        light.transform.position = new Vector3(0, 15.2f, 51.2f);
        var vs = root.AddComponent<AudioSource>(); vs.playOnAwake = false; vs.spatialBlend = 0f; vs.volume = 1f;
        var ms = new GameObject("Music").AddComponent<AudioSource>(); ms.transform.SetParent(root.transform); ms.playOnAwake = false; ms.spatialBlend = 0f;
        var seq = root.AddComponent<DungeonSovereign.Characters.BossIntroSequence>();
        seq.boss = an; seq.voiceSource = vs; seq.musicSource = ms; seq.music = AssetDatabase.LoadAssetAtPath<AudioClip>(Music);
        AudioClip V(string id, string lang) => AssetDatabase.LoadAssetAtPath<AudioClip>(Voice + id + "_" + lang + ".mp3");
        seq.steps = new List<DungeonSovereign.Characters.BossIntroSequence.Step>
        {
            new() { time = 0f, state = "Boss_ThroneSit" },
            new() { time = 3.0f, state = "Boss_ThroneStand", fade = 0.05f },
            new() { time = 6.2f, state = "Boss_Speech", fade = 0.3f },
            new() { time = 6.4f, voiceEN = V("DS2_INTRO_01", "EN_CINEMATIC"), voicePL = V("DS2_INTRO_01", "PL_CINEMATIC") },
            new() { time = 11.2f, state = "Boss_Locomotion", fade = 0.5f, speed = 0f },
            new() { time = 16.3f, state = "Boss_Aura", fade = 0.3f },
            new() { time = 16.4f, voiceEN = V("DS2_PHASE_01", "EN_POWER"), voicePL = V("DS2_PHASE_01", "PL_POWER") },
            new() { time = 17.0f, light = light, lightTarget = 260f, lightRamp = 1.2f },
            new() { time = 19.3f, state = "Boss_Summon", fade = 0.3f },
            new() { time = 20.5f, light = light, lightTarget = 90f, lightRamp = 2.0f },
            new() { time = 22.5f, state = "Boss_CombatStance", fade = 0.4f },
        };
        int voices = seq.steps.Count(s => s.voiceEN != null);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return $"removed {removed} old DS, v2 seated, voices {voices}/2, music {(seq.music != null)}";
    }
}

public static class U09ThroneDemoRec
{
    static readonly (float t0, Vector3 a, Vector3 b, Vector3 look, float fov)[] Shots =
    {
        (0f,    new Vector3(7.5f, 12.6f, 38.0f), new Vector3(4.5f, 12.9f, 42.5f), new Vector3(0, 13.8f, 53.0f), 40f),
        (6.2f,  new Vector3(3.2f, 14.0f, 46.2f), new Vector3(2.2f, 14.2f, 47.4f), new Vector3(0, 14.9f, 52.2f), 34f),
        (16.2f, new Vector3(-3.6f, 12.2f, 45.0f), new Vector3(-2.6f, 12.0f, 46.6f), new Vector3(0, 15.0f, 52.5f), 42f),
        (22.4f, new Vector3(0.0f, 13.2f, 41.5f), new Vector3(0.0f, 13.6f, 38.5f), new Vector3(0, 14.2f, 52.5f), 40f),
    };
    public const float Length = 27f;

    public static string Record(string outDir)
    {
        if (!Application.isPlaying) return "not in Play Mode";
        var seq = Object.FindAnyObjectByType<DungeonSovereign.Characters.BossIntroSequence>();
        if (seq == null) return "no BossIntroSequence";
        var cam = new GameObject("DemoCam").AddComponent<Camera>();
        var main = Camera.main;
        if (main) { cam.CopyFrom(main); cam.enabled = false; }
        var ud = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        ud.renderPostProcessing = true; ud.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
        if (System.IO.Directory.Exists(outDir)) System.IO.Directory.Delete(outDir, true);
        seq.Play();                                                  // restart the timeline with the capture clock
        const int fps = 30; int frames = Mathf.RoundToInt(Length * fps);
        DungeonSovereign.Dev.FrameRecorder.Begin(cam, outDir, frames, fps, 1280, 720, i =>
        {
            float t = i / (float)fps;
            int k = 0; for (int s = 0; s < Shots.Length; s++) if (Shots[s].t0 <= t) k = s;
            float t1 = k + 1 < Shots.Length ? Shots[k + 1].t0 : Length;
            float u = Mathf.SmoothStep(0, 1, (t - Shots[k].t0) / (t1 - Shots[k].t0));
            var p = Vector3.Lerp(Shots[k].a, Shots[k].b, u);
            cam.fieldOfView = Shots[k].fov;
            cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Shots[k].look - p));
        });
        return $"recording {frames} frames -> {outDir}";
    }
}
