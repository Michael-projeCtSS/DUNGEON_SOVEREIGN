using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// U09B · Necropolis Kit (NK): URP materials from the stylised CC0 sets and one prefab per procedural module
/// (Art/Environment/NecroKit/SM_<ID>.fbx + kit.json: material slot order, simple box colliders in Blender coordinates).
public static class U09Kit
{
    const string Art = "Assets/DungeonSovereign/Art/Environment/NecroKit/";
    const string Tex = Art + "Textures/";
    const string Mats = Art + "Materials/";
    const string Prefabs = "Assets/DungeonSovereign/Prefabs/Environment/NecroKit/";

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string BuildAll()
    {
        AssetDatabase.Refresh();
        var mats = Materials();
        string kit = File.ReadAllText(Art + "kit.json");
        int n = 0;
        foreach (Match m in Regex.Matches(kit, "\"(NK_[A-Za-z0-9]+)\": \\{"))
        {
            Module(m.Groups[1].Value, kit, mats);
            n++;
        }
        AssetDatabase.SaveAssets();
        return $"materials {mats.Count}, prefabs {n}";
    }

    // ------------------------------------------------------------------ materials
    static void ImportTex(string path, bool normal, bool srgb)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti == null) return;
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = srgb;
        ti.maxTextureSize = 2048;
        ti.mipmapEnabled = true;
        ti.anisoLevel = 4;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.SaveAndReimport();
    }

    static float Tiling(string json, string name)
    {
        var m = Regex.Match(json, "\"" + name + "\": \\{[^}]*?\"tiling\": ([0-9.]+)");
        return m.Success ? float.Parse(m.Groups[1].Value, Inv) : 1f;
    }

    static Material Get(string name)
    {
        Directory.CreateDirectory(Mats);
        string p = Mats + "M_" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, p); }
        return mat;
    }

    static Dictionary<string, Material> Materials()
    {
        string tj = File.ReadAllText(Art + "tex.json");
        var res = new Dictionary<string, Material>();
        foreach (var name in new[] { "NK_Stone", "NK_StoneOld", "NK_Floor", "NK_FloorDark", "NK_Trim", "NK_Marble", "NK_Metal", "NK_Gold" })
        {
            string t = Tex + "T_" + name + "_";
            ImportTex(t + "BaseColor.jpg", false, true);
            ImportTex(t + "Normal.jpg", true, false);
            ImportTex(t + "MS.png", false, false);
            var mat = Get(name);
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + "BaseColor.jpg"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + "Normal.jpg"));
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>(t + "MS.png");
            mat.SetTexture("_MetallicGlossMap", ms);
            mat.SetTexture("_OcclusionMap", ms);                       // AO packed in G (URP samples .g)
            float k = Tiling(tj, name);
            mat.SetTextureScale("_BaseMap", new Vector2(k, k));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 1f);
            mat.SetFloat("_Smoothness", 1f);
            mat.SetFloat("_BumpScale", name.StartsWith("NK_Gold") || name == "NK_Metal" ? 0.6f : 1.2f);
            mat.SetFloat("_OcclusionStrength", 1f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_NORMALMAP");
            mat.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(mat);
            res[name] = mat;
        }
        // stained glass of the lancet windows: cold magic light (emissive, opaque; light shafts come from the scene)
        var glass = Get("NK_Glass");
        glass.SetColor("_BaseColor", new Color(0.03f, 0.05f, 0.09f));   // dark base: scene spots no longer wash the panes to white; colour comes from emission
        glass.SetFloat("_Smoothness", 0.6f); glass.SetFloat("_Metallic", 0f);
        glass.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_NK_FloorDark_Normal.jpg"));
        glass.SetTextureScale("_BaseMap", new Vector2(1.5f, 1.5f));
        glass.EnableKeyword("_NORMALMAP");
        glass.EnableKeyword("_EMISSION");
        glass.SetColor("_EmissionColor", new Color(0.16f, 0.4f, 1.0f) * 0.3f   // ACES desaturates HDR blue > ~1 to white: keep panes in the blue range);
        glass.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(glass); res["NK_Glass"] = glass;
        // banner cloth: deep royal purple, double sided, woven normal
        var cloth = Get("NK_Cloth");
        cloth.SetColor("_BaseColor", new Color(0.22f, 0.05f, 0.16f));
        cloth.SetFloat("_Smoothness", 0.25f); cloth.SetFloat("_Metallic", 0f);
        cloth.SetFloat("_Cull", 0f); cloth.doubleSidedGI = true;
        cloth.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_NK_Trim_Normal.jpg"));
        cloth.SetFloat("_BumpScale", 0.4f); cloth.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(cloth); res["NK_Cloth"] = cloth;
        // magical ice: pale cyan, glossy, faint inner glow (the frost-blue of the Death Sovereign)
        var ice = Get("NK_Ice");
        // U09 v2: translucent deep-blue ice (opaque pale v1 read as plastic): alpha-blended URP Lit, glossy, faint inner glow
        ice.SetColor("_BaseColor", new Color(0.12f, 0.27f, 0.5f, 0.6f));
        ice.SetFloat("_Smoothness", 0.95f); ice.SetFloat("_Metallic", 0f);
        ice.SetFloat("_Surface", 1f); ice.SetFloat("_Blend", 0f); ice.SetFloat("_ZWrite", 0f); ice.SetFloat("_AlphaClip", 0f);
        ice.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); ice.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        ice.SetFloat("_SrcBlendAlpha", 1f); ice.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        ice.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); ice.SetOverrideTag("RenderType", "Transparent");
        ice.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent; ice.SetShaderPassEnabled("DepthOnly", false);
        ice.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "T_NK_Marble_Normal.jpg"));
        ice.SetFloat("_BumpScale", 0.5f); ice.EnableKeyword("_NORMALMAP");
        ice.EnableKeyword("_EMISSION"); ice.SetColor("_EmissionColor", new Color(0.25f, 0.55f, 1.0f) * 0.05f);
        ice.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(ice); res["NK_Ice"] = ice;
        var flame = Get("NK_Flame");
        flame.shader = Shader.Find("Universal Render Pipeline/Unlit");
        flame.SetColor("_BaseColor", new Color(1f, 0.72f, 0.35f) * 3f);
        EditorUtility.SetDirty(flame); res["NK_Flame"] = flame;
        return res;
    }

    // ------------------------------------------------------------------ modules
    static float[] Arr(string s) { var p = s.Split(','); var r = new float[p.Length]; for (int i = 0; i < p.Length; i++) r[i] = float.Parse(p[i].Trim(), Inv); return r; }

    // Blender (x, y, z) -> prefab-root local space. The imported model root carries a 180 deg Y turn, so in world space
    // Blender -Y ends at Unity +Z (front of the module) as in U04; locally the mapping is (x, z, y).
    static Vector3 B2U(float[] v) => new Vector3(v[0], v[2], v[1]);

    static void Module(string id, string kit, Dictionary<string, Material> mats)
    {
        string fbx = Art + "SM_" + id + ".fbx";
        var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
        if (mi == null) { Debug.LogWarning("U09Kit: missing " + fbx); return; }
        // Import the FBX material slots (embedded, never used in game) only to learn their names in SUBMESH order: the FBX
        // exporter orders submeshes differently from the Blender slots listed in kit.json (NK_FloorEmblem disc got gold, 09.12.2026).
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.importCameras = mi.importLights = false;
        mi.importNormals = ModelImporterNormals.Import;
        mi.importTangents = ModelImporterTangents.CalculateMikk;
        mi.isReadable = false;
        mi.SaveAndReimport();

        int a = kit.IndexOf("\"" + id + "\": {");
        int b = kit.IndexOf("\n }", a);
        string block = kit.Substring(a, b - a);
        var names = new List<string>();
        var mm = Regex.Match(block, "\"materials\": \\[([^\\]]*)\\]");
        foreach (Match q in Regex.Matches(mm.Groups[1].Value, "\"([A-Za-z_]+)\"")) names.Add(q.Groups[1].Value);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        go.name = "PF_" + id;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            var src = r.sharedMaterials;
            var arr = new Material[src.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                string n = src[i] != null ? src[i].name : "";
                int dot = n.IndexOf('.'); if (dot > 0) n = n.Substring(0, dot);   // Blender duplicates: NK_Gold.001
                if (!mats.TryGetValue(n, out arr[i])) { Debug.LogWarning($"U09Kit: {id} slot {i} '{n}' unknown"); arr[i] = mats["NK_Stone"]; }
            }
            r.sharedMaterials = arr;
            if (!names.TrueForAll(x => System.Array.Exists(arr, m => m.name == "M_" + x))) Debug.LogWarning("U09Kit: material set differs for " + id);
        }
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var cols = new GameObject("Colliders");
        cols.transform.SetParent(go.transform, false);
        foreach (Match c in Regex.Matches(block, "\"c\": \\[([^\\]]*)\\],\\s*\"s\": \\[([^\\]]*)\\](,\\s*\"ramp\": true)?"))
        {
            var cc = Arr(c.Groups[1].Value); var ss = Arr(c.Groups[2].Value);
            var bc = cols.AddComponent<BoxCollider>();
            if (c.Groups[3].Success)
            {   // stairs: one sloped walkable box (rise along Blender +Y = Unity -Z)
                float run = ss[1], rise = ss[2], ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
                var child = new GameObject("Ramp");
                child.transform.SetParent(cols.transform, false);
                child.transform.localPosition = new Vector3(0, rise / 2f, 0);
                child.transform.localRotation = Quaternion.Euler(-ang, 0, 0);
                var rb = child.AddComponent<BoxCollider>();
                rb.size = new Vector3(ss[0], 0.2f, Mathf.Sqrt(run * run + rise * rise));
                Object.DestroyImmediate(bc);
                continue;
            }
            bc.center = B2U(cc);
            bc.size = new Vector3(ss[0], ss[2], ss[1]);
        }
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI |
                                                                  StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        Directory.CreateDirectory(Prefabs);
        PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "PF_" + id + ".prefab");
        Object.DestroyImmediate(go);
    }

    /// Bounds check of the Blender->Unity axis mapping: renderer bounds vs collider bounds per prefab.
    public static string Check()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { Prefabs.TrimEnd('/') }))
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p);
            Bounds rb = default; bool f = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!f) { rb = r.bounds; f = true; } else rb.Encapsulate(r.bounds); }
            Bounds cb = default; bool g2 = false;
            Physics.SyncTransforms();
            foreach (var c in go.GetComponentsInChildren<Collider>()) { if (!g2) { cb = c.bounds; g2 = true; } else cb.Encapsulate(c.bounds); }
            sb.AppendLine($"{p.name}: R {rb.min:F1}..{rb.max:F1}" + (g2 ? $" C {cb.min:F1}..{cb.max:F1}" : ""));
            Object.DestroyImmediate(go);
        }
        return sb.ToString();
    }
}
