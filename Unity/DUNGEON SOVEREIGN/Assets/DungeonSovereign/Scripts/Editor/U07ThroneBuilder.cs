using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Cameras;
using DungeonSovereign.Dungeon;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U07D: throne hall kit (Art/Environment/Throne/&lt;ID&gt;/kit.json, U04 standard) and the throne hall scene built only
    /// from kit modules: arena (level 0) with the rune ring, a 10 m staircase over three flights (1.2 / 2.4 / 3.6 m),
    /// side terraces with statues and side stairs, the throne platform with the throne, screen and Ash Bell, 10 m walls with
    /// windows, colossal columns, cold braziers, NavMesh and BossArena anchors for a three-phase encounter.
    /// Grid 2 m; cell (i, j) centre = (2i, y, 2j). Hall interior x -15..15, z -1..41.
    /// </summary>
    public static class U07ThroneBuilder
    {
        public const string ArtRoot = "Assets/DungeonSovereign/Art/Environment/Throne/";
        public const string Shared = ArtRoot + "_Shared/";
        public const string PrefabRoot = "Assets/DungeonSovereign/Prefabs/Environment/Throne/";
        public const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U07_ThroneHall.unity";
        public const string VolumePath = "Assets/DungeonSovereign/Scenes/Dungeon/U07_ThroneVolume.asset";
        const int FloorLayer = U04CryptBuilder.FloorLayer;
        public const float L = 1.2f;

        public static IEnumerable<string> KitIds() =>
            Directory.Exists(ArtRoot) ? Directory.GetDirectories(ArtRoot).Select(Path.GetFileName).Where(d => File.Exists(ArtRoot + d + "/kit.json")).OrderBy(d => d)
                                      : Enumerable.Empty<string>();

        public static string BuildKit()
        {
            U04CryptBuilder.EnsureLayers();
            Directory.CreateDirectory(Shared); Directory.CreateDirectory(PrefabRoot);
            var shared = SharedMaterials();
            int n = 0;
            foreach (var id in KitIds()) { U04CryptBuilder.BuildPiece(id, shared, ArtRoot, PrefabRoot, "U07"); n++; }
            AssetDatabase.SaveAssets();
            return $"throne kit: {n} prefabs -> {PrefabRoot}";
        }

        static Dictionary<string, Material> SharedMaterials()
        {
            Material Unlit(string name, Color hdr)
            {
                var m = U04CryptBuilder.LoadOrCreate(Shared + $"M_{name}.mat", "Universal Render Pipeline/Unlit");
                m.SetColor("_BaseColor", hdr);
                return m;
            }
            var glass = U04CryptBuilder.LoadOrCreate(Shared + "M_U07_IceGlass.mat", "Universal Render Pipeline/Lit");
            glass.SetColor("_BaseColor", new Color(0.05f, 0.1f, 0.18f));
            glass.SetFloat("_Smoothness", 0.85f);
            glass.EnableKeyword("_EMISSION");
            glass.SetColor("_EmissionColor", new Color(0.18f, 0.42f, 0.9f));
            glass.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            var shared = new Dictionary<string, Material>
            {
                ["U07_IceRune"] = Unlit("U07_IceRune", new Color(0.55f, 1.5f, 2.8f)),
                ["U07_IceFlame"] = Unlit("U07_IceFlame", new Color(0.9f, 2.0f, 3.4f)),
                ["U07_IceGlass"] = glass,
            };
            // U04 pieces reused here keep their own shared materials
            foreach (var kv in new[] { "U04_Flame", "U04_Ember", "U04_Rune", "U04_Crystal" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(U04CryptBuilder.Shared + $"M_{kv}.mat");
                if (m) shared[kv] = m;
            }
            return shared;
        }

        internal static GameObject Prefab(string id) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + $"PF_U07_{id}.prefab") ?? U04CryptBuilder.Prefab(id);

        internal static Transform Place(string id, Vector3 pos, float yaw, Transform parent)
        {
            var p = Prefab(id) ?? throw new Exception("missing prefab " + id);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            return go.transform;
        }

        static Vector3 C(int i, int j, float y = 0) => new Vector3(2 * i, y, 2 * j);

        /// <summary>Walkable height of a cell (levels of 1.2 m), or -1 where a stair flight stands.</summary>
        public static int Level(int i, int j)
        {
            if (j <= 9) return 0;                                              // arena
            if (j >= 18) return 3;                                             // throne platform
            bool centre = Mathf.Abs(i) <= 2;
            if (centre) return j switch { 10 or 11 => -1, 12 => 1, 13 or 14 => -1, 15 => 2, _ => -1 };   // flights at 10-11, 13-14, 16-17
            if ((i == -4 || i == -3 || i == 3 || i == 4) && (j == 10 || j == 11)) return -1;              // side stairs
            return 1;                                                          // side terraces
        }

        public static string BuildScene()
        {
            if (Prefab("FLOOR_T") == null) return "throne kit missing: run BuildKit first";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rng = new System.Random(7007);
            var world = new GameObject("ThroneHall").transform;
            Transform G(string n) { var t = new GameObject(n).transform; t.SetParent(world); return t; }
            var gFloor = G("Floors"); var gLevel = G("Levels"); var gStairs = G("Stairs"); var gWall = G("Walls"); var gPier = G("Piers");
            var gEdge = G("Balustrades"); var gProp = G("Props"); var gThrone = G("Throne");

            // floors and levels
            for (int i = -7; i <= 7; i++)
                for (int j = 0; j <= 20; j++)
                {
                    int lv = Level(i, j);
                    if (j >= 4 && j <= 6 && Mathf.Abs(i) <= 1) continue;      // rune ring 3x3 at (0, 10)
                    if (lv < 0) continue;
                    if (lv == 0) { Place(rng.NextDouble() < 0.82 ? "FLOOR_T" : "FLOOR_T_CRACK", C(i, j), 90 * rng.Next(4), gFloor); continue; }
                    for (int k = 0; k < lv; k++) Place("TERRACE", C(i, j, k * L), 0, gLevel);
                }
            Place("FLOOR_RUNE_RING", C(0, 5), 0, gFloor);
            // flights: grand (5 cells) in the centre, side stairs to the terraces
            Place("STAIRS_GRAND", new Vector3(0, 0, 21), 0, gStairs);
            Place("STAIRS_GRAND", new Vector3(0, L, 27), 0, gStairs);
            Place("STAIRS_GRAND", new Vector3(0, 2 * L, 33), 0, gStairs);
            for (int k = 0; k < 2; k++)                                          // fill under the upper flights
                for (int i = -2; i <= 2; i++)
                {
                    if (k == 0) { Place("TERRACE", C(i, 13), 0, gLevel); Place("TERRACE", C(i, 14), 0, gLevel); }
                    Place("TERRACE", C(i, 16, k * L), 0, gLevel); Place("TERRACE", C(i, 17, k * L), 0, gLevel);
                }
            Place("STAIRS_T", new Vector3(-7, 0, 21), 0, gStairs);
            Place("STAIRS_T", new Vector3(7, 0, 21), 0, gStairs);

            // walls: windows on the sides, throne screen at the back, portal in front
            float wall = 0;
            for (int g = 0; g < 7; g++)
            {
                int j0 = g * 3;                                                  // cells j0, j0+1 = window, j0+2 = plain
                foreach (int s in new[] { -1, 1 })
                {
                    float yaw = s < 0 ? 90 : 270;
                    Place("WALL_TALL_WINDOW", new Vector3(s * 15, 0, 2 * j0 + 1), yaw, gWall);
                    Place("WALL_TALL", new Vector3(s * 15, 0, 2 * (j0 + 2)), yaw, gWall);
                    if (g > 0) Place("PILASTER_TALL", new Vector3(s * 15, 0, 2 * j0 - 1), yaw, gPier);
                }
                wall++;
            }
            Place("THRONE_SCREEN", new Vector3(0, 0, 41), 180, gWall);
            for (int i = 4; i <= 7; i++) { Place("WALL_TALL", C(i, 0) + new Vector3(0, 0, 41), 180, gWall); Place("WALL_TALL", C(-i, 0) + new Vector3(0, 0, 41), 180, gWall); }
            Place("PORTAL", new Vector3(0, 0, -1), 0, gWall);
            for (int i = -1; i <= 1; i++) Place("WALL_TALL_TOP", new Vector3(2 * i, 0, -1), 0, gWall);
            for (int i = 2; i <= 7; i++) { Place("WALL_TALL", new Vector3(2 * i, 0, -1), 0, gWall); Place("WALL_TALL", new Vector3(-2 * i, 0, -1), 0, gWall); }
            foreach (var c in new[] { new Vector3(-15, 0, -1), new Vector3(15, 0, -1), new Vector3(-15, 0, 41), new Vector3(15, 0, 41) })
                Place("CORNER_TALL", c, 0, gPier);
            foreach (int s in new[] { -1, 1 }) { Place("PILASTER_TALL", new Vector3(s * 7, 0, 41), 180, gPier); Place("PILASTER_TALL", new Vector3(s * 3, 0, -1), 0, gPier); }

            // balustrades on terrace edges facing the arena and the stairs
            for (int i = -7; i <= 7; i++)
            {
                if (Level(i, 10) == 1) Place("BALUSTRADE", new Vector3(2 * i, L, 19), 180, gEdge);
                if (Mathf.Abs(i) > 2) Place("BALUSTRADE", new Vector3(2 * i, 3 * L, 35), 180, gEdge);
            }
            foreach (int s in new[] { -1, 1 })
                for (int j = 12; j <= 17; j++) Place("BALUSTRADE", new Vector3(s * 5, L, 2 * j), s < 0 ? 270 : 90, gEdge);

            // throne platform
            var throne = Place("THRONE", C(0, 19, 3 * L), 180, gThrone);
            var bell = Place("ASH_BELL", new Vector3(0, 3 * L + 9.6f, 38.4f), 180, gThrone);
            _ = bell;
            foreach (int s in new[] { -1, 1 })
            {
                Place("BRAZIER_TALL", new Vector3(s * 5, 3 * L, 36.5f), 0, gProp);
                Place("BANNER_ASH", new Vector3(s * 11, 3 * L + 6.2f, 40.62f), 180, gProp);
                Place("STATUE_KING", new Vector3(s * 13, L, 25), s < 0 ? 90 : 270, gProp);
                Place("STATUE_KING", new Vector3(s * 13, L, 31), s < 0 ? 90 : 270, gProp);
                for (int z = 3; z <= 15; z += 6) Place("COLUMN_COLOSSAL", new Vector3(s * 12, 0, z), 0, gProp);
                for (int z = 4; z <= 16; z += 6) Place("BRAZIER_TALL", new Vector3(s * 7, 0, z), 0, gProp);
                Place("BRAZIER", new Vector3(s * 3.2f, 0, 0.6f), 0, gProp);       // warm fire only at the entrance
            }

            // party for scale (existing U03/U03F bases, not U07 assets)
            var gChar = new GameObject("Characters (scale)").transform;
            foreach (var (g, key, x, z) in new[] { ("U03", "OrcMale", -1.6f, 7.0f), ("U03F", "HumanMale", 0.0f, 7.6f), ("U03F", "DwarfFemale", 1.6f, 7.0f),
                                                   ("U03F", "TrollMale", -3.0f, 6.2f), ("U03F", "GnomeMale", 2.8f, 6.2f) })
                U04CryptBuilder.Character(g, key, new Vector3(x, 0, z), 0, gChar);

            // NavMesh
            var surface = world.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << 8) | (1 << 9) | 1;
            surface.BuildNavMesh();
            var navPath = Path.ChangeExtension(Scene, null) + "_NavMesh.asset";
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);

            // boss arena anchors
            var arenaGo = new GameObject("BossArena (Orthan)");
            var arena = arenaGo.AddComponent<BossArena>();
            Transform A(string n, Vector3 p) { var t = new GameObject(n).transform; t.SetParent(arenaGo.transform); t.position = p; return t; }
            arena.entrance = A("Entrance", new Vector3(0, 0, 1));
            arena.throneSeat = A("ThroneSeat", C(0, 19, 3 * L) + new Vector3(0, 2.17f, 0.4f));
            arena.introCamera = A("IntroCamera", new Vector3(6, 6, 18));
            arena.phases = new List<BossArena.Phase>
            {
                new() { id = "P1", namePl = "Faza 1 · Sąd na arenie", bossAnchor = A("P1_Boss", C(0, 5)), radius = 9f },
                new() { id = "P2", namePl = "Faza 2 · Wierni powstają", bossAnchor = A("P2_Boss", C(0, 7)), radius = 10f,
                        addSpawns = new List<Transform> { A("P2_Add_L1", new Vector3(-9, L, 28)), A("P2_Add_L2", new Vector3(-9, L, 34)),
                                                          A("P2_Add_R1", new Vector3(9, L, 28)), A("P2_Add_R2", new Vector3(9, L, 34)) } },
                new() { id = "P3", namePl = "Faza 3 · Dzwon i tron", bossAnchor = A("P3_Boss", C(0, 19, 4 * L) + new Vector3(0, 0, -1.4f)), radius = 7f,
                        addSpawns = new List<Transform> { A("P3_Add_L", new Vector3(-9, 3 * L, 38)), A("P3_Add_R", new Vector3(9, 3 * L, 38)) } },
            };

            // lighting, post, camera
            Lighting();
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.008f, 0.011f, 0.018f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 300f; cam.fieldOfView = 38f; cam.allowHDR = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var ctrl = camGo.AddComponent<StrategyCameraController>();
            ctrl.pivot = new Vector3(0, 1, 22); ctrl.yaw = 0f; ctrl.pitch = 42f; ctrl.distance = 46f;
            ctrl.minDistance = 0.8f; ctrl.maxDistance = 110f; ctrl.minPitch = 8f; ctrl.groundClearance = 0.3f;
            ctrl.groundMask = 1 << FloorLayer;
            ctrl.panBounds = new Bounds(new Vector3(0, 0, 20), new Vector3(34, 0, 46));
            ctrl.views = new[]
            {
                new CameraView { name = "Strategiczny", distance = 60f, pitch = 58f, fieldOfView = 38f },
                new CameraView { name = "Taktyczny", distance = 24f, pitch = 44f, fieldOfView = 38f },
                new CameraView { name = "Bliski", distance = 6f, pitch = 14f, fieldOfView = 36f },
            };
            var cut = camGo.AddComponent<WallCutaway>();
            cut.radius = 34f;
            var hud = camGo.AddComponent<DungeonDemoHud>();
            hud.cameraController = ctrl; hud.cutaway = cut;
            hud.spots = new[]
            {
                new DungeonDemoHud.Spot { name = "Wejście", pivot = new Vector3(0, 0, 2), yaw = 0 },
                new DungeonDemoHud.Spot { name = "Arena (faza 1)", pivot = new Vector3(0, 0, 10), yaw = 20 },
                new DungeonDemoHud.Spot { name = "Tarasy (faza 2)", pivot = new Vector3(-10, 1.2f, 27), yaw = 300 },
                new DungeonDemoHud.Spot { name = "Tron (faza 3)", pivot = new Vector3(0, 3.6f, 37), yaw = 0 },
            };

            Directory.CreateDirectory(Path.GetDirectoryName(Scene));
            EditorSceneManager.SaveScene(scene, Scene);
            var list = EditorBuildSettings.scenes.ToList();
            if (list.All(s => s.path != Scene)) { list.Add(new EditorBuildSettingsScene(Scene, true)); EditorBuildSettings.scenes = list.ToArray(); }
            int mods = Object.FindObjectsByType<DungeonModule>().Length;
            int lights = Object.FindObjectsByType<Light>().Length;
            return $"throne hall: {Scene} modules={mods} lights={lights}";
        }

        public static void Lighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.20f, 0.27f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.10f, 0.13f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.035f, 0.045f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.03f, 0.045f, 0.07f); RenderSettings.fogDensity = 0.008f;
            RenderSettings.skybox = null;
            var moon = new GameObject("Moonlight (cold key through the windows)").AddComponent<Light>();
            moon.type = LightType.Directional; moon.color = new Color(0.62f, 0.74f, 0.95f); moon.intensity = 0.9f;
            moon.shadows = LightShadows.Soft; moon.shadowStrength = 0.85f;
            moon.transform.rotation = Quaternion.Euler(52f, 160f, 0f);
            var vol = new GameObject("Post (throne grade)").AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, VolumePath); }
            foreach (var c in profile.components.ToList()) { profile.Remove(c.GetType()); Object.DestroyImmediate(c, true); }
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.0f); bloom.intensity.Override(1.0f); bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(0.75f, 0.88f, 1f));
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var ca = profile.Add<ColorAdjustments>(true); ca.postExposure.Override(0.8f); ca.contrast.Override(16f); ca.saturation.Override(-6f);
            var split = profile.Add<SplitToning>(true); split.shadows.Override(new Color(0.40f, 0.48f, 0.60f)); split.highlights.Override(new Color(0.62f, 0.70f, 0.82f)); split.balance.Override(-10f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.28f); vig.smoothness.Override(0.5f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            vol.sharedProfile = profile;
        }
    }
}
