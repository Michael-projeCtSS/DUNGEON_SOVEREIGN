using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

/// OPERATION CHARACTER RECONSTRUCTION, phase A1: inventory of every character prefab in main - GUID, source models
/// (path, mtime, sha1), triangles, parts, bones, avatar (Jaw/Eye mapping), blend shapes, controller, materials and
/// textures, and whether the necropolis world scene (or the prefab registry) uses it. U09CharInventory.Run(outJson)
public static class U09CharInventory
{
    const string Scene = "Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity";

    static string Sha(string assetPath)
    {
        var full = Path.GetFullPath(assetPath);
        if (!File.Exists(full)) return "";
        using var s = File.OpenRead(full); using var h = SHA1.Create();
        return System.BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").Substring(0, 12).ToLowerInvariant();
    }

    public static string Run(string outJson)
    {
        var used = new HashSet<string>(AssetDatabase.GetDependencies(Scene, true));
        foreach (var reg in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/DungeonSovereign/Resources" }).Select(AssetDatabase.GUIDToAssetPath))
            if (reg.ToLowerInvariant().Contains("prefab")) foreach (var d in AssetDatabase.GetDependencies(reg, true)) used.Add(d);
        var rows = new List<string>();
        foreach (var p in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/DungeonSovereign/Prefabs/Characters" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (!go) continue;
            var deps = AssetDatabase.GetDependencies(p, true);
            var models = deps.Where(d => d.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) || d.EndsWith(".glb") || d.EndsWith(".obj")).ToList();
            var tex = deps.Where(d => d.EndsWith(".png") || d.EndsWith(".jpg") || d.EndsWith(".tga")).Select(d => AssetDatabase.LoadAssetAtPath<Texture2D>(d)).Where(t => t).ToList();
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var mr = go.GetComponentsInChildren<MeshFilter>(true);
            long tris = smr.Where(s => s.sharedMesh).Sum(s => (long)s.sharedMesh.triangles.Length / 3) + mr.Where(m => m.sharedMesh).Sum(m => (long)m.sharedMesh.triangles.Length / 3);
            int bones = smr.SelectMany(s => s.bones ?? new Transform[0]).Where(b => b).Distinct().Count();
            int shapes = smr.Where(s => s.sharedMesh).Sum(s => s.sharedMesh.blendShapeCount);
            var shapeNames = smr.Where(s => s.sharedMesh).SelectMany(s => Enumerable.Range(0, s.sharedMesh.blendShapeCount).Select(i => s.sharedMesh.GetBlendShapeName(i))).Distinct().Take(6);
            var an = go.GetComponentInChildren<Animator>(true);
            var hum = an && an.avatar && an.avatar.isHuman ? an.avatar.humanDescription.human.Select(h => h.humanName).ToHashSet() : new HashSet<string>();
            var parts = go.GetComponentsInChildren<Renderer>(true).Select(r => r.name).ToList();
            var mats = go.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct().ToList();
            bool inWorld = used.Contains(p);
            string Esc(string s) => s.Replace("\\", "/").Replace("\"", "'");
            rows.Add("{" + $"\"prefab\":\"{Esc(p)}\",\"guid\":\"{AssetDatabase.AssetPathToGUID(p)}\",\"inWorld\":{inWorld.ToString().ToLower()},\"tris\":{tris},\"renderers\":{parts.Count},\"bones\":{bones}," +
                $"\"human\":{(hum.Count > 0).ToString().ToLower()},\"jaw\":{hum.Contains("Jaw").ToString().ToLower()},\"eyes\":{hum.Contains("LeftEye").ToString().ToLower()},\"blendshapes\":{shapes},\"shapeNames\":[{string.Join(",", shapeNames.Select(s => "\"" + Esc(s) + "\""))}]," +
                $"\"controller\":\"{Esc(an && an.runtimeAnimatorController ? an.runtimeAnimatorController.name : "")}\",\"materials\":{mats.Count},\"texMax\":{(tex.Count > 0 ? tex.Max(t => t.width) : 0)},\"textures\":{tex.Count}," +
                $"\"parts\":[{string.Join(",", parts.Take(24).Select(s => "\"" + Esc(s) + "\""))}]," +
                $"\"models\":[{string.Join(",", models.Select(m => "{\"path\":\"" + Esc(m) + "\",\"guid\":\"" + AssetDatabase.AssetPathToGUID(m) + "\",\"mtime\":\"" + File.GetLastWriteTime(Path.GetFullPath(m)).ToString("yyyy-MM-dd HH:mm") + "\",\"sha1\":\"" + Sha(m) + "\"}"))}]" + "}");
        }
        File.WriteAllText(outJson, "[\n" + string.Join(",\n", rows) + "\n]");
        return $"{rows.Count} prefabs, in world: {rows.Count(r => r.Contains("\"inWorld\":true"))}";
    }
}
