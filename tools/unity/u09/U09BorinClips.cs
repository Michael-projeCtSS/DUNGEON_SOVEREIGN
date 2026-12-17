using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// OPERATION CHARACTER RECONSTRUCTION · C4 frame sequences for Borin (before / candidate), same studio and cameras as
/// U09CharStudio (run U09CharStudio.Prepare, enter Play Mode, then Run). Sequences, 20 fps:
///  idle  - combat idle, animator running, upper-body camera (48 frames)
///  turn  - head turns +-35 deg (Head bone, animator paused on the idle pose), face camera (40 frames)
///  blink - Blink shape key 0 -> 100 -> 0 twice (eye camera, 30 frames); models without the key record unchanged frames
///  jaw   - Jaw bone opens 0 -> 9 deg -> 0 twice (face camera, 30 frames); models without a Jaw bone record unchanged frames
/// Frames: <dir>/<tag>/<seq>/f_000.png ; ffmpeg makes the MP4s.
public static class U09BorinClips
{
    public static async Task<string> Run(string dir, string list, int size)
    {
        if (!Application.isPlaying) return "enter play mode first";
        var cam = new GameObject("ClipCam").AddComponent<Camera>(); cam.nearClipPlane = 0.02f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.075f, 0.08f, 0.10f);
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
        var log = new List<string>();
        foreach (var item in list.Split(';').Where(s => s.Contains('=')))
        {
            var tag = item.Split('=')[0]; var path = item.Split('=')[1];
            bool noHelm = path.Contains("#nohelm"); var flags = path;
            // CP055: #jawmaxNN - the jaw sequence opens to NN degrees (default 9, speech); 16 = the wide 100 % test
            float jawMax = 9f; foreach (var f in path.Split('#').Skip(1)) if (f.StartsWith("jawmax") && float.TryParse(f.Substring(6), out var jm)) jawMax = jm;
            path = path.Split('#')[0];
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), Vector3.zero, Quaternion.identity);
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>()) if (c.GetType().Namespace != null && c.GetType().Namespace.StartsWith("DungeonSovereign.Architect")) c.enabled = false;
            var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var outfit = go.GetComponent<DungeonSovereign.Characters.ModularOutfit>();
            if (noHelm && outfit) outfit.SetSlot(DungeonSovereign.Characters.EquipmentSlot.Head, false);
            // CP056: #nohair hides the separate hair mesh (SK_*_HAIR) - proof that the hair is its own geometry
            if (flags.Contains("#nohair")) foreach (var hr in go.GetComponentsInChildren<Renderer>(true).Where(x => x.name.Contains("_HAIR"))) hr.enabled = false;
            await Task.Delay(1200);
            if (flags.Contains("#hairtint"))     // the hair renderer in plain red (own material, after the presentation components ran)
                foreach (var hr in go.GetComponentsInChildren<Renderer>(true).Where(x => x.name.Contains("_HAIR")))
                { var m = new Material(hr.sharedMaterial); m.SetTexture("_BaseMap", null); m.SetColor("_BaseColor", new Color(0.85f, 0.2f, 0.15f)); hr.sharedMaterial = m; }
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
            var head = an.GetBoneTransform(HumanBodyBones.Head);
            var jaw = an.GetBoneTransform(HumanBodyBones.Jaw) ?? go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "mixamorig:Jaw");   // CP049: CF avatar keeps Jaw unmapped (Alda)
            float s = go.transform.lossyScale.y / 0.88f;
            var l = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var r = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var fwd = Vector3.Cross(r.position - l.position, Vector3.up); fwd.y = 0; fwd.Normalize();
            float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            var od = Path.Combine(dir, tag);
            void Cam(Vector3 look, float y, float frameH, float fov)
            {
                cam.fieldOfView = fov; float d = frameH * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
                cam.transform.position = look + Quaternion.Euler(0, y, 0) * Vector3.forward * d; cam.transform.LookAt(look);
            }
            void Grab(string seq, int i)
            {
                cam.Render(); var prev = RenderTexture.active; RenderTexture.active = rt;
                var t = new Texture2D(size, size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply();
                RenderTexture.active = prev; var p = Path.Combine(od, seq); Directory.CreateDirectory(p);
                File.WriteAllBytes(Path.Combine(p, $"f_{i:000}.png"), t.EncodeToPNG()); Object.Destroy(t);
            }
            // idle: animator running (real time), camera fixed on the upper body
            Cam(head.position + Vector3.down * 0.25f * s, yaw + 25, 1.0f * s, 24);
            for (int i = 0; i < 48; i++) { await Task.Delay(50); Grab("idle", i); }
            // pose sequences: animator paused, bones driven here
            an.enabled = false;
            var eye = head.position + Vector3.up * 0.10f * s;
            var headRot = head.localRotation;
            Cam(eye + Vector3.down * 0.03f * s, yaw + 10, 0.40f * s, 18);
            for (int i = 0; i < 40; i++)
            {
                float a = Mathf.Sin(i / 40f * Mathf.PI * 2) * 35f;
                head.localRotation = headRot; head.rotation = Quaternion.AngleAxis(a, Vector3.up) * head.rotation;
                await Task.Yield(); Grab("turn", i);
            }
            head.localRotation = headRot;
            var shapes = new List<(SkinnedMeshRenderer, int)>();
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                for (int k = 0; smr.sharedMesh && k < smr.sharedMesh.blendShapeCount; k++)
                    if (smr.sharedMesh.GetBlendShapeName(k).ToLowerInvariant().Contains("blink")) shapes.Add((smr, k));
            Cam(eye, yaw + 8, 0.16f * s, 16);
            for (int i = 0; i < 30; i++)
            {
                float w = Mathf.Clamp01(1 - Mathf.Abs((i % 15) - 4f) / 3f) * 100f;   // closes in ~0.15 s, opens in ~0.15 s
                foreach (var (smr, k) in shapes) smr.SetBlendShapeWeight(k, w);
                await Task.Yield(); Grab("blink", i);
            }
            foreach (var (smr, k) in shapes) smr.SetBlendShapeWeight(k, 0);
            Cam(eye + Vector3.down * 0.07f * s, yaw + 20, 0.36f * s, 18);
            var jawRot = jaw ? jaw.localRotation : Quaternion.identity;
            var right = Vector3.Cross(Vector3.up, fwd);
            for (int i = 0; i < 30; i++)
            {
                float a = Mathf.Sin((i % 15) / 15f * Mathf.PI) * jawMax;
                if (jaw) { jaw.localRotation = jawRot; jaw.rotation = Quaternion.AngleAxis(a, right) * jaw.rotation; }
                await Task.Yield(); Grab("jaw", i);
            }
            // CP055 jawsteps: exact 0/25/50/75/100 % of jawMax, face camera and a 3/4 mouth close-up (+ a camera fill light,
            // the studio key comes from behind the face at this yaw)
            var fill = new GameObject("JawFill").AddComponent<Light>(); fill.type = LightType.Directional; fill.intensity = 0.9f; fill.shadows = LightShadows.Soft;
            for (int k = 0; k <= 4; k++)
            {
                fill.transform.rotation = Quaternion.Euler(18, yaw - 25 + 180 + 20, 0);
                if (jaw) { jaw.localRotation = jawRot; jaw.rotation = Quaternion.AngleAxis(jawMax * k / 4f, right) * jaw.rotation; }
                Cam(eye + Vector3.down * 0.08f * s, yaw - 25, 0.38f * s, 18); await Task.Yield(); Grab("jawsteps", k);   // the shoulder yaw is ~35 deg off the face: -25 is frontal
                Cam(eye + Vector3.down * 0.10f * s, yaw - 5, 0.20f * s, 18); await Task.Yield(); Grab("jawsteps_close", k);
            }
            if (jaw) jaw.localRotation = jawRot;
            Object.Destroy(fill.gameObject);
            log.Add($"{tag}: blink shapes {shapes.Count} jaw {(jaw ? jaw.name : "none")} yaw {yaw:0}");
            Object.Destroy(go); await Task.Delay(100);
        }
        rt.Release();
        File.WriteAllText(Path.Combine(dir, "clips.txt"), string.Join("\n", log));
        return string.Join(" | ", log);
    }
}
