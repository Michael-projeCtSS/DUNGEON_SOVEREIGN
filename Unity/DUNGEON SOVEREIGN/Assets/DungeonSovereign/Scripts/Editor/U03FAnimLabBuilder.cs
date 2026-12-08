using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Cameras;
using DungeonSovereign.Characters;
using DungeonSovereign.Lab;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U03F · animation method test (orc, 9 clips, finger bones) beside the U03 technical placeholder clips, and the
    /// modular appearance test (bull-folk tail with its own bones, troll mohawk + beard) attached to bases by bone.
    /// </summary>
    public static class U03FAnimLabBuilder
    {
        public const string AnimFbx = CharacterArtPostprocessor.U03FBodies + "OrcMaleAnim/SK_OrcMaleAnim.fbx";
        public const string OrcArt = CharacterArtPostprocessor.U03Bodies + "OrcMale/";
        public const string Prefabs = "Assets/DungeonSovereign/Prefabs/Characters/U03F/";
        public const string AnimRoot = "Assets/DungeonSovereign/Animation/U03F/";
        public const string Scene = "Assets/DungeonSovereign/Scenes/Lab/U03F_AnimLab.unity";
        public const string TailFbx = CharacterArtPostprocessor.Parts + "U03F/TailBullfolk/SK_TailBullfolk.fbx";
        public const string HairDir = CharacterArtPostprocessor.Parts + "U03F/TrollHair/";
        public static readonly string[] Clips = { "Idle", "Walk", "Run", "Attack1H", "Attack2H", "CastOffense", "CastHeal", "Hit", "Death" };
        static readonly string[] Fallback = { "Attack1H", "Attack", "Attack2H", "Attack", "CastOffense", "Cast", "CastHeal", "Cast" };

        [MenuItem("Dungeon Sovereign/U03F/Build Anim Lab")]
        public static void BuildMenu() => Debug.Log(Build());

        /// <summary>Humanoid finger mapping of the method-test avatar (empty = fingers not mapped).</summary>
        public static string FingerReport()
        {
            var avatar = AssetDatabase.LoadAllAssetsAtPath(AnimFbx).OfType<Avatar>().FirstOrDefault();
            if (avatar == null) return "no avatar";
            var hd = avatar.humanDescription;
            var fingers = hd.human.Where(h => h.humanName.Contains("Index") || h.humanName.Contains("Thumb") || h.humanName.Contains("Middle")
                                              || h.humanName.Contains("Ring") || h.humanName.Contains("Little")).Select(h => $"{h.humanName}={h.boneName}");
            return $"valid={avatar.isValid} human={avatar.isHuman} mapped={hd.human.Length} fingers=[{string.Join(", ", fingers)}]";
        }

        public static string Build()
        {
            foreach (var f in new[] { Prefabs.TrimEnd('/'), AnimRoot.TrimEnd('/'), "Assets/DungeonSovereign/Scenes/Lab" }) RaceStagingBuilder.EnsureFolder(f);
            AssetDatabase.Refresh();
            if (AssetImporter.GetAtPath(AnimFbx) is ModelImporter mi && mi.animationType != ModelImporterAnimationType.Human)
                AssetDatabase.ImportAsset(AnimFbx, ImportAssetOptions.ForceUpdate);
            var body = AssetDatabase.LoadAssetAtPath<Material>(OrcArt + "M_OrcMale.mat");
            var steel = RaceStagingBuilder.StageMaterial("M_U03F_WeaponSteel", new Color(0.62f, 0.63f, 0.66f), 0.7f);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(AnimFbx);
            var clips = AssetDatabase.LoadAllAssetsAtPath(AnimFbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
            var ac = Controller(AnimRoot + "AC_U03F_OrcMaleAnim.controller", clips);
            var root = new GameObject("PF_U03F_OrcMaleAnim");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            var animator = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = ac; animator.applyRootMotion = false;
            foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
                r.sharedMaterial = r.name.Contains("Sword") || r.name.Contains("Axe") ? steel : body;
            U03RaceLabBuilder.ZeroBlendShapes(inst);
            U03RaceLabBuilder.FitSkinnedBounds(inst);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "PF_U03F_OrcMaleAnim.prefab");
            Object.DestroyImmediate(root);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Stage();
            var before = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(U03RaceLabBuilder.PrefabRoot + "PF_U03_OrcMale.prefab"));
            before.transform.position = new Vector3(1.6f, 0, 0);
            var after = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            after.transform.position = new Vector3(-1.6f, 0, 0);
            Label(before.transform, "PRZED · U03 (TECHNICAL PLACEHOLDER)");
            Label(after.transform, "PO · test metody U03F (palce, IK, 9 klipów)");
            var cam = RaceStagingBuilder.MakeCamera("CAM_AnimLab", new Vector3(0, 2, 9), new Vector3(0, 1, 0), 34f, true);
            var ctrl = cam.gameObject.AddComponent<StrategyCameraController>();
            ctrl.pivot = Vector3.zero; ctrl.pivotHeight = 1.1f; ctrl.yaw = 180f; ctrl.pitch = 10f; ctrl.distance = 7.5f; ctrl.minDistance = 0.5f;
            var lab = new GameObject("AnimCompareLab").AddComponent<AnimCompareLab>();
            lab.cameraController = ctrl;
            var weapons = after.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name.Contains("Sword") || r.name.Contains("Axe")).ToArray();
            lab.entries = new[]
            {
                new AnimCompareEntry { label = "PRZED", animator = before.GetComponentInChildren<Animator>(),
                    states = new[] { "Idle", "Walk", "Run", "Attack", "Cast", "Hit", "Death" }, fallback = Fallback },
                new AnimCompareEntry { label = "PO", animator = after.GetComponentInChildren<Animator>(), states = Clips,
                    weapons = weapons, weaponStates = weapons.Select(w => w.name.Contains("Sword") ? "Attack1H" : "Attack2H").ToArray() },
            };
            EditorSceneManager.SaveScene(scene, Scene);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == Scene)) { list.Add(new EditorBuildSettingsScene(Scene, true)); EditorBuildSettings.scenes = list.ToArray(); }
            return $"anim lab: {Scene} clips=[{string.Join(", ", clips.Keys)}] weapons={weapons.Length} {FingerReport()}";
        }

        static AnimatorController Controller(string path, Dictionary<string, AnimationClip> clips)
        {
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            foreach (var (n, t) in new[] { ("Idle", 0f), ("Walk", 1.5f), ("Run", 4.5f) })
                if (clips.TryGetValue(n, out var c)) tree.AddChild(c, t);
            sm.defaultState = loco;
            foreach (var name in Clips.Skip(3))
            {
                if (!clips.TryGetValue(name, out var c)) continue;
                var st = sm.AddState(name); st.motion = c;
                if (name == "Death") continue;
                var back = st.AddTransition(loco); back.hasExitTime = true; back.exitTime = 0.95f; back.duration = 0.12f;
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }

        static void Stage()
        {
            RenderSettings.skybox = null;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground"; ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<Renderer>().sharedMaterial = RaceStagingBuilder.StageMaterial("M_Lab_Ground", new Color(0.36f, 0.35f, 0.34f), 0.15f);
            var key = new GameObject("Light_Key").AddComponent<Light>();
            key.type = LightType.Directional; key.shadows = LightShadows.Soft; key.intensity = 2f; key.color = new Color(1f, 0.97f, 0.92f);
            key.transform.rotation = Quaternion.Euler(38f, 148f, 0f);
            var rim = new GameObject("Light_Rim").AddComponent<Light>();
            rim.type = LightType.Directional; rim.intensity = 0.45f; rim.color = new Color(0.85f, 0.9f, 1f);
            rim.transform.rotation = Quaternion.Euler(25f, -30f, 0f);
            var volume = new GameObject("Volume_Global").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RaceStagingBuilder.StageRoot + "VP_U01_Staging.asset");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.56f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.44f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.20f);
        }

        static void Label(Transform parent, string text)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.position = parent.position + new Vector3(0, 0.02f, 0.9f);
            go.transform.rotation = Quaternion.Euler(90, 180, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.characterSize = 0.022f; tm.fontSize = 64;
            tm.anchor = TextAnchor.UpperCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(0.95f, 0.92f, 0.85f);
        }

        /// <summary>Modules exported in the body's bind space: placed under the body root, then re-parented to their bone
        /// keeping the world placement (the prefab shows the bind pose). Called from the U03F Race Lab prefab step.</summary>
        public static void AttachModules(string key, GameObject bodyInstance)
        {
            var animator = bodyInstance.GetComponentInChildren<Animator>();
            if (animator == null) return;
            if (key == "MinotaurMale" && AssetDatabase.LoadAssetAtPath<GameObject>(TailFbx) is GameObject tail)
            {
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                var t = (GameObject)PrefabUtility.InstantiatePrefab(tail, animator.transform.parent);   // same space as the body model root
                t.name = "MOD_TailBullfolk";
                t.transform.SetParent(hips, true);
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                    r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(CharacterArtPostprocessor.U03FBodies + "MinotaurFemale/M_MinotaurFemale.mat");
                var sway = t.AddComponent<TailSway>();
                sway.bones = t.GetComponentsInChildren<Transform>().Where(b => b.name.StartsWith("Tail") && b.name.Length <= 6).OrderBy(b => b.name).ToArray();
            }
            if (key == "TrollMale")
            {
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                var hair = RaceStagingBuilder.StageMaterial("M_U03F_TrollHair", Color.white, 0.2f);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(HairDir + "T_TrollHair_BaseColor.png");
                if (tex != null) { hair.SetTexture("_BaseMap", tex); EditorUtility.SetDirty(hair); }
                foreach (var n in new[] { "SK_TrollMohawk", "SK_TrollBeard" })
                {
                    if (!(AssetDatabase.LoadAssetAtPath<GameObject>(HairDir + n + ".fbx") is GameObject m)) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(m, animator.transform.parent);
                    go.name = "MOD_" + n.Substring(3);
                    go.transform.SetParent(head, true);
                    foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = hair;
                }
            }
        }
    }
}
