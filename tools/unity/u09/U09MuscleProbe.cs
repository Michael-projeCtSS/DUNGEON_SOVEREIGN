using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class U09MuscleProbe
{
    public static string Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.6f, 0.62f, 0.68f); RenderSettings.ambientEquatorColor = new Color(0.4f, 0.4f, 0.42f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 2f; key.transform.eulerAngles = new Vector3(30, 60, 0);
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.backgroundColor = new Color(0.15f, 0.16f, 0.18f); cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 30;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Prefabs/Characters/Unique/PF_U09_DeathSovereign_v2_Rig.prefab"));
        var an = go.GetComponent<Animator>();
        foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { s.forceMatrixRecalculationPerRender = true; if (s.name.Contains("Cape")) s.enabled = false; }
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.Rebind(); an.Play("Locomotion", 0, 0f); an.Update(0f);
        var h = new HumanPoseHandler(an.avatar, go.transform);
        var pose = new HumanPose(); h.GetHumanPose(ref pose);
        var base0 = (float[])pose.muscles.Clone(); var bp = pose.bodyPosition; var br = pose.bodyRotation;
        an.enabled = false;
        string[] tests = { "", "Spine Front-Back", "Left Arm Down-Up", "Left Arm Front-Back", "Left Forearm Stretch", "Left Upper Leg Front-Back", "Left Lower Leg Stretch", "Left Hand Down-Up", "Head Turn Left-Right", "Spine Twist Left-Right", "Left Shoulder Front-Back", "Left Arm Twist In-Out" };
        int w = 320, hh = 420; var sheet = new Texture2D(w * tests.Length, hh, TextureFormat.RGB24, false);
        for (int k = 0; k < tests.Length; k++)
        {
            var m = (float[])base0.Clone();
            if (tests[k] != "") m[Array.IndexOf(HumanTrait.MuscleName, tests[k])] += 0.5f;
            pose.muscles = m; pose.bodyPosition = bp; pose.bodyRotation = br;
            h.SetHumanPose(ref pose);
            // side view: camera on the character's left (+X world), looking -X; character faces +Z
            var c = new Vector3(0, 1.5f, 0); var from = c + new Vector3(7.5f, 0.3f, 2.5f);
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
            var rt = new RenderTexture(w, hh, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tx = new Texture2D(w, hh, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, w, hh), 0, 0); tx.Apply();
            sheet.SetPixels(k * w, 0, w, hh, tx.GetPixels()); RenderTexture.active = null; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt);
        }
        string p = "../../reports/U09/review/DS_anim/muscle_probe.png"; Directory.CreateDirectory(Path.GetDirectoryName(p));
        File.WriteAllBytes(p, sheet.EncodeToPNG());
        return p + " forward=" + go.transform.forward + " humanScale=" + an.humanScale;
    }
}
