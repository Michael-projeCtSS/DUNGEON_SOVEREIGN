using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// CP048 · Borin armour black-artifact diagnosis (read only): per renderer of the Borin candidate prefab - triangles
/// whose stored vertex normals point against the face winding (renders black under URP lit), zero/degenerate normals,
/// missing tangents with a normal map, material cull mode and normal-map strength, shadow casting.
/// U09ArmorDiag.Run("<prefab>")
public static class U09ArmorDiag
{
    public static string Run(string prefab)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
        if (!go) return "missing " + prefab;
        var log = new List<string>();
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
            if (!m) continue;
            var path = AssetDatabase.GetAssetPath(m);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp && !imp.isReadable && !m.isReadable) { log.Add($"{r.name}: not readable ({path})"); continue; }
            var v = m.vertices; var n = m.normals; var t = m.tangents; var tri = m.triangles;
            int flipped = 0, zeroN = 0, total = tri.Length / 3;
            for (int i = 0; i < tri.Length; i += 3)
            {
                var a = v[tri[i]]; var b = v[tri[i + 1]]; var c = v[tri[i + 2]];
                var fn = Vector3.Cross(b - a, c - a); if (fn.sqrMagnitude < 1e-14f) continue;
                var vn = n.Length > 0 ? n[tri[i]] + n[tri[i + 1]] + n[tri[i + 2]] : Vector3.zero;
                if (vn.sqrMagnitude < 1e-8f) zeroN++;
                else if (Vector3.Dot(fn, vn) < 0) flipped++;
            }
            var mats = r.sharedMaterials.Where(x => x).Select(x => $"{x.name}(cull {(x.HasProperty("_Cull") ? x.GetFloat("_Cull").ToString() : "-")}, bump {(x.HasProperty("_BumpScale") && x.GetTexture("_BumpMap") ? x.GetFloat("_BumpScale").ToString("0.0") : "-")}, smooth {(x.HasProperty("_Smoothness") ? x.GetFloat("_Smoothness").ToString("0.00") : "-")}, metal {(x.HasProperty("_Metallic") ? x.GetFloat("_Metallic").ToString("0.00") : "-")})");
            log.Add($"{r.name}: tris {total} flipped {flipped} ({100f * flipped / Mathf.Max(1, total):0.0}%) zeroN {zeroN} tangents {(t.Length > 0 ? "yes" : "NO")} shadows {r.shadowCastingMode} | {string.Join("; ", mats)}");
        }
        return string.Join("\n", log);
    }
}
