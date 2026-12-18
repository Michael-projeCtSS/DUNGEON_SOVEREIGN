// Only the in-memory catalogue creation path is needed outside the editor.
namespace UnityEngine
{
    public class Object
    {
        public string name; public static implicit operator bool(Object obj) => obj != null;
        public static void DestroyImmediate(Object o, bool allow) => throw new System.NotSupportedException();
    }
    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() => System.Activator.CreateInstance<T>();
    }
}
namespace UnityEditor
{
    public static class AssetDatabase
    {
        static object catalog;
        public static T LoadAssetAtPath<T>(string path) => (T)catalog;
        public static bool IsValidFolder(string path) => true;
        public static void CreateFolder(string parent, string name) {}
        public static void CreateAsset(object asset, string path) => catalog = asset;
        public static UnityEngine.Object[] LoadAllAssetsAtPath(string path) => new UnityEngine.Object[0];
        public static void AddObjectToAsset(object obj, object parent) {}
        public static void ImportAsset(string path) {}
        public static void SaveAssets() {}
    }
    public static class EditorUtility { public static void SetDirty(object o) {} }
}
namespace UnityEngine
{
    using System.Runtime.Serialization.Json;
    using System.IO;
    using System.Text;
    // The layout builder deep-clones its own in-memory data. No user save files.
    public static class JsonUtility
    {
        public static string ToJson(object value, bool pretty = false)
        {
            using var stream = new MemoryStream();
            new DataContractJsonSerializer(value.GetType()).WriteObject(stream, value);
            return Encoding.UTF8.GetString(stream.ToArray());
        }
        public static T FromJson<T>(string text)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
            return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
        }
    }
}
