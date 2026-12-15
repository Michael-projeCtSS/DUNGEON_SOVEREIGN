using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// CP029: render-quality audit of the necropolis world – z-fighting candidates (coplanar overlapping surfaces,
/// exact duplicates), camera depth range, URP AA/shadow settings, texture sampling (mips, aniso), materials.
public static class U09RenderAudit
{
    const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity";

    class Face { public Renderer r; public Vector3 n; public float d; public Bounds b; public float area; public List<Vector3> tris = new(); }

    public static string Run(string outPath)
    {
        EditorSceneManager.OpenScene(Scene);
        var sb = new StringBuilder();
        var cam = Camera.main;
        sb.AppendLine($"camera near {cam.nearClipPlane} far {cam.farClipPlane} ratio {cam.farClipPlane / cam.nearClipPlane:0} fov {cam.fieldOfView}");
        var cd = cam.GetComponent<UniversalAdditionalCameraData>();
        if (cd) sb.AppendLine($"camera AA {cd.antialiasing} quality {cd.antialiasingQuality} postFX {cd.renderPostProcessing} depthTex {cd.requiresDepthTexture}");
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp) sb.AppendLine($"URP {urp.name}: renderScale {urp.renderScale} msaa {urp.msaaSampleCount} hdr {urp.supportsHDR} shadowDist {urp.shadowDistance} cascades {urp.shadowCascadeCount} depthBias {urp.shadowDepthBias} normalBias {urp.shadowNormalBias} mainShadowRes {urp.mainLightShadowmapResolution} addShadowRes {urp.additionalLightsShadowmapResolution} soft {urp.supportsSoftShadows} upscale {urp.upscalingFilter}");
        sb.AppendLine($"quality level {QualitySettings.names[QualitySettings.GetQualityLevel()]} aniso {QualitySettings.anisotropicFiltering} mipBias? lodBias {QualitySettings.lodBias}");
        var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
        sb.AppendLine($"lights {lights.Length}, shadowed {lights.Count(l => l.shadows != LightShadows.None)}: " + string.Join("; ", lights.Where(l => l.shadows != LightShadows.None).Take(12).Select(l => $"{l.name}({l.type}, bias {l.shadowBias:0.###}/{l.shadowNormalBias:0.###}, col {ColorUtility.ToHtmlStringRGB(l.color)}, I {l.intensity:0.0})")));

