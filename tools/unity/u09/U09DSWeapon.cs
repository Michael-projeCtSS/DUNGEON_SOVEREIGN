using System.Linq;
using System.Collections.Generic;
using System.IO;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// U09 · DS greatsword v2 (tools/blender/u09_ds_greatsword.py): URP materials, weapon prefab, DS controller copy,
/// armed DS prefab with WeaponGrip (two-hand IK, grip per state, planted anchor), before/after and IK renders.
public static class U09DSWeapon
{
    const string GDir = "Assets/DungeonSovereign/Art/Characters/Unique/DeathSovereign/Greatsword/";
    const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    public const string Sword = Pf + "PF_U09_DS_Greatsword_v2.prefab";
    public const string Armed2 = Pf + "PF_U09_DeathSovereign_v2.prefab";   // v2 rig (new cape) + greatsword v2
    public const string Ctrl = "Assets/DungeonSovereign/Animation/U09/AC_U09_DeathSovereign.controller";
    const string Out = "../../reports/U09/unity/ds_weapon";

    static Material Mat(string name, Color c, float metal, float smooth, Color? emit = null)
    {
        string path = GDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
        if (emit.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        EditorUtility.SetDirty(m);
        return m;
    }

    public static string Build() => BuildVer("v2");

    public static string BuildVer(string ver)
    {
        string armedOut = Pf + $"PF_U09_DeathSovereign_{ver}.prefab";
        AssetDatabase.Refresh();
        string fbx = GDir + "SM_DS_Greatsword_v2.fbx";
        // emission kept low: ACES turns saturated HDR blue above ~1 into white
        var mats = new Dictionary<string, Material>
        {
            ["M_DSG_Steel"] = Mat("M_DSG_Steel", new Color(0.50f, 0.54f, 0.60f), 1f, 0.64f),
            ["M_DSG_Edge"] = Mat("M_DSG_Edge", new Color(0.80f, 0.84f, 0.88f), 1f, 0.82f),
            ["M_DSG_DarkSteel"] = Mat("M_DSG_DarkSteel", new Color(0.20f, 0.23f, 0.28f), 1f, 0.58f),
            ["M_DSG_Fuller"] = Mat("M_DSG_Fuller", new Color(0.24f, 0.26f, 0.23f), 0.85f, 0.55f),
            ["M_DSG_Silver"] = Mat("M_DSG_Silver", new Color(0.78f, 0.80f, 0.84f), 1f, 0.74f),
            ["M_DSG_Wrap"] = Mat("M_DSG_Wrap", new Color(0.10f, 0.27f, 0.52f), 0f, 0.42f),
            ["M_DSG_Ice"] = Mat("M_DSG_Ice", new Color(0.20f, 0.55f, 0.80f), 0f, 0.9f, new Color(0.16f, 0.5f, 1.0f) * 0.9f),
            ["M_DSG_Rune"] = Mat("M_DSG_Rune", new Color(0.12f, 0.35f, 0.55f), 0f, 0.5f, new Color(0.2f, 0.62f, 1.0f) * 0.8f),
        };
        var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
        mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importCameras = mi.importLights = false;
        mi.SaveAndReimport();

        // weapon prefab: root = main grip; grips, tip, guard and pommel as named children
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "PF_U09_DS_Greatsword_v2";
        // one renderer per material, named DSG_<Material> by u09_ds_greatsword.py (the character import ignores FBX materials)
        foreach (var mr in model.GetComponentsInChildren<MeshRenderer>())
        {
            string key = "M_DSG_" + mr.name.Replace("DSG_", "");
            if (!mats.TryGetValue(key, out var mm)) return "no material for " + mr.name;
            mr.sharedMaterial = mm;
        }
        string missing = "";
        foreach (var n in new[] { "Grip_Main", "Grip_Off", "Tip", "Guard", "Pommel" }) if (Find(model.transform, n) == null) missing += n + " ";
        PrefabUtility.SaveAsPrefabAsset(model, Sword); Object.DestroyImmediate(model);

        // DS controller: copy of the UndeadMale race controller (boss states are added here later)
        Directory.CreateDirectory(Path.GetDirectoryName(Ctrl));
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl) == null)
            AssetDatabase.CopyAsset("Assets/DungeonSovereign/Animation/U03F/AC_U03F_UndeadMale.controller", Ctrl);

