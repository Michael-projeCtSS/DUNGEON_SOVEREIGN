using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonSovereign.Cameras;
using DungeonSovereign.Dungeon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DungeonSovereign.EditorTools
{
    /// <summary>
    /// U04 crypt kit: URP materials and prefabs for every kit piece (Art/Environment/Crypt/&lt;ID&gt;/kit.json), and the
    /// presentation scene built only from those modules. Grid 2 m; cell (i, j) centre = (2i, 0, 2j).
    /// </summary>
    public static class U04CryptBuilder
    {
        public const string ArtRoot = "Assets/DungeonSovereign/Art/Environment/Crypt/";
        public const string Shared = ArtRoot + "_Shared/";
        public const string PrefabRoot = "Assets/DungeonSovereign/Prefabs/Environment/Crypt/";
        public const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U04_CryptDemo.unity";
        public const string VolumePath = "Assets/DungeonSovereign/Scenes/Dungeon/U04_CryptVolume.asset";
        public const int FloorLayer = 8, WallLayer = 9;
        static readonly Color Warm = new Color(1f, 0.58f, 0.27f), Arcane = new Color(0.32f, 0.95f, 0.86f), Ice = new Color(0.45f, 0.72f, 1f);

        [Serializable] class Socket { public string kind; public float[] pos; public float range; public float intensity; }
        [Serializable] class Kit { public string category; public int[] footprint; public string asset; public string id; public int tris; public Socket[] sockets; public string[] materials; }

        public static IEnumerable<string> KitIds() =>
            Directory.GetDirectories(ArtRoot).Select(Path.GetFileName).Where(d => File.Exists(ArtRoot + d + "/kit.json")).OrderBy(d => d);

        // ------------------------------------------------------------------ kit
        public static string BuildKit()
        {
            EnsureLayers();
            Directory.CreateDirectory(Shared); Directory.CreateDirectory(PrefabRoot);
            var shared = SharedMaterials();
            int n = 0;
            foreach (var id in KitIds()) { BuildPiece(id, shared); n++; }
            AssetDatabase.SaveAssets();
            return $"kit: {n} prefabs -> {PrefabRoot}";
        }

        internal static void EnsureLayers()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            layers.GetArrayElementAtIndex(FloorLayer).stringValue = "DungeonFloor";
            layers.GetArrayElementAtIndex(WallLayer).stringValue = "DungeonWall";
            tm.ApplyModifiedProperties();
        }

        static Dictionary<string, Material> SharedMaterials()
        {
            Material Unlit(string name, Color hdr)
            {
                var m = LoadOrCreate(Shared + $"M_{name}.mat", "Universal Render Pipeline/Unlit");
                m.SetColor("_BaseColor", hdr);
                return m;
            }
            var crystal = LoadOrCreate(Shared + "M_U04_Crystal.mat", "Universal Render Pipeline/Lit");
            crystal.SetColor("_BaseColor", new Color(0.12f, 0.55f, 0.52f));
            crystal.SetFloat("_Smoothness", 0.75f);
            crystal.EnableKeyword("_EMISSION");
            crystal.SetColor("_EmissionColor", new Color(0.25f, 1.9f, 1.7f));
            crystal.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return new Dictionary<string, Material>
            {
                ["U04_Flame"] = Unlit("U04_Flame", new Color(4.2f, 1.9f, 0.45f)),
                ["U04_Ember"] = Unlit("U04_Ember", new Color(2.6f, 0.62f, 0.12f)),
                ["U04_Rune"] = Unlit("U04_Rune", new Color(0.35f, 2.7f, 2.3f)),
                ["U04_Crystal"] = crystal,
            };
        }

        internal static Material LoadOrCreate(string path, string shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader.name != shader) m.shader = Shader.Find(shader);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Prefab for one kit piece. U07 kits reuse this with their own art folder, prefab folder and prefix.</summary>
        internal static void BuildPiece(string id, Dictionary<string, Material> shared, string artRoot = ArtRoot, string prefabRoot = PrefabRoot, string prefix = "U04")
        {
            string dir = artRoot + id + "/";
            var kit = JsonUtility.FromJson<Kit>(File.ReadAllText(dir + "kit.json"));
            var mat = LoadOrCreate(dir + $"M_{prefix}_{id}.mat", "Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + $"T_{id}_BaseColor.png"));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + $"T_{id}_Normal.png"));
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", 0.14f);
            mat.SetFloat("_Metallic", 0f);
            var fbx = dir + $"SM_{id}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            bool changed = false;
            foreach (var name in kit.materials)
            {
                var target = shared.TryGetValue(name, out var s) ? s : mat;
                var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                if (importer.GetExternalObjectMap().TryGetValue(key, out var cur) && cur == target) continue;
                importer.AddRemap(key, target); changed = true;
            }
            if (changed) importer.SaveAndReimport();

            var category = Category(kit.category);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var root = new GameObject($"PF_{prefix}_{id}");
            var module = root.AddComponent<DungeonModule>();
            module.assetId = kit.id; module.category = category;
            module.footprint = new Vector2Int(kit.footprint[0], kit.footprint[1]);
            module.occluder = category is ModuleCategory.Wall or ModuleCategory.Corner or ModuleCategory.Pilaster
                or ModuleCategory.Passage or ModuleCategory.Portal;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            bool floorish = category is ModuleCategory.Floor or ModuleCategory.Stairs or ModuleCategory.Dais or ModuleCategory.Trap;
            bool architecture = !(category is ModuleCategory.Prop or ModuleCategory.WallProp or ModuleCategory.Door or ModuleCategory.Gate);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = floorish ? FloorLayer : architecture ? WallLayer : 0;
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
            {
                bool moving = mf.name.EndsWith("_Lid") || mf.name.EndsWith("_DoorL") || mf.name.EndsWith("_DoorR") || mf.name.EndsWith("_Gate") || mf.name.EndsWith("_Spikes");
                if (architecture && !moving)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
                    GameObjectUtility.SetStaticEditorFlags(mf.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                }
                else if (category != ModuleCategory.WallProp && moving)
                {
                    var b = mf.sharedMesh.bounds; var bc = mf.gameObject.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size;
                }
                else if (category is ModuleCategory.Door or ModuleCategory.Gate)
                {   // static hinge pintles / guide rails sit on both jambs: a box would span (and block) the opening
                    var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
                }
            }
            if (category == ModuleCategory.Prop)
            {
                var b = LocalBounds(root);
                var bc = root.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("SOCKET_")).ToList())
            {
                var parts = t.name.Split('_');
                int idx = int.Parse(parts[^1]);
                var sk = kit.sockets != null && idx < kit.sockets.Length ? kit.sockets[idx] : null;
                var light = t.gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                bool warm = parts[1] == "LightWarm";
                light.color = warm ? Warm : parts[1] == "LightIce" ? Ice : Arcane;
                light.range = sk?.range ?? 6f;
                light.intensity = sk?.intensity ?? 2f;
                light.shadows = warm && category == ModuleCategory.Prop ? LightShadows.Soft : LightShadows.None;   // braziers are the key lights; torches fill
                light.shadowStrength = 0.85f;
                if (warm) t.gameObject.AddComponent<TorchFlicker>();
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefabRoot + $"PF_{prefix}_{id}.prefab");
            Object.DestroyImmediate(root);
        }

        static ModuleCategory Category(string c) => c switch
        {
            "floor" => ModuleCategory.Floor, "wall" => ModuleCategory.Wall, "corner" => ModuleCategory.Corner,
            "pilaster" => ModuleCategory.Pilaster, "column" => ModuleCategory.Column, "arch" => ModuleCategory.Arch,
            "passage" => ModuleCategory.Passage, "portal" => ModuleCategory.Portal, "door" => ModuleCategory.Door,
            "gate" => ModuleCategory.Gate, "stairs" => ModuleCategory.Stairs, "dais" => ModuleCategory.Dais,
            "wallprop" => ModuleCategory.WallProp, "trap" => ModuleCategory.Trap, _ => ModuleCategory.Prop,
        };

        public static Bounds LocalBounds(GameObject root)
        {
            var rs = root.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            b.center -= root.transform.position;
            return b;
        }

        public static GameObject Prefab(string id) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + $"PF_U04_{id}.prefab");

        // ------------------------------------------------------------------ scene
        class Layout
        {
            public readonly Dictionary<Vector2Int, string> cells = new();      // cell -> room
            public readonly HashSet<(Vector2Int, Vector2Int)> openings = new(); // cell pairs joined by a passage/portal
            public void Room(string name, int i0, int i1, int j0, int j1)
            { for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) cells[new Vector2Int(i, j)] = name; }
            public void Open(Vector2Int a, Vector2Int b) { openings.Add((a, b)); openings.Add((b, a)); }
        }

        static Transform Place(string id, Vector3 pos, float yaw, Transform parent, string name = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(id) ?? throw new Exception("missing prefab " + id), parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (name != null) go.name = name;
            return go.transform;
        }

        static Vector3 C(int i, int j, float y = 0) => new Vector3(2 * i, y, 2 * j);

        public static string BuildDemo()
        {
            if (!AssetDatabase.IsValidFolder("Assets/DungeonSovereign/Scenes/Dungeon"))
                AssetDatabase.CreateFolder("Assets/DungeonSovereign/Scenes", "Dungeon");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rng = new System.Random(4004);
            var world = new GameObject("Crypt").transform;
            var gFloor = new GameObject("Floors").transform; gFloor.SetParent(world);
            var gWall = new GameObject("Walls").transform; gWall.SetParent(world);
            var gProp = new GameObject("Props").transform; gProp.SetParent(world);
            var gChar = new GameObject("Characters").transform;

            var L = new Layout();
            L.Room("Court", -3, 3, -3, -1);
            L.Room("Hall", -3, 3, 0, 3);
            L.Room("Corridor", 0, 1, 4, 10);
            L.Room("Side", 2, 5, 6, 9);
            L.Room("Boss", -4, 5, 11, 20);
            for (int i = -1; i <= 1; i++) L.Open(new Vector2Int(i, -1), new Vector2Int(i, 0));      // portal
            for (int i = 0; i <= 1; i++) L.Open(new Vector2Int(i, 3), new Vector2Int(i, 4));        // hall -> corridor
            for (int j = 7; j <= 8; j++) L.Open(new Vector2Int(1, j), new Vector2Int(2, j));        // corridor -> side (door)
            for (int i = 0; i <= 1; i++) L.Open(new Vector2Int(i, 10), new Vector2Int(i, 11));      // corridor -> boss (open arch)
            for (int j = 15; j <= 16; j++) L.Open(new Vector2Int(5, j), new Vector2Int(6, j));      // boss -> unexplored (closed gate)
            var raised = new HashSet<Vector2Int> { new(4, 8), new(5, 8), new(4, 9), new(5, 9) };
            var stairs = new HashSet<Vector2Int> { new(4, 6), new(5, 6), new(4, 7), new(5, 7) };
            var dais = new HashSet<Vector2Int>();

            // floors
            foreach (var kv in L.cells)
            {
                var c = kv.Key;
                if (stairs.Contains(c)) continue;
                string id = raised.Contains(c) ? "FLOOR_RAISED" : Pick(rng, ("FLOOR_A", 50), ("FLOOR_B", 35), ("FLOOR_C", 15));
                if (kv.Value == "Corridor" && c == new Vector2Int(0, 8)) id = "TRAP_SPIKE";
                if (kv.Value == "Corridor" && c == new Vector2Int(1, 6)) id = "FLOOR_GRATE";
                if (kv.Value == "Boss" && (c == new Vector2Int(-2, 22 / 2) || c == new Vector2Int(4, 12))) id = "TRAP_RUNE";
                if (kv.Value == "Court" && (c.x == -3 || c.x == 3) && rng.Next(3) == 0) id = "FLOOR_C";
                Place(id, C(c.x, c.y), 90 * rng.Next(4), gFloor);
            }

            // walls on every boundary edge that is not an opening; remember edges per vertex for corners/pilasters
            var vertexEdges = new Dictionary<Vector2Int, List<Vector3>>();          // vertex (odd coords) -> room normals
            void Mark(Vector2Int v, Vector3 n) { if (!vertexEdges.TryGetValue(v, out var l)) vertexEdges[v] = l = new List<Vector3>(); l.Add(n); }
            var dirs = new[] { new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0) };
            var placedEdges = new HashSet<(Vector2Int, Vector2Int)>();
            var walls = new List<(Transform t, string room)>();
            foreach (var kv in L.cells)
            {
                foreach (var d in dirs)
                {
                    var a = kv.Key; var b = a + d;
                    L.cells.TryGetValue(b, out var rb);
                    if (rb == kv.Value) continue;
                    if (L.openings.Contains((a, b))) continue;
                    if (placedEdges.Contains((b, a))) continue;
                    placedEdges.Add((a, b));
                    var pos = new Vector3(a.x * 2 + d.x, 0, a.y * 2 + d.y);
                    var n = new Vector3(-d.x, 0, -d.y);                                 // room side points back into a
                    float yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
                    string room = kv.Value;
                    string id = room == "Court" ? Pick(rng, ("WALL_RUIN", 45), ("WALL_A", 35), ("WALL_B", 20))
                              : room == "Corridor" && d.x != 0 ? ((a.y % 2 == 0) ? "WALL_NICHE" : "WALL_A")
                              : room == "Boss" && a.x >= 4 && a.y >= 19 ? "WALL_RUIN"
                              : Pick(rng, ("WALL_A", 55), ("WALL_B", 30), ("WALL_NICHE", room == "Hall" ? 15 : 0));
                    var w = Place(id, pos, yaw, gWall);
                    walls.Add((w, room));
                    var along = new Vector2Int(Mathf.Abs(d.y), Mathf.Abs(d.x));             // edge direction
                    var mid = new Vector2Int(a.x * 2 + d.x, a.y * 2 + d.y);
                    Mark(mid + along, n); Mark(mid - along, n);
                }
            }
            // passages / portal / door / gate (centre of their edge run)
            var portal = Place("PORTAL", new Vector3(0, 0, -1), 0, gWall);
            Mark(new Vector2Int(-3, -1), Vector3.forward); Mark(new Vector2Int(3, -1), Vector3.forward);
            var p1 = Place("PASSAGE", new Vector3(1, 0, 7), 0, gWall); Mark(new Vector2Int(-1, 7), Vector3.forward); Mark(new Vector2Int(3, 7), Vector3.forward);
            var p2 = Place("PASSAGE", new Vector3(3, 0, 15), 90, gWall); Mark(new Vector2Int(3, 13), Vector3.right); Mark(new Vector2Int(3, 17), Vector3.right);
            var p3 = Place("PASSAGE", new Vector3(1, 0, 21), 0, gWall); Mark(new Vector2Int(-1, 21), Vector3.forward); Mark(new Vector2Int(3, 21), Vector3.forward);
            var p4 = Place("PASSAGE", new Vector3(11, 0, 31), -90, gWall); Mark(new Vector2Int(11, 29), Vector3.left); Mark(new Vector2Int(11, 33), Vector3.left);
            var door = Place("DOOR", new Vector3(3, 0, 15), 90, gWall);
            OpenDoor(door, 75f);
            Place("GATE", new Vector3(11, 0, 31), -90, gWall);                                        // closed: the crypt continues later
            // corners (perpendicular walls) and pilasters (wall ends / every other joint)
            var gPier = new GameObject("Piers").transform; gPier.SetParent(world);
            foreach (var kv in vertexEdges)
            {
                var v = kv.Key; var ns = kv.Value;
                bool perpendicular = ns.Any(a => ns.Any(b => Mathf.Abs(Vector3.Dot(a, b)) < 0.1f));
                bool end = ns.Count == 1;
                bool rhythm = ((v.x + v.y) / 2) % 2 == 0;
                if (!perpendicular && !end && !rhythm && ns.Count < 3) continue;
                var avg = ns.Aggregate(Vector3.zero, (s, n) => s + n); if (avg.sqrMagnitude < 1e-3f) avg = ns[0];
                float yaw = Mathf.Atan2(avg.x, avg.z) * Mathf.Rad2Deg;
                Place(perpendicular ? "CORNER" : "PILASTER", new Vector3(v.x, 0, v.y), DungeonGrid.SnapYaw(yaw), gPier);
            }
            // stairs + altar platform
            Place("STAIRS", new Vector3(9, 0, 13), 0, gFloor);
            Place("DAIS", new Vector3(1, 0, 31), 0, gFloor);

            // wall dressing: torches every other wall in rooms, banners/plaques on chosen walls
            int k = 0;
            foreach (var (w, room) in walls)
            {
                var mod = w.GetComponent<DungeonModule>();
                if (mod.assetId.EndsWith("RUIN")) continue;
                k++;
                bool niche = mod.assetId.EndsWith("NICHE");
                if (room == "Court") continue;
                if (k % 2 == 0 && !niche) Mount("TORCH", w, new Vector3(0, 2.55f, 0.36f));
                else if (room == "Boss" && k % 5 == 1 && !niche) Mount("BANNER", w, new Vector3(0, 4.25f, 0.36f));
                else if (room == "Hall" && k % 7 == 3 && !niche) Mount("PLAQUE", w, new Vector3(0, 2.2f, 0.36f));
                else if (niche && room == "Corridor" && k % 4 == 1) Mount("TORCH", w, new Vector3(0.75f, 3.6f, 0.36f));
            }

            // props
            void P(string id, float x, float z, float yaw, float y = 0) => Place(id, new Vector3(x, y, z), yaw, gProp);
            P("BRAZIER", -4.2f, -4.2f, 0); P("BRAZIER", 4.2f, -4.2f, 30);
            P("RUBBLE", -5.2f, -5.0f, 20); P("RUBBLE", 5.0f, -5.3f, 110); P("BARREL", -5.6f, -2.0f, 15); P("BARREL", -4.9f, -2.5f, 70);
            P("COLUMN", -4, 4, 0); P("COLUMN", 4, 4, 0);
            P("SARCOPHAGUS", -5.2f, 1.2f, 90); P("SARCOPHAGUS", 5.2f, 1.2f, 90); P("CHEST", 4.6f, 5.6f, 200); P("BARREL", 5.6f, 6.0f, 0);
            P("BARREL", 5.2f, 5.3f, 40); P("CRYSTAL", -5.4f, 6.0f, 0);
            P("SARCOPHAGUS", 0.2f, 11f, 90);            // along the wall between pilasters; the walkway stays 1.6 m wide
            P("ALTAR", 9f, 17.6f, 180, 1.2f); P("CHEST", 6.0f, 17.4f, 170); P("CHEST", 5.2f, 14.6f, 100); P("BARREL", 4.6f, 17.9f, 0);
            P("BARREL", 4.3f, 16.9f, 50); P("CRYSTAL", 7.9f, 15.9f, 0, 1.2f); P("BRAZIER", 6.3f, 12.3f, 0);
            foreach (var (x, z) in new[] { (-4f, 26f), (6f, 26f), (-4f, 36f), (6f, 36f), (-6f, 31f), (8f, 31f) }) P("COLUMN", x, z, 0);
            P("BRAZIER", -2.6f, 27.6f, 0); P("BRAZIER", 4.6f, 27.6f, 60); P("BRAZIER", -2.3f, 34.3f, 20); P("BRAZIER", 4.3f, 34.3f, 80);
            P("CRYSTAL", -7.0f, 38.8f, 0); P("CRYSTAL", 9.4f, 24.0f, 40); P("CRYSTAL", -7.2f, 23.6f, 80);
            P("CHEST", -0.6f, 37.6f, 180); P("CHEST", 2.8f, 37.8f, 160); P("BARREL", 9.8f, 34.6f, 10);
            P("RUBBLE", 9.0f, 39.0f, 30); P("RUBBLE", 7.2f, 40.0f, 200);
            Place("ARCH", new Vector3(1, 0, 39), 0, gProp);

            // characters: a party of five at the gate, the boss on the dais (working bases, Idle placeholder clips)
            var party = new[] { ("U03", "OrcMale", -0.6f, 24.2f), ("U03F", "HumanMale", 1.0f, 23.6f), ("U03F", "DwarfFemale", 2.6f, 24.3f),
                                ("U03F", "TrollMale", -2.0f, 23.0f), ("U03F", "GnomeMale", 3.8f, 23.2f) };
            foreach (var (g, key, x, z) in party) Character(g, key, new Vector3(x, 0, z), 0, gChar);
            Character("U03F", "OgreMale", new Vector3(1, 0.62f, 32.0f), 180, gChar);

            // lighting, post, camera
            Lighting();
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.012f, 0.016f, 0.022f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 300f; cam.fieldOfView = 38f; cam.allowHDR = true;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var ctrl = camGo.AddComponent<StrategyCameraController>();
            ctrl.pivot = new Vector3(1, 0, 22); ctrl.yaw = 205f; ctrl.pitch = 50f; ctrl.distance = 22f;
            ctrl.minDistance = 0.8f; ctrl.maxDistance = 90f; ctrl.minPitch = 8f; ctrl.groundClearance = 0.3f;
            ctrl.groundMask = 1 << FloorLayer;
            ctrl.panBounds = new Bounds(new Vector3(1, 0, 18), new Vector3(36, 0, 56));
            ctrl.views = new[]
            {
                new CameraView { name = "Strategiczny", distance = 40f, pitch = 60f, fieldOfView = 38f },
                new CameraView { name = "Taktyczny", distance = 16f, pitch = 46f, fieldOfView = 38f },
                new CameraView { name = "Bliski", distance = 4.2f, pitch = 16f, fieldOfView = 36f },
            };
            var cut = camGo.AddComponent<WallCutaway>();
            var hud = camGo.AddComponent<DungeonDemoHud>();
            hud.cameraController = ctrl; hud.cutaway = cut;
            hud.spots = new[]
            {
                new DungeonDemoHud.Spot { name = "Wejście (portal)", pivot = new Vector3(0, 0, -2), yaw = 20 },
                new DungeonDemoHud.Spot { name = "Hala wejściowa", pivot = new Vector3(0, 0, 3), yaw = 200 },
                new DungeonDemoHud.Spot { name = "Korytarz krypty", pivot = new Vector3(1, 0, 14), yaw = 160 },
                new DungeonDemoHud.Spot { name = "Komnata boczna", pivot = new Vector3(8, 0, 15), yaw = 230 },
                new DungeonDemoHud.Spot { name = "Komnata bossa", pivot = new Vector3(1, 0, 28), yaw = 205 },
            };

            Directory.CreateDirectory(Path.GetDirectoryName(Scene));
            EditorSceneManager.SaveScene(scene, Scene);
            var list = EditorBuildSettings.scenes.ToList();
            if (list.All(s => s.path != Scene)) { list.Add(new EditorBuildSettingsScene(Scene, true)); EditorBuildSettings.scenes = list.ToArray(); }
            int mods = Object.FindObjectsByType<DungeonModule>().Length;
            int lights = Object.FindObjectsByType<Light>().Length;
            return $"demo: {Scene} modules={mods} lights={lights} cells={L.cells.Count}";
        }

        static void Mount(string id, Transform wall, Vector3 local)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(id), wall);
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.identity;
        }

        static void OpenDoor(Transform door, float angle)
        {
            foreach (var t in door.GetComponentsInChildren<Transform>())
            {
                if (t.name.EndsWith("_DoorL")) t.localRotation = Quaternion.Euler(0, angle, 0) * t.localRotation;
                if (t.name.EndsWith("_DoorR")) t.localRotation = Quaternion.Euler(0, -angle, 0) * t.localRotation;
            }
        }

        internal static void Character(string gen, string key, Vector3 pos, float yaw, Transform parent)
        {
            var path = $"Assets/DungeonSovereign/Prefabs/Characters/{gen}/PF_{gen}_{key}.prefab";
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (pf == null) { Debug.LogWarning("missing character " + path); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        }

        static string Pick(System.Random rng, params (string id, int w)[] opts)
        {
            int total = opts.Sum(o => o.w), r = rng.Next(total);
            foreach (var o in opts) { if (r < o.w) return o.id; r -= o.w; }
            return opts[0].id;
        }

        public static void Lighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.26f, 0.30f);
            RenderSettings.ambientEquatorColor = new Color(0.15f, 0.15f, 0.16f);
            RenderSettings.ambientGroundColor = new Color(0.07f, 0.06f, 0.055f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.025f, 0.035f, 0.048f); RenderSettings.fogDensity = 0.006f;
            RenderSettings.skybox = null;
            var moon = new GameObject("Moonlight (cool key)").AddComponent<Light>();
            moon.type = LightType.Directional; moon.color = new Color(0.66f, 0.74f, 0.9f); moon.intensity = 0.75f;
            moon.shadows = LightShadows.Soft; moon.shadowStrength = 0.8f;
            moon.transform.rotation = Quaternion.Euler(58f, -35f, 0f);
            var vol = new GameObject("Post (crypt grade)").AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, VolumePath); }
            foreach (var c in profile.components.ToList()) { profile.Remove(c.GetType()); Object.DestroyImmediate(c, true); }
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.0f); bloom.intensity.Override(0.9f); bloom.scatter.Override(0.68f);
            var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            var ca = profile.Add<ColorAdjustments>(true); ca.postExposure.Override(0.7f); ca.contrast.Override(14f); ca.saturation.Override(8f);
            var split = profile.Add<SplitToning>(true); split.shadows.Override(new Color(0.44f, 0.5f, 0.56f)); split.highlights.Override(new Color(0.75f, 0.55f, 0.35f)); split.balance.Override(-5f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.24f); vig.smoothness.Override(0.5f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            vol.sharedProfile = profile;
        }
    }
}
