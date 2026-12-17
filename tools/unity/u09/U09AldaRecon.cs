using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// OPERATION CHARACTER RECONSTRUCTION REV.3 · Alda candidate prefab (CP049, Claude, isolated; the Character Factory's
/// PF_U09_HERO_HEALER, FBX and materials are not modified). Built from an unpacked copy of PF_U09_HERO_HEALER: the
/// root (Animator + controller, HeadPosture) and SmartRigArmature stay; Mesh_0 is replaced by the meshes of
/// SK_ALDA_RECON_v1.fbx (tools/blender/u09_alda_v1_build.sh: real eyeballs + lids with the Blink shape key, Jaw bone with
/// scaled chin weights, braids split into the separate SK_ALDA_HAIR object, holes under them closed), bound by bone
/// name; LeftEye/RightEye/Jaw are added under Head at the candidate rig's rest; the Animator takes the candidate avatar.
public static class U09AldaRecon
{
    // CP050: one builder for the Meshy/SmartRig slice heroes - hero = ALDA (HERO-HEALER), KESH (HERO-ROGUE), SYLWEN (HERO-HUNTER, CP053), ILMAR (HERO-MAGE)
    static string Hero = "ALDA", Cls = "HEALER", Name = "Alda";
    static void Use(string hero)
    {
        Hero = hero.ToUpperInvariant();
        Cls = Hero == "KESH" ? "ROGUE" : Hero == "SYLWEN" ? "HUNTER" : Hero == "ILMAR" ? "MAGE" : "HEALER";
        Name = Hero.Substring(0, 1) + Hero.Substring(1).ToLowerInvariant();
    }
    static string Src => "Assets/DungeonSovereign/Prefabs/Characters/Heroes/PF_U09_HERO_" + Cls + ".prefab";
    static string CF => "Assets/DungeonSovereign/Art/Characters/Heroes/HERO-" + Cls + "/";
    static string Dir => "Assets/DungeonSovereign/Art/Reconstruction/" + Name + "/";
    static string Fbx => Dir + "SK_" + Hero + "_RECON_v1.fbx";
    static string Out => "Assets/DungeonSovereign/Prefabs/Reconstruction/PF_U09_" + Hero + "_RECON_v1.prefab";

