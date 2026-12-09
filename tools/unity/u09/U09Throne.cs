using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.AI.Navigation;

/// U09D · Throne of Eternal Winter (GD-ENV-002), built from the Necropolis Kit (U09B) and the monuments.
/// Plan (Unity metres, +Z towards the throne, origin = arena centre): cruciform. Arena = 16-sided crossing (apothem 22 m) under a
/// gothic rib dome springing at +24 m (crown ~38 m). Arms 25 m wide: nave -Z (6 bays), transepts +-X (3 bays), apse +Z (5 bays)
/// with a two-flight royal stair (2 x 4.8 m) to the throne dais at +9.6 m in front of three lancet windows.
/// Elevation of every arm: niche wall 0-12 m, gallery balcony at +12 m, lancet window wall 12-24 m, groin vault 24-35 m.
/// Lighting variants: A ceremonial, B combat, C power activation (Volume profile + light groups).
public static class U09Throne
{
    const string NK = "Assets/DungeonSovereign/Prefabs/Environment/NecroKit/PF_";
    const string Mon = "Assets/DungeonSovereign/Prefabs/Environment/Monumental/";
    const string Uni = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    const string Gen = "Assets/DungeonSovereign/Art/Environment/NecroKit/Generated/";
    const string Out = "../../reports/U09/unity/throne_v3";
    static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", Out));

    const float Ra = 22f;                       // arena apothem
    const float Rc = 22.43f;                    // arena circumradius (22 / cos 11.25 deg)
    const float HalfArm = 12.46f;               // arm half width (16-gon vertex at 33.75 deg)
    const float ArmStart = 18.65f;              // arm begins where the 16-gon vertices sit
    const float Bay = 8f;
    const float Dais = 9.6f;

    static Transform tArch, tRoof, tProps, tLightsA, tLightsB, tLightsC, tVfx;
    static Material stoneMat;

    // ------------------------------------------------------------------ helpers
    static GameObject Put(string path, Vector3 pos, float yaw, Transform parent, Vector3? scale = null)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (a == null) { Debug.LogWarning("U09Throne: missing " + path); return null; }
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

    static void Brazier(Vector3 at, Color fire, float intensity, Transform lights, bool soul = false)
    {
        // soul braziers: the GD3 TRELLIS brazier (U09); warm braziers: the U08 brazier
        Put(Mon + (soul ? "PF_U08_GD3SoulBrazier_v1.prefab" : "PF_U08_Brazier_v1.prefab"), at, 0, tProps);
        Lamp("Brazier", LightType.Point, at + new Vector3(0, 2.9f, 0), Vector3.zero, intensity, 18f, fire, lights);
        Vfx(soul ? "PF_VFX_SOULFIRE" : "PF_VFX_FIRE", at + new Vector3(0, soul ? 2.1f : 1.75f, 0), 1.8f, soul ? lights : tVfx);
    }

