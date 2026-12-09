using System.Collections.Generic;
using System.IO;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Diagnostic: DS v2 in one pose with all layers / body only / cape only (which mesh makes the front flap in Cast).
public static class U09DSLayer
{
    public static string Run(string state, float t, float yaw)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.4f, 0.42f, 0.48f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.5f; key.transform.eulerAngles = new Vector3(38, -30, 0);
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f); cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 28;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v2.prefab"));
        var an = go.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var smrs = go.GetComponentsInChildren<SkinnedMeshRenderer>(); foreach (var s in smrs) s.forceMatrixRecalculationPerRender = true;
        an.Rebind(); an.Play(state, 0, t); an.Update(0f); go.GetComponent<WeaponGrip>()?.Step(10f);
        var cs = go.GetComponent<CapeSpring>(); cs.Build(); cs.ResetPose(); for (int i = 0; i < 45; i++) cs.Step(1f / 30f);
        var c = new Vector3(0, 1.5f, 0); var from = c + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.4f, 8.6f);
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
        int w = 560, h = 640; var sheet = new Texture2D(w * 3, h, TextureFormat.RGB24, false);
        for (int m = 0; m < 3; m++)
        {
            foreach (var s in smrs) s.enabled = m == 0 || (m == 1 ? !s.name.Contains("Cape") : s.name.Contains("Cape"));
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tx = new Texture2D(w, h, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, w, h), 0, 0); tx.Apply();
            sheet.SetPixels(m * w, 0, w, h, tx.GetPixels()); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt);
        }
        string p = $"../../reports/U09/review/DS_rig/layers_{state}_{t:0.00}.png"; Directory.CreateDirectory(Path.GetDirectoryName(p));
        File.WriteAllBytes(p, sheet.EncodeToPNG());
        return p;
    }
}
