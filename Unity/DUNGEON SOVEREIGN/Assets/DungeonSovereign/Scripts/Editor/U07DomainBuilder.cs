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
    /// U07E: the approach to the Death Sovereign's domain as one walkable route built from the U04 and U07 kits:
    /// outer court and the great gate, a bridge over the chasm, the Ash Bell sanctuary and the royal crypt.
    /// Grid 2 m; cell (i, j) centre = (2i, 0, 2j). Same module contract as the crypt and the throne hall.
    /// </summary>
    public static class U07DomainBuilder
    {
        public const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U07_DomainApproach.unity";
        static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        static Transform Place(string id, Vector3 pos, float yaw, Transform parent) => U07ThroneBuilder.Place(id, pos, yaw, parent);
        static Vector3 C(int i, int j, float y = 0) => new Vector3(2 * i, y, 2 * j);

        static string Pick(System.Random r, params (string id, int w)[] o)
        {
            int t = r.Next(o.Sum(x => x.w));
            foreach (var x in o) { if (t < x.w) return x.id; t -= x.w; }
            return o[0].id;
        }

        public static string BuildScene()
        {
            if (U07ThroneBuilder.Prefab("GATE_GRAND") == null) return "U07 kit missing: run U07ThroneBuilder.BuildKit first";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rng = new System.Random(7017);
            var world = new GameObject("DomainApproach").transform;
            Transform G(string n) { var t = new GameObject(n).transform; t.SetParent(world); return t; }
            var gFloor = G("Floors"); var gWall = G("Walls"); var gPier = G("Piers"); var gProp = G("Props"); var gBridge = G("Bridge");

            var cells = new Dictionary<Vector2Int, string>();
            void Room(string n, int i0, int i1, int j0, int j1) { for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) cells[new Vector2Int(i, j)] = n; }
            var open = new HashSet<(Vector2Int, Vector2Int)>();
            void Open(Vector2Int a, Vector2Int b) { open.Add((a, b)); open.Add((b, a)); }
            Room("Court", -3, 3, -6, -1);
            Room("Landing", -3, 3, 0, 1);
            Room("Bridge", -1, 1, 2, 13);
            Room("Sanctuary", -4, 4, 14, 23);
            Room("Crypt", 5, 9, 15, 20);
            for (int i = -2; i <= 2; i++) Open(new(i, -1), new(i, 0));         // great gate
            for (int i = -1; i <= 1; i++) { Open(new(i, 1), new(i, 2)); Open(new(i, 13), new(i, 14)); }
            for (int j = 17; j <= 18; j++) Open(new(4, j), new(5, j));          // sanctuary -> crypt

            // floors
            foreach (var kv in cells)
            {
                var c = kv.Key;
                switch (kv.Value)
                {
                    case "Bridge": break;
                    case "Court": case "Crypt": Place(Pick(rng, ("FLOOR_A", 50), ("FLOOR_B", 35), ("FLOOR_C", 15)), C(c.x, c.y), 90 * rng.Next(4), gFloor); break;
                    default:
                        if (kv.Value == "Sanctuary" && Mathf.Abs(c.x) <= 1 && c.y >= 18 && c.y <= 20) break;
                        Place(rng.NextDouble() < 0.85 ? "FLOOR_T" : "FLOOR_T_CRACK", C(c.x, c.y), 90 * rng.Next(4), gFloor); break;
                }
            }
            Place("FLOOR_RUNE_RING", C(0, 19), 0, gFloor);
            for (int j0 = 2; j0 <= 12; j0 += 2) Place("BRIDGE_SPAN", new Vector3(0, 0, 2 * j0 + 1), 0, gBridge);
            Place("BRIDGE_PIER", new Vector3(0, 0, 9), 0, gBridge);
            Place("BRIDGE_PIER", new Vector3(0, 0, 21), 0, gBridge);

            // walls on room boundaries
            var placed = new HashSet<(Vector2Int, Vector2Int)>();
            foreach (var kv in cells)
                foreach (var d in Dirs)
                {
                    var a = kv.Key; var b = a + d;
                    cells.TryGetValue(b, out var rb);
                    if (rb == kv.Value || open.Contains((a, b)) || placed.Contains((b, a))) continue;
                    placed.Add((a, b));
                    var pos = new Vector3(a.x * 2 + d.x, 0, a.y * 2 + d.y);
                    var n = new Vector3(-d.x, 0, -d.y);
                    float yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
                    string ra = kv.Value;
                    string id;
                    if ((ra == "Sanctuary" || rb == "Sanctuary") && d.x != 0) continue;   // side walls placed below (windows span 2 edges)
                    if (ra == "Sanctuary" || rb == "Sanctuary") id = "WALL_TALL";
                    else if ((ra, rb) is ("Court", "Landing") or ("Landing", "Court")) id = "WALL_TALL";
                    else if (ra == "Landing" || rb == "Landing") id = "BALUSTRADE";
                    else if (ra == "Court") id = Pick(rng, ("WALL_RUIN", 45), ("WALL_A", 35), ("WALL_B", 20));
                    else if (ra == "Crypt") id = Pick(rng, ("WALL_A", 50), ("WALL_B", 25), ("WALL_NICHE", 25));
                    else continue;                                              // bridge: parapets are part of the span
                    Place(id, pos, yaw, gWall);
                }
            foreach (int sx in new[] { -1, 1 })
            {
                float yaw = sx < 0 ? 90 : 270;
                foreach (int z in sx < 0 ? new[] { 29, 35, 41 } : new[] { 29, 41 }) Place("WALL_TALL_WINDOW", new Vector3(sx * 9, 0, z), yaw, gWall);
                foreach (int z in new[] { 32, 38, 44, 46 }) Place("WALL_TALL", new Vector3(sx * 9, 0, z), yaw, gWall);
            }
            // openings: great gate (open), portal into the sanctuary, passage into the crypt
            var gate = Place("GATE_GRAND", new Vector3(0, 0, -1), 0, gWall);
            foreach (var t in gate.GetComponentsInChildren<Transform>()) if (t.name.EndsWith("_Gate")) t.localPosition += Vector3.up * 6.2f;
            Place("PORTAL", new Vector3(0, 0, 27), 0, gWall);
            for (int i = -1; i <= 1; i++) Place("WALL_TALL_TOP", new Vector3(2 * i, 0, 27), 0, gWall);
            Place("PASSAGE", new Vector3(9, 0, 35), -90, gWall);
            foreach (int z in new[] { 34, 36 }) Place("WALL_TALL_TOP", new Vector3(9, 0, z), -90, gWall);
            // piers at room corners
            foreach (var c in new[] { new Vector3(-9, 0, 27), new Vector3(9, 0, 27), new Vector3(-9, 0, 47), new Vector3(9, 0, 47), new Vector3(-7, 0, -1), new Vector3(7, 0, -1) })
                Place("CORNER_TALL", c, 0, gPier);
            foreach (int s in new[] { -1, 1 }) foreach (int z in new[] { 33, 39 }) Place("PILASTER_TALL", new Vector3(s * 9, 0, z), s < 0 ? 90 : 270, gPier);
            foreach (var c in new[] { new Vector3(-7, 0, -13), new Vector3(7, 0, -13), new Vector3(19, 0, 29), new Vector3(19, 0, 41), new Vector3(9, 0, 29), new Vector3(9, 0, 41) })
                Place("CORNER", c, 0, gPier);

            // props
            void P(string id, float x, float z, float yaw, float y = 0) => Place(id, new Vector3(x, y, z), yaw, gProp);
            foreach (int s in new[] { -1, 1 })
            {
                P("STATUE_KING", s * 5.6f, -3.2f, 180);                         // guardians outside the gate
                P("BRAZIER_ICE", s * 3.0f, -5.5f, 0);
                P("RUBBLE", s * 4.6f, -10.5f, rng.Next(360));
                P("COLUMN_COLOSSAL", s * 6, 31, 0); P("COLUMN_COLOSSAL", s * 6, 43, 0);
                P("BRAZIER_TALL", s * 3.2f, 31.5f, 0);
                P("STATUE_KING", s * 7.4f, 45.4f, 180);
                Place("BANNER_ASH", new Vector3(s * 4, 6.2f, 46.62f), 180, gProp);      // on the back wall
            }
            P("BELL_FRAME", 0, 38, 180);
            P("ASH_BELL", 0, 38, 180, 1.0f);
            P("ALTAR_ASH", 0, 44.2f, 180);
            foreach (var (x, z) in new[] { (12f, 32f), (16f, 32f), (12f, 38.5f), (16f, 38.5f) }) P("SARCOPHAGUS", x, z, 90);
            P("STATUE_KING", 17.4f, 35.2f, 270);
            P("CRYSTAL", 11, 30.4f, 0); P("CRYSTAL", 17.6f, 40, 0);

            // party for scale (existing U03/U03F bases, not U07 assets)
            var gChar = new GameObject("Characters (scale)").transform;
            foreach (var (g, key, x, z) in new[] { ("U03", "OrcMale", -1.6f, 11.0f), ("U03F", "HumanMale", 0.0f, 11.6f), ("U03F", "DwarfFemale", 1.6f, 11.0f),
                                                   ("U03F", "TrollMale", -2.0f, 9.6f), ("U03F", "GnomeMale", 2.0f, 9.6f) })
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

            // lighting, post, camera
            U07ThroneBuilder.Lighting();
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.008f, 0.011f, 0.018f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 300f; cam.fieldOfView = 38f; cam.allowHDR = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var ctrl = camGo.AddComponent<StrategyCameraController>();
            ctrl.pivot = new Vector3(2, 0, 18); ctrl.yaw = 210f; ctrl.pitch = 48f; ctrl.distance = 52f;
            ctrl.minDistance = 0.8f; ctrl.maxDistance = 120f; ctrl.minPitch = 8f; ctrl.groundClearance = 0.3f;
            ctrl.groundMask = 1 << U04CryptBuilder.FloorLayer;
            ctrl.panBounds = new Bounds(new Vector3(4, 0, 17), new Vector3(40, 0, 66));
            ctrl.views = new[]
            {
                new CameraView { name = "Strategiczny", distance = 64f, pitch = 58f, fieldOfView = 38f },
                new CameraView { name = "Taktyczny", distance = 22f, pitch = 44f, fieldOfView = 38f },
                new CameraView { name = "Bliski", distance = 6f, pitch = 14f, fieldOfView = 36f },
            };
            var cut = camGo.AddComponent<WallCutaway>();
            var hud = camGo.AddComponent<DungeonDemoHud>();
            hud.cameraController = ctrl; hud.cutaway = cut;
            hud.spots = new[]
            {
                new DungeonDemoHud.Spot { name = "Brama domeny", pivot = new Vector3(0, 0, -4), yaw = 20 },
                new DungeonDemoHud.Spot { name = "Most nad otchłanią", pivot = new Vector3(0, 0, 14), yaw = 240 },
                new DungeonDemoHud.Spot { name = "Sanktuarium Dzwonu", pivot = new Vector3(0, 0, 38), yaw = 20 },
                new DungeonDemoHud.Spot { name = "Krypta królewska", pivot = new Vector3(14, 0, 35), yaw = 250 },
            };

            Directory.CreateDirectory(Path.GetDirectoryName(Scene));
            EditorSceneManager.SaveScene(scene, Scene);
            var list = EditorBuildSettings.scenes.ToList();
            if (list.All(s => s.path != Scene)) { list.Add(new EditorBuildSettingsScene(Scene, true)); EditorBuildSettings.scenes = list.ToArray(); }
            return $"domain approach: {Scene} modules={Object.FindObjectsByType<DungeonModule>().Length} lights={Object.FindObjectsByType<Light>().Length}";
        }
    }
}
