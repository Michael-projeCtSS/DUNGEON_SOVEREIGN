// CP052 Legacy Purge: drop Build Settings entries whose scene no longer exists (archived lab scenes). Reports what it removed.
using System.IO;
using System.Linq;
using UnityEditor;

public static class U09BuildScenesPrune
{
    public static string Run()
    {
        var all = EditorBuildSettings.scenes;
        var keep = all.Where(s => File.Exists(s.path)).ToArray();
        var gone = all.Where(s => !File.Exists(s.path)).Select(s => s.path).ToArray();
        EditorBuildSettings.scenes = keep;
        AssetDatabase.SaveAssets();
        return $"build scenes {all.Length} -> {keep.Length}; removed: {string.Join(", ", gone)}";
    }
}
