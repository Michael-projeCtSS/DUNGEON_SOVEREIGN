using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Cameras;
using DungeonSovereign.Lab;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U03 · Race Lab from the bases actually produced: every folder Art/Characters/U03/&lt;Key&gt;/ with SK_&lt;Key&gt;.fbx
    /// and u03_base.json (written by the Blender keep stage). Materials keep the generator maps (metallic 0); palette
    /// tones are URP Lit detail-albedo multipliers limited by the skin mask. No base is marked owner approved.
    /// </summary>
    public static class U03RaceLabBuilder
    {
        public const string Art = CharacterArtPostprocessor.U03Bodies;
        public const string PrefabRoot = "Assets/DungeonSovereign/Prefabs/Characters/U03/";
        public const string AnimRoot = "Assets/DungeonSovereign/Animation/U03/";
        public const string LabScene = "Assets/DungeonSovereign/Scenes/Lab/U03_RaceLab.unity";

        /// <summary>One generation of bases: art folder, prefab/controller prefix, lab scene, optional older generation
        /// whose prefab of the same key is placed beside the new one (old vs new in the same light and camera).</summary>
        public sealed class Generation
        {
            public string tag, art, prefabRoot, animRoot, scene, compareTag, comparePrefabRoot;
        }

        public static readonly Generation U03 = new Generation { tag = "U03", art = Art, prefabRoot = PrefabRoot, animRoot = AnimRoot, scene = LabScene };
        public static readonly Generation U03F = new Generation
        {
            tag = "U03F", art = CharacterArtPostprocessor.U03FBodies, prefabRoot = "Assets/DungeonSovereign/Prefabs/Characters/U03F/",
            animRoot = "Assets/DungeonSovereign/Animation/U03F/", scene = "Assets/DungeonSovereign/Scenes/Lab/U03F_RaceLab.unity",
            compareTag = "U03", comparePrefabRoot = PrefabRoot,
        };
        static readonly string[] OneShots = { "Attack", "Cast", "Hit", "Death" };

        [Serializable]
        public sealed class BaseInfo
        {
            public string key, displayPl, race, sex, status;
            public float height = 2f;
            public string[] toneNames = new string[0];
        }

        public static List<(string folder, BaseInfo info)> Discover() => Discover(U03);

        public static List<(string folder, BaseInfo info)> Discover(Generation g)
        {
            var list = new List<(string, BaseInfo)>();
            if (!AssetDatabase.IsValidFolder(g.art.TrimEnd('/'))) return list;
            foreach (var dir in AssetDatabase.GetSubFolders(g.art.TrimEnd('/')))
            {
                var json = Path.Combine(dir, "u03_base.json");
                if (!File.Exists(json)) continue;
                var info = JsonUtility.FromJson<BaseInfo>(File.ReadAllText(json));
                if (info == null || !File.Exists(Path.Combine(dir, $"SK_{info.key}.fbx"))) continue;
                list.Add((dir.Replace('\\', '/') + "/", info));
            }
            return list.OrderBy(x => x.Item2.key).ToList();
        }

        [MenuItem("Dungeon Sovereign/U03/Build Race Lab")]
        public static void BuildMenu() => Debug.Log(Build());

        [MenuItem("Dungeon Sovereign/U03/Build Race Lab U03 FINAL")]
        public static void BuildFinalMenu() => Debug.Log(Build(U03F));

        public static string Build() => Build(U03);

        public static string BuildFinal() => Build(U03F);

        public static string Build(Generation g)
        {
            foreach (var f in new[] { g.prefabRoot.TrimEnd('/'), g.animRoot.TrimEnd('/'), "Assets/DungeonSovereign/Scenes/Lab" }) RaceStagingBuilder.EnsureFolder(f);
            AssetDatabase.Refresh();                       // pick up bases re-exported by the Blender keep stage
            var bases = Discover(g);
            var built = new List<(BaseInfo info, GameObject prefab, Material[] tones)>();
            foreach (var (folder, info) in bases)
            {
                var tex = (Func<string, Texture2D>)(n => AssetDatabase.LoadAssetAtPath<Texture2D>(folder + $"T_{info.key}_{n}.png"));
                var tones = new List<Material> { U02CharacterBuilder.Lit(folder + $"M_{info.key}.mat", tex("BaseColor"), tex("Normal"), tex("MetallicSmoothness")) };
                var mask = tex("SkinMask");
                for (int i = 0; mask != null && tex($"Tone{i}") != null; i++)
                {
                    var m = U02CharacterBuilder.Lit(folder + $"M_{info.key}_Tone{i}.mat", tex("BaseColor"), tex("Normal"), tex("MetallicSmoothness"));
                    m.SetTexture("_DetailMask", mask);
                    m.SetTexture("_DetailAlbedoMap", tex($"Tone{i}"));
                    m.SetFloat("_DetailAlbedoMapScale", 1f);
                    m.EnableKeyword("_DETAIL_MULX2");
                    EditorUtility.SetDirty(m);
                    tones.Add(m);
                }
                var fbx = folder + $"SK_{info.key}.fbx";
                if (AssetImporter.GetAtPath(fbx) is ModelImporter mi && mi.animationType != ModelImporterAnimationType.Human)
                    AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);   // imported before the U03 rule existed
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                built.Add((info, Prefab(g, info, model, tones[0], Controller(g, folder, info)), tones.ToArray()));
            }
            AssetDatabase.SaveAssets();
            return Scene(g, built);
        }

        /// <summary>Each base plays the clips authored on its own rig (rest poses differ between races).</summary>
        static RuntimeAnimatorController Controller(Generation g, string folder, BaseInfo info)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(folder + $"SK_{info.key}.fbx").OfType<AnimationClip>()
                                     .Where(c => !c.name.StartsWith("__preview")).ToDictionary(c => c.name);
            var path = g.animRoot + $"AC_{g.tag}_{info.key}.controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            foreach (var (n, t) in new[] { ("Idle", 0f), ("Walk", 1.5f), ("Run", 4.5f) })
                if (clips.TryGetValue(n, out var c)) tree.AddChild(c, t);
            sm.defaultState = loco;
            foreach (var name in OneShots)
            {
                if (!clips.TryGetValue(name, out var c)) continue;
                var st = sm.AddState(name); st.motion = c;
                if (name == "Death") continue;
                var back = st.AddTransition(loco); back.hasExitTime = true; back.exitTime = 0.88f; back.duration = 0.15f;
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }

        static GameObject Prefab(Generation g, BaseInfo info, GameObject model, Material material, RuntimeAnimatorController controller)
        {
            var root = new GameObject($"PF_{g.tag}_{info.key}");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>()) r.sharedMaterial = material;
            ZeroBlendShapes(inst);                                            // FBX imports Face_* at 100: Standard face = all 0
            FitSkinnedBounds(inst);                                           // imported bounds miss the T-pose hands
            if (g.tag == "U03F") U03FAnimLabBuilder.AttachModules(info.key, inst);   // U03F-TAIL / hair modules by bone
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, g.prefabRoot + $"PF_{g.tag}_{info.key}.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static string Scene(Generation g, List<(BaseInfo info, GameObject prefab, Material[] tones)> built)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(8f, 1f, 3f);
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

            if (g.compareTag != null)
            {
                var paired = new List<(BaseInfo info, GameObject prefab, Material[] tones)>();
                foreach (var b in built)
                {
                    var old = AssetDatabase.LoadAssetAtPath<GameObject>(g.comparePrefabRoot + $"PF_{g.compareTag}_{b.info.key}.prefab");
                    if (old != null)
                    {
                        var smr = old.GetComponentInChildren<SkinnedMeshRenderer>();
                        var oi = new BaseInfo { key = b.info.key + "_" + g.compareTag, displayPl = b.info.displayPl + $" · {g.compareTag} (stary, porównanie)",
                                                race = b.info.race, sex = b.info.sex, status = "odrzucony przez właściciela", height = b.info.height };
                        paired.Add((oi, old, smr != null ? new[] { smr.sharedMaterial } : new Material[0]));
                    }
                    paired.Add(b);
                }
                built = paired;
            }
            var entries = new List<RaceLabEntry>();
            float x = 0f;
            var widths = built.Select(b => Mathf.Max(1.6f, b.info.height * 1.1f)).ToList();
            float total = widths.Sum();
            x = -total / 2f;
            for (int i = 0; i < built.Count; i++)
            {
                var (info, prefab, tones) = built[i];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = new Vector3(x + widths[i] / 2f, 0f, 0f);
                go.transform.rotation = Quaternion.identity;          // model front +Z, camera on +Z
                x += widths[i];
                Label(go.transform, $"{info.displayPl}\n{info.status}", new Vector3(0, 0.02f, 0.9f));
                entries.Add(new RaceLabEntry
                {
                    key = info.key, displayPl = info.displayPl, status = info.status, instance = go, height = info.height,
                    animator = go.GetComponentInChildren<Animator>(), body = go.GetComponentInChildren<SkinnedMeshRenderer>(),
                    tones = tones, toneNames = new[] { "Generator" }.Concat(info.toneNames).Take(tones.Length).ToArray(),
                });
            }
            var cam = RaceStagingBuilder.MakeCamera("CAM_RaceLab", new Vector3(0, 3, 12), new Vector3(0, 1, 0), 34f, true);
            cam.farClipPlane = 400f;
            var ctrl = cam.gameObject.AddComponent<StrategyCameraController>();
            ctrl.pivot = Vector3.zero; ctrl.yaw = 180f; ctrl.pitch = 16f; ctrl.distance = Mathf.Max(8f, total * 0.8f);
            ctrl.minDistance = 0.8f;
            var lab = new GameObject("RaceLab").AddComponent<RaceLab>();
            lab.entries = entries.ToArray(); lab.cameraController = ctrl;
            EditorSceneManager.SaveScene(scene, g.scene);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == g.scene)) { scenes.Add(new EditorBuildSettingsScene(g.scene, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
            return $"race lab: {g.scene} bases={entries.Count} [{string.Join(", ", entries.Select(e => e.key))}]";
        }

        /// <summary>The Blender FBX export makes Unity import every shape key with a default weight of 100, which showed
        /// all five face variants at once (the "box mouth" seen since U03). The neutral Standard face has all weights 0.</summary>
        public static void ZeroBlendShapes(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                for (int i = 0; r.sharedMesh != null && i < r.sharedMesh.blendShapeCount; i++) r.SetBlendShapeWeight(i, 0f);
        }

        /// <summary>The imported SkinnedMeshRenderer bounds were narrower than the bind pose (arms out), so close cameras culled
        /// the whole body when only a hand was in view, and in game a character could vanish at the screen edge. Bounds are refit
        /// from the baked bind-pose mesh in root-bone space, with a margin for animation reach.</summary>
        public static void FitSkinnedBounds(GameObject go, float margin = 0.25f)
        {
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.sharedMesh == null) continue;
                var root = r.rootBone != null ? r.rootBone : r.transform;
                var baked = new Mesh();
                r.BakeMesh(baked, true);
                var b = new Bounds(root.InverseTransformPoint(r.transform.TransformPoint(baked.vertices[0])), Vector3.zero);
                foreach (var v in baked.vertices) b.Encapsulate(root.InverseTransformPoint(r.transform.TransformPoint(v)));
                UnityEngine.Object.DestroyImmediate(baked);
                b.Expand(b.size.magnitude * margin);
                r.localBounds = b;
            }
        }

        static void Label(Transform parent, string text, Vector3 localPos)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.position = parent.position + localPos;
            go.transform.rotation = Quaternion.Euler(90, 180, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.characterSize = 0.022f; tm.fontSize = 64;
            tm.anchor = TextAnchor.UpperCenter; tm.alignment = TextAlignment.Center; tm.color = new Color(0.95f, 0.92f, 0.85f);
        }
    }
}
