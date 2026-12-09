using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.AI.Navigation;

/// U09E · Bridge of Mourners (GD-ENV-003): the final crossing of the necropolis. Plan (+Z across the abyss, deck top y=0):
/// start terrace z -16..0 -> span A (7 decks) -> boss arena bastion 32 x 32 m (z 56..88) with four pylons and overhead chains ->
/// span B (7 decks) -> far terrace and the city gate (z 144..176). Piers drop 60 m into mist, pointed arches between them.
/// Two colossal seated mourners (GD3 TRELLIS, 20 m) on pillars beside the spans, the chained colossus head (GD3 TRELLIS) rising
/// from the abyss beside the arena, teal soul-fire braziers (GD3 TRELLIS) along the parapets, crimson banners, distant spires.
public static class U09Bridge
{
    const string NK = "Assets/DungeonSovereign/Prefabs/Environment/NecroKit/PF_";
    const string Mon = "Assets/DungeonSovereign/Prefabs/Environment/Monumental/";
    const string Uni = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    const string Gen = "Assets/DungeonSovereign/Art/Environment/NecroKit/Generated/";
    const string Out = "../../reports/U09/unity/bridge_v2";
    static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", Out));
    static Transform tArch, tRoof, tProps, tLights, tVfx;
    static Material stoneMat;
    static readonly Color Teal = new Color(0.3f, 0.95f, 0.85f);

    // ------------------------------------------------------------------ helpers
    static GameObject Put(string path, Vector3 pos, float yaw, Transform parent, Vector3? scale = null)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (a == null) { Debug.LogWarning("U09Bridge: missing " + path); return null; }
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

    static void SoulBrazier(Vector3 at, float s = 1f)
    {
        Put(Mon + "PF_U08_GD3SoulBrazier_v1.prefab", at, 0, tProps, Vector3.one * s);
        Vfx("PF_VFX_SOULFIRE", at + Vector3.up * 2.1f * s, 1.6f * s, tVfx);
        Lamp("SoulFire", LightType.Point, at + Vector3.up * 2.9f * s, Vector3.zero, 38f * s, 16f * s, Teal, tLights);
    }