    // ------------------------------------------------------------------ architecture
    /// One arm of the cross: direction d (unit, from the arena outward), n bays, end wall with an optional portal.
    static void Arm(string name, Vector3 d, int bays, bool portal, bool endWindows, bool gallery = true)
    {
        var l = new Vector3(d.z, 0, -d.x);                       // lateral (right of d)
        float yawD = YawFacing(d);
        float sx = HalfArm * 2 / 24f;                            // vault / end-wall stretch to the 24.9 m arm width
        for (int i = 0; i < bays; i++)
        {
            float s = ArmStart + Bay * (i + 0.5f);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 wall = d * s + l * (side * HalfArm);
                float inward = YawFacing(-l * side);
                Put(NK + "NK_WallNiche.prefab", wall, inward, tArch);
                Put(NK + "NK_WallWindow.prefab", wall + Vector3.up * 12f, inward, tArch);
                if (gallery)
                {
                    Put(NK + "NK_Gallery8.prefab", wall - l * side * 2.6f + Vector3.up * 12f, inward, tArch);
                    Put(NK + "NK_Icicles8.prefab", wall - l * side * 4.55f + Vector3.up * 11.45f, inward, tProps);   // frost under the balcony lip
                }
            }
            Put(NK + "NK_Vault24x8.prefab", d * s + Vector3.up * 24f, yawD, tRoof, new Vector3(sx, 1, 1));
        }
        for (int i = 0; i <= bays; i++)                           // piers on the bay lines
            foreach (int side in new[] { -1, 1 })
                Put(NK + "NK_Pier24.prefab", d * (ArmStart + Bay * i) + l * (side * (HalfArm - 0.4f)), 0, tArch);
        float end = ArmStart + Bay * bays;
        for (int k = -1; k <= 1; k++)                             // end wall: three modules across the arm
        {
            Vector3 p = d * end + l * (k * HalfArm * 2 / 3f);
            string lower = portal && k == 0 ? "NK_WallPortal" : "NK_WallSolid";
            Put(NK + lower + ".prefab", p, yawD + 180, tArch, new Vector3(sx, 1, 1));
            Put(NK + (endWindows ? "NK_WallWindow" : "NK_WallSolid") + ".prefab", p + Vector3.up * 12f, yawD + 180, tArch, new Vector3(sx, 1, 1));
        }
        // diaphragm wall above the arm mouth closes the gap between the arm vault and the crossing dome
        Put(NK + "NK_WallSolid.prefab", d * ArmStart + Vector3.up * 24f, yawD + 180, tRoof, new Vector3(sx * 3f, 14f / 12f, 1));
        // banners on the piers between the bays, facing the arm axis
        for (int i = 1; i < bays; i++)
            foreach (int side in new[] { -1, 1 })
                Put(NK + "NK_Banner.prefab", d * (ArmStart + Bay * i) + l * (side * (HalfArm - 2.1f)) + Vector3.up * 23f, YawFacing(-l * side), tProps);
    }

    static void Arena()
    {
        for (int k = 0; k < 16; k++)
        {
            float th = k * 22.5f * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(th), 0, Mathf.Cos(th));
            float face = YawFacing(-dir);
            bool closed = k % 4 == 2;                             // the four diagonal sides close the crossing
            float w = 2 * Ra * Mathf.Tan(11.25f * Mathf.Deg2Rad) / 8f;
            if (closed)
            {
                Put(NK + "NK_WallNiche.prefab", dir * Ra, face, tArch, new Vector3(w, 1, 1));
                Put(NK + "NK_WallWindow.prefab", dir * Ra + Vector3.up * 12f, face, tArch, new Vector3(w, 1, 1));
                Put(NK + "NK_Gallery8.prefab", dir * (Ra - 2.6f) + Vector3.up * 12f, face, tArch, new Vector3(w, 1, 1));
                Put(NK + "NK_Icicles8.prefab", dir * (Ra - 4.55f) + Vector3.up * 11.45f, face, tProps, new Vector3(w, 1, 1));
                Put(NK + "NK_IceClusterL.prefab", dir * (Ra - 2.2f), face + 25, tProps);                 // ice erupting at the closed walls
            }
            float tv = (k * 22.5f + 11.25f) * Mathf.Deg2Rad;       // piers on the 16-gon vertices
            Put(NK + "NK_Pier24.prefab", new Vector3(Mathf.Sin(tv), 0, Mathf.Cos(tv)) * Rc, 0, tArch);
        }
        Put(NK + "NK_RibDome44.prefab", new Vector3(0, 24f, 0), 0, tRoof);
        Put(NK + "NK_FloorEmblem.prefab", new Vector3(0, 0.005f, 0), 0, tArch);
    }

    static void Floor()
    {
        for (int ix = -5; ix <= 5; ix++)
            for (int iz = -9; iz <= 8; iz++)
            {
                var c = new Vector3(ix * Bay, 0, iz * Bay + 4f);
                bool inCross = (Mathf.Abs(c.x) < HalfArm + 4 && c.z > -(ArmStart + 6 * Bay) - 4 && c.z < ArmStart + 5 * Bay + 4) ||
                               (Mathf.Abs(c.z) < HalfArm + 4 && Mathf.Abs(c.x) < ArmStart + 3 * Bay + 4) || c.magnitude < Rc + 6;
                if (inCross) Put(NK + "NK_Floor8.prefab", c, 0, tArch);
            }
    }

    static void ThroneStair()
    {
        // flight 1: z 22 -> 33.2 (0 -> 4.8 m), landing 33.2 -> 37.2, flight 2: 37.2 -> 48.4 (4.8 -> 9.6 m), dais 48.4 -> 58.65
        Put(NK + "NK_Stairs16.prefab", new Vector3(0, 0, 27.6f), 180, tArch);
        Block("Landing", new Vector3(-8.8f, 0, 33.2f), new Vector3(8.8f, 4.8f, 37.2f), stoneMat, tArch);
        Block("Flight2_Base", new Vector3(-8.8f, 0, 37.2f), new Vector3(8.8f, 4.8f, 48.4f), stoneMat, tArch);
        Put(NK + "NK_Stairs16.prefab", new Vector3(0, 4.8f, 42.8f), 180, tArch);
        float end = ArmStart + 5 * Bay;
        Block("Dais", new Vector3(-HalfArm, 0, 48.4f), new Vector3(HalfArm, Dais, end), stoneMat, tArch);
        foreach (int sd in new[] { -1, 1 })
        {
            float x0 = sd < 0 ? -HalfArm : 8.8f, x1 = sd < 0 ? -8.8f : HalfArm;
            Block("Terrace_Low_" + sd, new Vector3(x0, 0, 22f), new Vector3(x1, 4.8f, 37.2f), stoneMat, tArch);
            Block("Terrace_High_" + sd, new Vector3(x0, 0, 37.2f), new Vector3(x1, Dais, 48.4f), stoneMat, tArch);
            float xc = (x0 + x1) / 2;
            Put(NK + "NK_Balustrade4.prefab", new Vector3(xc, 4.8f, 22.3f), 0, tArch, new Vector3((x1 - x0) / 4f, 1, 1));
            Put(NK + "NK_Balustrade4.prefab", new Vector3(xc, Dais, 37.5f), 0, tArch, new Vector3((x1 - x0) / 4f, 1, 1));
            Put(NK + "NK_IceClusterL.prefab", new Vector3(xc, 4.8f, 30f), sd * 40, tProps);
            Put(NK + "NK_IceCluster.prefab", new Vector3(xc + sd * 0.8f, Dais, 44f), sd * 70, tProps);
        }
        for (int k = -2; k <= 2; k++)                              // dais front balustrade either side of the stair head
            if (k != 0) Put(NK + "NK_Balustrade4.prefab", new Vector3(k * 4.4f + (k > 0 ? 2.2f : -2.2f), Dais, 48.7f), 0, tArch);
    }

    // ------------------------------------------------------------------ build
    static string navInfo = "";
    static readonly List<ReflectionProbe> probes = new List<ReflectionProbe>();
    public static string Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        probes.Clear();
        stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Environment/NecroKit/Materials/M_NK_Stone.mat");
        tArch = new GameObject("Throne_Architecture_NK").transform;
        tRoof = new GameObject("Throne_Roof_NK").transform;
        tProps = new GameObject("Throne_Props").transform;
        tVfx = new GameObject("Throne_VFX").transform;
        tLightsA = new GameObject("Lights_A_Ceremonial").transform;
        tLightsB = new GameObject("Lights_B_Combat").transform;
        tLightsC = new GameObject("Lights_C_Power").transform;

        Floor();
        Arena();
        Arm("Nave", Vector3.back, 6, true, true);
        Arm("TransR", Vector3.right, 3, false, true);
        Arm("TransL", Vector3.left, 3, false, true);
        Arm("Apse", Vector3.forward, 5, false, true, gallery: false);
        ThroneStair();

        float apseEnd = ArmStart + 5 * Bay;
        // monuments: the U08 throne (kept), guardians at the transept ends and flanking the throne, king statues in the nave
        Put(Mon + "PF_U08_NecroThrone_v1.prefab", new Vector3(0, Dais, apseEnd - 5f), 180, tProps);
        string guard = Mon + "PF_U08_GD2Guardian_v1.prefab";                 // U09 TRELLIS GD2 guardian (12 m base size)
        foreach (int sd in new[] { -1, 1 })
        {
            Put(guard, new Vector3(sd * 9.0f, Dais, apseEnd - 4.0f), 180 - sd * 12, tProps, Vector3.one * 1.15f);              // flanking the throne
            Put(guard, new Vector3(sd * (ArmStart + 3 * Bay - 5.5f), 0, 0), sd < 0 ? 90 : -90, tProps, Vector3.one * 1.6f);     // 19 m at the transept ends
            Put(NK + "NK_IceClusterL.prefab", new Vector3(sd * (ArmStart + 3 * Bay - 9.5f), 0, sd * 4.5f), sd * 60, tProps);
            Put(NK + "NK_IceCluster.prefab", new Vector3(sd * 10.8f, Dais, apseEnd - 8.5f), sd * 30, tProps);
        }
        // GD2 throne screen: spire fan, ice-glass lancets and the spiked halo behind the throne (kit, procedural)
        Put(NK + "NK_ThroneScreen.prefab", new Vector3(0, Dais, apseEnd - 1.4f), 180, tProps);
        // GD2 carved columns (TRELLIS) as sleeves on the eight piers that frame the four arm mouths
        for (int k = 0; k < 16; k++)
        {
            if (k % 4 != 0 && k % 4 != 3) continue;
            float tv = (k * 22.5f + 11.25f) * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Sin(tv), 0, Mathf.Cos(tv)) * Rc;
            Put(Mon + "PF_U08_GD2Column_v1.prefab", at, k * 22.5f + 11.25f + 180, tProps, new Vector3(0.44f, 0.6f, 0.44f));
        }
        // U09: rigged Death Sovereign (tools/blender/u09_ds_rig.py), idle through the game Animator path
        // U09 addendum: DS v2 (new cape, greatsword v2) seated on the throne: feet on the throne's foot platform (y 11.86),
        // hips over the seat (y 12.69); U09ThroneDemo.Setup adds the scripted entrance (stand-up, line, power, music)
        var ds = Put(Uni + "PF_U09_DeathSovereign_v2.prefab", new Vector3(0, 11.83f, 53.6f), 180, tProps);
        if (ds != null && ds.TryGetComponent<Animator>(out var dsAn))
        {
            dsAn.cullingMode = AnimatorCullingMode.AlwaysAnimate; dsAn.Rebind(); dsAn.SetFloat("Speed", 0f); dsAn.Play("Boss_ThroneSit", 0, 0.1f); dsAn.Update(0f);
            ds.GetComponent<DungeonSovereign.Characters.WeaponGrip>()?.Step(10f);
            foreach (var smr in ds.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.forceMatrixRecalculationPerRender = true;
        }

        // party in the arena on the emblem, facing the throne (U08 rigs, idle through the game Animator path)
        var party = new (string role, Vector3 at, float yaw)[] { ("Tank", new Vector3(0.2f, 0, 9.5f), 5), ("Rogue", new Vector3(-2.2f, 0, 8.1f), -10),
            ("Hunter", new Vector3(2.4f, 0, 7.9f), 15), ("Mage", new Vector3(-1.1f, 0, 6.2f), 0), ("Healer", new Vector3(1.4f, 0, 6.1f), 8) };
        foreach (var (role, at, yaw) in party)
        {
            var h = Put(Uni + "PF_U08_Hero" + role + "_v1_Rig.prefab", at, yaw, tProps); if (h == null) continue;
            var an = h.GetComponent<Animator>(); if (an == null) continue;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.Rebind(); an.SetFloat("Speed", 0f);
            an.Play("Locomotion", 0, (role.Length % 5) / 5f); an.Update(0f);
        }

        // ---------------- lighting: shared base + three variant groups
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.46f, 0.56f, 0.74f); RenderSettings.ambientEquatorColor = new Color(0.27f, 0.32f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.09f, 0.11f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0075f;
        RenderSettings.fogColor = new Color(0.25f, 0.34f, 0.5f);   // v3: cold frost haze (GD-ENV-002 reads bright icy blue, not black)
        var cold = new Color(0.62f, 0.78f, 1f); var warm = new Color(1f, 0.6f, 0.28f); var soul = new Color(0.4f, 0.75f, 1f);

        // A ceremonial: cold window shafts + warm braziers along the nave and the stair + candles on the dais
        for (int i = 0; i < 6; i++)
            foreach (int sd in new[] { -1, 1 })
                Lamp("Window_Shaft", LightType.Spot, new Vector3(sd * 7.5f, 22f, -(ArmStart + Bay * (i + 0.5f))), new Vector3(66, sd < 0 ? 90 : -90, 0), 380f, 34f, cold, tLightsA, 30);
        for (int i = 0; i < 6; i += 2)
            foreach (int sd in new[] { -1, 1 })
                Brazier(new Vector3(sd * 6.5f, 0, -(ArmStart + 4 + Bay * i)), soul, 24f, tLightsA, true);
        foreach (var d in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })   // cold uplights grazing the vaults
            Lamp("Vault_Uplight", LightType.Spot, d * (ArmStart + 6f) + Vector3.up * 13f, Quaternion.LookRotation(d * 10f + Vector3.up * 14f).eulerAngles, 250f, 40f, cold, tLightsA, 70);
        Lamp("Dome_Uplight", LightType.Point, new Vector3(0, 26f, 0), Vector3.zero, 220f, 30f, new Color(0.5f, 0.65f, 0.95f), tLightsA);
        foreach (int sd in new[] { -1, 1 })
        {
            Brazier(new Vector3(sd * 7.2f, 0, 20.5f), warm, 16f, tLightsA);
            Brazier(new Vector3(sd * 6.2f, Dais, apseEnd - 7.5f), soul, 22f, tLightsA, true);
        }
        Lamp("Throne_Key", LightType.Spot, new Vector3(0, 23f, apseEnd - 16f), new Vector3(42, 0, 0), 520f, 40f, cold, tLightsA, 48, true);   // throne lit from the front-top, not the glass behind it
        Lamp("Dome_Moon", LightType.Spot, new Vector3(0, 36f, 0), new Vector3(90, 0, 0), 950f, 50f, new Color(0.7f, 0.8f, 0.95f), tLightsA, 55, true);
        for (int k = 0; k < 8; k++)
        {
            var at = new Vector3(Mathf.Sin(k * 45 * Mathf.Deg2Rad), 0, Mathf.Cos(k * 45 * Mathf.Deg2Rad)) * 2.0f + new Vector3(0, Dais, apseEnd - 7f);
            if (Mathf.Abs(at.x) > 1.2f) Put(NK + "NK_Candles.prefab", at + new Vector3(Mathf.Sign(at.x) * 3f, 0, 0), k * 40, tProps);
        }
        Lamp("Candles_Dais", LightType.Point, new Vector3(0, Dais + 1.2f, apseEnd - 7f), Vector3.zero, 10f, 9f, warm, tLightsA);

        // B combat: the arena ringed with soul-fire, hard cold key on the emblem, the nave dimmed
        for (int k = 0; k < 8; k++)
        {
            float th = (k * 45 + 22.5f) * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Sin(th), 0, Mathf.Cos(th)) * 17.5f;
            Lamp("Arena_SoulFire", LightType.Point, at + Vector3.up * 2.6f, Vector3.zero, 28f, 16f, soul, tLightsB);
            Vfx("PF_VFX_SOULFIRE", at + Vector3.up * 1.75f, 1.8f, tLightsB);
            Put(Mon + "PF_U08_Brazier_v1.prefab", at, 0, tLightsB);
        }
        Lamp("Arena_Key", LightType.Spot, new Vector3(-8f, 34f, -10f), new Vector3(68, 38, 0), 1800f, 60f, new Color(0.75f, 0.85f, 1f), tLightsB, 50, true);
        Lamp("Throne_Threat", LightType.Spot, new Vector3(0, 22f, 30f), new Vector3(30, 180, 0), 600f, 50f, new Color(0.55f, 0.6f, 1f), tLightsB, 40);

        // C power activation: the emblem and the ice glow, violet-blue surge from the throne
        Lamp("Power_Surge", LightType.Point, new Vector3(0, Dais + 7f, apseEnd - 12.5f), Vector3.zero, 200f, 40f, new Color(0.45f, 0.55f, 1f), tLightsC, 60, true);
        Lamp("Power_Emblem", LightType.Point, new Vector3(0, 1.5f, 0), Vector3.zero, 90f, 22f, new Color(0.35f, 0.7f, 1f), tLightsC);
        foreach (int sd in new[] { -1, 1 }) Lamp("Power_Ice", LightType.Point, new Vector3(sd * 10.6f, 7f, 30f), Vector3.zero, 40f, 14f, soul, tLightsC);
        // reflection probes so metals, gold inlay and polished floor read (realtime, rendered once on demand)
        foreach (var (n, c, size) in new[] { ("Probe_Arena", new Vector3(0, 6f, 0), new Vector3(46, 30, 46)), ("Probe_Nave", new Vector3(0, 6f, -43f), new Vector3(26, 26, 50)),
                                              ("Probe_Apse", new Vector3(0, 12f, 39f), new Vector3(26, 26, 42)), ("Probe_TransL", new Vector3(-31f, 6f, 0), new Vector3(26, 26, 26)),
                                              ("Probe_TransR", new Vector3(31f, 6f, 0), new Vector3(26, 26, 26)) })
        {
            var rp = new GameObject(n).AddComponent<ReflectionProbe>(); rp.transform.position = c; rp.size = size;
            rp.mode = ReflectionProbeMode.Realtime; rp.refreshMode = ReflectionProbeRefreshMode.ViaScripting; rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            rp.resolution = 256; rp.boxProjection = true; rp.intensity = 1f; probes.Add(rp);
        }

        var vol = new GameObject("Throne_PostVolume").AddComponent<Volume>(); vol.isGlobal = true;
        VolumeProfile Profile(string id, float exposure, float contrast, float sat, float bloom, Color filter)
        {
            string p = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Throne_" + id + ".asset";
            var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>(p);
            if (vp == null) { vp = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(vp, p); }
            T Comp<T>() where T : VolumeComponent { if (!vp.TryGet(out T c)) { c = vp.Add<T>(true); AssetDatabase.AddObjectToAsset(c, vp); } return c; }
            Comp<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var ca = Comp<ColorAdjustments>(); ca.postExposure.Override(exposure); ca.contrast.Override(contrast); ca.saturation.Override(sat); ca.colorFilter.Override(filter);
            var bl = Comp<Bloom>(); bl.threshold.Override(0.95f); bl.intensity.Override(bloom); bl.scatter.Override(0.7f);
            var vg = Comp<Vignette>(); vg.intensity.Override(0.3f); vg.smoothness.Override(0.45f);
            var sh = Comp<ShadowsMidtonesHighlights>();
            sh.shadows.Override(new Vector4(0.92f, 0.96f, 1.08f, 0f)); sh.highlights.Override(new Vector4(1.06f, 1.02f, 0.95f, 0f));
            EditorUtility.SetDirty(vp); return vp;
        }
        var pA = Profile("A_Ceremonial", 1.3f, 14f, 0f, 1.4f, Color.white);
        var pB = Profile("B_Combat", 1.1f, 22f, -5f, 1.6f, new Color(0.95f, 0.97f, 1f));
        var pC = Profile("C_Power", 0.75f, 20f, 5f, 2.2f, new Color(0.92f, 0.95f, 1f));
        AssetDatabase.SaveAssets();

        // ---------------- NavMesh: nave portal -> dais (two flights)
        Physics.SyncTransforms();
        var surf = new GameObject("Throne_NavMesh").AddComponent<NavMeshSurface>();
        surf.collectObjects = CollectObjects.All; surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders; surf.BuildNavMesh();
        var path = new NavMeshPath();
        NavMesh.SamplePosition(new Vector3(0, 0, -(ArmStart + 6 * Bay) + 5f), out var na, 3f, NavMesh.AllAreas);
        NavMesh.SamplePosition(new Vector3(3.5f, Dais, 51f), out var nb, 3f, NavMesh.AllAreas);
        NavMesh.CalculatePath(na.position, nb.position, NavMesh.AllAreas, path);
        float len = 0; for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
        var tri = NavMesh.CalculateTriangulation();
        navInfo = $"nave portal->dais {path.status} {len:0.0} m, navmesh {tri.indices.Length / 3} tris, dais sample {nb.position}";
        string Seg(Vector3 a, Vector3 b)
        {
            NavMesh.SamplePosition(a, out var ha, 3f, NavMesh.AllAreas); NavMesh.SamplePosition(b, out var hb, 3f, NavMesh.AllAreas);
            var pp = new NavMeshPath(); NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, pp);
            var last = pp.corners.Length > 0 ? pp.corners[pp.corners.Length - 1] : Vector3.zero;
            return $"[{a}->{b}: {pp.status} end {last}]";
        }
        navInfo += " " + Seg(new Vector3(0, 0, -60f), Vector3.zero) + Seg(Vector3.zero, new Vector3(0, 4.8f, 35f)) + Seg(new Vector3(0, 4.8f, 35f), new Vector3(3.5f, Dais, 51f))
                 + Seg(Vector3.zero, new Vector3(-31f, 0, 0));

        // ---------------- captures
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.02f, 0.025f, 0.035f);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.2f; cam.farClipPlane = 900f;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.renderPostProcessing = true;
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>()) ps.Simulate(2.5f, true, true);
        void Shot(string n, Vector3 from, Vector3 at, float fov) { cam.fieldOfView = fov; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from)); Render(cam, n, 1920, 1080); }
        void Variant(char v)
        {
            tLightsA.gameObject.SetActive(v == 'A'); tLightsB.gameObject.SetActive(v == 'B'); tLightsC.gameObject.SetActive(v == 'C');
            vol.sharedProfile = v == 'A' ? pA : v == 'B' ? pB : pC;
            foreach (var rp in probes) rp.RenderProbe();
        }
        float navEnd = -(ArmStart + 6 * Bay);
        foreach (char v in new[] { 'A', 'B', 'C' })
        {
            Variant(v);
            Shot($"throne_{v}_hero_nave", new Vector3(-1.5f, 1.8f, navEnd + 6f), new Vector3(0, 9f, 40f), 55);
            Shot($"throne_{v}_hero_arena", new Vector3(3f, 1.7f, -14f), new Vector3(0, 10f, 50f), 60);
            Shot($"throne_{v}_cine_throne", new Vector3(6f, Dais + 1.2f, apseEnd - 17f), new Vector3(0, Dais + 4.5f, apseEnd - 5f), 42);
        }
        Variant('A');
        Shot("throne_A_dais_back", new Vector3(-4.5f, Dais + 2.6f, apseEnd - 6f), new Vector3(0, 5f, -30f), 62);
        Shot("throne_A_gallery", new Vector3(-10.6f, 13.7f, -38f), new Vector3(2f, 8f, 30f), 58);
        Shot("throne_A_transept", new Vector3(0f, 2f, -6f), new Vector3(ArmStart + 3 * Bay, 9f, 0), 55);
        Shot("throne_A_party_close", new Vector3(1.2f, 1.6f, 13.5f), new Vector3(0.4f, 1.1f, 7f), 42);
        tRoof.gameObject.SetActive(false);                         // strategic views: roof cut away
        // strategic camera mode: a cold top fill replaces the light the cut-away roof would block (camera-mode lighting, not a scene light)
        var fill = Lamp("Strategy_Fill", LightType.Directional, Vector3.zero, new Vector3(62, 200, 0), 0.55f, 0, new Color(0.7f, 0.8f, 1f), tLightsA, 0, true);
        float fog0 = RenderSettings.fogDensity;   // strategy camera: haze thins with camera distance (keeps aerial depth up close, readability from 70-200 m)
        foreach (var d in new[] { 70f, 130f, 200f })
        {
            var piv = new Vector3(0, 0, 0); var dir = Quaternion.Euler(52, 215, 0) * Vector3.back;
            RenderSettings.fogDensity = fog0 * Mathf.Clamp(40f / d, 0.22f, 1f);
            Shot("throne_A_strategy_" + (int)d, piv + dir * d, piv, 38);
        }
        RenderSettings.fogDensity = fog0 * 0.18f;
        Shot("throne_A_top", new Vector3(0, 230, -1f), new Vector3(0, 0, 0), 40);
        RenderSettings.fogDensity = fog0;
        tRoof.gameObject.SetActive(true);
        Object.DestroyImmediate(fill.gameObject);
        Shot("throne_A_exterior_roof", new Vector3(70f, 75f, -95f), new Vector3(0, 20f, 0), 45);
        Object.DestroyImmediate(cam.gameObject);
        EditorSceneManager.SaveScene(scene, "Assets/DungeonSovereign/Scenes/Dungeon/U09_ThroneOfEternalWinter.unity");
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
