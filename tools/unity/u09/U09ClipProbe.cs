using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// Animation Factory review tool: every clip of a folder played on a target character through a PlayableGraph (the
/// runtime evaluation path, foot IK on), measured (travel direction and speed, yaw, hand gap, hips height) and shown as
/// a strip of 6 frames. Output: one sheet per 8 clips + a CSV.
public static class U09ClipProbe
{
    static Vector3 Palm(Animator an, bool left)
    {
        var h = an.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var m = an.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
        return m ? Vector3.Lerp(h.position, m.position, 0.55f) : h.position;
    }

    public static string Run(string prefab, string folder, string outDir, bool mirror)
    {
        Directory.CreateDirectory(outDir);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.5f, 0.52f, 0.56f); RenderSettings.ambientEquatorColor = new Color(0.3f, 0.3f, 0.32f);
        var key = new GameObject("K").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.5f; key.transform.eulerAngles = new Vector3(35, -30, 0);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = Vector3.one * 3;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
        foreach (var mb in go.GetComponents<MonoBehaviour>()) mb.enabled = false;
        var an = go.GetComponent<Animator>(); an.applyRootMotion = false;
        float h = an.GetBoneTransform(HumanBodyBones.Head).position.y + 0.3f;
        var cam = new GameObject("C").AddComponent<Camera>(); cam.fieldOfView = 30; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.17f, 0.18f, 0.2f);
        const int W = 220, H = 300;
        var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var files = Directory.GetFiles(folder, "*.fbx").OrderBy(f => f).ToList();
        var csv = new StringBuilder("clip;length_s;travel_dir;speed_m_s;yaw_deg;hand_gap_m_min;hand_gap_m_mean;hips_h_min;hips_h_max\n");
        var sheet = new List<Texture2D>(); int page = 0;
        Texture2D canvas = null; int row = 0; const int PerPage = 8, Cols = 6;
        void Flush()
        {
            if (canvas == null) return;
            canvas.Apply(); File.WriteAllBytes(Path.Combine(outDir, $"sheet_{page:D2}.png"), canvas.EncodeToPNG()); Object.DestroyImmediate(canvas); canvas = null; page++; row = 0;
        }
        foreach (var f in files)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(f.Replace('\\', '/')).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
            if (!clip) continue;
            var g = PlayableGraph.Create("probe"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(true);
            var outp = AnimationPlayableOutput.Create(g, "o", an); outp.SetSourcePlayable(cp);
            // mirror via an AnimatorController would need a state; the playable path uses the clip as authored (mirror flag reported)
            float len = clip.length; float gMin = 99, gSum = 0, hMin = 99, hMax = -99; int n = 0;
            if (canvas == null) canvas = new Texture2D(W * Cols + 260, H * PerPage, TextureFormat.RGB24, false);
            for (int k = 0; k < Cols; k++)
            {
                float t = len * k / (Cols - 1);
                cp.SetTime(t); g.Evaluate(0f);
                float gap = Vector3.Distance(Palm(an, true), Palm(an, false)); gMin = Mathf.Min(gMin, gap); gSum += gap; n++;
                float hy = an.GetBoneTransform(HumanBodyBones.Hips).position.y; hMin = Mathf.Min(hMin, hy); hMax = Mathf.Max(hMax, hy);
                var c = an.GetBoneTransform(HumanBodyBones.Hips).position;
                cam.transform.position = new Vector3(c.x + 2.6f, h * 0.55f, c.z + 4.4f); cam.transform.LookAt(new Vector3(c.x, h * 0.48f, c.z));
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
                canvas.SetPixels(260 + k * W, (PerPage - 1 - row) * H, W, H, tex.GetPixels());
            }
            g.Destroy();
            Vector3 v = clip.averageSpeed * an.humanScale; v.y = 0;
            string dir = v.magnitude < 0.05f ? "in-place" : Mathf.Abs(v.z) >= Mathf.Abs(v.x) ? (v.z > 0 ? "forward" : "BACK") : (v.x > 0 ? "right" : "left");
            float yaw = clip.averageAngularSpeed * len;
            // label strip: name in the left 260 px (dark bar; the name is written to the CSV, the sheet keeps the order)
            var bar = Enumerable.Repeat(new Color(0.1f, 0.1f, 0.12f), 260 * H).ToArray(); canvas.SetPixels(0, (PerPage - 1 - row) * H, 260, H, bar);
            csv.Append($"{page:D2}:{row} {clip.name};{len:0.00};{dir};{v.magnitude:0.00};{yaw:0};{gMin:0.00};{gSum / n:0.00};{hMin:0.00};{hMax:0.00}\n");
            row++;
            if (row == PerPage) Flush();
        }
        Flush();
        File.WriteAllText(Path.Combine(outDir, "clips.csv"), csv.ToString(), new UTF8Encoding(false));
        Object.DestroyImmediate(go);
        return csv.ToString();
    }
}
