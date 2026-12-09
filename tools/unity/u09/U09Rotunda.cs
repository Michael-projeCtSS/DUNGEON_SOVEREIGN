using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.AI.Navigation;

/// U09F · Royal Ossuary Rotunda (GD-ENV-004): ritual chamber, royal crypt, soul convergence.
/// Plan (+Z to the altar, origin = rotunda centre): 16-sided rotunda (apothem 22 m) - tomb-niche wall 0-12 m, elevated gallery at
/// +12 m, lancet tier 12-24 m, rib dome with an oculus springing at +24 m. Entrance vestibule (1 bay) to the south, raised altar
/// sanctuary (1 bay, +2.4 m) to the north. A suspended soul crystal (GD4 TRELLIS) on four chains over the floor emblem, a ring of
/// eight royal sarcophagi (GD4 TRELLIS), haloed guardian statues (GD4 TRELLIS), the ritual altar (GD4 TRELLIS), marble floor.
public static class U09Rotunda
{
    const string NK = "Assets/DungeonSovereign/Prefabs/Environment/NecroKit/PF_";
    const string Mon = "Assets/DungeonSovereign/Prefabs/Environment/Monumental/";
    const string Uni = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    const string Gen = "Assets/DungeonSovereign/Art/Environment/NecroKit/Generated/";
    const string Out = "../../reports/U09/unity/rotunda_v2";
    static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", Out));
    const float Ra = 22f, Rc = 22.43f, HalfArm = 12.46f, ArmStart = 18.65f, Bay = 8f, Sanct = 2.4f;
    static Transform tArch, tRoof, tProps, tLights, tVfx;
    static Material stoneMat, marbleMat;
    static readonly Color Violet = new Color(0.62f, 0.45f, 1f), Soul = new Color(0.4f, 0.72f, 1f), Warm = new Color(1f, 0.66f, 0.34f);

    // ------------------------------------------------------------------ helpers
    static GameObject Put(string path, Vector3 pos, float yaw, Transform parent, Vector3? scale = null)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (a == null) { Debug.LogWarning("U09Rotunda: missing " + path); return null; }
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


