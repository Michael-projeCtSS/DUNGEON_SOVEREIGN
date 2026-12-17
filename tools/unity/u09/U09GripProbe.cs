// CP053 probe: SmartRig heroes without finger bones carry the palm/finger chain (Bone_0xx) under the FOREARM, so the
// palm does not follow the wrist and the fingers cannot close. Reparents the chain under the hand (world pose kept,
// bind poses unchanged) and renders close-ups of finger-curl axes. Play Mode only; nothing is saved to assets.
using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks;
using UnityEditor; using UnityEngine; using UnityEngine.Rendering.Universal;
public static class U09GripProbe
{
    public static async Task<string> Run(string dir, string prefab, string side, string tests, int size)
    {
        if (!Application.isPlaying) return "enter Play Mode first";
        foreach (var o in Object.FindObjectsByType<GameObject>()) if (o.transform.parent == null) Object.Destroy(o);
        await Task.Delay(100);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.35f, 0.35f, 0.38f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.5f; key.transform.eulerAngles = new Vector3(38, -32, 0);
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = 0.01f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
        var rt = new RenderTexture(size, size, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
        var log = new List<string>(); Directory.CreateDirectory(dir);
        foreach (var test in tests.Split(';'))
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefab));
            var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false;
            if (test.Contains("bow")) { DungeonSovereign.Presentation.ClassLoadouts.On = true; DungeonSovereign.Presentation.ClassLoadouts.Register(go, "Characters/Heroes/PF_U09_HERO_HUNTER"); }
            await Task.Delay(900); an.speed = 0; await Task.Delay(50);
            bool left = side == "L";
            var hand = an.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            var fore = an.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            var chain = fore.Cast<Transform>().Where(t => t != hand && t.name.StartsWith("Bone_")).ToList();
            var all = chain.SelectMany(c => c.GetComponentsInChildren<Transform>()).ToList();
            if (test.Contains("re")) foreach (var c in chain) c.SetParent(hand, true);
            // tokens: re (reparent), cX60 / cY-60 / cZ60 (curl the last chain bone about its local axis)
            foreach (var tok in test.Split(',').Where(t => t.StartsWith("c") && t.Length > 2))
            {
                var ax = tok[1] == 'X' ? Vector3.right : tok[1] == 'Y' ? Vector3.up : Vector3.forward; float ang = float.Parse(tok.Substring(2));
                var tip = all.Last(); tip.localRotation = tip.localRotation * Quaternion.AngleAxis(ang, ax);
            }
            an.enabled = false; await Task.Delay(30);
            if (log.Count == 0)
                foreach (var t in all) log.Add($"{t.name} parent {t.parent.name} pos {t.position} right {t.right} up {t.up} fwd {t.forward}");
            log.Add($"hand {hand.position} fore {fore.position} charFwd {go.transform.forward}");
            var od = Path.Combine(dir, test.Replace(',', '_'));
            Directory.CreateDirectory(od);
            foreach (var (n, yaw, pitch) in new[] { ("a", left ? -60f : 60f, 10f), ("b", left ? -120f : 120f, 10f), ("c", 0f, 10f), ("d", 180f, 10f) })
            {
                cam.fieldOfView = 18; var d = 0.3f * 0.5f / Mathf.Tan(9 * Mathf.Deg2Rad);
                cam.transform.position = hand.position + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * d; cam.transform.LookAt(hand.position + (hand.position - fore.position).normalized * 0.06f);
                cam.Render(); var prev = RenderTexture.active; RenderTexture.active = rt;
                var tx = new Texture2D(size, size, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, size, size), 0, 0); tx.Apply(); RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(od, n + ".png"), tx.EncodeToPNG()); Object.Destroy(tx);
            }
            Object.Destroy(go); DungeonSovereign.Presentation.ClassLoadouts.On = false; await Task.Delay(80);
        }
        rt.Release(); return string.Join("\n", log);
    }
}
