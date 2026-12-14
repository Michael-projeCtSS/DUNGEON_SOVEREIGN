using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect.View;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// CP027 · U09_Necropolis_World: one connected, walkable necropolis built from the four U09 location scenes plus new rooms.
/// North = +Z. Plaza (y 0) → royal stair → gate terrace (9.6) → GREAT HALL (new, 9.6, z 35–111, pier nave, balconies, king
/// statues) → west portal → OSSUARIUM wing (new, down to 4.8) / north loggia stair → BRIDGE OF MOURNERS (scene, offset
/// 0,4.8,140) → closed gate → PRZEDSIONEK (new) → SANKTUARIUM (new rib dome, seal) → ROYAL OSSUARY ROTUNDA = Krypta Pana Kości
/// (scene, 0,4.8,426.7) → east portal, corridor → THRONE OF ETERNAL WINTER (scene, 102,4.8,426.7, yaw 90).
/// Rooms carry the layout's display names, so ExpeditionRules locks drive the real gates. One NavMesh baked with gates open;
/// closed gates carve it at runtime. Per-room fog/ambient (NecropolisWorld) and local post volumes.
public static class U09Necropolis
{
    const string Dun = "Assets/DungeonSovereign/Scenes/Dungeon/";
    const string NK = "Assets/DungeonSovereign/Prefabs/Environment/NecroKit/PF_NK_";
    const string Mon = "Assets/DungeonSovereign/Prefabs/Environment/Monumental/PF_U08_";
    const string Gen = "Assets/DungeonSovereign/Art/Environment/NecroKit/Generated/";
    const string Mats = "Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/";
    public const string ScenePath = Dun + "U09_Necropolis_World.unity";
    const float H = 9.6f, L = 4.8f;
    static Transform tHall, tOss, tPrz, tSan, tCon, tLights, tVfx, tRooms;
    static Material stone, dark;
    static readonly StringBuilder log = new();

