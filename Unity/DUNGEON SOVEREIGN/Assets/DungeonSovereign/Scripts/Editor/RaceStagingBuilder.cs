using System;
using System.Collections.Generic;
using System.IO;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U01 builder: URP materials, race base prefabs, race definitions, a staging scene and native captures.
    /// CLI: unity command script eval "return DungeonSovereign.EditorTools.RaceStagingBuilder.BuildAll();"
    /// </summary>
    public static class RaceStagingBuilder
    {
        public const string ArtRoot = "Assets/DungeonSovereign/Art/Characters/Races/";
        public const string PrefabRoot = "Assets/DungeonSovereign/Prefabs/Characters/Races/";
        public const string DataRoot = "Assets/DungeonSovereign/Data/Races/";
        public const string StageRoot = "Assets/DungeonSovereign/Art/Staging/";
        public const string ScenePath = "Assets/DungeonSovereign/Scenes/Staging/U01_RaceLineup.unity";
        public const int TriangleBudget = 40000;

        public sealed class RaceSpec
        {
            public string Key, Id, NamePl;
            public float Height;
            public AnatomyFamily Family;
            public RestPose Pose;
            public string Notes;
            public string Folder => ArtRoot + Key + "/";
            public string Model => Folder + "SM_Race_" + Key + "_Base.fbx";
            public string Texture(string channel) => Folder + "T_Race_" + Key + "_" + channel + ".png";
            public string Material => Folder + "M_Race_" + Key + "_Base.mat";
            public string Prefab => PrefabRoot + "PF_Race_" + Key + "_Base.prefab";
            public string Definition => DataRoot + "Race_" + Key + ".asset";
            public override string ToString() => Key;
        }

        public static readonly RaceSpec[] Races =
        {
            new RaceSpec { Key = "Human", Id = "race.human", NamePl = "Człowiek", Height = 1.85f, Family = AnatomyFamily.Humanoid, Pose = RestPose.TPose,
                Notes = "U01 Pixal3D base from DS_RACE_REFERENCE_PACK/human.png. Hair, beard and loincloth fused to body mesh. Needs retopology, split hair/underlayer, skeleton and weights." },
            new RaceSpec { Key = "Orc", Id = "race.orc", NamePl = "Ork", Height = 2.20f, Family = AnatomyFamily.Massive, Pose = RestPose.TPose,
                Notes = "U01 Pixal3D base from orc.png. Massive family. Hair, tusks and loincloth fused. Hands/wrists angles differ (see ART-005 pilot)." },
            new RaceSpec { Key = "Undead", Id = "race.undead", NamePl = "Nieumarły", Height = 1.80f, Family = AnatomyFamily.Gaunt, Pose = RestPose.TPose,
                Notes = "U01 Pixal3D base from undead_dark.png. Gaunt family; ribcage and wounds are surface/texture detail; thin limbs need topology review." },
            new RaceSpec { Key = "Werewolf", Id = "race.werewolf", NamePl = "Wilkołak", Height = 2.35f, Family = AnatomyFamily.Digitigrade, Pose = RestPose.APose,
                Notes = "U01 Pixal3D base from werewolf.png. Arms lowered (A-pose like). Digitigrade legs, muzzle, mane and claws must survive retopology." },
        };

        [Serializable] public class RaceReport
        {
            public string race, assetId, model, prefab, material, shader;
            public int triangles, vertices, submeshes;
            public float heightTarget, heightMeasured, minY, centerX, centerZ, width, depth;
            public List<string> textures = new List<string>();
            public bool rigReady, ownerApproved;
        }

        [Serializable] public class BuildReport
        {
            public string unityVersion, renderPipeline, scene, utc;
            public List<RaceReport> races = new List<RaceReport>();
            public List<string> missing = new List<string>();
            public List<string> captures = new List<string>();
        }

        [MenuItem("Dungeon Sovereign/U01/Build race staging")]
        public static void BuildAllMenu() => Debug.Log(BuildAll());

        public static string BuildAll()
        {
            var report = new BuildReport
            {
                unityVersion = Application.unityVersion,
                renderPipeline = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "none",
                scene = ScenePath,
                utc = DateTime.UtcNow.ToString("o"),
            };
            EnsureFolder(PrefabRoot); EnsureFolder(DataRoot); EnsureFolder(StageRoot); EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            var prefabs = new List<(RaceSpec, GameObject)>();
            foreach (var spec in Races)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(spec.Model);
                if (model == null) { report.missing.Add(spec.Model); continue; }
                var material = BuildMaterial(spec);
                var definition = LoadOrCreate<RaceBaseDefinition>(spec.Definition);
                var prefab = BuildPrefab(spec, model, material, definition);
                definition.raceId = spec.Id;
                definition.displayNamePl = spec.NamePl;
                definition.assetId = "U01-RACE-" + spec.Key.ToUpperInvariant();
                definition.assetVersion = 1;
                definition.heightMeters = RaceHeightSync.For(spec.Key, false, spec.Height);   // race_heights.json (CP023)
                definition.anatomyFamily = spec.Family;
                definition.restPose = spec.Pose;
                definition.basePrefab = prefab;
                definition.rigReady = false;
                definition.ownerApproved = false;
                definition.productionNotes = spec.Notes;
                EditorUtility.SetDirty(definition);
                prefabs.Add((spec, prefab));
                report.races.Add(Measure(spec, prefab, material, definition));
            }
            AssetDatabase.SaveAssets();
            if (prefabs.Count > 0) BuildScene(prefabs);
            return JsonUtility.ToJson(report, true);
        }

        static Material BuildMaterial(RaceSpec spec)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(spec.Material);
            if (material == null)
            {
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(spec.Material) };
                AssetDatabase.CreateAsset(material, spec.Material);
            }
            material.shader = shader;
            var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.Texture("BaseColor"));
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.Texture("Normal"));
            var metallic = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.Texture("MetallicSmoothness"));
            material.SetTexture("_BaseMap", baseColor);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            if (normal != null) { material.SetTexture("_BumpMap", normal); material.SetFloat("_BumpScale", 1f); material.EnableKeyword("_NORMALMAP"); }
            else material.DisableKeyword("_NORMALMAP");
            if (metallic != null)
            {
                // R metallic (0 for organic bases), G baked occlusion, A smoothness — written by tools/blender/u01_race_bases.py.
                material.SetTexture("_MetallicGlossMap", metallic); material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetTexture("_OcclusionMap", metallic); material.SetFloat("_OcclusionStrength", 1f); material.EnableKeyword("_OCCLUSIONMAP");
            }
            else { material.DisableKeyword("_METALLICSPECGLOSSMAP"); material.DisableKeyword("_OCCLUSIONMAP"); }
            // Hand-painted read: keep the specular response soft; map alpha carries the generator's roughness.
            material.SetFloat("_Smoothness", 0.45f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject BuildPrefab(RaceSpec spec, GameObject model, Material material, RaceBaseDefinition definition)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(spec.Prefab));
            try
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(model);
                body.name = "Body";
                body.transform.SetParent(root.transform, false);
                foreach (var r in body.GetComponentsInChildren<Renderer>())
                {
                    var mats = new Material[r.sharedMaterials.Length == 0 ? 1 : r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = material;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.On;
                }
                root.AddComponent<RaceBaseInstance>().definition = definition;
                return PrefabUtility.SaveAsPrefabAsset(root, spec.Prefab);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static RaceReport Measure(RaceSpec spec, GameObject prefab, Material material, RaceBaseDefinition def)
        {
            var r = new RaceReport { race = spec.Id, assetId = def.assetId, model = spec.Model, prefab = spec.Prefab, material = spec.Material,
                shader = material.shader.name, heightTarget = spec.Height, rigReady = def.rigReady, ownerApproved = def.ownerApproved };
            var bounds = new Bounds(); bool first = true;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh; if (mesh == null) continue;
                r.vertices += mesh.vertexCount; r.submeshes += mesh.subMeshCount;
                for (int s = 0; s < mesh.subMeshCount; s++) r.triangles += (int)(mesh.GetIndexCount(s) / 3);
                var corners = WorldCorners(mesh.bounds, mf.transform.localToWorldMatrix);
                foreach (var c in corners) { if (first) { bounds = new Bounds(c, Vector3.zero); first = false; } else bounds.Encapsulate(c); }
            }
            r.heightMeasured = bounds.size.y; r.minY = bounds.min.y; r.centerX = bounds.center.x; r.centerZ = bounds.center.z;
            r.width = bounds.size.x; r.depth = bounds.size.z;
            foreach (var name in material.GetTexturePropertyNames())
            {
                var t = material.GetTexture(name) as Texture2D;
                if (t != null) r.textures.Add(name + ":" + t.name + ":" + t.width + "x" + t.height);
            }
            return r;
        }

        static IEnumerable<Vector3> WorldCorners(Bounds b, Matrix4x4 m)
        {
            for (int i = 0; i < 8; i++)
                yield return m.MultiplyPoint3x4(new Vector3(i % 2 == 0 ? b.min.x : b.max.x, (i / 2) % 2 == 0 ? b.min.y : b.max.y, i / 4 == 0 ? b.min.z : b.max.z));
        }

        static void BuildScene(List<(RaceSpec spec, GameObject prefab)> prefabs)
        {
            var active = SceneManager.GetActiveScene();
            if (active.isDirty && active.path != ScenePath)
                throw new InvalidOperationException("Active scene has unsaved changes: " + active.path + ". Save or discard it first.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Neutral evaluation light: albedo comparison with the 2D references must not be tinted by the stage.
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.56f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.44f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.20f);
            RenderSettings.skybox = null;

            var key = new GameObject("Light_Key_Warm").AddComponent<Light>();
            key.type = LightType.Directional; key.color = new Color(1f, 0.96f, 0.9f); key.intensity = 2.0f; key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            var rim = new GameObject("Light_Rim_Cool").AddComponent<Light>();
            rim.type = LightType.Directional; rim.color = new Color(0.8f, 0.86f, 1f); rim.intensity = 0.35f; rim.shadows = LightShadows.None;
            rim.transform.rotation = Quaternion.Euler(25f, 160f, 0f);

            var groundMat = StageMaterial("M_Stage_Ground", new Color(0.29f, 0.30f, 0.33f), 0.15f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "Stage_Ground"; ground.transform.localScale = new Vector3(16f, 0.05f, 9f);
            ground.transform.position = new Vector3(0f, -0.05f, 0f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;
            UnityEngine.Object.DestroyImmediate(ground.GetComponent<Collider>());

            // 2 m scale post with 0.5 m bands, left of the lineup.
            var dark = StageMaterial("M_Stage_RulerDark", new Color(0.12f, 0.12f, 0.13f), 0.2f);
            var light = StageMaterial("M_Stage_RulerLight", new Color(0.85f, 0.74f, 0.48f), 0.2f);
            var ruler = new GameObject("Stage_ScalePost_2m");
            for (int i = 0; i < 4; i++)
            {
                var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
                band.name = "Band_" + i; band.transform.SetParent(ruler.transform, false);
                band.transform.localScale = new Vector3(0.08f, 0.5f, 0.08f);
                band.transform.localPosition = new Vector3(0f, 0.25f + 0.5f * i, 0f);
                band.GetComponent<Renderer>().sharedMaterial = i % 2 == 0 ? dark : light;
                UnityEngine.Object.DestroyImmediate(band.GetComponent<Collider>());
            }
            ruler.transform.position = new Vector3(4.9f, 0f, 0f); // camera looks along -Z, so +X is screen-left

            var lineup = new GameObject("Lineup");
            float spacing = 2.4f, start = spacing * (prefabs.Count - 1) / 2f; // Human first from screen-left
            for (int i = 0; i < prefabs.Count; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i].prefab, scene);
                go.transform.SetParent(lineup.transform, false);
                go.transform.localPosition = new Vector3(start - spacing * i, 0f, 0f);
            }

            var volumeGo = new GameObject("Volume_Global");
            var volume = volumeGo.AddComponent<Volume>(); volume.isGlobal = true;
            var profilePath = StageRoot + "VP_U01_Staging.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
                var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.Neutral);
                var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.25f); bloom.threshold.Override(1.1f);
                var color = profile.Add<ColorAdjustments>(true); color.saturation.Override(8f); color.contrast.Override(6f);
                foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }
            volume.sharedProfile = profile;

            MakeCamera("CAM_Lineup_Front", new Vector3(0f, 1.3f, 13.5f), new Vector3(0f, 1.05f, 0f), 26f, true);
            var strategic = Quaternion.Euler(50f, 215f, 0f);
            MakeCamera("CAM_Strategic", strategic * new Vector3(0f, 0f, -14f) + new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, 0f), 38f, false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }

        public static Material StageMaterial(string name, Color color, float smoothness)
        {
            var path = StageRoot + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smoothness); m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Camera MakeCamera(string name, Vector3 position, Vector3 target, float fov, bool main)
        {
            var go = new GameObject(name);
            var cam = go.AddComponent<Camera>();
            go.transform.position = position; go.transform.LookAt(target);
            cam.fieldOfView = fov; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.13f, 0.15f, 0.19f);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (main) go.tag = "MainCamera"; else cam.enabled = false;
            return cam;
        }

        // ---------------------------------------------------------------- captures

        /// <summary>Renders native URP frames of the staging scene: lineup, strategic view and per-race front/side/back.</summary>
        public static string CaptureAll(string outputDir)
        {
            Directory.CreateDirectory(outputDir);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var report = new BuildReport { unityVersion = Application.unityVersion, scene = ScenePath, utc = DateTime.UtcNow.ToString("o"),
                renderPipeline = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "none" };
            var front = GameObject.Find("CAM_Lineup_Front").GetComponent<Camera>();
            var strategic = GameObject.Find("CAM_Strategic").GetComponent<Camera>();
            report.captures.Add(Render(front, Path.Combine(outputDir, "lineup_front.png"), 1920, 1080));
            report.captures.Add(Render(strategic, Path.Combine(outputDir, "lineup_strategic.png"), 1920, 1080));

            var bodies = UnityEngine.Object.FindObjectsByType<RaceBaseInstance>();
            var saved = new Dictionary<RaceBaseInstance, (Vector3, Quaternion)>();
            foreach (var b in bodies) saved[b] = (b.transform.position, b.transform.rotation);
            var lineupBack = Quaternion.Euler(0f, 180f, 0f);
            foreach (var b in bodies) b.transform.rotation = lineupBack;
            report.captures.Add(Render(front, Path.Combine(outputDir, "lineup_back.png"), 1920, 1080));

            var cameraPose = (front.transform.position, front.transform.rotation, front.fieldOfView);
            foreach (var body in bodies)
            {
                foreach (var other in bodies) other.gameObject.SetActive(other == body);
                var key = body.definition != null ? body.definition.raceId.Replace("race.", "") : body.name;
                body.transform.position = Vector3.zero;
                var h = Mathf.Max(1.2f, body.CalculateBounds().size.y);
                front.fieldOfView = 28f;
                var distance = h * 1.25f / Mathf.Tan(front.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.5f + 1.2f;
                front.transform.position = new Vector3(0f, h * 0.55f, distance);
                front.transform.LookAt(new Vector3(0f, h * 0.5f, 0f));
                foreach (var (label, yaw) in new[] { ("front", 0f), ("side", -90f), ("back", 180f) })
                {
                    body.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    report.captures.Add(Render(front, Path.Combine(outputDir, key + "_" + label + ".png"), 1024, 1280));
                }
            }
            foreach (var kv in saved) { kv.Key.gameObject.SetActive(true); kv.Key.transform.SetPositionAndRotation(kv.Value.Item1, kv.Value.Item2); }
            front.transform.SetPositionAndRotation(cameraPose.position, cameraPose.rotation); front.fieldOfView = cameraPose.fieldOfView;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // discard capture-time transforms
            return JsonUtility.ToJson(report, true);
        }

        public static string Render(Camera cam, string path, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var previous = RenderTexture.active; var wasEnabled = cam.enabled;
            try
            {
                cam.enabled = true; cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                return path.Replace('\\', '/');
            }
            finally
            {
                cam.targetTexture = null; cam.enabled = wasEnabled; RenderTexture.active = previous;
                rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static void EnsureFolder(string path)
        {
            path = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
