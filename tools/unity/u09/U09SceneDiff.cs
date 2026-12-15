using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// CP029: compares renderer bounds of the open necropolis scene with a reference copy (the committed scene) —
/// how far the world fix moved/scaled anything.
public static class U09SceneDiff
{
    public static string Run(string refScene)
    {
        var cur = EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        var a = Snap();
        var reference = EditorSceneManager.OpenScene(refScene, OpenSceneMode.Additive);
        var b = Snap(reference);
        EditorSceneManager.CloseScene(reference, true);
        var d = new List<(float, string)>();
        foreach (var kv in a) if (b.TryGetValue(kv.Key, out var o)) { float m = Mathf.Max((kv.Value.min - o.min).magnitude, (kv.Value.max - o.max).magnitude); if (m > 0.0005f) d.Add((m, kv.Key)); }
        var top = d.OrderByDescending(x => x.Item1).Take(8).Select(x => $"{x.Item2} {x.Item1 * 100:0.0}cm");
        return $"changed {d.Count}/{a.Count}, max {d.Max(x => x.Item1) * 100:0.0} cm, >5cm {d.Count(x => x.Item1 > 0.05f)}; " + string.Join("; ", top);
    }

    static Dictionary<string, Bounds> Snap(UnityEngine.SceneManagement.Scene? s = null)
    {
        var dict = new Dictionary<string, Bounds>();
        var scene = s ?? EditorSceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var t = r.transform; var key = ""; while (t) { key = t.GetSiblingIndex() + "/" + key; t = t.parent; }
                dict[key + r.name] = r.bounds;
            }
        return dict;
    }
}
