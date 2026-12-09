using System.Linq;
using UnityEditor;
using UnityEngine;

/// U09 · Unity 6 Mesh LOD for monuments (importer-generated LOD chain inside each mesh; no extra prefabs).
public static class U09Lod
{
    static readonly string[] Names = { "GD2Guardian","GD4SoulCrystal","GD1KingStatue","GD2Column","GD4Altar","GD3SoulBrazier","GD4Guardian","GD3Mourner","GD3Colossus","GD4Sarcophagus" };
    public static string Apply()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var n in Names)
        {
            var guid = AssetDatabase.FindAssets("SM_" + n + "_v1 t:Model").FirstOrDefault();
            if (guid == null) { sb.AppendLine(n + " MISSING"); continue; }
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!mi.generateMeshLods) { mi.generateMeshLods = true; mi.SaveAndReimport(); }
            var mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().First();
            var lods = Enumerable.Range(0, mesh.lodCount).Select(l => Enumerable.Range(0, mesh.subMeshCount).Sum(s => (long)mesh.GetLod(s, l).indexCount) / 3);
            sb.AppendLine($"{n} lodCount={mesh.lodCount} tris/LOD={string.Join("/", lods)}");
        }
        return sb.ToString();
    }
}
