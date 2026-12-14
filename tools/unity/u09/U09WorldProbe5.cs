using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09WorldProbe5
{
    // direct children of roots whose world bounds intersect a box
    public static string Run(string scene, float x0, float x1, float z0, float z1)
    {
        var s = EditorSceneManager.OpenScene($"Assets/DungeonSovereign/Scenes/Dungeon/{scene}.unity", OpenSceneMode.Single);
        var sb = new StringBuilder();
        foreach (var r in s.GetRootGameObjects())
            foreach (Transform t in r.transform)
            {
                var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
                if (b.max.x < x0 || b.min.x > x1 || b.max.z < z0 || b.min.z > z1) continue;
                sb.AppendLine($"{r.name}/{t.name} pos {t.position:F1} yaw {t.eulerAngles.y:F0} min {b.min:F1} max {b.max:F1} col {t.GetComponentsInChildren<Collider>().Length}");
            }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        return sb.ToString();
    }
}
