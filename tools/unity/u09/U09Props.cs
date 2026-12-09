using UnityEditor;
using UnityEngine;
using DungeonSovereign.Editor;

/// U09 · prefabs for the TRELLIS monuments that passed the geometry + visual gate (queue B, 09.12.2026).
public static class U09Props
{
    static readonly string[,] Items = {
        {"Throne","GD2Guardian"}, {"Ossuary","GD4SoulCrystal"}, {"Statues","GD1KingStatue"}, {"Pillars","GD2Column"},
        {"Ossuary","GD4Altar"}, {"Props","GD3SoulBrazier"}, {"Statues","GD4Guardian"}, {"Statues","GD3Mourner"}, {"Statues","GD3Colossus"},
    };
    public static string All()
    {
        AssetDatabase.Refresh();
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < Items.GetLength(0); i++)
        {
            var p = U08UniqueCharacterBuilder.BuildProp(Items[i, 0], Items[i, 1] + "_v1", "SM_" + Items[i, 1] + "_v1.fbx"); var path = AssetDatabase.GetAssetPath(p);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var b = new Bounds(); bool first = true; int tris = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                tris += mf.sharedMesh.triangles.Length / 3;
                var rb = mf.GetComponent<Renderer>().bounds; if (first) { b = rb; first = false; } else b.Encapsulate(rb);
            }
            sb.AppendLine($"{Items[i,1]} {path} tris={tris} size={b.size}");
        }
        return sb.ToString();
    }
}
