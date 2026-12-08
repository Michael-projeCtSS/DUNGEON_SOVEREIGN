using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Architect;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Cameras;
using DungeonSovereign.Dungeon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DungeonSovereign.EditorTools
{
    /// <summary>U05: prefab registry for the runtime view and the Dungeon Architect scene (preparation + expedition).</summary>
    public static class U05ArchitectScene
    {
        public const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U05_DungeonArchitect.unity";
        public const string RegistryPath = "Assets/DungeonSovereign/Data/Architect/ArchitectPrefabs.asset";
        const string PrefabRoot = "Assets/DungeonSovereign/Prefabs/";

        public static string BuildRegistry()
        {
            var cat = U05ArchitectContent.Load();
            var keys = new SortedSet<string>();
            foreach (var id in U04CryptBuilder.KitIds()) keys.Add(ArchitectPrefabs.Kit + id);
            foreach (var u in cat.units) if (!string.IsNullOrEmpty(u.prefabPath)) keys.Add(u.prefabPath);
            foreach (var b in cat.bosses) if (!string.IsNullOrEmpty(b.prefabPath)) keys.Add(b.prefabPath);
            foreach (var p in cat.placeables) if (!string.IsNullOrEmpty(p.prefabPath)) keys.Add(p.prefabPath);
            foreach (var h in PartyRunner.DefaultHeroes) keys.Add(h);
            foreach (var v in U05VfxBuilder.Ids) keys.Add(ArchitectPrefabs.Vfx + v);
            var reg = AssetDatabase.LoadAssetAtPath<ArchitectPrefabs>(RegistryPath);
            if (reg == null) { reg = ScriptableObject.CreateInstance<ArchitectPrefabs>(); AssetDatabase.CreateAsset(reg, RegistryPath); }
            reg.entries.Clear();
            var missing = new List<string>();
            foreach (var k in keys)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + k + ".prefab");
                if (go == null) { missing.Add(k); continue; }
                reg.entries.Add(new ArchitectPrefabs.Entry { key = k, prefab = go });
            }
            EditorUtility.SetDirty(reg); AssetDatabase.SaveAssets();
            return $"registry: {reg.entries.Count} prefabs, missing: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}";
        }

        public static string BuildScene()
        {
            BuildRegistry();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            U04CryptBuilder.Lighting();
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.012f, 0.016f, 0.022f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f; cam.fieldOfView = 38f; cam.allowHDR = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var ctrl = camGo.AddComponent<StrategyCameraController>();
            ctrl.pivot = new Vector3(2, 0, 20); ctrl.yaw = 205f; ctrl.pitch = 55f; ctrl.distance = 48f;
            ctrl.minDistance = 0.8f; ctrl.maxDistance = 120f; ctrl.minPitch = 8f; ctrl.groundClearance = 0.3f;
            ctrl.groundMask = 1 << U04CryptBuilder.FloorLayer;
            ctrl.panBounds = new Bounds(new Vector3(0, 0, 20), new Vector3(120, 0, 120));
            ctrl.views = new[]
            {
                new CameraView { name = "Strategiczny", distance = 48f, pitch = 62f, fieldOfView = 38f },
                new CameraView { name = "Taktyczny", distance = 18f, pitch = 48f, fieldOfView = 38f },
                new CameraView { name = "Bliski", distance = 5f, pitch = 18f, fieldOfView = 36f },
            };
            camGo.AddComponent<WallCutaway>();

            var root = new GameObject("DungeonArchitect");
            var view = root.AddComponent<ArchitectView>();
            view.catalog = U05ArchitectContent.Load();
            view.prefabs = AssetDatabase.LoadAssetAtPath<ArchitectPrefabs>(RegistryPath);
            var party = root.AddComponent<PartyRunner>(); party.view = view;
            var ac = root.AddComponent<ArchitectController>();
            ac.catalog = view.catalog; ac.view = view; ac.party = party; ac.cameraController = ctrl;

            Directory.CreateDirectory(Path.GetDirectoryName(Scene));
            EditorSceneManager.SaveScene(scene, Scene);
            var list = EditorBuildSettings.scenes.ToList();
            if (list.All(s => s.path != Scene)) { list.Add(new EditorBuildSettingsScene(Scene, true)); EditorBuildSettings.scenes = list.ToArray(); }
            return "scene: " + Scene;
        }

        /// <summary>Edit-time preview for captures: builds a demo layout into the open scene (not saved).</summary>
        public static string Preview(string which)
        {
            var view = Object.FindFirstObjectByType<ArchitectView>();
            var cat = view.catalog;
            var l = which == "linear" ? ArchitectDemoLayouts.Linear(cat) : ArchitectDemoLayouts.Necropolis(cat);
            view.Build(l);
            var rep = ProgressionValidator.Validate(l, cat, view.Geometry, view.Synergies);
            return $"{l.displayName}: rooms={l.rooms.Count} modules={view.ModuleCount} walls={view.walls.Count} links={view.Synergies.Active.Count()} locks={view.lockVisuals.Count} canOpen={rep.CanOpen}";
        }
    }
}
