using UnityEditor.SceneManagement;
public static class CleanScene {
    public static string Run() {
        var s = EditorSceneManager.GetActiveScene();
        string info = s.path + " dirty=" + s.isDirty;
        if (s.isDirty && s.path.Contains("/Scenes/Characters/U09_")) EditorSceneManager.SaveScene(s);   // generated, gitignored lineup scenes only
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        return info + " -> new untitled scene";
    }
}