    static void BannerPole(Vector3 at, float h, float yaw)
    {
        Block("BannerPole", at + new Vector3(-0.18f, 0, -0.18f), at + new Vector3(0.18f, h, 0.18f), AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_NK_Metal.mat"), tProps);
        Put(NK + "NK_Banner.prefab", at + new Vector3(0, h - 0.5f, 0) + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.3f, yaw, tProps, new Vector3(0.75f, 0.75f, 0.75f));
    }

    /// Chain module (20 m along its local X, sagging) stretched between two points.
    static void ChainBetween(Vector3 a, Vector3 b)
    {
        var g = Put(NK + "NK_Chain20.prefab", (a + b) / 2, 0, tProps); if (g == null) return;
        var baseRot = g.transform.rotation; var d = b - a;
        var flat = new Vector3(d.x, 0, d.z);
        g.transform.rotation = Quaternion.FromToRotation(baseRot * Vector3.right, flat.normalized) * baseRot;
        g.transform.rotation = Quaternion.AngleAxis(Mathf.Atan2(d.y, flat.magnitude) * Mathf.Rad2Deg, Vector3.Cross(flat, Vector3.up).normalized) * g.transform.rotation;
        g.transform.localScale = Vector3.Scale(g.transform.localScale, new Vector3(d.magnitude / 20f, 1, 1));
    }

    static void Span(float z0, int decks)
    {
        for (int i = 0; i < decks; i++) Put(NK + "NK_BridgeDeck8.prefab", new Vector3(0, 0, z0 + 4f + 8f * i), 0, tArch);
        for (int i = 0; i < decks; i += 2)
        {
            float z = z0 + 4f + 8f * i;
            foreach (int sd in new[] { -1, 1 })
            {
                if (i % 4 == 0) SoulBrazier(new Vector3(sd * 6.2f, 0, z));
                else BannerPole(new Vector3(sd * 7.3f, 0, z), 7.5f, sd < 0 ? 90 : -90);
            }
        }
    }

    static string navInfo = "";
    public static string Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_NK_Stone.mat");
        tArch = new GameObject("Bridge_Architecture_NK").transform; tRoof = new GameObject("Bridge_Distant").transform;
        tProps = new GameObject("Bridge_Props").transform; tLights = new GameObject("Bridge_Lights").transform; tVfx = new GameObject("Bridge_VFX").transform;

        // ---------------- start terrace, spans, arena bastion, far terrace
        for (int ix = -2; ix <= 1; ix++) for (int iz = 0; iz < 2; iz++) Put(NK + "NK_Floor8.prefab", new Vector3(ix * 8f + 4f, 0, -12f + iz * 8f), 0, tArch);
        Block("Start_Terrace", new Vector3(-16f, -40f, -16f), new Vector3(16f, -0.4f, 0f), stoneMat, tArch);
        Span(0f, 7);
        Span(88f, 7);
        Block("Arena_Bastion", new Vector3(-16f, -1.2f, 56f), new Vector3(16f, -0.4f, 88f), stoneMat, tArch);
        Block("Arena_Pier", new Vector3(-12f, -62f, 60f), new Vector3(12f, -1.2f, 84f), stoneMat, tArch);
        for (int ix = -2; ix <= 1; ix++) for (int iz = 0; iz < 4; iz++) Put(NK + "NK_Floor8.prefab", new Vector3(ix * 8f + 4f, 0, 60f + iz * 8f), 0, tArch);
        foreach (int sd in new[] { -1, 1 })
        {
            for (int k = 0; k < 8; k++) Put(NK + "NK_Balustrade4.prefab", new Vector3(sd * 15.7f, 0, 58f + 4f * k), sd < 0 ? 90 : -90, tArch);
            foreach (float z in new[] { 56.3f, 87.7f })
                for (int k = 0; k < 2; k++) Put(NK + "NK_Balustrade4.prefab", new Vector3(sd * (10f + 4f * k), 0, z), 0, tArch);
            foreach (float z in new[] { 58.5f, 85.5f })
            {
                Put(NK + "NK_Pier24.prefab", new Vector3(sd * 14f, 0, z), 0, tArch, new Vector3(0.8f, 0.75f, 0.8f));
                SoulBrazier(new Vector3(sd * 10.5f, 0, z + (z < 70 ? 2.5f : -2.5f)), 1.15f);
            }
            ChainBetween(new Vector3(sd * 14f, 17.2f, 58.5f), new Vector3(sd * 14f, 17.2f, 85.5f));
        }
        ChainBetween(new Vector3(-14f, 17.2f, 58.5f), new Vector3(14f, 17.2f, 85.5f));
        ChainBetween(new Vector3(14f, 17.2f, 58.5f), new Vector3(-14f, 17.2f, 85.5f));
        Put(NK + "NK_FloorEmblem.prefab", new Vector3(0, 0.005f, 72f), 0, tArch, new Vector3(0.95f, 1, 0.95f));
        for (int ix = -2; ix <= 2; ix++) for (int iz = 0; iz < 4; iz++) Put(NK + "NK_Floor8.prefab", new Vector3(ix * 8f, 0, 148f + iz * 8f), 0, tArch);
        Block("Far_Terrace", new Vector3(-20f, -40f, 144f), new Vector3(20f, -0.4f, 176f), stoneMat, tArch);

        // piers and arches under both spans
        foreach (float z0 in new[] { 0f, 88f })
        {
            foreach (float dz in new[] { 2f, 24f, 46f }) Put(NK + "NK_BridgePier.prefab", new Vector3(0, -1.2f, z0 + dz + (z0 > 0 ? 8f : 0)), 90, tArch);
            foreach (float dz in new[] { 13f, 35f }) Put(NK + "NK_BridgeArch16.prefab", new Vector3(0, 0, z0 + dz + (z0 > 0 ? 8f : 0)), 90, tArch, new Vector3(1, 1, 1.1f));
        }

        // far gate of the necropolis city
        for (int k = 0; k < 5; k++)
        {
            float x = -16f + 8f * k;
            if (Mathf.Abs(x) > 8f) Put(NK + "NK_WallSolidTall.prefab", new Vector3(x, 0, 176.6f), 180, tArch);
            Put(NK + "NK_WallWindow.prefab", new Vector3(x, 24f, 176.6f), 180, tArch);
            Put(NK + "NK_Pier24.prefab", new Vector3(x - 4f, 0, 176f), 0, tArch);
        }
        foreach (int sd in new[] { -1, 1 })
        {
            Put(NK + "NK_Tower.prefab", new Vector3(sd * 24f, 0, 178f), 0, tArch, Vector3.one * 1.15f);
            Put(Mon + "PF_U08_GD4Guardian_v1.prefab", new Vector3(sd * 10.5f, 0, 173.5f), 180, tProps, Vector3.one * 2.2f);   // haloed wardens of the city gate
            Put(NK + "NK_Banner.prefab", new Vector3(sd * 6.5f, 22f, 175.8f), 180, tProps, Vector3.one * 1.2f);
            SoulBrazier(new Vector3(sd * 10f, 0, 170f), 1.2f);
        }
        Put(Mon + "PF_U08_GothicGate_v1.prefab", new Vector3(0, 0, 174.5f), 0, tArch, new Vector3(0.66f, 1.3f, 0.8f));
        Block("City_Mass", new Vector3(-36f, 0, 177f), new Vector3(36f, 36f, 220f), stoneMat, tRoof);

        Abyss(new Vector3(0, 0, 80f), 420f);
        // ---------------- monuments: two seated mourners on pillars, the chained colossus
        foreach (var (x, z, yaw) in new[] { (-27f, 26f, 90f), (27f, 118f, -90f) })
        {
            Block("Mourner_Pillar", new Vector3(x - 10f, -70f, z - 9f), new Vector3(x + 10f, -2.4f, z + 9f), stoneMat, tArch);
            Put(NK + "NK_WallSolidTall.prefab", new Vector3(x, -26.4f, z - 9.6f), 180, tArch, new Vector3(2.5f, 1, 1));
            Put(Mon + "PF_U08_GD3Mourner_v1.prefab", new Vector3(x, -2.4f, z), yaw, tProps, Vector3.one * 4f);
            SoulBrazier(new Vector3(x + (x < 0 ? 7.5f : -7.5f), -2.4f, z - 6.5f), 1.6f);
        }
        Put(Mon + "PF_U08_GD3Colossus_v1.prefab", new Vector3(44f, -24f, 74f), -105, tProps, Vector3.one * 1.8f);   // bust rising out of the mist sheet
        ChainBetween(new Vector3(14f, 14f, 58.5f), new Vector3(36f, 2f, 68f));
        ChainBetween(new Vector3(14f, 14f, 85.5f), new Vector3(37f, 0f, 80f));
        Put(Mon + "PF_U08_GD3Colossus_v1.prefab", new Vector3(-60f, -48f, 150f), 120, tRoof, Vector3.one * 1.4f);       // a second, drowned colossus far below

        // distant necropolis spires in the mist
        var rnd = new System.Random(19);
        for (int i = 0; i < 18; i++)
        {
            float side = i % 2 == 0 ? -1 : 1;
            var at = new Vector3(side * (70f + (float)rnd.NextDouble() * 120f), -30f + (float)rnd.NextDouble() * 20f, 60f + (float)rnd.NextDouble() * 320f);
            Put(NK + "NK_Tower.prefab", at, (float)rnd.NextDouble() * 90f, tRoof, Vector3.one * (1.3f + (float)rnd.NextDouble() * 1.4f));
        }
        foreach (var (x, z) in new[] { (-110f, 120f), (120f, 210f), (-150f, 260f) })
        {
            Put(NK + "NK_BridgePier.prefab", new Vector3(x, -10f, z), 0, tRoof, new Vector3(1.5f, 1, 1.5f));
            Put(NK + "NK_BridgeArch16.prefab", new Vector3(x, -10f, z + 20f), 90, tRoof, new Vector3(1.5f, 1.2f, 1.5f));
        }

        // ---------------- party crossing span A
        var party = new (string role, Vector3 at, float yaw)[] { ("Tank", new Vector3(0.4f, 0, 34f), 0), ("Rogue", new Vector3(-2.2f, 0, 32.4f), -5),
            ("Hunter", new Vector3(2.6f, 0, 32.2f), 6), ("Mage", new Vector3(-1.1f, 0, 30.4f), 0), ("Healer", new Vector3(1.5f, 0, 30.2f), 3) };
        foreach (var (role, at, yaw) in party)
        {
            var h = Put(Uni + "PF_U08_Hero" + role + "_v1_Rig.prefab", at, yaw, tProps); if (h == null) continue;
            var an = h.GetComponent<Animator>(); if (an == null) continue;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.Rebind(); an.SetFloat("Speed", 0f); an.Play("Locomotion", 0, (role.Length % 5) / 5f); an.Update(0f);
        }

        // ---------------- lighting: overcast moonlit storm, teal soul fire, grey mist
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.44f, 0.48f, 0.56f); RenderSettings.ambientEquatorColor = new Color(0.25f, 0.28f, 0.32f);
        RenderSettings.ambientGroundColor = new Color(0.05f, 0.06f, 0.07f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0068f;
        RenderSettings.fogColor = new Color(0.36f, 0.4f, 0.46f);   // v2: storm haze, aerial perspective for the distant city
        Lamp("Moon_Overcast", LightType.Directional, Vector3.zero, new Vector3(38, 150, 0), 1.2f, 0, new Color(0.7f, 0.76f, 0.88f), tLights, 0, true);
        Lamp("Arena_Key", LightType.Spot, new Vector3(-20f, 40f, 50f), new Vector3(55, 50, 0), 1400f, 70f, new Color(0.75f, 0.82f, 0.95f), tLights, 50, true);
        Lamp("Colossus_Rim", LightType.Spot, new Vector3(30f, -6f, 50f), new Vector3(-25, 40, 0), 1500f, 60f, Teal, tLights, 40);
        foreach (var (x, z) in new[] { (-27f, 26f), (27f, 118f) })
            Lamp("Mourner_Uplight", LightType.Spot, new Vector3(x * 0.55f, 0.5f, z - 12f), Quaternion.LookRotation(new Vector3(x * 0.45f, 18f, 12f)).eulerAngles, 900f, 45f, new Color(0.7f, 0.8f, 0.95f), tLights, 40);
        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunDisk", 0f); sky.SetFloat("_AtmosphereThickness", 0.9f); sky.SetFloat("_Exposure", 0.62f);
        sky.SetColor("_SkyTint", new Color(0.42f, 0.45f, 0.52f)); sky.SetColor("_GroundColor", new Color(0.12f, 0.13f, 0.15f));
        AssetDatabase.CreateAsset(sky, "Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_U09_StormSky.mat");
        RenderSettings.skybox = sky;

        var probes = new List<ReflectionProbe>();
        foreach (var (n, c, size) in new[] { ("Probe_Arena", new Vector3(0, 6f, 72f), new Vector3(40, 30, 40)), ("Probe_SpanA", new Vector3(0, 4f, 28f), new Vector3(24, 20, 60)) })
        {
            var rp = new GameObject(n).AddComponent<ReflectionProbe>(); rp.transform.position = c; rp.size = size;
            rp.mode = ReflectionProbeMode.Realtime; rp.refreshMode = ReflectionProbeRefreshMode.ViaScripting; rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            rp.resolution = 256; rp.boxProjection = true; probes.Add(rp);
        }
        var vol = new GameObject("Bridge_PostVolume").AddComponent<Volume>(); vol.isGlobal = true;
        string pp = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Bridge.asset";
        var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>(pp);
        if (vp == null) { vp = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(vp, pp); }
        T Comp<T>() where T : VolumeComponent { if (!vp.TryGet(out T c)) { c = vp.Add<T>(true); AssetDatabase.AddObjectToAsset(c, vp); } return c; }
        Comp<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var ca = Comp<ColorAdjustments>(); ca.postExposure.Override(1.15f); ca.contrast.Override(18f); ca.saturation.Override(-12f);
        var bl = Comp<Bloom>(); bl.threshold.Override(0.95f); bl.intensity.Override(1.3f); bl.scatter.Override(0.72f);
        var vg = Comp<Vignette>(); vg.intensity.Override(0.28f);
        EditorUtility.SetDirty(vp); AssetDatabase.SaveAssets(); vol.sharedProfile = vp;

        // ---------------- NavMesh across the bridge
        Physics.SyncTransforms();
        var surf = new GameObject("Bridge_NavMesh").AddComponent<NavMeshSurface>();
        surf.collectObjects = CollectObjects.All; surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders; surf.BuildNavMesh();
        string Seg(Vector3 a, Vector3 b)
        {
            NavMesh.SamplePosition(a, out var ha, 3f, NavMesh.AllAreas); NavMesh.SamplePosition(b, out var hb, 3f, NavMesh.AllAreas);
            var p = new NavMeshPath(); NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, p);
            float len = 0; for (int i = 1; i < p.corners.Length; i++) len += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            var last = p.corners.Length > 0 ? p.corners[p.corners.Length - 1] : Vector3.zero;
            return $"[{a}->{b}: {p.status} {len:0.0} m end {last}]";
        }
        navInfo = Seg(new Vector3(0, 0, -8f), new Vector3(0, 0, 72f)) + Seg(new Vector3(0, 0, 72f), new Vector3(0, 0, 166f)) + Seg(new Vector3(0, 0, -8f), new Vector3(0, 0, 166f));