    static GameObject Put(string path, Vector3 pos, float yaw, Transform parent, Vector3? scale = null)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (a == null) { log.AppendLine("missing " + path); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(a, parent);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0) * g.transform.rotation;
        if (scale.HasValue) g.transform.localScale = Vector3.Scale(g.transform.localScale, scale.Value);
        return g;
    }

    static GameObject Block(string name, Vector3 min, Vector3 max, Material m, Transform parent)
    {
        Vector3 s = max - min;
        string key = $"Block_{s.x:0.##}x{s.y:0.##}x{s.z:0.##}".Replace(',', '.');
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + key + ".asset");
        if (mesh == null)
        {
            mesh = new Mesh { name = key };
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
            void Face(Vector3 o, Vector3 a, Vector3 b, Vector3 nn)
            {
                int i = v.Count;
                v.AddRange(new[] { o, o + a, o + a + b, o + b });
                float la = a.magnitude / 4f, lb = b.magnitude / 4f;
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(la, 0), new Vector2(la, lb), new Vector2(0, lb) });
                n.AddRange(new[] { nn, nn, nn, nn });
                t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            Vector3 h = s / 2, X = new(s.x, 0, 0), Y = new(0, s.y, 0), Z = new(0, 0, s.z);
            Face(-h, X, Y, Vector3.back); Face(new Vector3(h.x, -h.y, h.z), -X, Y, Vector3.forward);
            Face(new Vector3(-h.x, -h.y, h.z), -Z, Y, Vector3.left); Face(new Vector3(h.x, -h.y, -h.z), Z, Y, Vector3.right);
            Face(new Vector3(-h.x, h.y, -h.z), X, Z, Vector3.up); Face(new Vector3(-h.x, -h.y, h.z), X, -Z, Vector3.down);
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetNormals(n); mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Gen + key + ".asset");
        }
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = (min + max) / 2;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        g.AddComponent<BoxCollider>();
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        return g;
    }

    /// A polygonal floor slab (top at c.y, 0.4 m thick) for round rooms: square kit tiles would poke out of the wall ring.
    static GameObject Disc(string name, Vector3 c, float r, int sides, Material m, Transform parent)
    {
        string key = $"Disc_{r:0.#}_{sides}".Replace(',', '.');
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + key + ".asset");
        if (mesh == null)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float rr = r / Mathf.Cos(Mathf.PI / sides);
            v.Add(Vector3.zero); uv.Add(Vector2.zero);
            for (int i = 0; i <= sides; i++) { float a = (i + 0.5f) * Mathf.PI * 2 / sides; var p = new Vector3(Mathf.Sin(a) * rr, 0, Mathf.Cos(a) * rr); v.Add(p); uv.Add(new Vector2(p.x, p.z) / 4f); }
            for (int i = 1; i <= sides; i++) { tri.Add(0); tri.Add(i); tri.Add(i + 1); }
            int top = v.Count;
            for (int i = 0; i <= sides; i++) { var p = v[i + 1]; v.Add(p); v.Add(p - Vector3.up * 0.4f); float u = i * rr * 2 * Mathf.PI / sides / 4f; uv.Add(new Vector2(u, 0.1f)); uv.Add(new Vector2(u, 0)); }
            for (int i = 0; i < sides; i++) { int a = top + i * 2; tri.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
            mesh = new Mesh { name = key }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Gen + key + ".asset");
        }
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = c;
        g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m;
        g.AddComponent<MeshCollider>().sharedMesh = mesh;
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
        return g;
    }

    static Light Lamp(string n, Vector3 pos, float i, float range, Color c, Transform p, bool shadows = false)
    {
        var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(p, false);
        l.type = LightType.Point; l.transform.position = pos; l.intensity = i; l.range = range; l.color = c;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None; return l;
    }

    static void Vfx(string prefab, Vector3 at, float scale)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/VFX/" + prefab + ".prefab");
        if (a == null) { log.AppendLine("missing vfx " + prefab); return; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(a, tVfx); g.transform.position = at; g.transform.localScale = Vector3.one * scale;
    }

    static readonly Color Soul = new(0.42f, 0.74f, 1f), Ember = new(1f, 0.62f, 0.32f), Violet = new(0.66f, 0.45f, 1f);

    static void Brazier(Vector3 at, Transform p, float s = 1f)
    {
        Put(NK + "CrownBrazier.prefab", at, 0, p, Vector3.one * s);
        Vfx("PF_VFX_SOULFIRE", at + Vector3.up * 2.2f * s, 1.4f * s);
        Lamp("Brazier", at + Vector3.up * 2.9f * s, 30f * s, 14f * s, Soul, tLights);
    }

    // ------------------------------------------------------------------ scene merging
    static Transform Merge(string scene, string group, Vector3 offset, float yaw, params string[] dropRoots)
    {
        var world = SceneManager.GetActiveScene();
        var s = EditorSceneManager.OpenScene(Dun + scene + ".unity", OpenSceneMode.Additive);
        var g = new GameObject(group).transform;
        SceneManager.MoveGameObjectToScene(g.gameObject, world);
        foreach (var r in s.GetRootGameObjects())
        {
            if (dropRoots.Any(d => r.name.EndsWith(d))) { Object.DestroyImmediate(r); continue; }
            SceneManager.MoveGameObjectToScene(r, world);
            r.transform.SetParent(g, true);
        }
        EditorSceneManager.CloseScene(s, true);
        g.SetPositionAndRotation(offset, Quaternion.Euler(0, yaw, 0));
        return g;
    }

    static void Drop(Transform root, System.Func<Transform, bool> match)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t != root && match(t)).ToList())
            if (t) Object.DestroyImmediate(t.gameObject);
    }

    /// A global post volume of a merged scene becomes a local one around its room.
    static void LocalVolume(Transform group, Vector3 center, Vector3 size)
    {
        foreach (var v in group.GetComponentsInChildren<Volume>(true))
        {
            v.isGlobal = false; v.blendDistance = 8f;
            var bc = v.gameObject.GetComponent<BoxCollider>(); if (!bc) bc = v.gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = v.transform.InverseTransformPoint(center);
            var ls = v.transform.lossyScale;
            bc.size = Quaternion.Inverse(v.transform.rotation) * size;
            bc.size = new Vector3(Mathf.Abs(bc.size.x / ls.x), Mathf.Abs(bc.size.y / ls.y), Mathf.Abs(bc.size.z / ls.z));
        }
    }

    // ------------------------------------------------------------------ build
    public static string Build(bool render)
    {
        log.Clear();

        BuildScene();

        var nav = BakeAndVerify();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
        if (render) log.AppendLine(Render());
        return nav + "\n" + log;
    }

    static void BuildScene()
    {
        var world = EditorSceneManager.OpenScene(Dun + "U09_GateOfFallenKings.unity", OpenSceneMode.Single);
        EditorSceneManager.SaveScene(world, ScenePath, false);   // a new scene based on the gate's lighting and roots
        world = SceneManager.GetActiveScene();
        stone = AssetDatabase.LoadAssetAtPath<Material>(Mats + "M_NK_Stone.mat") ;
        dark = AssetDatabase.LoadAssetAtPath<Material>(Mats + "M_NK_FloorDark.mat");
        if (stone == null) stone = dark;
        log.AppendLine($"materials stone {stone?.name} dark {dark?.name}");

        foreach (var r in world.GetRootGameObjects()) if (r.name == "Gate_NavMesh") Object.DestroyImmediate(r);
        var gateGroup = new GameObject("W_Gate").transform;
        foreach (var r in world.GetRootGameObjects()) if (r.transform != gateGroup) r.transform.SetParent(gateGroup, true);
        Drop(gateGroup, t => t.name == "Facade_Mass");
        foreach (var c in gateGroup.GetComponentsInChildren<Collider>(true).Where(c => c.name == "Abyss_Floor")) Object.DestroyImmediate(c);

        var bridge = Merge("U09_BridgeOfMourners", "W_Bridge", new Vector3(0, L, 140), 0, "_NavMesh");
        Drop(bridge, t => t.name == "Abyss_Floor" || t.name.StartsWith("Mist_"));
        // the bridge scene's distant city silhouette stood where the new rooms are now built
        Physics.SyncTransforms();
        Drop(bridge, t => t.parent && t.parent.name == "Bridge_Distant" && t.GetComponentsInChildren<Renderer>().Any(r => r.bounds.max.z > 317f && Mathf.Abs(r.bounds.center.x) < 140f));
        var rot = Merge("U09_RoyalOssuaryRotunda", "W_Krypta", new Vector3(0, L, 426.7f), 0, "_NavMesh");
        var throne = Merge("U09_ThroneOfEternalWinter_DSM", "W_Throne", new Vector3(102, L, 426.7f), 90, "_NavMesh");
        Drop(throne, t => t.GetComponent<Animator>() && PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) is { } src && src.name.Contains("DSM"));

        // one moon: the gate's directional light
        bool first = true;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Where(l => l.type == LightType.Directional).OrderBy(l => l.transform.IsChildOf(gateGroup) ? 0 : 1))
        { if (first && l.transform.IsChildOf(gateGroup)) { first = false; continue; } l.gameObject.SetActive(false); }
        LocalVolume(bridge, new Vector3(0, 20, 228), new Vector3(60, 80, 200));
        LocalVolume(rot, new Vector3(0, 15, 426.7f), new Vector3(50, 40, 60));
        LocalVolume(throne, new Vector3(98, 20, 426.7f), new Vector3(140, 60, 92));

        tHall = new GameObject("W_GreatHall").transform; tOss = new GameObject("W_Ossuarium").transform;
        tPrz = new GameObject("W_Przedsionek").transform; tSan = new GameObject("W_Sanktuarium").transform;
        tCon = new GameObject("W_Connectors").transform; tLights = new GameObject("W_Lights").transform; tVfx = new GameObject("W_VFX").transform;
        tRooms = new GameObject("W_Rooms").transform;

        var abyss = Block("Abyss_FloorNorth", new Vector3(-400, -66, 360), new Vector3(400, -64, 900), dark, gateGroup);
        Object.DestroyImmediate(abyss.GetComponent<Collider>());
        GreatHall();
        Ossuarium();
        Przedsionek();
        Sanktuarium();
        Connectors(rot);
        WorldComponent(gateGroup, bridge, rot, throne);
        Gameplay();
    }

    /// The playable layer: camera (2.5D, fader), party runner with the combat view, director.
    static void Gameplay()
    {
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) Object.DestroyImmediate(c.gameObject);
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>(); camGo.AddComponent<AudioListener>();
        cam.fieldOfView = 40; cam.nearClipPlane = 0.3f; cam.farClipPlane = 1200;
        var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var fader = camGo.AddComponent<DungeonSovereign.Cameras.OcclusionFader>();
        fader.roots = new[] { "W_Gate", "W_Bridge", "W_Krypta", "W_Throne", "W_GreatHall", "W_Ossuarium", "W_Przedsionek", "W_Sanktuarium", "W_Connectors", "W_Gates" }
            .Select(n => GameObject.Find(n)?.transform).Where(t => t).ToArray();
        var g = new GameObject("W_Gameplay");
        var runner = g.AddComponent<PartyRunner>();
        runner.catalog = AssetDatabase.LoadAssetAtPath<DungeonSovereign.Architect.ArchitectCatalog>("Assets/DungeonSovereign/Data/Architect/ArchitectCatalog.asset");
        runner.prefabs = AssetDatabase.LoadAssetAtPath<ArchitectPrefabs>("Assets/DungeonSovereign/Data/Architect/ArchitectPrefabs.asset");
        runner.heroPrefabs = (string[])PartyRunner.SliceHeroes.Clone();
        runner.legTimeout = 120f;
        runner.encounter = g.AddComponent<EncounterView>();
        var dir = g.AddComponent<NecropolisDirector>();
        dir.runner = runner; dir.world = Object.FindAnyObjectByType<NecropolisWorld>(); dir.fader = fader; dir.cam = cam;
        log.AppendLine($"gameplay: catalog {(runner.catalog ? "ok" : "MISSING")} prefabs {(runner.prefabs ? "ok" : "MISSING")} fader roots {fader.roots.Length}");
    }

    // ------------------------------------------------------------------ Great Hall (y 9.6, x ±16.6, z 35–111)
    static void GreatHall()
    {
        var t = tHall;
        Block("Hall_Foundation", new Vector3(-20, -40, 35.2f), new Vector3(20, H - 0.02f, 112), dark, t);
        for (int x = -12; x <= 12; x += 8) for (int z = 39; z <= 107; z += 8) Put(NK + "Floor8.prefab", new Vector3(x, H, z), 0, t);
        Put(NK + "FloorEmblem.prefab", new Vector3(0, H + 0.03f, 75), 0, t, new Vector3(0.8f, 1, 0.8f));
        // side walls: tall solid bays, a west portal to the ossuarium wing at z 95
        for (int z = 39; z <= 107; z += 8)
        {
            Put(NK + (z == 95 ? "WallPortal.prefab" : "WallSolidTall.prefab"), new Vector3(-16.6f, H, z), 270, t);
            if (z == 95) Put(NK + "WallWindow.prefab", new Vector3(-16.6f, H + 12, z), 270, t);
            Put(NK + (z % 16 == 7 ? "WallSolidTall.prefab" : "WallSolidTall.prefab"), new Vector3(16.6f, H, z), 90, t);
        }
        for (int z = 35; z <= 111; z += 8) { Put(NK + "Pier24.prefab", new Vector3(-16.2f, H, z), 90, t); Put(NK + "Pier24.prefab", new Vector3(16.2f, H, z), 270, t); }
        // nave piers carrying the vaults (cover and line-of-sight blockers in fights)
        foreach (int z in new[] { 51, 67, 83, 99 }) { Put(NK + "Pier24.prefab", new Vector3(-8.6f, H, z), 90, t); Put(NK + "Pier24.prefab", new Vector3(8.6f, H, z), 270, t); }
        // vaults and roof mass (hidden over the fight by the occlusion fader)
        foreach (int z in new[] { 43, 59, 75, 91, 107 }) Put(NK + "Vault16.prefab", new Vector3(0, H + 24, z), 0, t);
        Block("Hall_AisleRoofW", new Vector3(-17.4f, H + 24, 35.2f), new Vector3(-8.3f, H + 25.2f, 111), stone, t);
        Block("Hall_AisleRoofE", new Vector3(8.3f, H + 24, 35.2f), new Vector3(17.4f, H + 25.2f, 111), stone, t);
        Block("Hall_RoofCap", new Vector3(-17.4f, H + 36, 35.2f), new Vector3(17.4f, H + 42, 111), stone, t);
        // the old facade mass, now hollow: flanking masses beside the hall
        Block("Facade_MassW", new Vector3(-41.6f, H, 35.2f), new Vector3(-17.4f, 51.6f, 78), stone, t);
        Block("Facade_MassE", new Vector3(17.4f, H, 35.2f), new Vector3(41.6f, 51.6f, 78), stone, t);
        // balconies on both sides at +12 m (a gallery level the heroes see from below)
        foreach (int z in new[] { 47, 63, 79, 103 }) { Put(NK + "Gallery8.prefab", new Vector3(-14.2f, H + 12, z), 90, t); Put(NK + "Gallery8.prefab", new Vector3(14.2f, H + 12, z), 270, t); }
        // fallen kings in the aisles, braziers and banners along the nave
        foreach (int z in new[] { 59, 91 }) { Put(Mon + "KingStatue_v1.prefab", new Vector3(-12.6f, H, z), 90, t); Put(Mon + "KingStatue_v1.prefab", new Vector3(12.6f, H, z), 270, t); }
        foreach (int z in new[] { 43, 75, 107 }) { Brazier(new Vector3(-5.2f, H, z), t); Brazier(new Vector3(5.2f, H, z), t); }
        foreach (int z in new[] { 51, 67, 83, 99 }) { Put(NK + "Banner.prefab", new Vector3(-7.4f, H + 14, z), 90, t); Put(NK + "Banner.prefab", new Vector3(7.4f, H + 14, z), 270, t); }
        Lamp("Hall_Fill", new Vector3(0, H + 16, 60), 18f, 40f, new Color(0.55f, 0.65f, 0.85f), tLights);
        Lamp("Hall_Fill2", new Vector3(0, H + 16, 96), 18f, 40f, new Color(0.55f, 0.65f, 0.85f), tLights);
        // north: open loggia to the bridge, royal stair down to the bridge terrace (9.6 → 4.8)
        Put(NK + "WallSolidTall.prefab", new Vector3(-13f, H, 111.6f), 0, t); Put(NK + "WallSolidTall.prefab", new Vector3(13f, H, 111.6f), 0, t);
        Put(NK + "Stairs16.prefab", new Vector3(0, L, 117.5f), 0, t);
        Block("Hall_StairLanding", new Vector3(-9, L - 0.3f, 122.5f), new Vector3(9, L, 125), stone, t);
        Block("Hall_StairFoundation", new Vector3(-9.5f, -40, 111.5f), new Vector3(9.5f, L - 0.3f, 125), dark, t);
        Put(Mon + "GD3Mourner_v1.prefab", new Vector3(-10.8f, L, 123.5f), 180, t); Put(Mon + "GD3Mourner_v1.prefab", new Vector3(10.8f, L, 123.5f), 180, t);
    }

    // ------------------------------------------------------------------ Ossuarium wing (x −74..−34, z 79..111, y 4.8)
    static void Ossuarium()
    {
        var t = tOss;
        Block("Oss_Foundation", new Vector3(-75, -40, 78), new Vector3(-17, L - 0.02f, 112), dark, t);
        for (int x = -70; x <= -38; x += 8) for (int z = 83; z <= 107; z += 8) Put(NK + "Floor8.prefab", new Vector3(x, L, z), 0, t);
        // corridor from the hall's west portal (y 9.6), landing, stair down westwards into the room
        Block("Oss_Podium", new Vector3(-34, L, 91), new Vector3(-16.9f, H - 0.02f, 99), stone, t);
        foreach (int x in new[] { -30, -22 }) Put(NK + "Floor8.prefab", new Vector3(x, H, 95), 0, t);
        foreach (int x in new[] { -30, -22 }) { Put(NK + "WallSolid.prefab", new Vector3(x, H, 90.4f), 180, t); Put(NK + "WallSolid.prefab", new Vector3(x, H, 99.6f), 0, t); }
        Block("Oss_CorridorRoof", new Vector3(-34, H + 12, 90), new Vector3(-17, H + 13, 100), stone, t);
        Put(NK + "Stairs8.prefab", new Vector3(-39.5f, L, 95), 270, t);   // ramp top meets the podium edge (x −34)
        Block("Oss_StairSideS", new Vector3(-45.4f, L, 89.4f), new Vector3(-34, H, 90.2f), stone, t);
        Block("Oss_StairSideN", new Vector3(-45.4f, L, 99.8f), new Vector3(-34, H, 100.6f), stone, t);
        // walls: niche walls of skulls (west, north, south), east wall with the corridor opening
        for (int z = 83; z <= 107; z += 8) Put(NK + "WallNiche.prefab", new Vector3(-74.6f, L, z), 270, t);
        for (int x = -70; x <= -38; x += 8) { Put(NK + "WallNiche.prefab", new Vector3(x, L, 111.6f), 0, t); Put(NK + "WallNiche.prefab", new Vector3(x, L, 78.4f), 180, t); }
        Put(NK + "WallNiche.prefab", new Vector3(-33.4f, L, 83), 90, t); Put(NK + "WallNiche.prefab", new Vector3(-33.4f, L, 107), 90, t);
        Block("Oss_EastFillS", new Vector3(-34.2f, L, 87), new Vector3(-33, L + 12, 89.4f), stone, t);
        Block("Oss_EastFillN", new Vector3(-34.2f, L, 100.6f), new Vector3(-33, L + 12, 103), stone, t);
        Block("Oss_EastLintel", new Vector3(-34.2f, H + 6, 89.4f), new Vector3(-33, L + 12, 100.6f), stone, t);
        foreach (int x in new[] { -66, -50 }) foreach (float z in new[] { 87.5f, 103.5f }) Put(NK + "Vault16.prefab", new Vector3(x, L + 12, z), 0, t);
        Block("Oss_RoofCap", new Vector3(-75, L + 24, 78), new Vector3(-33, L + 26, 112), stone, t);
        // the necromancer's circle: altar, soul crystal, sarcophagi rows, runes
        var c = new Vector3(-58, L, 95);
        Put(Mon + "GD4Altar_v1.prefab", c + new Vector3(-10, 0, 0), 90, t);
        Put(Mon + "GD4SoulCrystal_v1.prefab", c + new Vector3(-13.5f, 0, 0), 0, t, Vector3.one * 0.7f);
        foreach (int z in new[] { -12, 12 }) foreach (int x in new[] { -12, -4, 4, 12 }) Put(Mon + "GD4Sarcophagus_v1.prefab", c + new Vector3(x, 0, z), z < 0 ? 0 : 180, t);
        foreach (int z in new[] { -8, 8 }) Put(Mon + "GD3SoulBrazier_v1.prefab", c + new Vector3(-6, 0, z), 0, t);
        Vfx("PF_VFX_RUNES", c + Vector3.up * 0.1f, 2.2f); Vfx("PF_VFX_NECROMANCY", c + new Vector3(-12, 1, 0), 1.6f); Vfx("PF_VFX_MIST", c, 2.5f);
        Lamp("Oss_Circle", c + Vector3.up * 6, 26f, 26f, Violet, tLights, true);
        Lamp("Oss_Altar", c + new Vector3(-12, 4, 0), 20f, 14f, new Color(0.5f, 1f, 0.7f), tLights);
        Lamp("Oss_Stair", new Vector3(-36, H + 4, 95), 14f, 16f, Ember, tLights);
    }

    // ------------------------------------------------------------------ Przedsionek krypty (x ±12, z 317..349, y 4.8)
    static void Przedsionek()
    {
        var t = tPrz;
        Block("Prz_Foundation", new Vector3(-13, -40, 316.8f), new Vector3(13, L - 0.02f, 350), dark, t);
        Block("Prz_Threshold", new Vector3(-6, L - 0.3f, 315.2f), new Vector3(6, L + 0.01f, 317.6f), stone, t);   // the bridge terrace ends at z 316
        for (int x = -8; x <= 8; x += 8) for (int z = 321; z <= 345; z += 8) Put(NK + "Floor8.prefab", new Vector3(x, L, z), 0, t);
        for (int z = 321; z <= 345; z += 8) { Put(NK + "WallArcade.prefab", new Vector3(-12.6f, L, z), 270, t); Put(NK + "WallArcade.prefab", new Vector3(12.6f, L, z), 90, t); }
        Put(NK + "WallSolid.prefab", new Vector3(-8, L, 349.6f), 0, t); Put(NK + "WallPortal.prefab", new Vector3(0, L, 349.6f), 0, t); Put(NK + "WallSolid.prefab", new Vector3(8, L, 349.6f), 0, t);
        Block("Prz_Roof", new Vector3(-13, L + 12, 316.8f), new Vector3(13, L + 13.5f, 350.4f), stone, t);
        foreach (int z in new[] { 325, 341 }) { Put(Mon + "GD3Mourner_v1.prefab", new Vector3(-9.6f, L, z), 90, t); Put(Mon + "GD3Mourner_v1.prefab", new Vector3(9.6f, L, z), 270, t); }
        Brazier(new Vector3(-4.5f, L, 333), t, 0.8f); Brazier(new Vector3(4.5f, L, 333), t, 0.8f);
        Vfx("PF_VFX_MIST", new Vector3(0, L, 333), 2f);
    }

    // ------------------------------------------------------------------ Sanktuarium pieczęci (rib dome, centre 0,4.8,374)
    static void Sanktuarium()
    {
        var t = tSan; var c = new Vector3(0, L, 374);
        Block("San_Foundation", new Vector3(-24, -40, 350), new Vector3(24, L - 0.02f, 397), dark, t);
        Disc("San_Floor", c, 22.2f, 16, stone, t);
        Put(NK + "FloorEmblem.prefab", c + Vector3.up * 0.03f, 0, t, new Vector3(0.9f, 1, 0.9f));
        for (int i = 0; i < 16; i++)
        {
            float a = i * 22.5f; var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
            string w = i == 0 || i == 8 ? "WallPortal.prefab" : i % 2 == 0 ? "WallWindow.prefab" : "WallNiche.prefab";
            Put(NK + w, c + d * 21.5f, a, t, new Vector3(1.06f, 1, 1));
            Put(NK + "WallSolid.prefab", c + d * 21.5f + Vector3.up * 12, a, t, new Vector3(1.06f, 0.5f, 1));
        }
        Put(NK + "RibDome44.prefab", c + Vector3.up * 18, 0, t);
        Put(Mon + "GD4SoulCrystal_v1.prefab", c, 0, t);
        for (int i = 0; i < 6; i++) { float a = 30 + i * 60; var d = Quaternion.Euler(0, a, 0) * Vector3.forward; Put(Mon + "GD3Mourner_v1.prefab", c + d * 14f, a + 180, t); }
        Vfx("PF_VFX_RUNES", c + Vector3.up * 0.1f, 3f); Vfx("PF_VFX_SOULFIRE", c + Vector3.up * 6, 2f);
        Lamp("San_Crystal", c + Vector3.up * 7, 40f, 30f, Soul, tLights, true);
        Lamp("San_Dome", c + Vector3.up * 18, 12f, 30f, new Color(0.6f, 0.7f, 0.95f), tLights);
    }

    // ------------------------------------------------------------------ connectors and gates
    static GameObject sealDoors, kingDoors, bridgeOpen, bridgeClosed, gateClosed, gateOpen;

    static void Connectors(Transform rot)
    {
        var t = tCon;
        // Przedsionek ↔ Sanktuarium (z 349.6..352.5) and Sanktuarium ↔ Krypta (z 395.5..400)
        foreach (var (z0, z1) in new[] { (349.5f, 353.2f), (395f, 400.5f) })
        {
            Block("Con_Floor", new Vector3(-4.2f, L - 0.25f, z0), new Vector3(4.2f, L + 0.02f, z1), stone, t);
            Block("Con_WallW", new Vector3(-5.2f, L, z0), new Vector3(-4.2f, L + 12, z1), stone, t);
            Block("Con_WallE", new Vector3(4.2f, L, z0), new Vector3(5.2f, L + 12, z1), stone, t);
        }
        // the crypt's east niche becomes a portal; corridor to the throne room (x 22..35.3)
        Drop(rot, x => x.name.StartsWith("PF_NK_WallNiche") && Vector3.Distance(x.position, new Vector3(22, L, 426.7f)) < 1.5f);
        Put(NK + "WallPortal.prefab", new Vector3(22, L, 426.7f), 90, rot);
        Block("Con_ThroneFloor", new Vector3(22, L - 0.25f, 422.4f), new Vector3(36.2f, L + 0.02f, 431), stone, t);
        Block("Con_ThroneFoundation", new Vector3(22, -40, 422.4f), new Vector3(36.2f, L - 0.25f, 431), dark, t);
        Block("Con_ThroneWallS", new Vector3(22.6f, L, 421.4f), new Vector3(35.4f, L + 12, 422.4f), stone, t);
        Block("Con_ThroneWallN", new Vector3(22.6f, L, 431), new Vector3(35.4f, L + 12, 432), stone, t);
        Block("Con_ThroneRoof", new Vector3(22.6f, L + 12, 421.4f), new Vector3(35.4f, L + 13, 432), stone, t);
        Lamp("Con_Throne", new Vector3(29, L + 5, 426.7f), 12f, 12f, Soul, tLights);

        // gates (closed objects inactive while baking: the NavMesh is baked open, closed gates carve it at runtime)
        var gatesRoot = new GameObject("W_Gates").transform;
        gateOpen = GameObject.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(x => x.name == "PF_U08_GothicGate_v1_Open").gameObject;
        // the open gate's mesh collider has a raised sill inside the passage: walkable passage, solid jambs instead
        foreach (var mc in gateOpen.GetComponentsInChildren<MeshCollider>()) mc.enabled = false;
        Block("Gate_JambW", new Vector3(-17.6f, H, 25), new Vector3(-7.4f, H + 24, 35), stone, gatesRoot).GetComponent<MeshRenderer>().enabled = false;
        Block("Gate_JambE", new Vector3(7.4f, H, 25), new Vector3(17.6f, H + 24, 35), stone, gatesRoot).GetComponent<MeshRenderer>().enabled = false;
        gateClosed = Put(Mon + "GothicGate_v1.prefab", gateOpen.transform.position, gateOpen.transform.eulerAngles.y, gatesRoot);
        gateClosed.transform.rotation = gateOpen.transform.rotation; gateClosed.transform.localScale = gateOpen.transform.lossyScale;
        bridgeClosed = GameObject.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(x => x.name == "PF_U08_GothicGate_v1" && x.position.z > 300)?.gameObject;
        if (bridgeClosed)
        {
            bridgeOpen = Put(Mon + "GothicGate_v1_Open.prefab", bridgeClosed.transform.position, 0, gatesRoot);
            bridgeOpen.transform.rotation = bridgeClosed.transform.rotation; bridgeOpen.transform.localScale = bridgeClosed.transform.lossyScale;
            foreach (var mc in bridgeOpen.GetComponentsInChildren<MeshCollider>()) mc.enabled = false;
            var bb = bridgeOpen.GetComponentInChildren<Renderer>().bounds; foreach (var r in bridgeOpen.GetComponentsInChildren<Renderer>()) bb.Encapsulate(r.bounds);
            float half = 7.4f * bb.size.x / 35.2f, z = bridgeOpen.transform.position.z, y = bb.min.y;
            Block("Bridge_JambW", new Vector3(bb.min.x, y, z - 2), new Vector3(-half, y + 20, z + 2), stone, gatesRoot).GetComponent<MeshRenderer>().enabled = false;
            Block("Bridge_JambE", new Vector3(half, y, z - 2), new Vector3(bb.max.x, y + 20, z + 2), stone, gatesRoot).GetComponent<MeshRenderer>().enabled = false;
            log.AppendLine($"bridge gate bounds {bb.min:F1}..{bb.max:F1} opening ±{half:F1}");
        }
        else log.AppendLine("bridge gate not found");
        sealDoors = Put(Mon + "GothicGate_v1_Doors.prefab", new Vector3(0, L, 397.6f), 0, gatesRoot, new Vector3(1.5f, 1, 1));
        kingDoors = Put(Mon + "GothicGate_v1_Doors.prefab", new Vector3(28.5f, L, 426.7f), 90, gatesRoot, new Vector3(1.5f, 1, 1));
        foreach (var g in new[] { gateClosed, bridgeClosed, sealDoors, kingDoors }) if (g) g.SetActive(false);
    }

    static NavMeshObstacle Obstacle(string name, Vector3 c, Vector3 size, float yaw)
    {
        var o = new GameObject(name).AddComponent<NavMeshObstacle>();
        o.transform.SetPositionAndRotation(c, Quaternion.Euler(0, yaw, 0));
        o.shape = NavMeshObstacleShape.Box; o.size = size; o.carving = true; o.carveOnlyStationary = false;
        o.transform.SetParent(GameObject.Find("W_Gates").transform, true);
        return o;
    }

    static Transform Anchor(string name, Vector3 at, Vector3? encounter = null)
    {
        var a = new GameObject("Room_" + name).transform; a.SetParent(tRooms, false); a.position = at;
        if (encounter.HasValue) { var e = new GameObject("Encounter").transform; e.SetParent(a, false); e.position = encounter.Value; }
        return a;
    }

    static void WorldComponent(Transform gate, Transform bridge, Transform rot, Transform throne)
    {
        var w = new GameObject("W_Necropolis").AddComponent<NecropolisWorld>();
        NecropolisWorld.Room R(string n, Vector3 at, Vector3 size, Color fog, float dens, Color amb, Vector3? enc = null, float arena = 18f, params Transform[] content)
        {
            var a = Anchor(n, at, enc);
            return new NecropolisWorld.Room { name = n, anchor = a, encounter = enc.HasValue ? a.GetChild(0) : null, size = size, fog = fog, fogDensity = dens, ambient = amb, arena = arena,
                content = content.Where(c => c).Select(c => c.gameObject).ToArray() };
        }
        Color outsideFog = RenderSettings.fogColor; float outsideDens = RenderSettings.fogDensity; Color outsideAmb = RenderSettings.ambientSkyColor;
        w.rooms.Add(R("Plac nekropolii", new Vector3(0, 0, -32), new Vector3(80, 60, 52), outsideFog, outsideDens, outsideAmb));
        w.rooms.Add(R("Brama nekropolii", new Vector3(0, 5, 14), new Vector3(90, 60, 44), outsideFog, outsideDens, outsideAmb));
        w.rooms.Add(R("Wielka Hala", new Vector3(0, H, 73), new Vector3(34, 40, 77), new Color(0.1f, 0.12f, 0.17f), 0.006f, new Color(0.26f, 0.29f, 0.37f), new Vector3(0, H, 79), 15f, tHall));
        w.rooms.Add(R("Schody w głąb", new Vector3(0, 7, 118), new Vector3(20, 24, 13), new Color(0.2f, 0.25f, 0.34f), 0.005f, outsideAmb));
        w.rooms.Add(R("Most nad otchłanią", new Vector3(0, L, 220), new Vector3(60, 80, 192), outsideFog, outsideDens, outsideAmb, new Vector3(0, L, 212), 14f, bridge));
        w.rooms.Add(R("Ossuarium", new Vector3(-50, L, 95), new Vector3(50, 30, 34), new Color(0.1f, 0.08f, 0.13f), 0.009f, new Color(0.24f, 0.2f, 0.3f), new Vector3(-56, L, 95), 13f, tOss));
        w.rooms.Add(R("Przedsionek krypty", new Vector3(0, L, 333), new Vector3(26, 24, 33), new Color(0.08f, 0.1f, 0.14f), 0.008f, new Color(0.2f, 0.23f, 0.3f), null, 18f, tPrz));
        w.rooms.Add(R("Sanktuarium pieczęci", new Vector3(0, L, 374), new Vector3(46, 40, 44), new Color(0.08f, 0.12f, 0.18f), 0.007f, new Color(0.22f, 0.28f, 0.38f), new Vector3(0, L, 362), 16f, tSan));
        w.rooms.Add(R("Krypta Pana Kości", new Vector3(0, L, 426.7f), new Vector3(48, 40, 56), new Color(0.07f, 0.09f, 0.13f), 0.008f, new Color(0.2f, 0.24f, 0.32f), new Vector3(0, L, 424), 17f, rot));
        w.rooms.Add(R("Sala Tronowa", new Vector3(98, L, 426.7f), new Vector3(138, 60, 92), new Color(0.07f, 0.1f, 0.15f), 0.0055f, new Color(0.22f, 0.27f, 0.36f), new Vector3(102, L, 426.7f), 20f, throne));

        var g = GameObject.Find("W_Gates").transform;
        w.gates.Add(new NecropolisWorld.Gate { roomA = "Brama nekropolii", roomB = "Wielka Hala", closed = gateClosed, open = gateOpen, obstacle = Obstacle("Obstacle_Gate", gateOpen.transform.position + new Vector3(0, 4, 0.5f), new Vector3(16, 8, 3), 0) });
        if (bridgeClosed) w.gates.Add(new NecropolisWorld.Gate { roomA = "Most nad otchłanią", roomB = "Przedsionek krypty", closed = bridgeClosed, open = bridgeOpen, obstacle = Obstacle("Obstacle_Bridge", bridgeClosed.transform.position + Vector3.up * 4, new Vector3(16, 8, 3), 0) });
        w.gates.Add(new NecropolisWorld.Gate { roomA = "Sanktuarium pieczęci", roomB = "Krypta Pana Kości", closed = sealDoors, obstacle = Obstacle("Obstacle_Seal", new Vector3(0, L + 3, 397.6f), new Vector3(9, 6, 2), 0) });
        w.gates.Add(new NecropolisWorld.Gate { roomA = "Krypta Pana Kości", roomB = "Sala Tronowa", closed = kingDoors, obstacle = Obstacle("Obstacle_King", new Vector3(28.5f, L + 3, 426.7f), new Vector3(9, 6, 2), 90) });
        foreach (var o in g.GetComponentsInChildren<NavMeshObstacle>(true)) o.enabled = false;

        const string Cre = "Characters/Creatures/PF_U09_CRE_";
        void S(string id, string path, float scale = 1f)
            => w.skins.Add(new NecropolisWorld.Skin { id = id, prefab = path, scale = scale, asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/DungeonSovereign/Prefabs/{path}.prefab") });
        S("skeleton_warrior", Cre + "SKEL_SWORD"); S("skeleton_archer", Cre + "SKEL_ARCHER"); S("skeleton_guard", Cre + "UNDEAD_GUARD");
        S("necromancer", Cre + "NECROMANCER"); S("ghoul", Cre + "GHOUL"); S("plague_ghoul", Cre + "GHOUL", 1.1f); S("mutated_ghoul", Cre + "STITCHED_BRUTE");
        S("shade_assassin", Cre + "ARMORED_ELITE"); S("bone_lord", Cre + "FROST_KNIGHT", 1.45f); S("death_king", "Characters/Unique/PF_U09_DSM_Armed", 1f);
        log.AppendLine("skins: " + string.Join(", ", w.skins.Select(s => $"{s.id}={(s.asset ? "ok" : "MISSING")}")));
        w.heroStart = Anchor("HeroStart", new Vector3(0, 0, -46));
    }

    // ------------------------------------------------------------------ NavMesh
    static string BakeAndVerify()
    {
        var s = new GameObject("W_NavMesh").AddComponent<NavMeshSurface>();
        s.collectObjects = CollectObjects.All; s.useGeometry = NavMeshCollectGeometry.PhysicsColliders; s.agentTypeID = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        s.BuildNavMesh();
        string path = Dun + "U09_Necropolis_World_NavMesh.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(s.navMeshData, path);
        var sb = new StringBuilder($"navmesh baked in {sw.ElapsedMilliseconds} ms\n");
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        var start = w.heroStart.position;
        foreach (var r in w.rooms)
        {
            var target = r.encounter ? r.encounter.position : r.anchor.position;
            bool okA = NavMesh.SamplePosition(start, out var a, 4, NavMesh.AllAreas), okB = NavMesh.SamplePosition(target, out var b, 4, NavMesh.AllAreas);
            var p = new NavMeshPath();
            bool ok = okA && okB && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, p);
            float len = 0; for (int i = 1; i < p.corners.Length; i++) len += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            sb.AppendLine($"  {r.name}: {(okB ? "" : "NO NAVMESH ")}{p.status} len {len:0} m end {(p.corners.Length > 0 ? p.corners[^1].ToString("F0") : "-")}");
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ renders
    public static string Render()
    {
        var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../reports/U09/unity/world_cp027"));
        Directory.CreateDirectory(dir);
        var go = new GameObject("RenderCam"); var cam = go.AddComponent<Camera>();
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cam.farClipPlane = 2000; cam.fieldOfView = 40;
        var shots = new (string n, Vector3 pos, Vector3 look)[]
        {
            ("overview_top", new Vector3(140, 420, 180), new Vector3(10, 0, 200)),
            ("hall_from_gate", new Vector3(0, 22, 30), new Vector3(0, 12, 90)),
            ("hall_top", new Vector3(30, 60, 50), new Vector3(0, 10, 80)),
            ("ossuarium_top", new Vector3(-30, 45, 70), new Vector3(-56, 5, 95)),
            ("sanktuarium_top", new Vector3(28, 46, 345), new Vector3(0, 5, 374)),
            ("route_krypta_throne", new Vector3(-20, 80, 370), new Vector3(50, 5, 426)),
        };
        // ceilings would hide the interiors from above: hide roofs for the top shots only
        var roofs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.bounds.min.y > 12 && r.bounds.size.y < 30 && r.bounds.center.z > 35).ToList();
        var sb = new StringBuilder();
        bool fog = RenderSettings.fog;
        foreach (var (n, pos, look) in shots)
        {
            bool top = n.Contains("top") || n.Contains("route");
            RenderSettings.fog = fog && !n.StartsWith("overview");
            foreach (var r in roofs) r.enabled = !top || r.bounds.min.y < look.y + 9.5f && !r.name.Contains("Roof");
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            var rt = new RenderTexture(2560, 1440, 24) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(2560, 1440, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 2560, 1440), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, n + ".jpg"), tex.EncodeToJPG(90));
            RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            sb.Append(n + " ");
        }
        foreach (var r in roofs) if (r) r.enabled = true;
        RenderSettings.fog = fog;
        Object.DestroyImmediate(go);
        return "renders: " + sb;
    }
}