    static GameObject Marble(GameObject g)
    {
        if (g == null) return g;
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = marbleMat; r.sharedMaterials = ms; }
        return g;
    }

    static void SoulBrazier(Vector3 at, float s = 1f)
    {
        Put(Mon + "PF_U08_GD3SoulBrazier_v1.prefab", at, 0, tProps, Vector3.one * s);
        Vfx("PF_VFX_SOULFIRE", at + Vector3.up * 2.1f * s, 1.5f * s, tVfx);
        Lamp("SoulFire", LightType.Point, at + Vector3.up * 2.9f * s, Vector3.zero, 30f * s, 14f * s, Soul, tLights);
    }

    static void Bay1(Vector3 d, bool portal)
    {
        var l = new Vector3(d.z, 0, -d.x); float yawD = YawFacing(d); float sx = HalfArm * 2 / 24f;
        float s = ArmStart + Bay * 0.5f;
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 wall = d * s + l * (side * HalfArm); float inward = YawFacing(-l * side);
            Put(NK + "NK_WallNiche.prefab", wall, inward, tArch); Put(NK + "NK_WallWindow.prefab", wall + Vector3.up * 12f, inward, tArch);
        }
        Put(NK + "NK_Vault24x8.prefab", d * s + Vector3.up * 24f, yawD, tRoof, new Vector3(sx, 1, 1));
        for (int i = 0; i <= 1; i++) foreach (int side in new[] { -1, 1 }) Put(NK + "NK_Pier24.prefab", d * (ArmStart + Bay * i) + l * (side * (HalfArm - 0.4f)), 0, tArch);
        float end = ArmStart + Bay;
        for (int k = -1; k <= 1; k++)
        {
            Vector3 p = d * end + l * (k * HalfArm * 2 / 3f);
            Put(NK + (portal && k == 0 ? "NK_WallPortal" : "NK_WallSolid") + ".prefab", p, yawD + 180, tArch, new Vector3(sx, 1, 1));
            Put(NK + "NK_WallWindow.prefab", p + Vector3.up * 12f, yawD + 180, tArch, new Vector3(sx, 1, 1));
        }
        Put(NK + "NK_WallSolid.prefab", d * ArmStart + Vector3.up * 24f, yawD + 180, tRoof, new Vector3(sx * 3f, 14f / 12f, 1));
    }

    static string navInfo = "";
    public static string Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_NK_Stone.mat");
        marbleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_NK_Marble.mat");
        tArch = new GameObject("Rotunda_Architecture_NK").transform; tRoof = new GameObject("Rotunda_Roof_NK").transform;
        tProps = new GameObject("Rotunda_Props").transform; tLights = new GameObject("Rotunda_Lights").transform; tVfx = new GameObject("Rotunda_VFX").transform;

        // ---------------- floor (marble), rotunda walls, gallery, dome with oculus
        for (int ix = -4; ix <= 4; ix++)
            for (int iz = -5; iz <= 4; iz++)
            {
                var c = new Vector3(ix * Bay, 0, iz * Bay);
                if (c.magnitude < Rc + 4 || (Mathf.Abs(c.x) < HalfArm + 4 && Mathf.Abs(c.z) < ArmStart + Bay + 4)) Marble(Put(NK + "NK_Floor8.prefab", c, 0, tArch));
            }
        for (int k = 0; k < 16; k++)
        {
            float th = k * 22.5f * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Sin(th), 0, Mathf.Cos(th)); float face = YawFacing(-dir);
            float w = 2 * Ra * Mathf.Tan(11.25f * Mathf.Deg2Rad) / 8f;
            if (k != 0 && k != 8)
            {
                Put(NK + "NK_WallNiche.prefab", dir * Ra, face, tArch, new Vector3(w, 1, 1));
                Put(NK + "NK_WallWindow.prefab", dir * Ra + Vector3.up * 12f, face, tArch, new Vector3(w, 1, 1));
                Put(NK + "NK_Gallery8.prefab", dir * (Ra - 2.6f) + Vector3.up * 12f, face, tArch, new Vector3(w, 1, 1));
                if (k % 2 == 1) Put(NK + "NK_Banner.prefab", dir * (Ra - 0.75f) + Vector3.up * 22.5f, face, tProps, Vector3.one * 0.95f);
                for (int c = 0; c < 2; c++) Put(NK + "NK_Candles.prefab", dir * (Ra - 1.3f) + Quaternion.Euler(0, face + 90, 0) * Vector3.forward * (c * 2.4f - 1.2f), k * 31 + c * 50, tProps);
            }
            float tv = (k * 22.5f + 11.25f) * Mathf.Deg2Rad;
            Put(NK + "NK_Pier24.prefab", new Vector3(Mathf.Sin(tv), 0, Mathf.Cos(tv)) * Rc, 0, tArch);
        }
        Put(NK + "NK_RibDome44Oculus.prefab", new Vector3(0, 24f, 0), 0, tRoof);
        Bay1(Vector3.back, true);
        Bay1(Vector3.forward, false);

        // ---------------- sanctuary: raised platform, stair, altar, guardians
        Block("Sanctuary", new Vector3(-HalfArm, 0, ArmStart - 2f), new Vector3(HalfArm, Sanct, ArmStart + Bay), marbleMat, tArch);
        Put(NK + "NK_Stairs8.prefab", new Vector3(0, 0, ArmStart - 2f - 2.8f), 180, tArch, new Vector3(1.2f, 0.5f, 0.5f));
        Put(Mon + "PF_U08_GD4Altar_v1.prefab", new Vector3(0, Sanct, ArmStart + 4.6f), 180, tProps, Vector3.one * 2.0f);
        foreach (int sd in new[] { -1, 1 })
        {
            Put(Mon + "PF_U08_GD4Guardian_v1.prefab", new Vector3(sd * 8.6f, Sanct, ArmStart + 4.2f), 180 - sd * 15, tProps, Vector3.one * 1.9f);
            SoulBrazier(new Vector3(sd * 4.6f, Sanct, ArmStart + 1.2f), 0.9f);
            for (int c = 0; c < 3; c++) Put(NK + "NK_Candles.prefab", new Vector3(sd * (2.2f + c * 0.9f), Sanct, ArmStart + 2.4f + c * 0.5f), c * 40, tProps);
            for (int k = 0; k < 2; k++) Put(NK + "NK_Balustrade4.prefab", new Vector3(sd * (6f + 4f * k), Sanct, ArmStart - 1.7f), 0, tArch);
        }
        foreach (float a in new[] { 45f, 135f, 225f, 315f })                                   // haloed guardians at the diagonals
        {
            var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
            Put(Mon + "PF_U08_GD4Guardian_v1.prefab", d * (Ra - 3.6f), YawFacing(-d), tProps, Vector3.one * 1.7f);
        }

        // ---------------- the sarcophagus ring and the suspended soul crystal over the emblem
        Put(NK + "NK_FloorEmblem.prefab", new Vector3(0, 0.005f, 0), 0, tArch, new Vector3(0.62f, 1, 0.62f));
        for (int k = 0; k < 8; k++)
        {
            float a = k * 45f + 22.5f; var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
            Put(Mon + "PF_U08_GD4Sarcophagus_v1.prefab", d * 13.2f, a + 90f, tProps, Vector3.one * 1.3f);
            Put(NK + "NK_Candles.prefab", d * 13.2f + Quaternion.Euler(0, a + 90, 0) * Vector3.forward * 2.0f, a, tProps);
            Put(NK + "NK_Candles.prefab", d * 13.2f - Quaternion.Euler(0, a + 90, 0) * Vector3.forward * 2.0f, a + 70, tProps);
            if (k % 2 == 0) SoulBrazier(Quaternion.Euler(0, a + 22.5f, 0) * Vector3.forward * 15.5f, 0.85f);
        }
        float cy = 12.5f;
        Put(Mon + "PF_U08_GD4SoulCrystal_v1.prefab", new Vector3(0, cy, 0), 0, tProps, Vector3.one * 1.05f);
        for (int k = 0; k < 4; k++)
        {
            var d = Quaternion.Euler(0, 45 + 90 * k, 0) * Vector3.forward;
            ChainBetween(new Vector3(0, cy + 7.4f, 0) + d * 3.2f, new Vector3(0, 35.5f, 0) + d * 11f);
        }

        // ---------------- party at the vestibule, looking at the crystal
        var party = new (string role, Vector3 at, float yaw)[] { ("Tank", new Vector3(0.4f, 0, -19f), 0), ("Rogue", new Vector3(-2.2f, 0, -20.6f), -5),
            ("Hunter", new Vector3(2.6f, 0, -20.8f), 6), ("Mage", new Vector3(-1.1f, 0, -22.6f), 0), ("Healer", new Vector3(1.5f, 0, -22.8f), 3) };
        foreach (var (role, at, yaw) in party)
        {
            var h = Put(Uni + "PF_U08_Hero" + role + "_v1_Rig.prefab", at, yaw, tProps); if (h == null) continue;
            var an = h.GetComponent<Animator>(); if (an == null) continue;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.Rebind(); an.SetFloat("Speed", 0f); an.Play("Locomotion", 0, (role.Length % 5) / 5f); an.Update(0f);
        }

        // ---------------- lighting: violet soul crystal, moonlit oculus shaft, candle warmth, cold gallery uplights
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.44f, 0.43f, 0.6f); RenderSettings.ambientEquatorColor = new Color(0.25f, 0.23f, 0.32f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.06f, 0.08f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0055f;
        RenderSettings.fogColor = new Color(0.24f, 0.22f, 0.34f);   // v2: violet incense haze under the dome
        Lamp("Crystal_Core", LightType.Point, new Vector3(0, cy + 3.5f, 0), Vector3.zero, 900f, 38f, Violet, tLights, 60, true);
        Lamp("Crystal_Floor", LightType.Point, new Vector3(0, 2.5f, 0), Vector3.zero, 120f, 18f, new Color(0.5f, 0.55f, 1f), tLights);
        Lamp("Oculus_Shaft", LightType.Spot, new Vector3(0, 46f, -3f), new Vector3(86, 0, 0), 1600f, 60f, new Color(0.7f, 0.78f, 1f), tLights, 28, true);
        for (int k = 0; k < 8; k++)
        {
            var d = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward;
            Lamp("Gallery_Uplight", LightType.Spot, d * 18.6f + Vector3.up * 12.6f, Quaternion.LookRotation(d * 3f + Vector3.up * 10f).eulerAngles, 160f, 22f, new Color(0.55f, 0.62f, 1f), tLights, 70);
            Lamp("Candle_Glow", LightType.Point, d * 13.2f + Vector3.up * 1.4f, Vector3.zero, 9f, 7f, Warm, tLights);
        }
        Lamp("Altar_Key", LightType.Spot, new Vector3(0, 16f, ArmStart - 8f), new Vector3(40, 0, 0), 520f, 30f, new Color(0.85f, 0.82f, 1f), tLights, 45, true);
        Lamp("Altar_Candles", LightType.Point, new Vector3(0, Sanct + 2f, ArmStart + 2.8f), Vector3.zero, 20f, 10f, Warm, tLights);

        var probes = new List<ReflectionProbe>();
        var rp0 = new GameObject("Probe_Rotunda").AddComponent<ReflectionProbe>(); rp0.transform.position = new Vector3(0, 6f, 0); rp0.size = new Vector3(46, 36, 46);
        rp0.mode = ReflectionProbeMode.Realtime; rp0.refreshMode = ReflectionProbeRefreshMode.ViaScripting; rp0.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        rp0.resolution = 256; rp0.boxProjection = true; probes.Add(rp0);
        var vol = new GameObject("Rotunda_PostVolume").AddComponent<Volume>(); vol.isGlobal = true;
        string pp = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Rotunda.asset";
        var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>(pp);
        if (vp == null) { vp = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(vp, pp); }
        T Comp<T>() where T : VolumeComponent { if (!vp.TryGet(out T c)) { c = vp.Add<T>(true); AssetDatabase.AddObjectToAsset(c, vp); } return c; }
        Comp<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var ca = Comp<ColorAdjustments>(); ca.postExposure.Override(1.3f); ca.contrast.Override(14f); ca.saturation.Override(4f);
        var bl = Comp<Bloom>(); bl.threshold.Override(0.95f); bl.intensity.Override(1.8f); bl.scatter.Override(0.72f);
        var vg = Comp<Vignette>(); vg.intensity.Override(0.3f);
        EditorUtility.SetDirty(vp); AssetDatabase.SaveAssets(); vol.sharedProfile = vp;

        // ---------------- NavMesh: vestibule -> ring -> sanctuary
        Physics.SyncTransforms();
        var surf = new GameObject("Rotunda_NavMesh").AddComponent<NavMeshSurface>();
        surf.collectObjects = CollectObjects.All; surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders; surf.BuildNavMesh();
        string Seg(Vector3 a, Vector3 b)
        {
            NavMesh.SamplePosition(a, out var ha, 3f, NavMesh.AllAreas); NavMesh.SamplePosition(b, out var hb, 3f, NavMesh.AllAreas);
            var p = new NavMeshPath(); NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, p);
            float len = 0; for (int i = 1; i < p.corners.Length; i++) len += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            var last = p.corners.Length > 0 ? p.corners[p.corners.Length - 1] : Vector3.zero;
            return $"[{a}->{b}: {p.status} {len:0.0} m end {last}]";
        }
        navInfo = Seg(new Vector3(0, 0, -24f), new Vector3(0, 0, 0)) + Seg(new Vector3(0, 0, 0), new Vector3(3f, Sanct, ArmStart + 1.5f)) + Seg(new Vector3(0, 0, -24f), new Vector3(-17f, 0, 4f));

        // ---------------- captures
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.02f, 0.02f, 0.035f);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.2f; cam.farClipPlane = 900f;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.renderPostProcessing = true;
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>()) ps.Simulate(2.5f, true, true);
        foreach (var rp in probes) rp.RenderProbe();
        void Shot(string n, Vector3 from, Vector3 at, float fov) { cam.fieldOfView = fov; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); Render(cam, n, 1920, 1080); }
        Shot("rotunda_hero_entrance", new Vector3(-1.5f, 1.8f, -24f), new Vector3(0, 10f, 10f), 62);
        Shot("rotunda_hero_ring", new Vector3(-9f, 1.7f, -9f), new Vector3(4f, 9f, 14f), 64);
        Shot("rotunda_cine_crystal", new Vector3(5f, 3f, -14f), new Vector3(0, cy + 2f, 0), 48);
        Shot("rotunda_cine_altar", new Vector3(3f, Sanct + 1.6f, ArmStart - 9f), new Vector3(0, Sanct + 4f, ArmStart + 4.6f), 50);
        Shot("rotunda_sarcophagus_close", new Vector3(-3.5f, 2.6f, -6.5f), Quaternion.Euler(0, 202.5f, 0) * Vector3.forward * 13.2f + Vector3.up * 1.2f, 45);
        Shot("rotunda_gallery", new Vector3(-17f, 13.7f, 8f), new Vector3(4f, 9f, -6f), 62);
        Shot("rotunda_dome_up", new Vector3(0.5f, 1.7f, -12f), new Vector3(0, 34f, 0), 70);
        Shot("rotunda_party_close", new Vector3(1.6f, 1.6f, -15.5f), new Vector3(0.3f, 1.0f, -21f), 42);
        tRoof.gameObject.SetActive(false);
        var fill = Lamp("Strategy_Fill", LightType.Directional, Vector3.zero, new Vector3(62, 200, 0), 0.5f, 0, new Color(0.75f, 0.75f, 1f), tLights, 0, true);
        float fog0 = RenderSettings.fogDensity;   // strategy camera: haze thins with camera distance (keeps aerial depth up close, readability from 70-200 m)
        foreach (var d in new[] { 70f, 130f })
        {
            var piv = Vector3.zero; var dir = Quaternion.Euler(52, 25, 0) * Vector3.back;
            RenderSettings.fogDensity = fog0 * Mathf.Clamp(40f / d, 0.22f, 1f);
            Shot("rotunda_strategy_" + (int)d, piv + dir * d, piv, 38);
        }
        RenderSettings.fogDensity = fog0 * 0.18f;
        Shot("rotunda_top", new Vector3(0, 180f, -1f), Vector3.zero, 40);
        RenderSettings.fogDensity = fog0;
        Object.DestroyImmediate(fill.gameObject);
        tRoof.gameObject.SetActive(true);
        Object.DestroyImmediate(cam.gameObject);
        EditorSceneManager.SaveScene(scene, "Assets/DungeonSovereign/Scenes/Dungeon/U09_RoyalOssuaryRotunda.unity");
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
