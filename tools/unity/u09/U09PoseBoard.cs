// U09-CP054 pose matrix stills: one actor, a controller, a list of state@normalizedTime[#tint] entries; frames from the
// real Animator (Play + speed 0, as in the game, not editor clip sampling). tint = fire / ice / arcane: an emissive orb
// and a point light at the STAFF_FOCUS child (presentation preview only, no gameplay VFX change).
using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks;
using UnityEditor; using UnityEngine; using UnityEngine.Rendering.Universal;
public static class U09PoseBoard
{
    public static async Task<string> Run(string dir, string prefab, string controller, string list, int size, string loadoutKey = "")
    {
        if (!Application.isPlaying) return "enter Play Mode first";
        foreach (var o in Object.FindObjectsByType<GameObject>()) if (o.transform.parent == null) Object.Destroy(o);
        await Task.Delay(100);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.36f, 0.37f, 0.40f);
        RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.21f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.5f; key.shadows = LightShadows.Soft; key.transform.eulerAngles = new Vector3(38, -32, 0);
        var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 0.5f; rim.color = new Color(0.75f, 0.82f, 1f); rim.transform.eulerAngles = new Vector3(20, 160, 0);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); floor.transform.localScale = new Vector3(8, 0.005f, 8); floor.transform.position = new Vector3(0, -0.005f, 0);
        var fm = new Material(Shader.Find("Universal Render Pipeline/Lit")); fm.SetColor("_BaseColor", new Color(0.13f, 0.135f, 0.15f)); floor.GetComponent<Renderer>().sharedMaterial = fm;
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = 0.02f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.075f, 0.08f, 0.10f);
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var rt = new RenderTexture(size, size, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
        Directory.CreateDirectory(dir); var log = new List<string>();
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefab), Vector3.zero, Quaternion.identity);
        foreach (var c in go.GetComponentsInChildren<MonoBehaviour>()) if (c.GetType().Namespace != null && c.GetType().Namespace.StartsWith("DungeonSovereign.Architect")) c.enabled = false;
        // BEFORE shots: the in-game class presentation (weapon socket from ClassLoadouts.asset) on the same actor
        bool wasOn = DungeonSovereign.Presentation.ClassLoadouts.On;
        if (loadoutKey != "") { DungeonSovereign.Presentation.ClassLoadouts.On = true; DungeonSovereign.Presentation.ClassLoadouts.Register(go, loadoutKey); }
        var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        // CP056: controller "" keeps the actor's own (with loadoutKey: the ClassLoadouts override = the real in-game class clips)
        if (controller != "") an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controller);
        await Task.Delay(400);
        var focus = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "STAFF_FOCUS");
        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(orb.GetComponent<Collider>()); orb.transform.localScale = Vector3.one * 0.07f;
        var om = new Material(Shader.Find("Universal Render Pipeline/Unlit")); orb.GetComponent<Renderer>().sharedMaterial = om;
        var pl = new GameObject("FocusLight").AddComponent<Light>(); pl.type = LightType.Point; pl.range = 1.1f;
        int i = 0;
        foreach (var item in list.Split(';').Where(x => x.Contains('@')))
        {
            var parts = item.Split('#'); var st = parts[0].Split('@')[0]; float t = float.Parse(parts[0].Split('@')[1], System.Globalization.CultureInfo.InvariantCulture);
            var flags = parts.Skip(1).ToList(); bool close = flags.Remove("close"); bool closeR = flags.Remove("closeR");
            // CP056: spdX sets the Speed parameter (Locomotion blend tree: 0 idle, 1.5 walk, 4.5 run)
            var spd = flags.FirstOrDefault(f => f.StartsWith("spd")); if (spd != null) { flags.Remove(spd); an.SetFloat("Speed", float.Parse(spd.Substring(3), System.Globalization.CultureInfo.InvariantCulture)); }
            string tint = flags.FirstOrDefault() ?? "";
            an.speed = 1; an.Play(st, 0, t); await Task.Delay(120); an.speed = 0; await Task.Delay(60);
            var col = tint == "fire" ? new Color(1f, 0.45f, 0.12f) : tint == "ice" ? new Color(0.45f, 0.8f, 1f) : tint == "arcane" ? new Color(0.72f, 0.4f, 1f) : Color.clear;
            orb.SetActive(tint != "" && focus); pl.enabled = tint != "" && focus;
            if (focus && tint != "") { orb.transform.position = focus.position; pl.transform.position = focus.position; om.SetColor("_BaseColor", col * 2.2f); pl.color = col; pl.intensity = 1.1f; }
            await Task.Delay(30);
            var rs = go.GetComponentsInChildren<Renderer>().Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).ToArray();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var mid = new Vector3(0, 1.0f, 0); float H = 2.3f;
            // camera from the hero's front-right (the staff hand), framing the whole figure with the staff
            cam.fieldOfView = 26; float d = H * 0.5f / Mathf.Tan(13 * Mathf.Deg2Rad);
            cam.transform.position = mid + Quaternion.Euler(8, 32, 0) * Vector3.forward * d; cam.transform.LookAt(mid);
            if (closeR)
            {   // CP056: right-hand close-up (dagger), from the hero's front-right
                var hp = an.GetBoneTransform(HumanBodyBones.RightHand).position; var aim = hp + Vector3.down * 0.03f;
                var side = hp; side.y = 0; side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.left;
                cam.fieldOfView = 24; cam.transform.position = aim + (Vector3.forward * 1f + side * 0.6f + Vector3.up * 0.15f).normalized * 1.1f; cam.transform.LookAt(aim);
            }
            else if (close)
            {   // grip close-up: the hand that holds the staff (or the left hand), from the outside of the fist
                var sbh = go.GetComponentInChildren<DungeonSovereign.Presentation.StaffBalance>();
                var hand = sbh ? sbh.transform.parent : an.GetBoneTransform(HumanBodyBones.LeftHand);
                var hp = hand.position; var outside = (hp - new Vector3(0, hp.y, 0)); outside.y = 0; outside = outside.sqrMagnitude > 1e-4f ? outside.normalized : Vector3.right;
                // from the front and a little outside, so the curled fingers wrap the shaft in view (not hidden behind it)
                var aim = hp + Vector3.down * 0.02f;
                cam.fieldOfView = 22; cam.transform.position = aim + (Vector3.forward * 1f + outside * 0.35f + Vector3.up * 0.12f).normalized * 0.95f; cam.transform.LookAt(aim);
            }
            cam.Render(); var prev = RenderTexture.active; RenderTexture.active = rt;
            var tx = new Texture2D(size, size, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, size, size), 0, 0); tx.Apply(); RenderTexture.active = prev;
            var name = $"{i:00}_{st.Replace(' ', '_')}_{t:0.00}{(tint != "" ? "_" + tint : "")}{(close ? "_close" : "")}{(closeR ? "_closeR" : "")}{(spd != null ? "_" + spd : "")}";
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tx.EncodeToPNG()); Object.Destroy(tx);
            var clip = an.GetCurrentAnimatorClipInfo(0).Select(c => c.clip.name).FirstOrDefault();
            log.Add($"{name}: clip {clip} focus {(focus ? (focus.position.y).ToString("0.00") : "-")}"); i++;
        }
        Object.Destroy(go); rt.Release(); DungeonSovereign.Presentation.ClassLoadouts.On = wasOn;
        return string.Join("\n", log);
    }
}
