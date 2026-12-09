using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.AI.Navigation;

/// U09C · Gate of Fallen Kings (GD-ENV-001) from the Necropolis Kit + U08/U09 monuments.
/// Plan (Unity metres, +Z towards the gate): approach bridge over the abyss (z -104..-56, 6 decks on two arches) -> plaza (72 x 48 m,
/// crown braziers, banners) on a retaining podium -> two-flight royal stair 35 m wide (0 -> 4.8 -> 9.6 m) between podium wings ->
/// terrace (+9.6) -> facade at z 34: open gothic gate (U08 GothicGate x1.4, 35 x 25 m), two 37 m fallen-king statues (GD1 TRELLIS)
/// against the flanks, three facade tiers to +58 m, corner towers with spires, building mass behind.
/// Scale note: the board labels (statues 120 m, apex 220 m) are read as mood; the playable scale keeps statues at ~20 x hero height.
public static class U09Gate
{
    const string NK = "Assets/DungeonSovereign/Prefabs/Environment/NecroKit/PF_";
    const string Mon = "Assets/DungeonSovereign/Prefabs/Environment/Monumental/";
    const string Uni = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    const string Gen = "Assets/DungeonSovereign/Art/Environment/NecroKit/Generated/";
    const string Out = "../../reports/U09/unity/gate_v2";
    static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", Out));
    const float T = 9.6f;                       // terrace level
    static Transform tArch, tRoof, tProps, tLights, tVfx;
    static Material stoneMat;