    static Material Mat(string name, string albedo, string normal, string ms, float smooth)
    {
        var path = Dir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo)); m.SetColor("_BaseColor", Color.white);
        if (normal != null) { m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal)); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
        else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
        if (ms != null) { m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ms)); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); }
        else { m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", smooth); }
        m.SetFloat("_Metallic", 0f); m.SetFloat("_SmoothnessTextureChannel", 0f);
        EditorUtility.SetDirty(m); return m;
    }

    public static string Import(string hero = "ALDA")
    {
        Use(hero);
        var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        if (imp == null) return "missing " + Fbx;
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importBlendShapes = true;
        imp.importNormals = ModelImporterNormals.Import;
        imp.SaveAndReimport();
        var hd = imp.humanDescription;
        var list = hd.human.ToList();
        foreach (var (hn, bn) in new[] { ("LeftEye", "mixamorig:LeftEye"), ("RightEye", "mixamorig:RightEye"), ("Jaw", "mixamorig:Jaw") })
            if (!list.Any(h => h.humanName == hn)) list.Add(new HumanBone { humanName = hn, boneName = bn, limit = new HumanLimit { useDefaultValues = true } });
        hd.human = list.ToArray(); imp.humanDescription = hd; imp.SaveAndReimport();
        var ip = (TextureImporter)AssetImporter.GetAtPath(Dir + "T_" + Hero + "_BaseColor.png");
        if (ip != null && ip.maxTextureSize < 2048) { ip.maxTextureSize = 2048; ip.SaveAndReimport(); }
        var av = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
        var hum = av ? av.humanDescription.human.Select(h => h.humanName + "=" + h.boneName).ToList() : new List<string>();
        return $"avatar {(av ? av.name : "none")} valid {(av && av.isValid)} human {(av && av.isHuman)} jaw {hum.FirstOrDefault(h => h.StartsWith("Jaw=")) ?? "-"} eyes {hum.FirstOrDefault(h => h.StartsWith("LeftEye=")) ?? "-"}";
    }

    public static string Build(string avatarFrom = "original", string hero = "ALDA")
    {
        Use(hero);
        var skin = Mat("M_" + Hero + "_SKIN", Dir + "T_" + Hero + "_BaseColor.png", CF + "T_HERO_" + Cls + "_Normal.png", CF + "T_HERO_" + Cls + "_MetallicSmoothness.png", 0.3f);
        var eye = Mat("M_" + Hero + "_EYE", Dir + "T_" + Hero + "_EYE_Iris.png", null, null, 0.86f);
        AssetDatabase.SaveAssets();
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Src);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var avatar = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
        if (!src || !model || !avatar) return "missing source/model/avatar";
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "PF_U09_" + Hero + "_RECON_v1";
        var log = new List<string>();
        var bones = go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
        var tmp = Object.Instantiate(model);
        var mt = tmp.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
        foreach (var n in new[] { "mixamorig:LeftEye", "mixamorig:RightEye", "mixamorig:Jaw" })
        {
            if (!mt.TryGetValue(n, out var src2)) { log.Add(n + " missing in candidate FBX"); continue; }
            if (!bones.TryGetValue(n, out var b))
            {
                b = new GameObject(n).transform; b.SetParent(bones["mixamorig:Head"], false); bones[n] = b; log.Add(n + " added under Head");
            }
            b.localPosition = src2.localPosition; b.localRotation = src2.localRotation; b.localScale = Vector3.one;
        }
        var old = go.transform.Find("Mesh_0").GetComponent<SkinnedMeshRenderer>();
        foreach (var s in tmp.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var g = new GameObject(s.name); g.transform.SetParent(go.transform, false);
            var r = g.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = s.sharedMesh;
            var missing = s.bones.Where(b => b && !bones.ContainsKey(b.name)).Select(b => b.name).ToList();
            r.bones = s.bones.Select(b => b && bones.TryGetValue(b.name, out var t) ? t : null).ToArray();
            r.rootBone = bones["mixamorig:Hips"];
            r.updateWhenOffscreen = false; r.localBounds = old.localBounds;
            var m = s.name.Contains("_EYE_") ? eye : skin;
            r.sharedMaterials = Enumerable.Range(0, s.sharedMesh.subMeshCount).Select(_ => m).ToArray();
            log.Add($"{s.name}: shapes {s.sharedMesh.blendShapeCount} verts {s.sharedMesh.vertexCount} bones {s.bones.Length} missing [{string.Join(",", missing)}]");
        }
        Object.DestroyImmediate(tmp);
        Object.DestroyImmediate(old.gameObject);
        // CP053: SmartRig heroes without finger bones carry a palm/finger chain (Bone_0xx) parented to the FOREARM - the
        // palm did not follow the wrist and the hand could not close. Chain moved under the hand (world pose kept, bind
        // poses unchanged) and the finger bone curled about its local X (towards the palm, both sides) for the held weapon.
        var curl = Hero == "SYLWEN" ? (70f, 25f) : (0f, 0f);       // HERO-MAGE (Ilmar) has real finger bones
        if (curl != (0f, 0f))
            foreach (var (fore, hand, deg) in new[] { ("mixamorig:LeftForeArm", "mixamorig:LeftHand", curl.Item1), ("mixamorig:RightForeArm", "mixamorig:RightHand", curl.Item2) })
            {
                if (!bones.TryGetValue(fore, out var f) || !bones.TryGetValue(hand, out var h)) continue;
                foreach (var c in f.Cast<Transform>().Where(t => t != h && t.name.StartsWith("Bone_")).ToList())
                {
                    c.SetParent(h, true);
                    var tip = c.GetComponentsInChildren<Transform>(true).Last();
                    tip.localRotation = tip.localRotation * Quaternion.AngleAxis(deg, Vector3.right);
                    log.Add($"{c.name} chain -> {hand}, {tip.name} curl {deg}");
                }
            }
        if (avatarFrom == "candidate") go.GetComponent<Animator>().avatar = avatar;   // "original": keep the CF avatar (no eye/jaw muscles)
        System.IO.Directory.CreateDirectory("Assets/DungeonSovereign/Prefabs/Reconstruction");
        // CP049: the candidate FBX avatar (eye/jaw mapped) collapses the pose under the CF controller (hips at the floor);
        // the CF avatar is kept - eyes and jaw are plain bones driven by name (Blink is a shape key)
        var outPath = avatarFrom == "original" ? Out : Out.Replace(".prefab", "_" + avatarFrom + "Avatar.prefab");
        PrefabUtility.SaveAsPrefabAsset(go, outPath);
        Object.DestroyImmediate(go);
        return string.Join("\n", log) + "\nsaved " + outPath + " guid " + AssetDatabase.AssetPathToGUID(outPath);
    }
}
