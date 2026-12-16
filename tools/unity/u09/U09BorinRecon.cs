using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using DungeonSovereign.Characters;

/// OPERATION CHARACTER RECONSTRUCTION · Borin candidate prefab (Claude, isolated; the Character Factory's TANK-C prefab,
/// FBX and materials are not modified). Built from an unpacked copy of PF_U09_HERO_TANK_C_MOD: the armour pieces,
/// helmet, sockets, hammer, shield, ModularOutfit, HeadPosture and WeaponGrip stay; the body, beard and hair renderers
/// are replaced by the meshes of SK_BORIN_RECON_v1/v2.fbx (tools/blender/u09_borin_head.py: TANK-C body without its head,
/// TANK-B head - the owner's preferred face - and the TANK-B beard), bound by bone name; mixamorig:Jaw is added under
/// Head; the Animator takes the candidate FBX's Humanoid avatar (Jaw mapped). U09BorinRecon.Build()
public static class U09BorinRecon
{
    const string Src = "Assets/DungeonSovereign/Prefabs/Characters/Heroes/PF_U09_HERO_TANK_C_MOD.prefab";
    const string Dir = "Assets/DungeonSovereign/Art/Reconstruction/Borin/";
    static string Fbx = Dir + "SK_BORIN_RECON_v2.fbx";
    static string Out = "Assets/DungeonSovereign/Prefabs/Reconstruction/PF_U09_BORIN_RECON_v2.prefab";
    const string HeadMat = "Assets/DungeonSovereign/Art/Characters/Heroes/HERO-TANK-B-MOD/M_HERO_TANK_B_MOD_BODY.mat";

    /// version: "v1" (head transplant only) or "v2" (+ eyeballs, lids with the Blink shape key, smoothed jaw weights)
    static void Use(string v) { Fbx = Dir + "SK_BORIN_RECON_" + v + ".fbx"; Out = "Assets/DungeonSovereign/Prefabs/Reconstruction/PF_U09_BORIN_RECON_" + v + ".prefab"; }