        // ---------------- captures
        var cam = new GameObject("Cam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox; cam.nearClipPlane = 0.2f; cam.farClipPlane = 1500f;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.renderPostProcessing = true;
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>()) ps.Simulate(2.5f, true, true);
        foreach (var rp in probes) rp.RenderProbe();
        void Shot(string n, Vector3 from, Vector3 at, float fov) { cam.fieldOfView = fov; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); Render(cam, n, 1920, 1080); }
        Shot("bridge_hero_start", new Vector3(-2f, 1.8f, -10f), new Vector3(0, 6f, 90f), 55);
        Shot("bridge_hero_arena", new Vector3(5f, 1.7f, 52f), new Vector3(-2f, 8f, 100f), 62);
        Shot("bridge_cine_mourner", new Vector3(-6f, 3.5f, 6f), new Vector3(-27f, 10f, 28f), 50);
        Shot("bridge_cine_colossus", new Vector3(10f, 2.2f, 64f), new Vector3(44f, -6f, 76f), 55);
        Shot("bridge_party_close", new Vector3(1.6f, 1.6f, 37.5f), new Vector3(0.3f, 1.0f, 32f), 42);
        Shot("bridge_side_wide", new Vector3(-150f, 26f, 60f), new Vector3(0, -6f, 80f), 48);
        Shot("bridge_far_gate", new Vector3(3f, 1.8f, 120f), new Vector3(0, 14f, 176f), 58);
        Shot("bridge_exterior_wide", new Vector3(110f, 60f, -60f), new Vector3(0, -5f, 80f), 45);
        var fill = Lamp("Strategy_Fill", LightType.Directional, Vector3.zero, new Vector3(62, 200, 0), 0.4f, 0, new Color(0.75f, 0.8f, 0.9f), tLights, 0, true);
        float fog0 = RenderSettings.fogDensity;   // strategy camera: haze thins with camera distance (keeps aerial depth up close, readability from 70-200 m)
        foreach (var d in new[] { 70f, 130f, 200f })
        {
            var piv = new Vector3(0, 0, 72f); var dir = Quaternion.Euler(50, 25, 0) * Vector3.back;
            RenderSettings.fogDensity = fog0 * Mathf.Clamp(40f / d, 0.22f, 1f);
            Shot("bridge_strategy_" + (int)d, piv + dir * d, piv, 38);
        }
        RenderSettings.fogDensity = fog0 * 0.18f;
        Shot("bridge_top", new Vector3(0, 300f, 80f), new Vector3(0, 0, 81f), 42);
        RenderSettings.fogDensity = fog0;
        Object.DestroyImmediate(fill.gameObject);
        Object.DestroyImmediate(cam.gameObject);
        EditorSceneManager.SaveScene(scene, "Assets/DungeonSovereign/Scenes/Dungeon/U09_BridgeOfMourners.unity");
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