    // ------------------------------------------------------------------ helpers
    static GameObject Put(string path, Vector3 pos, float yaw, Transform parent, Vector3? scale = null)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (a == null) { Debug.LogWarning("U09Gate: missing " + path); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(a, parent);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0) * g.transform.rotation;
        if (scale.HasValue) g.transform.localScale = Vector3.Scale(g.transform.localScale, scale.Value);
        return g;
    }

    static float YawFacing(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

    /// Solid masonry block with world-scaled UVs (4 m per UV unit, as the kit), saved as a mesh asset and reused per size.
    static GameObject Block(string name, Vector3 min, Vector3 max, Material m, Transform parent)
    {
        Vector3 s = max - min;
        string key = $"Block_{s.x:0.##}x{s.y:0.##}x{s.z:0.##}".Replace(',', '.');
        Directory.CreateDirectory(Gen);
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
            Vector3 h = s / 2, X = new Vector3(s.x, 0, 0), Y = new Vector3(0, s.y, 0), Z = new Vector3(0, 0, s.z);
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

    static Light Lamp(string n, LightType t, Vector3 pos, Vector3 euler, float i, float range, Color c, Transform p, float spot = 60f, bool shadows = false)
    {
        var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(p, false);
        l.type = t; l.transform.position = pos; l.transform.eulerAngles = euler; l.intensity = i; l.range = range; l.color = c;
        l.spotAngle = spot; l.innerSpotAngle = spot * 0.55f;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None; return l;
    }

    static void Vfx(string prefab, Vector3 at, float scale, Transform parent)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/VFX/" + prefab + ".prefab");
        if (a == null) return;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(a, parent); g.transform.position = at; g.transform.localScale = Vector3.one * scale;
    }


    /// Abyss: dark floor far below + two translucent mist sheets (a sea of cloud that hides pier feet and the colossi's bodies).
    static void Abyss(Vector3 centre, float size)
    {
        var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_NK_FloorDark.mat");
        Block("Abyss_Floor", centre + new Vector3(-size, -66f, -size), centre + new Vector3(size, -64f, size), dark, tArch);
        string mp = "Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_U09_Mist.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, mp);
        }
        m.SetColor("_BaseColor", new Color(0.27f, 0.3f, 0.35f, 0.5f)); EditorUtility.SetDirty(m);
        foreach (float y in new[] { -16f, -30f })
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Plane); q.name = "Mist_" + (int)y; Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(tArch, false); q.transform.position = centre + new Vector3(0, y, 0); q.transform.localScale = new Vector3(size / 5f, 1, size / 5f);
            q.GetComponent<Renderer>().sharedMaterial = m; q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static void CrownBrazier(Vector3 at, float s)
    {
        Put(NK + "NK_CrownBrazier.prefab", at, 0, tProps, Vector3.one * s);
        Vfx("PF_VFX_SOULFIRE", at + Vector3.up * 2.2f * s, 1.5f * s, tVfx);
        Lamp("CrownFire", LightType.Point, at + Vector3.up * 2.9f * s, Vector3.zero, 45f * s, 16f * s, new Color(0.4f, 0.72f, 1f), tLights);
    }

    static void BannerPole(Vector3 at, float h)
    {
        Block("BannerPole", at + new Vector3(-0.22f, 0, -0.22f), at + new Vector3(0.22f, h, 0.22f), AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_NK_Metal.mat"), tProps);
        Put(NK + "NK_Banner.prefab", at + new Vector3(0, h - 0.6f, -0.35f), 180, tProps, Vector3.one * 1.15f);
        Put(NK + "NK_Candles.prefab", at + new Vector3(0, 0, -0.9f), 0, tProps);
    }

    static string navInfo = "";
    public static string Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_NK_Stone.mat");
        var darkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_NK_FloorDark.mat");
        tArch = new GameObject("Gate_Architecture_NK").transform; tRoof = new GameObject("Gate_Roof_NK").transform;
        tProps = new GameObject("Gate_Props").transform; tLights = new GameObject("Gate_Lights").transform; tVfx = new GameObject("Gate_VFX").transform;

        // ---------------- approach bridge over the abyss
        for (int i = 0; i < 6; i++) Put(NK + "NK_BridgeDeck8.prefab", new Vector3(0, 0, -60f - 8f * i), 0, tArch);
        foreach (float z in new[] { -58f, -80f, -102f }) Put(NK + "NK_BridgePier.prefab", new Vector3(0, -1.2f, z), 90, tArch);
        foreach (float z in new[] { -69f, -91f }) Put(NK + "NK_BridgeArch16.prefab", new Vector3(0, 0, z), 90, tArch, new Vector3(1, 1, 1.1f));

        // ---------------- plaza on its retaining podium
        for (int ix = -4; ix <= 4; ix++) for (int iz = 0; iz < 6; iz++) Put(NK + "NK_Floor8.prefab", new Vector3(ix * 8f, 0, -52f + iz * 8f), 0, tArch);
        Block("Plaza_Podium", new Vector3(-36f, -40f, -56f), new Vector3(36f, -0.4f, -8f), stoneMat, tArch);
        for (int k = 0; k < 9; k++)
        {
            float x = -32f + 8f * k;
            if (Mathf.Abs(x) > 8f) Put(NK + "NK_WallSolidTall.prefab", new Vector3(x, -24.4f, -56.6f), 180, tArch);   // podium front face
        }
        for (int k = 0; k < 6; k++)
            foreach (int sd in new[] { -1, 1 })
            {
                float z = -52f + 8f * k;
                Put(NK + "NK_WallSolidTall.prefab", new Vector3(sd * 36.6f, -24.4f, z), sd * 90, tArch);
                Put(NK + "NK_Balustrade4.prefab", new Vector3(sd * 35.7f, 0, z - 2f), sd < 0 ? 90 : -90, tArch);
                Put(NK + "NK_Balustrade4.prefab", new Vector3(sd * 35.7f, 0, z + 2f), sd < 0 ? 90 : -90, tArch);
            }
        for (int k = 0; k < 7; k++)
        {
            float x = -34f + 4f * k + (k > 2 ? 0 : 0);
            foreach (int sd in new[] { -1, 1 }) Put(NK + "NK_Balustrade4.prefab", new Vector3(sd * (10f + 4f * k), 0, -55.7f), 0, tArch);
        }
        foreach (int sd in new[] { -1, 1 }) Put(NK + "NK_Buttress24.prefab", new Vector3(sd * 9f, -24.4f, -57f), 180, tArch);

        Abyss(new Vector3(0, 0, -40f), 400f);
        // ---------------- royal stair between the podium wings
        Put(NK + "NK_Stairs16.prefab", new Vector3(0, 0, -2.4f), 180, tArch, new Vector3(2f, 1, 1));
        Block("Landing", new Vector3(-17.6f, 0, 3.2f), new Vector3(17.6f, 4.8f, 7.2f), stoneMat, tArch);
        Block("Flight2_Base", new Vector3(-17.6f, 0, 7.2f), new Vector3(17.6f, 4.8f, 18.4f), stoneMat, tArch);
        Put(NK + "NK_Stairs16.prefab", new Vector3(0, 4.8f, 12.8f), 180, tArch, new Vector3(2f, 1, 1));
        Block("Terrace", new Vector3(-44f, 0, 18.4f), new Vector3(44f, T, 36f), stoneMat, tArch);
        foreach (int sd in new[] { -1, 1 })
        {
            float x0 = sd < 0 ? -36f : 17.6f, x1 = sd < 0 ? -17.6f : 36f;
            Block("Wing_" + sd, new Vector3(x0, 0, -8f), new Vector3(x1, T, 18.4f), stoneMat, tArch);
            for (int k = 0; k < 2; k++) Put(NK + "NK_WallNiche.prefab", new Vector3((x0 + x1) / 2 + (k - 0.5f) * 8f * 1.15f, -2.4f, -8.6f), 180, tArch, new Vector3(1.15f, 1, 1));
            for (int k = 0; k < 4; k++) Put(NK + "NK_Balustrade4.prefab", new Vector3(x0 + 2.3f + k * 4.6f, T, -7.7f), 0, tArch, new Vector3(1.15f, 1, 1));
            for (int k = 0; k < 6; k++) Put(NK + "NK_Balustrade4.prefab", new Vector3(sd * 17.9f, k < 3 ? 4.8f : T, -6f + k * 4.1f), 90, tArch, Vector3.one);
            CrownBrazier(new Vector3(sd * 19.6f, T, -6.2f), 1.4f);
            CrownBrazier(new Vector3(sd * 34f, T, -6.2f), 1.4f);
            CrownBrazier(new Vector3(sd * 15.5f, T, 21f), 1.2f);
            CrownBrazier(new Vector3(sd * 30f, 0, -50f), 1.6f);
            CrownBrazier(new Vector3(sd * 30f, 0, -30f), 1.6f);
            CrownBrazier(new Vector3(sd * 10.5f, 0, -58f), 1.3f);
            BannerPole(new Vector3(sd * 23f, 0, -44f), 15f);
            BannerPole(new Vector3(sd * 23f, 0, -24f), 15f);
        }

        // ---------------- facade, gate, statues, towers
        var gate = Put(Mon + "PF_U08_GothicGate_v1_Open.prefab", new Vector3(0, T, 37.5f), 0, tArch, new Vector3(1.4f, 2.0f, 1.4f));   // 35 x 36 m lancet portal
        for (int k = 0; k < 3; k++)
            foreach (int sd in new[] { -1, 1 })
            {
                float x = sd * (21.6f + 8f * k);
                Put(NK + "NK_WallSolidTall.prefab", new Vector3(x, T, 34.6f), 180, tArch);
                Put(NK + "NK_WallWindow.prefab", new Vector3(x, T + 24f, 34.6f), 180, tArch);
                Put(NK + "NK_WallNiche.prefab", new Vector3(x, T + 36f, 34.6f), 180, tArch, new Vector3(1, 0.5f, 1));
                Put(NK + "NK_Pier24.prefab", new Vector3(sd * (17.6f + 8f * k), T, 34.0f), 0, tArch);
                Put(NK + "NK_Pier24.prefab", new Vector3(sd * (17.6f + 8f * k), T + 24f, 34.0f), 0, tArch, new Vector3(1, 0.75f, 1));
            }
        for (int k = 0; k < 4; k++)
        {
            float x = -12f + 8f * k;
            Put(NK + "NK_WallNiche.prefab", new Vector3(x, T + 36f, 34.6f), 180, tArch, new Vector3(1, 0.5f, 1));
        }
        Block("Facade_Mass", new Vector3(-41.6f, T, 35.2f), new Vector3(41.6f, T + 42f, 78f), stoneMat, tRoof);
        foreach (int sd in new[] { -1, 1 })
        {
            Put(NK + "NK_Tower.prefab", new Vector3(sd * 46f, T, 36f), 0, tArch, new Vector3(1.1f, 1.1f, 1.1f));
            Put(NK + "NK_Tower.prefab", new Vector3(sd * 22f, T + 42f, 48f), 0, tRoof, Vector3.one * 0.75f);
            Put(NK + "NK_Tower.prefab", new Vector3(sd * 34f, T + 42f, 66f), 0, tRoof, Vector3.one * 0.6f);
            Put(Mon + "PF_U08_GD1KingStatue_v1.prefab", new Vector3(sd * 29f, T, 26.5f), 180, tProps, Vector3.one * 1.55f);
            Put(NK + "NK_Banner.prefab", new Vector3(sd * 16.9f, T + 30f, 33.2f), 180, tProps, Vector3.one * 1.5f);
        }
        Put(NK + "NK_Tower.prefab", new Vector3(0, T + 42f, 52f), 0, tRoof, Vector3.one * 0.95f);

        // ---------------- party on the plaza, facing the gate
        var party = new (string role, Vector3 at, float yaw)[] { ("Tank", new Vector3(0.4f, 0, -24f), 0), ("Rogue", new Vector3(-2.2f, 0, -25.6f), -5),
            ("Hunter", new Vector3(2.6f, 0, -25.8f), 6), ("Mage", new Vector3(-1.1f, 0, -27.6f), 0), ("Healer", new Vector3(1.5f, 0, -27.8f), 3) };
        foreach (var (role, at, yaw) in party)
        {
            var h = Put(Uni + "PF_U08_Hero" + role + "_v1_Rig.prefab", at, yaw, tProps); if (h == null) continue;
            var an = h.GetComponent<Animator>(); if (an == null) continue;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.Rebind(); an.SetFloat("Speed", 0f); an.Play("Locomotion", 0, (role.Length % 5) / 5f); an.Update(0f);
        }

        // ---------------- lighting: night, moon, soul fire, the gate's glow
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.4f, 0.48f, 0.66f); RenderSettings.ambientEquatorColor = new Color(0.22f, 0.27f, 0.36f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.08f, 0.1f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0058f;
        RenderSettings.fogColor = new Color(0.27f, 0.35f, 0.48f);   // v2: aerial perspective — lighter cold haze separates the depth layers like the GD board
        var cold = new Color(0.62f, 0.76f, 1f);
        Lamp("Moon", LightType.Directional, Vector3.zero, new Vector3(32, 24, 0), 1.15f, 0, new Color(0.62f, 0.72f, 1f), tLights, 0, true);
        Lamp("Gate_Glow", LightType.Point, new Vector3(0, T + 8f, 42f), Vector3.zero, 2600f, 46f, new Color(0.35f, 0.7f, 1f), tLights);
        Lamp("Gate_Spill", LightType.Spot, new Vector3(0, T + 18f, 46f), new Vector3(24, 180, 0), 1200f, 80f, new Color(0.45f, 0.75f, 1f), tLights, 55, true);
        foreach (int sd in new[] { -1, 1 })
            Lamp("Statue_Uplight", LightType.Spot, new Vector3(sd * 29f, T + 1f, 12f), new Vector3(-58, 0, 0), 1100f, 50f, cold, tLights, 38);
        Lamp("Facade_Wash", LightType.Spot, new Vector3(0, 40f, -40f), new Vector3(22, 0, 0), 900f, 110f, new Color(0.55f, 0.65f, 0.95f), tLights, 60);
        var moonMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); moonMat.SetColor("_BaseColor", new Color(0.85f, 0.9f, 1f) * 6f);
        AssetDatabase.CreateAsset(moonMat, "Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_U09_Moon.mat");
        var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere); moon.name = "Moon_Disc"; Object.DestroyImmediate(moon.GetComponent<Collider>());
        moon.transform.position = new Vector3(-70f, 112f, 150f); moon.transform.localScale = Vector3.one * 13f; moon.GetComponent<Renderer>().sharedMaterial = moonMat;
        // night sky: procedural skybox tuned to a dark blue-violet gradient with a lighter horizon band (no sun disc)
        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunDisk", 0f); sky.SetFloat("_AtmosphereThickness", 0.55f); sky.SetFloat("_Exposure", 0.6f);
        sky.SetColor("_SkyTint", new Color(0.4f, 0.5f, 0.78f)); sky.SetColor("_GroundColor", new Color(0.05f, 0.06f, 0.08f));
        AssetDatabase.CreateAsset(sky, "Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_U09_NightSky.mat");
        RenderSettings.skybox = sky;

        var probes = new List<ReflectionProbe>();
        foreach (var (n, c, size) in new[] { ("Probe_Plaza", new Vector3(0, 6f, -32f), new Vector3(74, 30, 52)), ("Probe_Stair", new Vector3(0, 10f, 10f), new Vector3(80, 40, 50)) })
        {
            var rp = new GameObject(n).AddComponent<ReflectionProbe>(); rp.transform.position = c; rp.size = size;
            rp.mode = ReflectionProbeMode.Realtime; rp.refreshMode = ReflectionProbeRefreshMode.ViaScripting; rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            rp.resolution = 256; rp.boxProjection = true; probes.Add(rp);
        }
        var vol = new GameObject("Gate_PostVolume").AddComponent<Volume>(); vol.isGlobal = true;
        string pp = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Gate.asset";
        var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>(pp);
        if (vp == null) { vp = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(vp, pp); }
        T Comp<T>() where T : VolumeComponent { if (!vp.TryGet(out T c)) { c = vp.Add<T>(true); AssetDatabase.AddObjectToAsset(c, vp); } return c; }
        Comp<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var ca = Comp<ColorAdjustments>(); ca.postExposure.Override(1.25f); ca.contrast.Override(16f); ca.saturation.Override(0f);
        var bl = Comp<Bloom>(); bl.threshold.Override(0.95f); bl.intensity.Override(1.9f); bl.scatter.Override(0.75f);
        var vg = Comp<Vignette>(); vg.intensity.Override(0.28f);
        EditorUtility.SetDirty(vp); AssetDatabase.SaveAssets(); vol.sharedProfile = vp;

        // ---------------- NavMesh: far end of the bridge -> through the gate
        Physics.SyncTransforms();
        var surf = new GameObject("Gate_NavMesh").AddComponent<NavMeshSurface>();
        surf.collectObjects = CollectObjects.All; surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders; surf.BuildNavMesh();
        string Seg(Vector3 a, Vector3 b)
        {
            NavMesh.SamplePosition(a, out var ha, 3f, NavMesh.AllAreas); NavMesh.SamplePosition(b, out var hb, 3f, NavMesh.AllAreas);
            var p = new NavMeshPath(); NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, p);
            float len = 0; for (int i = 1; i < p.corners.Length; i++) len += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            var last = p.corners.Length > 0 ? p.corners[p.corners.Length - 1] : Vector3.zero;
            return $"[{a}->{b}: {p.status} {len:0.0} m end {last}]";
        }
        navInfo = Seg(new Vector3(0, 0, -100f), new Vector3(0, 0, -20f)) + Seg(new Vector3(0, 0, -20f), new Vector3(0, T, 24f)) + Seg(new Vector3(0, 0, -100f), new Vector3(0, T, 33f));

        // ---------------- captures
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.07f, 0.08f, 0.11f);
        cam.clearFlags = CameraClearFlags.Skybox; cam.nearClipPlane = 0.2f; cam.farClipPlane = 1200f;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.renderPostProcessing = true;
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>()) ps.Simulate(2.5f, true, true);
        foreach (var rp in probes) rp.RenderProbe();
        void Shot(string n, Vector3 from, Vector3 at, float fov) { cam.fieldOfView = fov; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); Render(cam, n, 1920, 1080); }
        Shot("gate_approach_bridge", new Vector3(1.5f, 1.8f, -98f), new Vector3(0, 22f, 30f), 55);
        Shot("gate_hero_plaza", new Vector3(-3f, 1.7f, -34f), new Vector3(0, 24f, 34f), 60);
        Shot("gate_cine_statue", new Vector3(-12f, T + 1.2f, 15f), new Vector3(-29f, T + 26f, 28f), 52);
        Shot("gate_stair", new Vector3(9f, 2.2f, -12f), new Vector3(0, 14f, 34f), 58);
        Shot("gate_portal_front", new Vector3(1.5f, T + 1.7f, 12f), new Vector3(0, T + 15f, 36f), 62);
        Shot("gate_party_close", new Vector3(1.6f, 1.6f, -21f), new Vector3(0.3f, 1.0f, -26.5f), 42);
        Shot("gate_side_elevation", new Vector3(-150f, 22f, -14f), new Vector3(0, 20f, -14f), 38);
        Shot("gate_exterior_wide", new Vector3(95f, 48f, -170f), new Vector3(0, 18f, -10f), 42);
        var fill = Lamp("Strategy_Fill", LightType.Directional, Vector3.zero, new Vector3(62, 200, 0), 0.5f, 0, new Color(0.7f, 0.8f, 1f), tLights, 0, true);
        float fog0 = RenderSettings.fogDensity;   // strategy camera: haze thins with camera distance (keeps aerial depth up close, readability from 70-200 m)
        foreach (var d in new[] { 70f, 130f, 200f })
        {
            var piv = new Vector3(0, 4f, -14f); var dir = Quaternion.Euler(50, 25, 0) * Vector3.back;
            RenderSettings.fogDensity = fog0 * Mathf.Clamp(40f / d, 0.22f, 1f);
            Shot("gate_strategy_" + (int)d, piv + dir * d, piv, 38);
        }
        tRoof.gameObject.SetActive(false);
        RenderSettings.fogDensity = fog0 * 0.18f;
        Shot("gate_top", new Vector3(0, 260f, -20f), new Vector3(0, 0, -19f), 42);
        RenderSettings.fogDensity = fog0;
        tRoof.gameObject.SetActive(true);
        Object.DestroyImmediate(fill.gameObject);
        Object.DestroyImmediate(cam.gameObject);
        EditorSceneManager.SaveScene(scene, "Assets/DungeonSovereign/Scenes/Dungeon/U09_GateOfFallenKings.unity");
        return Dir + " | NAV " + navInfo;
    }

    static void Render(Camera cam, string name, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        Directory.CreateDirectory(Dir); File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
    }
}
