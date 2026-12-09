using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// U09 · Death Sovereign rig (tools/blender/u09_ds_rig.py) → Humanoid avatar, UndeadMale race controller, prefab, game-path contact sheet.
public static class U09DS
{
    const string Dir = "Assets/DungeonSovereign/Art/Characters/Unique/DeathSovereign/";
    const string Out = "../../reports/U09/unity/ds_rig";
    public const string Prefab = "Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v1_Rig.prefab";

    public static string Rig()
    {
        AssetDatabase.Refresh();
        string fbx = Dir + "SK_DeathSovereign_v1_Rig.fbx";
        var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
        mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importAnimation = false; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = mi.importLights = false;
        // same bone names as the race body: take its human bone mapping (auto-detection dropped RightHand on the DS proportions);
        // the skeleton (rest pose) stays this model's own
        var src = (ModelImporter)AssetImporter.GetAtPath("Assets/DungeonSovereign/Art/Characters/U03F/UndeadMale/SK_UndeadMale.fbx");
        var hd = src.humanDescription;
        var names = new HashSet<string>(AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Transform>().Select(t => t.name));
        hd.human = hd.human.Where(h => names.Contains(h.boneName)).ToArray();
        hd.skeleton = new SkeletonBone[0];
        mi.humanDescription = hd;
        mi.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
        go.name = "PF_U09_DeathSovereign_v1_Rig";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "M_DeathSovereign_v1_NoSword.mat");
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { s.updateWhenOffscreen = false; s.quality = SkinQuality.Bone4; }
        var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
        an.avatar = avatar; an.applyRootMotion = false;
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/DungeonSovereign/Animation/U03F/AC_U03F_UndeadMale.controller");
        bool ctrl = an.runtimeAnimatorController != null;
        PrefabUtility.SaveAsPrefabAsset(go, Prefab); Object.DestroyImmediate(go);
        return $"avatar valid={avatar?.isValid} human={avatar?.isHuman} controller={ctrl} -> {Prefab}";
    }


    public const string PrefabV2 = "Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v2_Rig.prefab";

    /// v2: body with the old cape shell closed + independent cape mesh (DS_Cape) on 7x5 Cape_C bones (u09_ds_rig.py --cape),
    /// cape material (alpha-clipped tattered hem, two-sided), CapeSpring secondary motion, DS controller.
    public static string RigV2() => RigVer("v2");

    /// v3 (owner REJECT_ART of the glued v2 cape): free-hanging drape cape 9x8 bones, avatar reference in upright T-pose.
    public static string RigVer(string ver)
    {
        AssetDatabase.Refresh();
        string fbx = Dir + $"SK_DeathSovereign_{ver}_Rig.fbx", tex = Dir + $"T_DS_Cape_{ver}_BaseColor.png";
        string prefabOut = $"Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_{ver}_Rig.prefab";
        var ti = (TextureImporter)AssetImporter.GetAtPath(tex);
        ti.sRGBTexture = true; ti.alphaIsTransparency = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.mipmapEnabled = true;
        ti.maxTextureSize = 1024; ti.SaveAndReimport();
        var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
        mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importAnimation = false; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = mi.importLights = false;
        var src = (ModelImporter)AssetImporter.GetAtPath("Assets/DungeonSovereign/Art/Characters/U03F/UndeadMale/SK_UndeadMale.fbx");
        var hd = src.humanDescription;
        var names = new HashSet<string>(AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Transform>().Select(t => t.name));
        hd.human = hd.human.Where(h => names.Contains(h.boneName)).ToArray();
        hd.skeleton = new SkeletonBone[0];
        mi.humanDescription = hd;
        mi.SaveAndReimport();
        // retarget reference = upright T-pose, not the generated (crouched) bind pose (U09 animation audit)
        var avatar = DungeonSovereign.EditorTools.AvatarTPose.Apply(fbx, DungeonSovereign.EditorTools.AvatarTPose.Options.All);
        string capeMatPath = Dir + $"M_DS_Cape_{ver}.mat";
        var capeMat = AssetDatabase.LoadAssetAtPath<Material>(capeMatPath);
        if (capeMat == null) { capeMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(capeMat, capeMatPath); }
        capeMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex)); capeMat.SetColor("_BaseColor", Color.white);
        capeMat.SetFloat("_AlphaClip", 1); capeMat.EnableKeyword("_ALPHATEST_ON"); capeMat.SetFloat("_Cutoff", 0.5f);
        capeMat.SetFloat("_Cull", 0); capeMat.doubleSidedGI = true;                 // two-sided cloth
        capeMat.SetFloat("_Smoothness", 0.18f); capeMat.SetFloat("_Metallic", 0f);
        capeMat.renderQueue = (int)RenderQueue.AlphaTest; EditorUtility.SetDirty(capeMat);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = $"PF_U09_DeathSovereign_{ver}_Rig";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "M_DeathSovereign_v1_NoSword.mat");
        int capeR = 0;
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            bool cape = r.name.Contains("Cape"); capeR += cape ? 1 : 0;
            r.sharedMaterial = cape ? capeMat : mat; r.updateWhenOffscreen = false; r.quality = SkinQuality.Bone4;
        }
        var an = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
        an.avatar = avatar; an.applyRootMotion = false;
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/DungeonSovereign/Animation/U09/AC_U09_DeathSovereign.controller");
        var cs = go.AddComponent<DungeonSovereign.Characters.CapeSpring>();
        cs.body = DungeonSovereign.Characters.CapeSpring.DefaultBody();
        int capeBones = go.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("Cape_C"));
        PrefabUtility.SaveAsPrefabAsset(go, prefabOut); Object.DestroyImmediate(go);
        return $"avatar valid={avatar?.isValid} human={avatar?.isHuman} cape renderers={capeR} cape bones={capeBones} -> {prefabOut}";
    }

    /// Game path (Animator + controller, Play + Update), 4 phases per state, front-3/4 and side, one contact sheet per view.
    public static string Sheet()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.36f, 0.38f, 0.42f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.22f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.6f; key.transform.eulerAngles = new Vector3(38, -30, 0);
        var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 1.1f; rim.color = new Color(0.65f, 0.8f, 1f); rim.transform.eulerAngles = new Vector3(20, 160, 0);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 3;
        var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.12f, 0.125f, 0.135f)); ground.GetComponent<Renderer>().sharedMaterial = gm;
        var hero = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
        var an = hero.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var smr in hero.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;   // editor: skin from the current bones on manual cam.Render
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f); cam.clearFlags = CameraClearFlags.SolidColor;
        cam.fieldOfView = 28; cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var states = new (string clip, string state, float speed)[] { ("Idle", "Locomotion", 0), ("Walk", "Locomotion", 1.5f), ("Run", "Locomotion", 4.5f),
            ("Attack", "Attack", 0), ("Cast", "Cast", 0), ("Hit", "Hit", 0), ("Death", "Death", 0) };
        Directory.CreateDirectory(Out);
        var frames = new List<string>();
        foreach (var (view, yaw) in new[] { ("q34", 30f), ("side", 90f) })
        {
            int w = 420, h = 600; var sheet = new Texture2D(w * 4, h * states.Length, TextureFormat.RGB24, false);
            for (int s = 0; s < states.Length; s++)
                for (int k = 0; k < 4; k++)
                {
                    an.Rebind(); an.SetFloat("Speed", states[s].speed); an.Play(states[s].state, 0, k / 4f); an.Update(0f);
                    var c = new Vector3(0, 1.55f, 0); var from = c + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.3f, 8.4f);
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
                    var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                    sheet.SetPixels(k * w, (states.Length - 1 - s) * h, w, h, t.GetPixels());
                    RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
                }
            sheet.Apply(); File.WriteAllBytes(Path.Combine(Out, "ds_rig_sheet_" + view + ".png"), sheet.EncodeToPNG()); Object.DestroyImmediate(sheet);
            frames.Add(view);
        }
        return "rows: " + string.Join(",", states.Select(s => s.clip)) + " views " + string.Join(",", frames);
    }

    public const string Armed = "Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v1_Rig_Armed.prefab";

    /// Sword + eye glow from the U08 static Armed prefab moved onto the bones (bind pose = the static pose, so world transforms carry over).
    /// The U08 socket is named Socket_Weapon_R but sits at the character's LEFT fist (the forward one): it goes on LeftHand.
    public static string ArmedRig()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
        PrefabUtility.UnpackPrefabInstance(rig, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var old = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U08_DeathSovereign_v1_Armed.prefab"));
        PrefabUtility.UnpackPrefabInstance(old, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var an = rig.GetComponent<Animator>();
        var hand = an.GetBoneTransform(HumanBodyBones.LeftHand); var head = an.GetBoneTransform(HumanBodyBones.Head);
        var sock = old.transform.Find("Socket_Weapon_R"); var eyes = old.transform.Find("EyeGlow");
        float dHand = Vector3.Distance(sock.position, hand.position), dOther = Vector3.Distance(sock.position, an.GetBoneTransform(HumanBodyBones.RightHand).position);
        sock.SetParent(hand, true); sock.name = "Socket_Weapon_Main";
        eyes.SetParent(head, true);
        Object.DestroyImmediate(old);
        rig.name = "PF_U09_DeathSovereign_v1_Rig_Armed";
        PrefabUtility.SaveAsPrefabAsset(rig, Armed); Object.DestroyImmediate(rig);
        return $"socket->LeftHand {dHand:0.00} m (RightHand would be {dOther:0.00} m) -> {Armed}";
    }

    /// Animator-path video frames (editor stepping 1/30 s, NOT Play Mode): Idle 2 s, Walk 2.5 s, Attack, Cast, Hit; ffmpeg joins them.
    public static string Video()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.36f, 0.38f, 0.44f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.23f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.6f; key.transform.eulerAngles = new Vector3(38, -30, 0); key.shadows = LightShadows.Soft;
        var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 1.2f; rim.color = new Color(0.65f, 0.8f, 1f); rim.transform.eulerAngles = new Vector3(20, 160, 0);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 3;
        var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.12f, 0.125f, 0.135f)); ground.GetComponent<Renderer>().sharedMaterial = gm;
        var hero = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Armed));
        var an = hero.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var smr in hero.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f); cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 30;
        var cd = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        string dir = Path.Combine(Out, "video_frames"); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
        var seq = new (string state, float speed, float sec)[] { ("Locomotion", 0, 2f), ("Locomotion", 1.5f, 2.5f), ("Attack", 0, 1.6f), ("Locomotion", 0, 0.6f), ("Cast", 0, 2f), ("Hit", 0, 1.0f), ("Locomotion", 0, 0.8f) };
        int f = 0; const float dt = 1f / 30f; int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 }; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        an.Rebind();
        foreach (var (state, speed, sec) in seq)
        {
            an.SetFloat("Speed", speed); an.CrossFade(state, 0.15f, 0, 0f);
            for (float t = 0; t < sec; t += dt)
            {
                an.Update(dt);
                float yaw = 25f + f * 0.35f;                       // slow orbit, so front, 3/4 and side all appear
                var c = new Vector3(0, 1.5f, 0); var from = c + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.5f, 8.8f);
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"f_{f:0000}.png"), tex.EncodeToPNG()); RenderTexture.active = null; cam.targetTexture = null; f++;
            }
        }
        Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        return $"{f} frames -> {dir}";
    }
}
