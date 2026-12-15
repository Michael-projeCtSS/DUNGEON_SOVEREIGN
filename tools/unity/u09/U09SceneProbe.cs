using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using DungeonSovereign.Architect.View;

public static class U09SceneProbe
{
    public static string Stairs()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        var sb = new StringBuilder();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.name.Contains("Stairs") || r.name.Contains("Flight") || r.name.Contains("Landing")))
            sb.AppendLine($"{r.transform.parent?.parent?.name}/{r.transform.parent?.name}/{r.name} c {r.bounds.center:F1} size {r.bounds.size:F1} rotY {r.transform.eulerAngles.y:0}");
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        foreach (var room in w.rooms) sb.AppendLine($"room {room.name} anchor {(room.anchor ? room.anchor.position.ToString("F1") : "-")} enc {(room.encounter ? room.encounter.position.ToString("F1") : "-")} arena {room.arena}");
        sb.AppendLine($"heroStart {w.heroStart.position:F1}");
        var f = Object.FindAnyObjectByType<DungeonSovereign.Cameras.OcclusionFader>();
        sb.AppendLine($"fader roots: {string.Join(",", f.roots.Select(x => x ? x.name : "null"))} corridor {f.corridor} ceiling {f.ceiling} wallH {f.wallHeight}");
        return sb.ToString();
    }
}