        // armed DS: socket = weapon pose. Position/orientation from the U08 static armed prefab (the fist that held the
        // TRELLIS sword in the approved concept pose), the weapon axes follow the same convention (blade +Y, flat +Z).
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_{ver}_Rig.prefab"));
        PrefabUtility.UnpackPrefabInstance(rig, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var old = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Pf + "PF_U08_DeathSovereign_v1_Armed.prefab"));
        var oldSword = Find(old.transform, "PF_U08_DS_Sword_v1"); var eyes = old.transform.Find("EyeGlow");
        PrefabUtility.UnpackPrefabInstance(old, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var an = rig.GetComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Ctrl);
        var hand = an.GetBoneTransform(HumanBodyBones.LeftHand);
        var sock = new GameObject("Socket_Weapon_Main").transform;
        // the fist is ~0.17 m deep at 3 m scale: slide the weapon 7 cm toward the blade so the guard clears the knuckles
        sock.SetPositionAndRotation(oldSword.position + oldSword.up * 0.07f, oldSword.rotation);
        sock.SetParent(hand, true);
        var sword = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Sword));
        sword.transform.SetParent(sock, false);
        eyes.SetParent(an.GetBoneTransform(HumanBodyBones.Head), true);
        Object.DestroyImmediate(old);
        // planted: blade down in front of the body, tip on the floor, grip at chest height of the 3 m king
        var plant = new GameObject("Anchor_Weapon_Planted").transform; plant.SetParent(rig.transform, false);
        // the blade axis is measured (grip -> tip), not assumed: the FBX root carries its own axis rotation
        var gT = Find(sword.transform, "Grip_Main"); var tT = Find(sword.transform, "Tip");
        float bladeLen = Vector3.Distance(gT.position, tT.position);
        Vector3 want = Quaternion.AngleAxis(6f, Vector3.right) * Vector3.down;      // tip 6 deg forward of the grip
        var swR = sword.transform.rotation; var swP = sword.transform.position;
        Quaternion best = Quaternion.identity; float bestW = -1;
        var bladeR = sword.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.Contains("Steel") && !r.name.Contains("Dark")) ?? sword.GetComponentInChildren<Renderer>();
        for (int a = 0; a < 360; a += 15)                                           // twist about the blade: flat face to the front
        {
            sword.transform.rotation = swR;
            var r0 = Quaternion.FromToRotation(tT.position - gT.position, want) * swR;
            var q = Quaternion.AngleAxis(a, want) * r0;
            sword.transform.rotation = q;
            float wX = bladeR.bounds.size.x - bladeR.bounds.size.z;
            if (wX > bestW) { bestW = wX; best = q; }
        }
        sword.transform.SetPositionAndRotation(swP, swR);
        float gripH = bladeLen * Mathf.Cos(6f * Mathf.Deg2Rad) + 0.03f;
        plant.localPosition = new Vector3(-0.05f, gripH, 0.75f - bladeLen * Mathf.Sin(6f * Mathf.Deg2Rad));
        plant.rotation = best;
        var g = rig.AddComponent<WeaponGrip>();
        g.weapon = sword.transform; g.mainSocket = sock; g.plantedAnchor = plant;
        g.mainGrip = Find(sword.transform, "Grip_Main"); g.offGrip = Find(sword.transform, "Grip_Off");
        g.tip = Find(sword.transform, "Tip"); g.pommel = Find(sword.transform, "Pommel");
        g.mainHand = HumanBodyBones.LeftHand; g.offHand = HumanBodyBones.RightHand; g.palmOffset = 0.11f;
        g.defaultMode = WeaponGripMode.OneHand;
        g.states = new List<WeaponGrip.StateGrip> {
            new() { state = "Death", mode = WeaponGripMode.Free } };   // UndeadMale Attack is one-handed: two-hand states come with the boss clips
        rig.name = "PF_U09_DeathSovereign_v2";
        PrefabUtility.SaveAsPrefabAsset(rig, armedOut); Object.DestroyImmediate(rig);
        AssetDatabase.SaveAssets();
        return $"sword prefab {Sword} (missing: '{missing}'), controller {Ctrl}, armed {Armed2}, planted grip height {gripH:0.00} m";
    }

    static Transform Find(Transform t, string n)
    {
        if (t.name == n) return t;
        foreach (Transform c in t) { var r = Find(c, n); if (r) return r; }
        return null;
    }

    static Camera Stage()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.36f, 0.38f, 0.44f); RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.23f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.6f; key.transform.eulerAngles = new Vector3(38, -30, 0); key.shadows = LightShadows.Soft;
        var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 1.2f; rim.color = new Color(0.65f, 0.8f, 1f); rim.transform.eulerAngles = new Vector3(20, 160, 0);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 3;
        var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")); gm.SetColor("_BaseColor", new Color(0.12f, 0.125f, 0.135f)); ground.GetComponent<Renderer>().sharedMaterial = gm;
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f); cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 28;
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }

    static Texture2D Shot(Camera cam, Vector3 at, float yaw, float dist, float h, int w, int hh)
    {
        var from = at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, h, dist);
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        var rt = new RenderTexture(w, hh, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, hh, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, hh), 0, 0); t.Apply();
        RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt);
        return t;
    }

    static void Save(string name, List<Texture2D> tiles, int cols)
    {
        int w = tiles[0].width, h = tiles[0].height, rows = (tiles.Count + cols - 1) / cols;
        var sheet = new Texture2D(w * cols, h * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(i % cols * w, (rows - 1 - i / cols) * h, w, h, tiles[i].GetPixels());
        Directory.CreateDirectory(Out); File.WriteAllBytes(Path.Combine(Out, name), sheet.EncodeToPNG());
        foreach (var t in tiles) Object.DestroyImmediate(t);
    }

    /// Before/after: same cameras, U09 Rig_Armed (U08 TRELLIS sword) vs Rig_Greatsword (v2 + WeaponGrip).
    /// Rows: idle full, idle hand close-up, attack (two hands) at 3 phases.
    public static string Shots()
    {
        var cam = Stage();
        var log = new System.Text.StringBuilder();
        foreach (var (tag, path) in new[] { ("before", "Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v1_Rig_Armed.prefab"), ("after", Armed2) })
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var an = go.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
            var g = go.GetComponent<WeaponGrip>(); var cs = go.GetComponent<CapeSpring>();
            var tiles = new List<Texture2D>();
            void Pose(string st, float t, float speed = 0)
            {
                an.Rebind(); an.SetFloat("Speed", speed); an.Play(st, 0, t); an.Update(0f);
                if (g) g.Step(10f);
                if (cs) { cs.Build(); cs.ResetPose(); for (int i = 0; i < 45; i++) cs.Step(1f / 30f); }   // cloth settles on the held pose
            }
            Pose("Locomotion", 0.3f);
            tiles.Add(Shot(cam, new Vector3(0, 1.5f, 0), 25, 8.6f, 0.4f, 640, 720));
            tiles.Add(Shot(cam, new Vector3(0, 1.5f, 0), 180, 8.6f, 0.4f, 640, 720));
            tiles.Add(Shot(cam, new Vector3(0, 1.5f, 0), 95, 8.6f, 0.4f, 640, 720));
            var fist = an.GetBoneTransform(HumanBodyBones.LeftHand).position;
            tiles.Add(Shot(cam, fist, 25, 2.2f, 0.25f, 640, 720));
            tiles.Add(Shot(cam, fist, -35, 2.2f, 0.25f, 640, 720));
            foreach (float t in new[] { 0.25f, 0.5f })
            {
                Pose("Attack", t);
                if (g)
                {
                    var oh = an.GetBoneTransform(HumanBodyBones.RightHand); var ol = oh.parent;
                    var palm = oh.position + (oh.position - ol.position).normalized * g.palmOffset;
                    log.Append($"{tag} Attack t={t:0.00} offW={g.OffWeight:0.00} palm-grip {Vector3.Distance(palm, g.offGrip.position):0.000} m; ");
                }
                tiles.Add(Shot(cam, new Vector3(0, 1.7f, 0), -50, 8.6f, 0.5f, 640, 720));
            }
            Save($"ds_weapon_{tag}.png", tiles, 4);
            Object.DestroyImmediate(go);
        }
        return "ok -> " + Out + " | " + log;
    }
}
