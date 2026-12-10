using System.Linq;
using UnityEditor;
using UnityEngine;
using DungeonSovereign.Characters;
/// U09 · DSM cape refit import (tools/blender/u09_dsm_cape_refit.py -> SK_DSM_Full_Rig.fbx) and cloth freedom bake
public static class U09CapeRefit
{
    const string Fbx = "Assets/DungeonSovereign/Art/Characters/Unique/DeathSovereignM/SK_DSM_Full_Rig.fbx";
    const string Pf = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
    public static string Reimport()
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        mi.isReadable = true; mi.SaveAndReimport();
        var cape = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Mesh>().First(m => m.name.Contains("Cape"));
        // Unity Cloth welds coincident vertices: one particle per unique position, in order of first occurrence
        var cols = cape.colors; var vs = cape.vertices; var seen = new System.Collections.Generic.Dictionary<Vector3, int>();
        var frl = new System.Collections.Generic.List<float>(); var pos = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < vs.Length; i++) if (!seen.ContainsKey(vs[i])) { seen[vs[i]] = frl.Count; frl.Add(cols[i].r); pos.Add(vs[i]); }
        var fr = frl.ToArray();
        System.IO.File.WriteAllText("../../.local/u09/cape_refit/freedom_pos.txt", string.Join(" ", pos.Select(p => string.Join(",", new[] { p.x, p.y, p.z }.Select(f => f.ToString("R", System.Globalization.CultureInfo.InvariantCulture))))));
        mi.isReadable = false; mi.SaveAndReimport();
        System.IO.File.WriteAllText("../../.local/u09/cape_refit/freedom.txt", string.Join(" ", fr.Select(f => f.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture))));
        return $"cape v{cape.vertexCount} unique {fr.Length} pinned {fr.Count(f => f < 0.005f)} -> freedom.txt";
    }
    public static string Apply()
    {
        var fr = System.IO.File.ReadAllText("../../.local/u09/cape_refit/freedom.txt").Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var sb = new System.Text.StringBuilder($"freedom {fr.Length} pinned {fr.Count(f => f < 0.005f)}; ");
        foreach (var p in new[] { "PF_U09_DSM_Full", "PF_U09_DSM_ArmedBase", "PF_U09_DSM_Armed" })
        {
            var root = PrefabUtility.LoadPrefabContents(Pf + p + ".prefab");
            var cr = root.GetComponent<CapeClothRig>(); bool found = cr != null;
            if (cr) { cr.freedom = fr; cr.freedomPos = System.IO.File.ReadAllText("../../.local/u09/cape_refit/freedom_pos.txt").Split(' ').Select(t => { var q = t.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return new Vector3(q[0], q[1], q[2]); }).ToArray(); cr.pinFromVertexColor = true; cr.armColliders = true; }
            PrefabUtility.SaveAsPrefabAsset(root, Pf + p + ".prefab"); PrefabUtility.UnloadPrefabContents(root);
            sb.Append($"| {p}: rig {(found ? "baked" : "NONE")} ");
        }
        return sb.ToString();
    }
}
