using UnityEditor;
using UnityEngine;

/// U09N · soul fire: copy of the U05 fire VFX (KEEP_TECH) recoloured to the necropolis cyan-blue (GD-ENV-002/003 braziers).
public static class U09Vfx
{
    const string Dir = "Assets/DungeonSovereign/Prefabs/VFX/";

    static Gradient Grad(Color a, Color b, Color c)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.45f), new GradientColorKey(c, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    public static string SoulFire()
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "PF_VFX_FIRE.prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "PF_VFX_SOULFIRE";
        int n = 0;
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.9f, 1f), new Color(0.25f, 0.55f, 1f));
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(0.85f, 0.97f, 1f), new Color(0.3f, 0.75f, 1f), new Color(0.15f, 0.25f, 0.7f)));
            n++;
        }
        PrefabUtility.SaveAsPrefabAsset(go, Dir + "PF_VFX_SOULFIRE.prefab");
        Object.DestroyImmediate(go);
        return "soulfire systems " + n;
    }
}
