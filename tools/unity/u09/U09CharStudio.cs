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
            // CP048: blinkNN (partial blink, 0-100), hairB (hair variant B: HAIR_B on, HAIR_A off), helmopen (open-face helmet
            // piece HELM_OPEN instead of the closed one), gazeL/gazeR/gazeU/gazeD (eye bones turned 18 degrees, animator frozen)
            float blinkW = blink ? 100 : -1;
            foreach (var f in flags) if (f.StartsWith("blink") && f.Length > 5 && float.TryParse(f.Substring(5), out var bw)) { blink = true; blinkW = bw; }
            bool hairB = flags.Contains("hairB"), helmOpen = flags.Contains("helmopen");
            // CP048 armour diagnosis: noshadow (no renderer casts shadows), twoside (material copies with Cull Off), collar (extra
            // shoulder/collar close-ups front-left, front-right and from above at the RTS pitch)
            bool noShadow = flags.Contains("noshadow"), twoSide = flags.Contains("twoside"), collar = flags.Contains("collar");
            string gaze = flags.FirstOrDefault(f => f.StartsWith("gaze"));
            // CP049: nohair (renderers named *HAIR* hidden - the separate hair object), jawNN (Jaw bone opened NN degrees, animator frozen)
            bool noHair = flags.Contains("nohair");
            // loadoutXXX: the CP044 class presentation (F6) of PF_U09_HERO_XXX applied to this actor (weapon in the socket + class clips)
            string loadout = flags.FirstOrDefault(f => f.StartsWith("loadout"));
            float jawDeg = 0; foreach (var f in flags) if (f.StartsWith("jaw") && float.TryParse(f.Substring(3), out var jd)) jawDeg = jd;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { log.Add(tag + ": missing " + path); continue; }
            var go = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>()) if (c.GetType().Namespace != null && c.GetType().Namespace.StartsWith("DungeonSovereign.Architect")) c.enabled = false;
            var an = go.GetComponentInChildren<Animator>();
            if (an) { an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            var outfit = go.GetComponent<DungeonSovereign.Characters.ModularOutfit>();
            if (noHelm && outfit) outfit.SetSlot(DungeonSovereign.Characters.EquipmentSlot.Head, false);
            if (helmOpen && outfit)
            {
                var closed = outfit.InSlot(DungeonSovereign.Characters.EquipmentSlot.Head).FirstOrDefault(p => p.id != "HELM_OPEN");
                if (closed != null) outfit.Swap(closed.id, "HELM_OPEN");
            }
            if (hairB)
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                { if (t.name.Contains("HAIR_A")) t.gameObject.SetActive(false); else if (t.name.Contains("HAIR_B")) t.gameObject.SetActive(true); }
            if (noHair) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (r.name.ToUpperInvariant().Contains("HAIR")) r.enabled = false;
            if (noShadow) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (twoSide)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterials = r.sharedMaterials.Select(m => { if (!m) return m; var c = new Material(m); if (c.HasProperty("_Cull")) c.SetFloat("_Cull", 0); c.doubleSidedGI = true; return c; }).ToArray();
            if (loadout != null)
            {
                DungeonSovereign.Presentation.ClassLoadouts.On = true;
                DungeonSovereign.Presentation.ClassLoadouts.Register(go, "Characters/Heroes/PF_U09_HERO_" + loadout.Substring(7));
            }
            await Task.Delay(1200);
            if (!Application.isPlaying) return "play mode ended";
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
            if (an) { an.speed = 0; }
            int blinkShapes = 0;
            if (blink)
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                    for (int i = 0; smr.sharedMesh && i < smr.sharedMesh.blendShapeCount; i++)
                        if (smr.sharedMesh.GetBlendShapeName(i).ToLowerInvariant().Contains("blink")) { smr.SetBlendShapeWeight(i, blinkW); blinkShapes++; }
            Transform ByName(HumanBodyBones hb, string n) => (an && an.isHuman ? an.GetBoneTransform(hb) : null) ?? go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);
            if (gaze != null && an)
            {
                an.enabled = false;
                float yaw = gaze == "gazeL" ? 18 : gaze == "gazeR" ? -18 : 0, pitch = gaze == "gazeU" ? -14 : gaze == "gazeD" ? 14 : 0;
                foreach (var eb in new[] { ByName(HumanBodyBones.LeftEye, "mixamorig:LeftEye"), ByName(HumanBodyBones.RightEye, "mixamorig:RightEye") })
                    if (eb) eb.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(pitch, go.transform.right) * eb.rotation;
            }
            if (jawDeg != 0 && an)
            {
                an.enabled = false;
                var jb = ByName(HumanBodyBones.Jaw, "mixamorig:Jaw");
                if (jb) jb.rotation = Quaternion.AngleAxis(jawDeg, go.transform.right) * jb.rotation;
            }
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
            // CP050: real eye bones (reconstruction candidates) give the exact eye line
            var eL = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "mixamorig:LeftEye");
            var eR = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "mixamorig:RightEye");
            if (eL && eR && (eL.position - eR.position).sqrMagnitude > 1e-4f) eyeLine = (eL.position + eR.position) * 0.5f;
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
            if (hand) { Shot("hand", hand.position, 50, 0.32f, 18); if (loadout != null) { Shot("hand_front", hand.position, faceYaw + 20, 0.7f, 18); Shot("hand_side", hand.position, faceYaw + 100, 0.7f, 18); } }
            var lhand = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            if (lhand && loadout != null) { Shot("lhand_front", lhand.position, faceYaw - 20, 0.7f, 18); Shot("lhand_side", lhand.position, faceYaw - 100, 0.7f, 18); Shot("hand_close", hand.position, faceYaw + 60, 0.28f, 18); Shot("lhand_close", lhand.position, faceYaw - 60, 0.28f, 18); }
            Shot("full", mid, 30, H * 1.3f, 30);
            if (collar && head)
            {
                var c0 = head.position - Vector3.up * 0.12f;
                Shot("collar_l", c0, faceYaw + 35, 0.62f, 20); Shot("collar_r", c0, faceYaw - 35, 0.62f, 20);
                cam.fieldOfView = 20; var d0 = 0.7f * 0.5f / Mathf.Tan(10 * Mathf.Deg2Rad);
                cam.transform.position = c0 + Quaternion.Euler(52, faceYaw + 20, 0) * Vector3.back * -d0; cam.transform.LookAt(c0);
                cam.Render();
                var pr = RenderTexture.active; RenderTexture.active = rt;
                var tx = new Texture2D(size, size, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, size, size), 0, 0); tx.Apply();
                RenderTexture.active = pr; File.WriteAllBytes(Path.Combine(od, "collar_top.png"), tx.EncodeToPNG()); Object.Destroy(tx);
            }
            log.Add($"{tag}: {path} height {H:0.000} m head {(head ? "bone" : "bounds")} renderers {rs.Length} blinkShapes {blinkShapes}");
            Object.Destroy(go);
            DungeonSovereign.Presentation.ClassLoadouts.On = false;   // static switch: never leak the F6 state into the editor/tests
            await Task.Delay(100);
        }
        File.WriteAllText(Path.Combine(dir, "studio.txt"), string.Join("\n", log));
        rt.Release();
        return string.Join(" | ", log);
    }
}
