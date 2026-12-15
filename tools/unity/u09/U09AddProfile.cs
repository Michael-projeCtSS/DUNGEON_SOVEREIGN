using UnityEditor.SceneManagement;
using UnityEngine;
using DungeonSovereign.Cameras;
public static class U09AddProfile
{
    public static string Run()
    {
        EditorSceneManager.OpenScene("Assets/DungeonSovereign/Scenes/Dungeon/U09_Necropolis_World.unity");
        var cam = Camera.main;
        var gp = cam.GetComponent<GraphicsProfile>() ?? cam.gameObject.AddComponent<GraphicsProfile>();
        gp.aa = AaMode.SMAA; gp.renderScale = 1.5f; gp.applyOnStart = true;
        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene); EditorSceneManager.SaveScene(cam.gameObject.scene);
        return $"{cam.name}: {gp.Current}, near {cam.nearClipPlane} far {cam.farClipPlane}";
    }
}
