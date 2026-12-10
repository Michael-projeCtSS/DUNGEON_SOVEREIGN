using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using DungeonSovereign.Characters;

/// U09 continuation P0: the Meshy Death Sovereign (PF_U09_DSM_Armed) on the Throne of Eternal Winter: seated start,
/// BossIntroSequence (stand, PL/EN line, ice aura VFX, summon of undead, combat stance), cape Cloth vs the throne seat.
public static class U09ThroneDSM
{
    public const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U09_ThroneOfEternalWinter.unity";
    const string Uni = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    const string Cre = "Assets/DungeonSovereign/Prefabs/Characters/Creatures/";
    const string Vfx = "Assets/DungeonSovereign/Prefabs/VFX/";

    static List<MeshCollider> TempColliders(Vector3 c, float r)
    {
        var l = new List<MeshCollider>();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var rr = mf.GetComponent<Renderer>(); if (!rr || !mf.sharedMesh) continue;
            if ((rr.bounds.ClosestPoint(c) - c).magnitude > r) continue;
            if (mf.GetComponentInParent<Animator>()) continue;
            if (mf.GetComponent<Collider>()) continue;
            var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; l.Add(mc);
        }
        Physics.SyncTransforms(); return l;
    }

    static float Floor(Vector3 p, float from = 6f) =>
        Physics.Raycast(p + Vector3.up * from, Vector3.down, out var h, 30f, ~(1 << 2)) ? h.point.y : float.NaN;

    static Bounds BodyBounds(GameObject go, out float buttock)
    {
        var an = go.GetComponent<Animator>();
        var hips = an.GetBoneTransform(HumanBodyBones.Hips);
        Bounds b = default; bool first = true; buttock = float.MaxValue;
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (smr.GetComponent<Cloth>() || smr.name.Contains("Cape")) continue;
            var m = new Mesh(); smr.BakeMesh(m, true);
            var v = m.vertices; var tr = smr.transform;
            foreach (var x in v)
            {
                var w = tr.TransformPoint(x);
                if (first) { b = new Bounds(w, Vector3.zero); first = false; } else b.Encapsulate(w);
                // seat contact: vertices within 0.35 m horizontally of the hips
                // seat contact: under and behind the hips (the boss faces -Z on the throne)
                var d = w - hips.position;
                if (Mathf.Abs(d.x) < 0.3f && d.z > -0.05f && d.z < 0.4f) buttock = Mathf.Min(buttock, w.y);
            }
            Object.DestroyImmediate(m);
        }
        return b;
    }

    static void Pose(GameObject ds, string state, float t)
    {
        var an = ds.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.Rebind(); an.Play(state, 0, t); an.Update(0f);
        ds.GetComponent<WeaponGrip>()?.Step(10f);
    }

    public static string Probe()
    {
        var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        var th = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t => t.name.Contains("NecroThrone"));
        var rs = th.GetComponentsInChildren<Renderer>(); var tb = rs[0].bounds; foreach (var r in rs) tb.Encapsulate(r.bounds);
        var cols = TempColliders(new Vector3(0, 12, 46), 30f);
        var sb = new System.Text.StringBuilder($"throne {th.position} bounds {tb.min}..{tb.max}\n");
        for (float z = 53.0f; z <= 54.8f; z += 0.1f) sb.Append($"seat z{z:0.0}:{Floor(new Vector3(0, 12, z), 8f):0.00} ");
        sb.Append("\n");
        foreach (var z in new[] { 40f, 42f, 44f, 46f, 48f, 50f, 51f, 52f, 53f, 54f })
            sb.Append($"floor x0 z{z}: {Floor(new Vector3(0, 12, z), 8f):0.00}  x3: {Floor(new Vector3(3, 12, z), 8f):0.00}  x-3: {Floor(new Vector3(-3, 12, z), 8f):0.00}\n");
        foreach (var name in new[] { "PF_U09_DeathSovereign_v2", "PF_U09_DSM_Armed" })
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Uni + name + ".prefab"), scene);
            go.transform.SetPositionAndRotation(new Vector3(0, 11.83f, 53.6f), Quaternion.Euler(0, 180, 0));
            Pose(go, "Boss_Idle", 0f); var stand = BodyBounds(go, out _);
            Pose(go, "Boss_ThroneSit", 0.1f); var sit = BodyBounds(go, out float butt);
            var hips = go.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips).position;
            sb.Append($"{name}: stand h {stand.size.y:0.00} w {stand.size.x:0.00}; sit bounds {sit.min}..{sit.max} hips {hips} buttock {butt:0.00}\n");
            Object.DestroyImmediate(go);
        }
        foreach (var c in cols) Object.DestroyImmediate(c);
        return sb.ToString();
    }

    public static string PoseProbe(string prefab, float y, float z)
    {
        var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Uni + prefab + ".prefab"), scene);
        go.transform.SetPositionAndRotation(new Vector3(0, y, z), Quaternion.Euler(0, 180, 0));
        var an = go.GetComponent<Animator>();
        var sb = new System.Text.StringBuilder($"apply root motion {an.applyRootMotion}\n");
        var probes = new List<(string, float)> { ("Boss_ThroneSit", 0.1f), ("Boss_ThroneSit", 0.5f) };
        for (int i = 0; i <= 20; i++) probes.Add(("Boss_ThroneStand", i * 0.05f));
        for (int i = 0; i <= 10; i++) probes.Add(("Boss_ThroneSitDown", i * 0.1f));
        probes.Add(("Speech", 0f)); probes.Add(("Boss_Idle", 0f));
        foreach (var (st, t) in probes)
        {
            go.transform.SetPositionAndRotation(new Vector3(0, y, z), Quaternion.Euler(0, 180, 0));
            Pose(go, st, t);
            var h = an.GetBoneTransform(HumanBodyBones.Hips).position; var l = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var r = an.GetBoneTransform(HumanBodyBones.RightFoot).position;
            BodyBounds(go, out float butt);
            var lk = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position; var rk = an.GetBoneTransform(HumanBodyBones.RightLowerLeg).position;
            sb.Append($"{st} {t:0.00}: hips {h.y:0.00}/{h.z:0.00} L {l.y:0.00}/{l.z:0.00} R {r.y:0.00}/{r.z:0.00} knees dx {Mathf.Abs(lk.x - rk.x):0.00} feet dx {Mathf.Abs(l.x - r.x):0.00} buttock {butt:0.00}\n");
        }
        var clip = an.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.Contains("ThroneStand"));
        sb.Append($"stand clip {clip?.name} len {clip?.length:0.00}");
        Object.DestroyImmediate(go);
        return sb.ToString();
    }

    public const string DsmScene = "Assets/DungeonSovereign/Scenes/Dungeon/U09_ThroneOfEternalWinter_DSM.unity";
    const string Voice = "Assets/DungeonSovereign/Audio/Voice/Local/";
    const string Music = "Assets/DungeonSovereign/Audio/Music/Local/OST-003_A.mp3";

    static GameObject Recolor(string src, string dst, Color a, Color b, Color fade, float sizeMul, float rateMul)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Vfx + src));
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = System.IO.Path.GetFileNameWithoutExtension(dst);
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.startSizeMultiplier *= sizeMul;
            var em = ps.emission; em.rateOverTimeMultiplier *= rateMul;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(a, 0.4f), new GradientColorKey(fade, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
        }
        var pf = PrefabUtility.SaveAsPrefabAsset(go, Vfx + dst);
        Object.DestroyImmediate(go);
        return pf;
    }

    /// Builds the local DSM throne scene (copy of the tracked throne scene; the tracked one keeps DS v2).
    public static string Setup(float seatLift, float seatZ, float stepZ, float standFadeFrom, float standFadeTo)
    {
        AssetDatabase.Refresh();
        BuildFrostVfx();
        var frost = AssetDatabase.LoadAssetAtPath<GameObject>(Vfx + "PF_VFX_U09_FROSTAURA.prefab");
        var burst = AssetDatabase.LoadAssetAtPath<GameObject>(Vfx + "PF_VFX_U09_SUMMON.prefab");

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DsmScene)) AssetDatabase.DeleteAsset(DsmScene);
        AssetDatabase.CopyAsset(Scene, DsmScene);
        var scene = EditorSceneManager.OpenScene(DsmScene, OpenSceneMode.Single);
        Transform parent = null; int removed = 0;
        foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (a && (a.gameObject.name.StartsWith("PF_U09_DeathSovereign") || a.gameObject.name.StartsWith("PF_U09_DSM"))) { parent = a.transform.parent; Object.DestroyImmediate(a.gameObject); removed++; }
        var old = GameObject.Find("BossIntro"); if (old) Object.DestroyImmediate(old);

        var ds = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Uni + "PF_U09_DSM_Armed.prefab"), scene);
        if (parent) ds.transform.SetParent(parent, true);
        ds.transform.SetPositionAndRotation(new Vector3(0, 11.89f, seatZ), Quaternion.Euler(0, 180, 0));
        var an = ds.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(AnimDir + "AOC_U09_DSM.overrideController");
        if (aoc) an.runtimeAnimatorController = aoc;
        foreach (var smr in ds.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;

        var gc = ds.GetComponent<GroundContact>(); if (gc == null) gc = ds.AddComponent<GroundContact>();
        gc.ankleHeight = 0.245f;                                     // measured: foot bone above the floor in Boss_Idle
        gc.lifts = new List<GroundContact.Lift>
        {
            new() { state = "Boss_ThroneSit", height = seatLift, fadeFrom = 0, fadeTo = 0 },
            new() { state = "Boss_ThroneStand", height = seatLift, fadeFrom = standFadeFrom, fadeTo = standFadeTo, footLockAfter = true },
        };
        var wg = ds.GetComponent<WeaponGrip>();
        wg.plantWorldLock = false;                                   // the sword follows the knees (prefab), feet stay planted while he rises
        int si = wg.states.FindIndex(x => x.state == "Boss_ThroneStand");
        var sgp = si >= 0 ? wg.states[si] : new WeaponGrip.StateGrip { state = "Boss_ThroneStand" };
        sgp.mode = WeaponGripMode.Planted; sgp.offHand = null;
        if (si >= 0) wg.states[si] = sgp; else wg.states.Add(sgp);
        var fp = ds.GetComponent<FootPlant>(); if (fp == null) fp = ds.AddComponent<FootPlant>();
        fp.states = new List<string> { "Boss_ThroneSit" };  // sit-down: plane states below fp.ankleHeight = 0.245f;
        // first part of the stand-up: the clip lifts the feet onto a footrest; keep them on the step instead
        fp.planeStates = new List<FootPlant.PlaneState> { new() { state = "Boss_ThroneStand", untilNormalized = standFadeTo + 0.05f } };

        var root = new GameObject("BossIntro");
        // throne colliders: physics for feet and summons (Default layer) + cloth capsules for the cape (Ignore Raycast)
        var step = new GameObject("Dais_StepCollider"); step.transform.SetParent(root.transform);
        var bx = step.AddComponent<BoxCollider>(); step.transform.position = new Vector3(0, 11.89f - 0.25f, 52.55f); bx.size = new Vector3(2.8f, 0.5f, 1.3f);
        var seatB = new GameObject("Throne_SeatCollider"); seatB.transform.SetParent(root.transform);
        var bs = seatB.AddComponent<BoxCollider>(); seatB.transform.position = new Vector3(0, 12.69f - 0.4f, 53.95f); bs.size = new Vector3(1.9f, 0.8f, 1.45f);
        var capsules = new List<CapsuleCollider>();
        CapsuleCollider Cap(string n, Vector3 p, int dir, float r, float h)
        {
            var g = new GameObject(n); g.layer = 2; g.transform.SetParent(root.transform); g.transform.position = p;
            var c = g.AddComponent<CapsuleCollider>(); c.direction = dir; c.radius = r; c.height = h; capsules.Add(c); return c;
        }
        Cap("ClothSeat_Front", new Vector3(0, 12.69f - 0.26f, 53.55f), 0, 0.26f, 1.9f);
        Cap("ClothSeat_Back", new Vector3(0, 12.69f - 0.26f, 54.30f), 0, 0.26f, 1.9f);
        Cap("ClothBackrest", new Vector3(0, 13.9f, 54.62f + 0.18f), 1, 0.18f, 2.6f);
        var rig = ds.GetComponent<CapeClothRig>(); rig.extraCapsules = capsules;

        var to = new GameObject("DS_StandMark").transform; to.SetParent(root.transform);
        to.SetPositionAndRotation(new Vector3(0, 11.89f, stepZ), Quaternion.Euler(0, 180, 0));

        var aura = (GameObject)PrefabUtility.InstantiatePrefab(frost, scene); aura.name = "DS_FrostAura";
        aura.transform.SetParent(ds.transform, false); aura.transform.localPosition = Vector3.zero; aura.SetActive(false);

        var light = new GameObject("DS_Aura_Surge").AddComponent<Light>(); light.transform.SetParent(root.transform);
        light.type = LightType.Point; light.color = new Color(0.45f, 0.62f, 1f); light.range = 26f; light.intensity = 0f; light.shadows = LightShadows.None;
        light.transform.position = new Vector3(0, 15.2f, 51.2f);

        // summons: two skeleton swordsmen and two undead guards rise at the foot of the dais
        var cols = TempColliders(new Vector3(0, 10, 48), 12f);
        var sg = new GameObject("DS_Summon").AddComponent<SummonGroup>(); sg.transform.SetParent(root.transform);
        sg.burstVfx = burst; sg.units = new List<GameObject>();
        foreach (var (id, x, z) in new[] { ("SKEL_SWORD", -2.3f, 49.3f), ("SKEL_SWORD", 2.3f, 49.3f), ("UNDEAD_GUARD", -4.1f, 48.4f), ("UNDEAD_GUARD", 4.1f, 48.4f) })
        {
            var u = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Cre + $"PF_U09_CRE_{id}.prefab"), scene);
            float y = Floor(new Vector3(x, 10, z), 4f);
            u.transform.SetParent(sg.transform, true);
            u.transform.SetPositionAndRotation(new Vector3(x, float.IsNaN(y) ? 9.6f : y, z), Quaternion.Euler(0, 180, 0));
            var ua = u.GetComponent<Animator>(); if (ua) ua.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            u.SetActive(false); sg.units.Add(u);
        }
        foreach (var c in cols) Object.DestroyImmediate(c);

        var vs = root.AddComponent<AudioSource>(); vs.playOnAwake = false; vs.spatialBlend = 0f; vs.volume = 1f;
        var ms = new GameObject("Music").AddComponent<AudioSource>(); ms.transform.SetParent(root.transform); ms.playOnAwake = false; ms.spatialBlend = 0f;
        var seq = root.AddComponent<BossIntroSequence>();
        seq.boss = an; seq.voiceSource = vs; seq.musicSource = ms; seq.music = AssetDatabase.LoadAssetAtPath<AudioClip>(Music);
        AudioClip V(string id, string lang) => AssetDatabase.LoadAssetAtPath<AudioClip>(Voice + id + "_" + lang + ".mp3");
        seq.steps = new List<BossIntroSequence.Step>
        {
            new() { time = 0f, state = "Boss_ThroneSit" },
            new() { time = 3.0f, state = "Boss_ThroneStand", fade = 0.5f },
            new() { time = 4.05f, moveTo = to, moveTime = 1.55f },   // root comes over the feet while the clip tucks them (no foot slide)
            new() { time = 6.2f, state = "Speech", fade = 0.4f },
            new() { time = 6.4f, voiceEN = V("DS2_INTRO_01", "EN_CINEMATIC"), voicePL = V("DS2_INTRO_01", "PL_CINEMATIC") },
            new() { time = 11.2f, state = "Boss_Locomotion", fade = 0.5f, speed = 0f },
            new() { time = 16.3f, state = "Boss_Aura", fade = 0.3f, activate = aura },
            new() { time = 16.4f, voiceEN = V("DS2_PHASE_01", "EN_POWER"), voicePL = V("DS2_PHASE_01", "PL_POWER") },
            new() { time = 17.0f, light = light, lightTarget = 55f, lightRamp = 1.2f },
            new() { time = 21.0f, state = "Boss_Locomotion", fade = 0.6f, speed = 0f, light = light, lightTarget = 22f, lightRamp = 2.0f },
            new() { time = 25.8f, state = "Boss_Summon", fade = 0.3f },
            new() { time = 26.1f, voiceEN = V("DS2_SUMMON_01", "EN_POWER"), voicePL = V("DS2_SUMMON_01", "PL_POWER") },
            new() { time = 26.6f, summon = sg, light = light, lightTarget = 70f, lightRamp = 0.6f },
            new() { time = 28.5f, light = light, lightTarget = 24f, lightRamp = 2.5f },
            new() { time = 30.6f, state = "Boss_Command", fade = 0.4f },
            new() { time = 33.4f, state = "Boss_CombatStance", fade = 0.4f },
        };
        an.Rebind(); an.Play("Boss_ThroneSit", 0, 0.1f); an.Update(0f);
        int voices = seq.steps.Count(s => s.voiceEN != null), pl = seq.steps.Count(s => s.voicePL != null);
        string lit = Relight(ds.transform);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return $"removed {removed} old DS; DSM seat z {seatZ} lift {seatLift}; voices EN {voices} PL {pl}; music {(seq.music != null)}; summons {sg.units.Count} at y {string.Join(",", sg.units.Select(u => u.transform.position.y.ToString("0.00")))}; cloth capsules {capsules.Count}; {lit}";
    }

    const string AnimDir = "Assets/DungeonSovereign/Animation/U09/";
    /// DSM-only override: the authored stand-up (Boss/Boss_ThroneStand.anim, pushes up on the sword) in place of the
    /// library "Sitting" clip, which holds a static half-seated pose for the whole state.
    public static string Override(string standClip)
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "AC_U09_DS_V2.controller");
        string path = AnimDir + "AOC_U09_DSM.overrideController";
        var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (aoc == null) { aoc = new AnimatorOverrideController(ctrl); AssetDatabase.CreateAsset(aoc, path); }
        aoc.runtimeAnimatorController = ctrl;
        var list = new List<KeyValuePair<AnimationClip, AnimationClip>>(); aoc.GetOverrides(list);
        var sm = ((UnityEditor.Animations.AnimatorController)ctrl).layers[0].stateMachine;
        var st = sm.states.First(s => s.state.name == "Boss_ThroneStand").state;
        var src = (AnimationClip)st.motion;
        var dst = AssetDatabase.LoadAssetAtPath<AnimationClip>(standClip);
        for (int i = 0; i < list.Count; i++) list[i] = new KeyValuePair<AnimationClip, AnimationClip>(list[i].Key, list[i].Key == src ? dst : null);
        aoc.ApplyOverrides(list); EditorUtility.SetDirty(aoc); AssetDatabase.SaveAssets();
        // use it on the DSM in the open DSM scene
        int n = 0;
        foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
            if (a.name.StartsWith("PF_U09_DSM")) { a.runtimeAnimatorController = aoc; n++; }
        EditorSceneManager.MarkAllScenesDirty(); EditorSceneManager.SaveOpenScenes();
        return $"override {src?.name} -> {dst?.name} ({dst?.length:0.00}s), DSM animators {n}";
    }

    const string VfxArt = "Assets/DungeonSovereign/Art/VFX/U09/";

    static Material Tinted(string prefab, string name, Color tint)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Vfx + prefab).GetComponentInChildren<ParticleSystemRenderer>().sharedMaterial;
        if (!AssetDatabase.IsValidFolder("Assets/DungeonSovereign/Art/VFX/U09")) AssetDatabase.CreateFolder("Assets/DungeonSovereign/Art/VFX", "U09");
        var m = new Material(src) { name = name };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
        string path = VfxArt + name + ".mat";
        AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static ParticleSystem Sys(Transform parent, string name, Material mat, bool loop, float life, Vector2 size, Vector2 speed, Color c0, Color c1)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = loop; main.duration = loop ? 5f : 2f; main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 400;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.7f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        return ps;
    }

    /// U09 frost magic, built for the Meshy DS: ground mist ring + rising ice motes (aura), and a summon burst
    /// (radial frost ring, upward shard column, mist puff, short cold light). Original procedural particles.
    public static string BuildFrostVfx()
    {
        var mist = Tinted("PF_VFX_MIST.prefab", "M_VFX_U09_FrostMist", new Color(0.75f, 0.9f, 1f, 1f));
        var spark = Tinted("PF_VFX_SPARKS.prefab", "M_VFX_U09_FrostSpark", new Color(0.8f, 0.95f, 1f, 1f));
        Color ice = new(0.55f, 0.85f, 1f, 0.38f), deep = new(0.25f, 0.45f, 0.95f, 0.30f);
        Color moteA = new(0.85f, 0.97f, 1f, 1f), moteB = new(0.45f, 0.75f, 1f, 1f);

        // aura
        var aura = new GameObject("PF_VFX_U09_FROSTAURA");
        var m1 = Sys(aura.transform, "GroundMist", mist, true, 3.2f, new Vector2(1.1f, 2.0f), new Vector2(0.05f, 0.25f), ice, deep);
        { var sh = m1.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.3f; sh.radiusThickness = 0.6f; sh.rotation = new Vector3(-90, 0, 0);
          var em = m1.emission; em.rateOverTime = 14; var v = m1.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
          v.x = new ParticleSystem.MinMaxCurve(0f, 0f); v.y = new ParticleSystem.MinMaxCurve(0.05f, 0.18f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
          m1.transform.localPosition = new Vector3(0, 0.15f, 0); }
        var m2 = Sys(aura.transform, "IceMotes", spark, true, 2.2f, new Vector2(0.03f, 0.08f), new Vector2(0.1f, 0.4f), moteA, moteB);
        { var sh = m2.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.9f; sh.rotation = new Vector3(-90, 0, 0);
          var em = m2.emission; em.rateOverTime = 45; var v = m2.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
          v.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f); v.y = new ParticleSystem.MinMaxCurve(0.6f, 1.4f); v.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
          m2.transform.localPosition = new Vector3(0, 0.1f, 0); }
        var auraPf = PrefabUtility.SaveAsPrefabAsset(aura, Vfx + "PF_VFX_U09_FROSTAURA.prefab"); Object.DestroyImmediate(aura);

        // summon burst
        var burst = new GameObject("PF_VFX_U09_SUMMON");
        var b1 = Sys(burst.transform, "FrostRing", mist, false, 0.9f, new Vector2(0.5f, 0.9f), new Vector2(2.2f, 3.2f), new Color(0.7f, 0.92f, 1f, 0.6f), new Color(0.35f, 0.6f, 1f, 0.5f));
        { var sh = b1.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.3f; sh.rotation = new Vector3(-90, 0, 0);
          var em = b1.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
          var lim = b1.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.6f; lim.dampen = 0.25f; b1.transform.localPosition = new Vector3(0, 0.12f, 0); }
        var b2 = Sys(burst.transform, "ShardColumn", spark, false, 1.3f, new Vector2(0.05f, 0.14f), new Vector2(2.0f, 4.5f), moteA, moteB);
        { var sh = b2.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12; sh.radius = 0.45f; sh.rotation = new Vector3(-90, 0, 0);
          var em = b2.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 50), new ParticleSystem.Burst(0.25f, 40), new ParticleSystem.Burst(0.5f, 30) });
          var main = b2.main; main.gravityModifier = 0.35f; }
        var b3 = Sys(burst.transform, "MistPuff", mist, false, 2.4f, new Vector2(1.4f, 2.4f), new Vector2(0.2f, 0.6f), ice, deep);
        { var sh = b3.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.7f; sh.rotation = new Vector3(-90, 0, 0);
          var em = b3.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 10), new ParticleSystem.Burst(0.4f, 6) }); b3.transform.localPosition = new Vector3(0, 0.3f, 0); }
        var lg = new GameObject("ColdFlash").AddComponent<Light>(); lg.transform.SetParent(burst.transform, false); lg.transform.localPosition = new Vector3(0, 1.0f, 0);
        lg.type = LightType.Point; lg.color = new Color(0.5f, 0.75f, 1f); lg.range = 5f; lg.intensity = 6f; lg.shadows = LightShadows.None;
        burst.AddComponent<DungeonSovereign.Characters.LightFade>().duration = 1.2f;
        var burstPf = PrefabUtility.SaveAsPrefabAsset(burst, Vfx + "PF_VFX_U09_SUMMON.prefab"); Object.DestroyImmediate(burst);
        return $"aura {AssetDatabase.GetAssetPath(auraPf)}, summon {AssetDatabase.GetAssetPath(burstPf)}";
    }

    /// GD review CP19: the throne room read as one monochrome blue. Dark stone (lower, neutral ambient), warm fire in the hall
    /// (braziers away from the dais, candles), cold magic kept at the throne (dais braziers, aura), a warm-neutral key on the
    /// face and crown with a cold back rim, less reflection; post: neutral filter, slight contrast. DSM scene only.
    static string Relight(Transform ds)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.26f, 0.29f, 0.36f);
        RenderSettings.ambientEquatorColor = new Color(0.14f, 0.14f, 0.16f);
        RenderSettings.ambientGroundColor = new Color(0.06f, 0.05f, 0.045f);
        RenderSettings.fogColor = new Color(0.12f, 0.13f, 0.17f); RenderSettings.fogDensity = 0.006f;
        RenderSettings.reflectionIntensity = 0.65f;
        foreach (var rp in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) rp.intensity = 0.6f;
        Color warm = new(1f, 0.56f, 0.26f), moon = new(0.80f, 0.85f, 0.95f), cold = new(0.40f, 0.72f, 1f);
        int nWarm = 0, nCold = 0, fx = 0;
        var fire = AssetDatabase.LoadAssetAtPath<GameObject>(Vfx + "PF_VFX_FIRE.prefab");
        var soul = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("PF_VFX_SOULFIRE")).ToList();
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l == null) continue;                               // soul fire lights destroyed by the swap below
            string n = l.name;
            if (n.StartsWith("Window_Shaft")) { l.color = moon; l.intensity = 260f; }
            else if (n.StartsWith("Vault_Uplight")) { l.color = new Color(1f, 0.78f, 0.6f); l.intensity = 140f; }
            else if (n.StartsWith("Dome_Uplight")) { l.color = new Color(0.78f, 0.80f, 0.88f); l.intensity = 120f; }
            else if (n.StartsWith("Dome_Moon")) { l.color = moon; l.intensity = 700f; }
            else if (n.StartsWith("Candles_Dais")) { l.color = warm; l.intensity = 22f; l.range = 11f; }
            else if (n.StartsWith("Throne_Key")) { l.color = new Color(1f, 0.9f, 0.8f); l.intensity = 380f; }
            else if (n == "Brazier" && l.gameObject.activeInHierarchy)
            {
                bool dais = l.transform.position.z > 47.5f;            // the two/four nearest the throne stay cold magic
                if (dais) { l.color = cold; nCold++; continue; }
                l.color = warm; l.intensity = 26f; l.range = 15f; nWarm++;
                // swap the soul fire above this brazier for real fire
                foreach (var sf in soul.Where(t => t && (t.position - l.transform.position).magnitude < 2.2f).ToList())
                {
                    var f = (GameObject)PrefabUtility.InstantiatePrefab(fire, sf.gameObject.scene);
                    f.transform.SetParent(sf.parent, false); f.transform.SetPositionAndRotation(sf.position, sf.rotation); f.transform.localScale = sf.localScale;
                    Object.DestroyImmediate(sf.gameObject); fx++;
                }
            }
        }
        // cold back rim on the boss (silhouette against the throne), placed behind and above the throne seat
        var rim = new GameObject("DS_ColdRim").AddComponent<Light>(); rim.transform.SetParent(GameObject.Find("BossIntro").transform);
        rim.type = LightType.Spot; rim.color = cold; rim.intensity = 260f; rim.range = 14f; rim.spotAngle = 40f; rim.shadows = LightShadows.None;
        rim.transform.position = new Vector3(0f, 17.2f, 55.6f); rim.transform.LookAt(new Vector3(0f, 13.6f, 52.8f));
        // post: own profile copy for this scene (neutral filter, cool shadows, warm highlights, more contrast)
        var vol = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).FirstOrDefault(v => v.isGlobal);
        string post = "no volume";
        if (vol && vol.sharedProfile)
        {
            const string dir = "Assets/DungeonSovereign/Scenes/Dungeon/U09_ThroneOfEternalWinter_DSM";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/DungeonSovereign/Scenes/Dungeon", "U09_ThroneOfEternalWinter_DSM");
            string pp = dir + "/U09_Throne_DSM_Post.asset";
            AssetDatabase.DeleteAsset(pp);
            var prof = Object.Instantiate(vol.sharedProfile); AssetDatabase.CreateAsset(prof, pp);
            if (prof.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var ca))
            {
                ca.colorFilter.overrideState = true; ca.colorFilter.value = new Color(1f, 0.97f, 0.93f);
                ca.contrast.overrideState = true; ca.contrast.value = 14f;
                ca.saturation.overrideState = true; ca.saturation.value = -4f;
            }
            if (prof.TryGet<UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights>(out var smh))
            {
                smh.shadows.overrideState = true; smh.shadows.value = new Vector4(0.94f, 0.98f, 1.06f, -0.04f);
                smh.midtones.overrideState = true; smh.midtones.value = new Vector4(1f, 1f, 1f, 0f);
                smh.highlights.overrideState = true; smh.highlights.value = new Vector4(1.05f, 1.0f, 0.95f, 0f);
            }
            EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
            vol.sharedProfile = prof; post = "post profile " + pp;
        }
        return $"relight: warm braziers {nWarm}, cold dais braziers {nCold}, soul fire -> fire {fx}, {post}";
    }
}
