// CP037 (ENV): room-by-room light pass on U09_Necropolis_World from the Play Mode audit (tools/unity/u09/U09RoomWalk.cs,
// reports/U09/data/room_light_cp037_before.json). Versioned copy: tools/unity/u09/U09RoomLightTune.cs.
// Dark rooms (crushed blacks > 35% of the game frame): Ossuarium, Przedsionek krypty, Sanktuarium pieczęci - key lights
// up and the room ambient x1.3. Overexposed room (Krypta Pana Kości, 2.9% clipped, pink floor): the two big key lights
// down. Lights are matched by path and room; each change is logged old -> new. Saves the scene.
using System.Linq;
using DungeonSovereign.Architect.View;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class U09RoomLightTune
{
    static readonly (string room, string light, float intensity, float range)[] Lights =
    {
        ("Ossuarium", "W_Lights/Oss_Circle", 40f, 30f), ("Ossuarium", "W_Lights/Oss_Stair", 26f, 20f),
        ("Przedsionek krypty", "W_Lights/Brazier", 48f, 16f),
        ("Sanktuarium pieczęci", "W_Lights/San_Crystal", 70f, 34f), ("Sanktuarium pieczęci", "W_Lights/San_Dome", 28f, 36f),
        ("Krypta Pana Kości", "W_Krypta/Rotunda_Lights/Crystal_Core", 400f, 38f), ("Krypta Pana Kości", "W_Krypta/Rotunda_Lights/Altar_Key", 320f, 30f),
    };
    static readonly (string room, float ambient)[] Ambient = { ("Ossuarium", 1.3f), ("Przedsionek krypty", 1.3f), ("Sanktuarium pieczęci", 1.3f) };

    public static string Run(bool save)
    {
        var scene = EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        var w = Object.FindAnyObjectByType<NecropolisWorld>();
        var all = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
        var sb = new System.Text.StringBuilder();
        foreach (var (room, path, intensity, range) in Lights)
        {
            var r = w.Find(room);
            foreach (var l in all.Where(l => w.RoomAt(l.transform.position) == r && Path(l.transform) == path))
            {
                sb.Append($"{room} {path}: I {l.intensity:0.#} -> {intensity:0.#}, R {l.range:0.#} -> {range:0.#}\n");
                l.intensity = intensity; l.range = range;
            }
        }
        foreach (var (room, k) in Ambient)
        {
            var r = w.Find(room); var a = r.ambient; r.ambient = new Color(a.r * k, a.g * k, a.b * k, 1f);
            sb.Append($"{room} ambient {a} -> {r.ambient}\n");
        }
        if (save) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        return sb.ToString();
    }
    static string Path(Transform t) => t.parent ? Path(t.parent) + "/" + t.name : t.name;
}
