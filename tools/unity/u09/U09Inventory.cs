using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// Reporting standard U09+: per-prefab technical card data for tools/report_intel.py (reports/<S>/data/unity_inventory.json).
public static class U09Inventory
{
    [System.Serializable] class Item { public string name, path, animator; public long tris, verts; public int materials, bones, lods, colliders, tex_max; public List<string> scenes = new List<string>(); }
    [System.Serializable] class Inv { public string utc; public List<Item> prefabs = new List<Item>(); public List<string> scenes = new List<string>(); }

    public static string Run(string sprint)
    {
        var inv = new Inv { utc = System.DateTime.UtcNow.ToString("o") };
        var sceneDeps = new Dictionary<string, HashSet<string>>();
        foreach (var sg in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/DungeonSovereign/Scenes" }))
        {
            var sp = AssetDatabase.GUIDToAssetPath(sg); inv.scenes.Add(sp);
            sceneDeps[Path.GetFileNameWithoutExtension(sp)] = new HashSet<string>(AssetDatabase.GetDependencies(sp, true));
        }
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/DungeonSovereign/Prefabs" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (go == null) continue;
            var it = new Item { name = Path.GetFileNameWithoutExtension(p), path = p };
            var mats = new HashSet<Material>(); var meshes = new List<Mesh>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) meshes.Add(mf.sharedMesh);
            foreach (var sm in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (sm.sharedMesh) meshes.Add(sm.sharedMesh); it.bones = Mathf.Max(it.bones, sm.bones.Length); }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m) mats.Add(m);
            foreach (var m in meshes)
            {
                it.verts += m.vertexCount;
                for (int s = 0; s < m.subMeshCount; s++) it.tris += (m.lodCount > 1 ? m.GetLod(s, 0).indexCount : m.GetSubMesh(s).indexCount) / 3;
                it.lods = Mathf.Max(it.lods, m.lodCount);
            }
            var lg = go.GetComponentInChildren<LODGroup>(true); if (lg) it.lods = Mathf.Max(it.lods, lg.lodCount);
            it.materials = mats.Count;
            foreach (var m in mats) foreach (var tn in m.GetTexturePropertyNames()) { var t = m.GetTexture(tn); if (t) it.tex_max = Mathf.Max(it.tex_max, Mathf.Max(t.width, t.height)); }
            it.colliders = go.GetComponentsInChildren<Collider>(true).Length;
            var an = go.GetComponentInChildren<Animator>(true); it.animator = an ? (an.runtimeAnimatorController ? an.runtimeAnimatorController.name : "Animator (no controller)") : "";
            foreach (var kv in sceneDeps) if (kv.Value.Contains(p)) it.scenes.Add(kv.Key);
            inv.prefabs.Add(it);
        }
        var outp = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "reports", sprint, "data", "unity_inventory.json"));
        var sb = new System.Text.StringBuilder();
        string Q(string v) => "\"" + (v ?? "").Replace("\\", "/").Replace("\"", "'") + "\"";
        sb.Append("{\"utc\":").Append(Q(inv.utc)).Append(",\"scenes\":[").Append(string.Join(",", inv.scenes.Select(Q))).Append("],\"prefabs\":[\n");
        sb.Append(string.Join(",\n", inv.prefabs.Select(i => "{\"name\":" + Q(i.name) + ",\"path\":" + Q(i.path) + ",\"tris\":" + i.tris + ",\"verts\":" + i.verts
            + ",\"materials\":" + i.materials + ",\"bones\":" + i.bones + ",\"lods\":" + i.lods + ",\"colliders\":" + i.colliders + ",\"tex_max\":" + i.tex_max
            + ",\"animator\":" + Q(i.animator) + ",\"scenes\":[" + string.Join(",", i.scenes.Select(Q)) + "]}")));
        sb.Append("\n]}\n");
        File.WriteAllText(outp, sb.ToString());
        return $"{inv.prefabs.Count} prefabs, {inv.scenes.Count} scenes -> {outp}";
    }
}
