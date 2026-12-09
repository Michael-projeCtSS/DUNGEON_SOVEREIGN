using System.IO;
using UnityEditor;
using UnityEngine;

namespace DungeonSovereign.Editor
{
    /// <summary>
    /// U08 · UNIQUE_FIXED characters (complete authored models): texture import settings, URP Lit material with separate
    /// metallic-smoothness, normal and occlusion maps, and a prefab without colliders. Pivot between the feet, front +Z.
    /// </summary>
    public static class U08UniqueCharacterBuilder
    {
        public const string ArtRoot = "Assets/DungeonSovereign/Art/Characters/Unique/";
        public const string PrefabRoot = "Assets/DungeonSovereign/Prefabs/Characters/Unique/";
        public const string PropArtRoot = "Assets/DungeonSovereign/Art/Environment/Monumental/";
        public const string PropPrefabRoot = "Assets/DungeonSovereign/Prefabs/Environment/Monumental/";

        static void Tex(string path, bool srgb, bool normal = false)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) throw new FileNotFoundException(path);
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = srgb;
            ti.maxTextureSize = 4096;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        /// <summary>folder: e.g. "DeathSovereign"; name: texture/mesh suffix e.g. "DeathSovereign_v0".</summary>
        public static GameObject Build(string folder, string name, string meshFile) =>
            Make(ArtRoot, PrefabRoot, folder, name, meshFile, false);

        /// <summary>A variant mesh (same UVs) that reuses another version's textures, e.g. the body without the sword.</summary>
        public static GameObject BuildVariant(string folder, string name, string meshFile, string textureName) =>
            Make(ArtRoot, PrefabRoot, folder, name, meshFile, false, textureName);

        /// <summary>U08G monumental props (statue, throne, gate, pillar): same material path, static, one MeshCollider for NavMesh and camera cutaway.</summary>
        public static GameObject BuildProp(string folder, string name, string meshFile) =>
            Make(PropArtRoot, PropPrefabRoot, folder, name, meshFile, true);

        /// A part split from a prop (e.g. the opening doors of a gate) that shares the prop's texture set.
        public static GameObject BuildPropVariant(string folder, string name, string meshFile, string textureName) =>
            Make(PropArtRoot, PropPrefabRoot, folder, name, meshFile, true, textureName);

        static GameObject Make(string artRoot, string prefabRoot, string folder, string name, string meshFile, bool prop, string textureName = null)
        {
            string dir = artRoot + folder + "/";
            string t = dir + "T_" + (textureName ?? name) + "_";
            Tex(t + "BaseColor.png", true);
            Tex(t + "MetallicSmoothness.png", false);
            Tex(t + "Occlusion.png", false);
            Tex(t + "Normal.png", false, true);
            var mi = (ModelImporter)AssetImporter.GetAtPath(dir + meshFile);
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = mi.importLights = false;
            mi.SaveAndReimport();

            string matPath = dir + "M_" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + "BaseColor.png"));
            mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + "MetallicSmoothness.png"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + "Normal.png"));
            mat.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(t + "Occlusion.png"));
            mat.SetFloat("_Metallic", 1f);
            mat.SetFloat("_Smoothness", 0.6f);
            mat.SetFloat("_BumpScale", 1f);
            mat.SetFloat("_OcclusionStrength", 0.8f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_NORMALMAP");
            mat.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(mat);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(dir + meshFile);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = "PF_U08_" + name;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            if (prop)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                foreach (var t2 in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t2.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            }
            Directory.CreateDirectory(prefabRoot);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabRoot + go.name + ".prefab");
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            return prefab;
        }
    }
}
