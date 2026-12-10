using UnityEditor;
using UnityEngine;
using DungeonSovereign.Characters;

/// GD review CP19: heavier cape (natural folds, less wide swing into the body during heavy attacks).
public static class U09DSMCape
{
    public static string Tune(string prefab, float bending, float damping, float accel, float velocity, float stretch)
    {
        var root = PrefabUtility.LoadPrefabContents(prefab);
        var r = root.GetComponent<CapeClothRig>();
        string before = $"bend {r.bending} damp {r.damping} acc {r.worldAccelerationScale} vel {r.worldVelocityScale} stretch {r.stretching} maxDist {r.maxDistance}";
        r.bending = bending; r.damping = damping; r.worldAccelerationScale = accel; r.worldVelocityScale = velocity; r.stretching = stretch;
        PrefabUtility.SaveAsPrefabAsset(root, prefab); PrefabUtility.UnloadPrefabContents(root);
        return before + " -> " + $"bend {bending} damp {damping} acc {accel} vel {velocity} stretch {stretch}";
    }
}
