using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// CP026 (GD CP025 §3): bring the reworked armour smoothness maps (tools/art/u09_metal_wear.py) into the
// HERO-TANK-C-MOD materials: copy, import as linear data, assign as URP Lit metallic/smoothness map.
public static class U09MatUpdate
{
    const string Dir = "Assets/DungeonSovereign/Art/Characters/Heroes/HERO-TANK-C-MOD/";
    public static string Run(string src)
    {
        var s = "";
        foreach (var f in Directory.GetFiles(src, "T_HERO_TANK_C_*_MetallicSmoothness.png"))
        {
            var tag = Path.GetFileNameWithoutExtension(f).Replace("T_HERO_TANK_C_", "").Replace("_MetallicSmoothness", "");
            if (tag is "BODY" or "HAIR" or "BEARD") continue;
            var dst = Dir + Path.GetFileName(f);
            File.Copy(f, dst, true);
            AssetDatabase.ImportAsset(dst);
            var ti = (TextureImporter)AssetImporter.GetAtPath(dst);
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.maxTextureSize = 2048; ti.mipmapEnabled = true;
            ti.SaveAndReimport();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + $"M_HERO_TANK_C_MOD_{tag}.mat");
            if (mat == null) { s += $"{tag}: no material\n"; continue; }
            mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dst));
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Metallic", 1f); mat.SetFloat("_Smoothness", 1f);
            EditorUtility.SetDirty(mat);
            s += $"{tag}: ok\n";
        }
        AssetDatabase.SaveAssets();
        return s;
    }
}