        // ---- planar faces per renderer (from the mesh triangles, grouped by plane)
        var faces = new List<Face>();
        var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList();
        sb.AppendLine($"mesh renderers {rends.Count}");
        foreach (var r in rends)
        {
            var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
            if (!m || !m.isReadable) continue;
            var v = m.vertices; var t = m.triangles; var M = r.transform.localToWorldMatrix;
            var planes = new Dictionary<(int, int, int, int), Face>();
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i + 1]]), c = M.MultiplyPoint3x4(v[t[i + 2]]);
                var cr = Vector3.Cross(b - a, c - a); float area = cr.magnitude * 0.5f;
                if (area < 0.05f) continue;
                var n = cr.normalized; float d = Vector3.Dot(n, a);
                var key = (Mathf.RoundToInt(n.x * 50), Mathf.RoundToInt(n.y * 50), Mathf.RoundToInt(n.z * 50), Mathf.RoundToInt(d * 50));
                var tb = new Bounds(a, Vector3.zero); tb.Encapsulate(b); tb.Encapsulate(c);
                if (!planes.TryGetValue(key, out var p)) planes[key] = p = new Face { r = r, n = n, d = d, b = tb };
                p.b.Encapsulate(tb); p.area += area; p.tris.Add(a); p.tris.Add(b); p.tris.Add(c);
            }
            foreach (var p in planes.Values) if (p.area > 0.5f) faces.Add(p);
        }
        // coplanar, same facing, overlapping, different renderers
        var hits = new List<(float score, string s)>();
        var byKey = faces.GroupBy(f => (Mathf.RoundToInt(f.n.x * 20), Mathf.RoundToInt(f.n.y * 20), Mathf.RoundToInt(f.n.z * 20)));
        foreach (var g in byKey)
        {
            var list = g.OrderBy(f => f.d).ToList();
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count && list[j].d - list[i].d < 0.012f; j++)
                {
                    var A = list[i]; var B = list[j];
                    if (A.r == B.r) continue;
                    var ib = Intersect(A.b, B.b, 0.01f);
                    if (ib == null) continue;
                    float ov = Covered(A, B, ib.Value);
                    if (ov < 0.1f) continue;
                    hits.Add((ov, $"{Path(A.r)} ⟷ {Path(B.r)} · n {A.n:F1} Δd {(B.d - A.d) * 1000:0.0} mm · overlap ≈{ov:0.0} m²"));
                }
        }
        var up = hits.Where(h => h.s.Contains("n (0.0, 1.0, 0.0)")).ToList();
        sb.AppendLine($"UP-FACING (floors, stairs, platforms) OVERLAPS: {up.Count}, {up.Sum(h => h.score):0} m²");
        foreach (var h in up.OrderByDescending(h => h.score).Take(40)) sb.AppendLine("  " + h.s);
        sb.AppendLine($"COPLANAR OVERLAPS (z-fighting candidates): {hits.Count}, {hits.Sum(h => h.score):0} m²");
        foreach (var h in hits.OrderByDescending(h => h.score).Take(60)) sb.AppendLine("  " + h.s);
        // categories of offenders
        var cat = hits.SelectMany(h => h.s.Split('⟷').Take(2)).Select(x => x.Trim().Split('/').Last().Split(' ')[0]).GroupBy(x => System.Text.RegularExpressions.Regex.Replace(x, @"[\s_\(\)\d]+$", "")).OrderByDescending(x => x.Count()).Take(25);
        sb.AppendLine("offender names: " + string.Join(", ", cat.Select(c => $"{c.Key}×{c.Count()}")));

        // exact duplicates
        var dups = rends.Where(r => r.GetComponent<MeshFilter>()?.sharedMesh).GroupBy(r => (r.GetComponent<MeshFilter>().sharedMesh, Vector3Int.RoundToInt(r.transform.position * 100), Vector3Int.RoundToInt(r.transform.eulerAngles)))
            .Where(g => g.Count() > 1).ToList();
        sb.AppendLine($"EXACT DUPLICATES: {dups.Count} groups, {dups.Sum(g => g.Count() - 1)} extra renderers");
        foreach (var g in dups.Take(30)) sb.AppendLine("  " + string.Join(" | ", g.Select(Path)));

        // textures
        var texs = new Dictionary<Texture, int>();
        foreach (var r in rends) foreach (var mat in r.sharedMaterials) if (mat)
                    foreach (var id in mat.GetTexturePropertyNameIDs()) { var tx = mat.GetTexture(id); if (tx) texs[tx] = texs.TryGetValue(tx, out var c) ? c + 1 : 1; }
        int noMip = 0, lowAniso = 0, point = 0;
        var tsb = new StringBuilder();
        foreach (var kv in texs.OrderByDescending(k => k.Value))
        {
            var tx = kv.Key; bool mip = tx.mipmapCount > 1;
            var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tx)) as TextureImporter;
            if (!mip) noMip++; if (tx.anisoLevel < 4) lowAniso++; if (tx.filterMode == FilterMode.Point) point++;
            tsb.AppendLine($"  {tx.name} {tx.width}x{tx.height} mips {tx.mipmapCount} aniso {tx.anisoLevel} filter {tx.filterMode} bias {tx.mipMapBias} {(imp ? $"type {imp.textureType} maxSize {imp.maxTextureSize} streaming {imp.streamingMipmaps} mipFilter {imp.mipmapFilter}" : "(no importer)")} uses {kv.Value}");
        }
        sb.AppendLine($"TEXTURES {texs.Count}: no mips {noMip}, aniso<4 {lowAniso}, point {point}");
        sb.Append(tsb);
        // materials
        var mats = rends.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
        sb.AppendLine($"MATERIALS {mats.Count}: " + string.Join("; ", mats.GroupBy(m => m.shader.name).Select(g => $"{g.Key}×{g.Count()}")));
        foreach (var m in mats.Take(80))
            sb.AppendLine($"  {m.name} [{m.shader.name}] smooth {(m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : -1):0.00} metal {(m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : -1):0.00} normal {(m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") ? "yes" : "no")} base {(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-")} tiling {(m.HasProperty("_BaseMap") ? m.GetTextureScale("_BaseMap").ToString("F2") : "")}");
        File.WriteAllText(outPath, sb.ToString());
        return $"{hits.Count} coplanar, {dups.Count} dup groups, {texs.Count} textures (no mips {noMip}, aniso<4 {lowAniso}) → {outPath}";
    }

    /// Area (m²) of the intersection box region covered by triangles of BOTH faces, by sampling a 12x12 grid in the plane.
    static float Covered(Face A, Face B, Bounds ib)
    {
        var n = A.n; var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var v = Vector3.Cross(n, u);
        var c = ib.center; var e = ib.extents;
        float hu = Mathf.Abs(Vector3.Dot(u, new Vector3(e.x, 0, 0))) + Mathf.Abs(Vector3.Dot(u, new Vector3(0, e.y, 0))) + Mathf.Abs(Vector3.Dot(u, new Vector3(0, 0, e.z)));
        float hv = Mathf.Abs(Vector3.Dot(v, new Vector3(e.x, 0, 0))) + Mathf.Abs(Vector3.Dot(v, new Vector3(0, e.y, 0))) + Mathf.Abs(Vector3.Dot(v, new Vector3(0, 0, e.z)));
        if (hu < 0.02f || hv < 0.02f) return 0;
        int hit = 0, N = 12;
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                var p = c + u * hu * ((i + 0.5f) / N * 2 - 1) + v * hv * ((j + 0.5f) / N * 2 - 1);
                if (In(A, p) && In(B, p)) hit++;
            }
        return hit / (float)(N * N) * (4 * hu * hv);
    }

    static bool In(Face f, Vector3 p)
    {
        var t = f.tris;
        for (int i = 0; i < t.Count; i += 3)
        {
            Vector3 a = t[i], b = t[i + 1], c = t[i + 2];
            var q = p - f.n * Vector3.Dot(f.n, p - a);
            Vector3 v0 = c - a, v1 = b - a, v2 = q - a;
            float d00 = Vector3.Dot(v0, v0), d01 = Vector3.Dot(v0, v1), d02 = Vector3.Dot(v0, v2), d11 = Vector3.Dot(v1, v1), d12 = Vector3.Dot(v1, v2);
            float inv = 1 / (d00 * d11 - d01 * d01 + 1e-12f);
            float uu = (d11 * d02 - d01 * d12) * inv, vv = (d00 * d12 - d01 * d02) * inv;
            if (uu >= -0.001f && vv >= -0.001f && uu + vv <= 1.001f) return true;
        }
        return false;
    }

    static Bounds? Intersect(Bounds a, Bounds b, float pad)
    {
        var min = Vector3.Max(a.min, b.min); var max = Vector3.Min(a.max, b.max);
        if (max.x < min.x - pad || max.y < min.y - pad || max.z < min.z - pad) return null;
        var bb = new Bounds(); bb.SetMinMax(min, Vector3.Max(min, max)); return bb;
    }

    static string Path(Renderer r)
    {
        var t = r.transform; var s = t.name; int k = 0;
        while (t.parent && k++ < 3) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}
