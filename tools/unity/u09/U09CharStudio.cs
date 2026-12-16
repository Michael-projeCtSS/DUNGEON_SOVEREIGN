using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// CHARACTER RECONSTRUCTION A2 / C4: controlled studio board of character prefabs - identical lights, lens rules, scale
/// (metres, no normalisation) and pose (each prefab's own Animator idle after 1.2 s, the game path). Views: front, 45,
/// profile, back, face close-up, right-hand close-up, full figure. Output <dir>/<tag>/<view>.png + studio.txt.
/// Prepare() -> editor.playmode start -> Run(dir, "tag=Prefabs/Characters/...prefab;tag2=...", size)
public static class U09CharStudio
{
    public static string Prepare() { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); return "empty scene"; }

    public static async Task<string> Run(string dir, string list, int size)
    {
        if (!Application.isPlaying) return "enter Play Mode first";
        foreach (var o in Object.FindObjectsByType<GameObject>()) if (o.transform.parent == null) Object.Destroy(o);
        await Task.Delay(100);
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.36f, 0.37f, 0.40f);
        RenderSettings.ambientEquatorColor = new Color(0.20f, 0.20f, 0.21f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.55f; key.shadows = LightShadows.Soft; key.transform.eulerAngles = new Vector3(38, -32, 0);
        var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 0.55f; rim.color = new Color(0.75f, 0.82f, 1f); rim.transform.eulerAngles = new Vector3(20, 160, 0);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); floor.transform.localScale = new Vector3(6, 0.005f, 6); floor.transform.position = new Vector3(0, -0.005f, 0);
        var fm = new Material(Shader.Find("Universal Render Pipeline/Lit")); fm.SetColor("_BaseColor", new Color(0.13f, 0.135f, 0.15f)); fm.SetFloat("_Smoothness", 0.15f); floor.GetComponent<Renderer>().sharedMaterial = fm;
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = 0.02f; cam.farClipPlane = 200;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.075f, 0.08f, 0.10f);
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
        var log = new List<string>();
        foreach (var item in list.Split(';').Where(s => s.Contains('=')))
        {
            var tag = item.Split('=')[0]; var path = item.Split('=')[1];
            // flags after '#': nohelm (Head slot off), blink (shape keys containing "Blink" at 100), turn (head turntable), game (RTS camera)
            var flags = path.Contains('#') ? path.Substring(path.IndexOf('#') + 1).Split('#') : new string[0];
            path = path.Split('#')[0];
            bool noHelm = flags.Contains("nohelm"), blink = flags.Contains("blink"), turn = flags.Contains("turn"), game = flags.Contains("game");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { log.Add(tag + ": missing " + path); continue; }
            var go = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>()) if (c.GetType().Namespace != null && c.GetType().Namespace.StartsWith("DungeonSovereign.Architect")) c.enabled = false;
            var an = go.GetComponentInChildren<Animator>();
            if (an) { an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            var outfit = go.GetComponent<DungeonSovereign.Characters.ModularOutfit>();
            if (noHelm && outfit) outfit.SetSlot(DungeonSovereign.Characters.EquipmentSlot.Head, false);
            await Task.Delay(1200);
            if (!Application.isPlaying) return "play mode ended";
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
            if (an) { an.speed = 0; }
            int blinkShapes = 0;
            if (blink)
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                    for (int i = 0; smr.sharedMesh && i < smr.sharedMesh.blendShapeCount; i++)
                        if (smr.sharedMesh.GetBlendShapeName(i).ToLowerInvariant().Contains("blink")) { smr.SetBlendShapeWeight(i, 100); blinkShapes++; }
            await Task.Delay(50);
            var rs = go.GetComponentsInChildren<Renderer>().Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).ToArray();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            Transform head = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            Transform hand = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightHand) : null;
            var hp = head ? head.position + Vector3.up * 0.06f : new Vector3(b.center.x, b.max.y - b.size.y * 0.09f, b.center.z);
            var od = Path.Combine(dir, tag); Directory.CreateDirectory(od);
            float H = b.size.y;
            void Shot(string n, Vector3 look, float yaw, float frameH, float fov)
            {
                cam.fieldOfView = fov;
                float d = frameH * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
                cam.transform.position = look + Quaternion.Euler(0, yaw, 0) * Vector3.forward * d;
                cam.transform.LookAt(look);
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var t = new Texture2D(size, size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(od, n + ".png"), t.EncodeToPNG()); Object.Destroy(t);
            }
            var mid = new Vector3(b.center.x, b.min.y + H * 0.52f, b.center.z);
            Shot("front", mid, 0, H * 1.12f, 22); Shot("q45", mid, 45, H * 1.12f, 22); Shot("profile", mid, 90, H * 1.12f, 22); Shot("back", mid, 180, H * 1.12f, 22);
            // face camera follows the posed torso (a combat stance turns the body), as the live portraits do
            float faceYaw = 0;
            if (an && an.isHuman)
            {
                var l = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var r2 = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
                if (l && r2) { var f = Vector3.Cross(r2.position - l.position, Vector3.up); f.y = 0; if (f.sqrMagnitude > 1e-4f) faceYaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
            }
            Shot("face", hp - Vector3.up * 0.04f, faceYaw + 12, 0.42f, 18);
            Shot("face_profile", hp - Vector3.up * 0.04f, faceYaw + 80, 0.42f, 18);
            // eye line: ~0.10 m above the Head joint on the Mixamo heads (scaled with the prefab)
            var eyeLine = head ? head.position + Vector3.up * 0.10f * go.transform.lossyScale.y / 0.88f : hp;
            Shot("eyes", eyeLine, faceYaw + 8, 0.15f, 16);
            if (turn) for (int k = 0; k < 7; k++) Shot("turn_" + k, hp - Vector3.up * 0.05f, faceYaw - 90 + k * 30, 0.46f, 18);
            if (game)
            {   // RTS game camera: 52 deg pitch, 11 m, fov 32 (the Necropolis follow camera's framing class)
                cam.fieldOfView = 32; cam.transform.rotation = Quaternion.Euler(52, 200, 0);
                cam.transform.position = mid - cam.transform.forward * 11f; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var t = new Texture2D(size, size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply();
                RenderTexture.active = prev; File.WriteAllBytes(Path.Combine(od, "game.png"), t.EncodeToPNG()); Object.Destroy(t);
            }
            if (hand) Shot("hand", hand.position, 50, 0.32f, 18);
            Shot("full", mid, 30, H * 1.3f, 30);
            log.Add($"{tag}: {path} height {H:0.000} m head {(head ? "bone" : "bounds")} renderers {rs.Length} blinkShapes {blinkShapes}");
            Object.Destroy(go);
            await Task.Delay(100);
        }
        File.WriteAllText(Path.Combine(dir, "studio.txt"), string.Join("\n", log));
        rt.Release();
        return string.Join(" | ", log);
    }
}