    static Material EyeMaterial()
    {
        var path = Dir + "M_BORIN_EYE.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "T_BORIN_EYE_Iris.png");
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.86f); m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
        return m;
    }

    public static string Import(string v = "v2")
    {
        Use(v);
        var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;   // submesh identity by FBX material name (BODY__<piece>)
        imp.importBlendShapes = true;
        imp.isReadable = true;   // ModularOutfit hides covered submeshes of the body
        imp.importNormals = ModelImporterNormals.Import;
        imp.SaveAndReimport();
        // eyes: the Humanoid auto-mapper skips the Mixamo eye bones; map them so LookAt/eye rotation drives the new globes
        var hd = imp.humanDescription;
        var list = hd.human.ToList();
        foreach (var (hn, bn) in new[] { ("LeftEye", "mixamorig:LeftEye"), ("RightEye", "mixamorig:RightEye") })
            if (!list.Any(h => h.humanName == hn)) list.Add(new HumanBone { humanName = hn, boneName = bn, limit = new HumanLimit { useDefaultValues = true } });
        hd.human = list.ToArray(); imp.humanDescription = hd; imp.SaveAndReimport();
        var av = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
        var hum = av ? av.humanDescription.human.Select(h => h.humanName + "=" + h.boneName).ToList() : new List<string>();
        return $"avatar {(av ? av.name : "none")} valid {(av && av.isValid)} human {(av && av.isHuman)} jaw {hum.FirstOrDefault(h => h.StartsWith("Jaw=")) ?? "-"} eyes {hum.FirstOrDefault(h => h.StartsWith("LeftEye=")) ?? "-"}";
    }

    static void piece_hides_fix(ModularOutfit outfit, GameObject go, List<string> log)
    {
        // the helmet hid the TANK-C hair cap; the TANK-B hair is part of the head mesh (not separable yet): nothing to hide
        foreach (var p in outfit.pieces) p.hides = p.hides.Where(h => h).ToArray();
    }

    public static string Build(string v = "v2")
    {
        Use(v);
        var eyeMat = v == "v1" ? null : EyeMaterial();
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Src);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var avatar = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
        if (!src || !model || !avatar) return "missing source/model/avatar";
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "PF_U09_BORIN_RECON_" + v;
        var log = new List<string>();
        var bones = go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
        // Jaw under Head at the candidate rig's rest position
        var tmp = Object.Instantiate(model);
        var mt = tmp.GetComponentsInChildren<Transform>(true).ToDictionary(t => t.name, t => t);
        if (!bones.ContainsKey("mixamorig:Jaw") && mt.TryGetValue("mixamorig:Jaw", out var mj))
        {
            var j = new GameObject("mixamorig:Jaw").transform;
            j.SetParent(bones["mixamorig:Head"], false);
            j.localPosition = mj.localPosition; j.localRotation = mj.localRotation; j.localScale = Vector3.one;
            bones["mixamorig:Jaw"] = j; log.Add("jaw added");
        }
        // eye bones were moved onto the new globes in Blender (bind poses expect them there): copy their rest transforms
        foreach (var n in new[] { "mixamorig:LeftEye", "mixamorig:RightEye" })
            if (bones.TryGetValue(n, out var eb) && mt.TryGetValue(n, out var me2))
            { eb.localPosition = me2.localPosition; eb.localRotation = me2.localRotation; log.Add($"{n} rest -> {me2.localPosition}"); }
        var oldBody = go.transform.Find("SK_HERO_TANK_C_BODY").GetComponent<SkinnedMeshRenderer>();
        var bodyMats = oldBody.sharedMaterials;
        var headMat = AssetDatabase.LoadAssetAtPath<Material>(HeadMat);
        SkinnedMeshRenderer newBody = null;
        foreach (var s in tmp.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var g = new GameObject(s.name); g.transform.SetParent(go.transform, false);
            var r = g.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = s.sharedMesh;
            var missing = s.bones.Where(b => b && !bones.ContainsKey(b.name)).Select(b => b.name).ToList();
            r.bones = s.bones.Select(b => b && bones.TryGetValue(b.name, out var t) ? t : null).ToArray();
            r.rootBone = bones["mixamorig:Hips"];
            r.updateWhenOffscreen = false; r.localBounds = oldBody.localBounds;
            if (s.name.Contains("BODY")) { r.sharedMaterials = Enumerable.Range(0, s.sharedMesh.subMeshCount).Select(i => i < bodyMats.Length ? bodyMats[i] : bodyMats[0]).ToArray(); newBody = r; }
            else if (s.name.Contains("_EYE_")) r.sharedMaterials = new[] { eyeMat };
            else r.sharedMaterials = Enumerable.Range(0, s.sharedMesh.subMeshCount).Select(_ => headMat).ToArray();
            log.Add($"{s.name}: shapes {s.sharedMesh.blendShapeCount} verts {s.sharedMesh.vertexCount} submeshes {s.sharedMesh.subMeshCount} bones {s.bones.Length} missing [{string.Join(",", missing)}]");
        }
        Object.DestroyImmediate(tmp);
        foreach (var n in new[] { "SK_HERO_TANK_C_BODY", "SK_HERO_TANK_C_BEARD", "SK_HERO_TANK_C_HAIR" })
        { var t = go.transform.Find(n); if (t) Object.DestroyImmediate(t.gameObject); }
        var outfit = go.GetComponent<ModularOutfit>();
        if (outfit && newBody)
        {
            outfit.body = newBody;
            // the export reorders submeshes: covered submeshes are remapped by the FBX material name BODY__<piece id>
            var fbxBody = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.Contains("BODY"));
            var names = fbxBody.sharedMaterials.Select(m => m ? System.Text.RegularExpressions.Regex.Replace(m.name, @"\.\d+$", "") : "").ToList();
            foreach (var piece in outfit.pieces)
            {
                if (piece.coveredSubmeshes.Length == 0) continue;
                int i = names.IndexOf("BODY__" + piece.id);
                piece.coveredSubmeshes = i >= 0 ? new[] { i } : new int[0];
                log.Add($"  {piece.id} covers {(i >= 0 ? i.ToString() : "NONE")}");
            }
            piece_hides_fix(outfit, go, log);
            log.Add($"outfit body -> {newBody.name} ({newBody.sharedMesh.subMeshCount} submeshes) order [{string.Join(",", names)}]");
        }
        var an = go.GetComponent<Animator>(); an.avatar = avatar;
        var saved = PrefabUtility.SaveAsPrefabAsset(go, Out);
        Object.DestroyImmediate(go);
        return string.Join("\n", log) + "\nsaved " + Out + " guid " + AssetDatabase.AssetPathToGUID(Out);
    }
}
