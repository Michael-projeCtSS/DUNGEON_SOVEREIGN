using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// CP026 probe: can a single-submesh body keep Mesh LODs after the ModularOutfit rebuild?
public static class U09LodProbe
{
    public static string Run()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Heroes/PF_U09_HERO_TANK_C_MOD.prefab");
        var outfit = go.GetComponentInChildren<DungeonSovereign.Characters.ModularOutfit>();
        var src = outfit.body.sharedMesh;
        int lods = src.lodCount, subs = src.subMeshCount;
        var s = $"src {src.name} subs {subs} lods {lods} readable {src.isReadable}\n";
        for (int l = 0; l < lods; l++) s += $"  lod{l} sub0 tris {src.GetTriangles(0, l, true).Length / 3} range {src.GetLod(0, l).indexStart}/{src.GetLod(0, l).indexCount} sub0 desc {src.GetSubMesh(0).indexStart}/{src.GetSubMesh(0).indexCount}\n";
        // rebuild: visible = all submeshes except 1
        var m = Object.Instantiate(src);
        var per = new List<int>[lods];
        for (int l = 0; l < lods; l++) { per[l] = new List<int>(); for (int sub = 0; sub < subs; sub++) if (sub != 1) per[l].AddRange(src.GetTriangles(sub, l, true)); }
        var all = per.SelectMany(x => x).ToArray();
        m.subMeshCount = 1;
        m.SetIndices(all, MeshTopology.Triangles, 0, true, 0);
        var ranges = new MeshLodRange[lods];
        int at = 0;
        for (int l = 0; l < lods; l++) { ranges[l] = new MeshLodRange((uint)at, (uint)per[l].Count); at += per[l].Count; }
        m.lodCount = lods;
        m.SetLods(ranges, 0, UnityEngine.Rendering.MeshUpdateFlags.Default);
        s += $"rebuilt subs {m.subMeshCount} lods {m.lodCount} idx {m.GetIndexCount(0)}\n";
        for (int l = 0; l < m.lodCount; l++) s += $"  lod{l} tris {m.GetTriangles(0, l, true).Length / 3} expect {per[l].Count / 3}\n";
        Object.DestroyImmediate(m);
        return s;
    }
}
