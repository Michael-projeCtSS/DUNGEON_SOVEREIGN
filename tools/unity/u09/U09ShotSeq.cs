// U09-CP053: archer shot sequence on an isolated candidate - a demo controller chaining the local Mixamo Pro Longbow clips
// (idle -> draw arrow -> aim overdraw -> aim recoil -> idle) and a 1x frame capture (Time.captureFramerate = fps, so one
// recorded frame = 1/fps s of game time). Combat clips/timings of the game are not touched (demo controller only).
using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading.Tasks;
using UnityEditor; using UnityEditor.Animations; using UnityEngine; using UnityEngine.Rendering.Universal;
public static class U09ShotSeq
{
    const string Lib = "Assets/DungeonSovereign/Art/Animation/Library/Mixamo/Pro Longbow Pack/";
    public static string Controller(string outPath, string seq)
    {
        var ac = AnimatorController.CreateAnimatorControllerAtPath(outPath);
        var sm = ac.layers[0].stateMachine; AnimatorState prev = null, first = null; var log = new List<string>();
        foreach (var n in seq.Split(','))
        {
            var path = n.Contains("/") ? "Assets/DungeonSovereign/Art/Animation/Library/Mixamo/" + n + ".fbx" : Lib + n + ".fbx";
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (!clip) { log.Add("missing " + n); continue; }
            var st = sm.AddState(n.Contains("/") ? n.Substring(n.LastIndexOf('/') + 1) : n); st.motion = clip; log.Add($"{n} {clip.length:0.00}s loop {clip.isLooping}");
            if (prev != null) { var t = prev.AddTransition(st); t.hasExitTime = true; t.exitTime = 0.97f; t.duration = 0.08f; t.hasFixedDuration = true; }
            else first = st;
            prev = st;
        }
        if (prev != null && first != null) { var t = prev.AddTransition(first); t.hasExitTime = true; t.exitTime = 0.97f; t.duration = 0.15f; t.hasFixedDuration = true; }
        sm.defaultState = first; AssetDatabase.SaveAssets();
        return string.Join("\n", log);
    }


    /// <summary>Bow calibration in the full-draw pose: the stave vertical in the hero's frame, the string side towards the
    /// draw hand. Returns the hand-local stave axis, string direction and the stave axis in the finger bone's parent space.</summary>
    public static async Task<string> Calibrate(string prefab, string controller, string state, float t)
    {
        if (!Application.isPlaying) return "enter Play Mode first";
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefab), new Vector3(30, 0, 0), Quaternion.identity);
        var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false;
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controller);
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.Play(state, 0, t); await Task.Delay(300); an.speed = 0; await Task.Delay(100);
        var lh = an.GetBoneTransform(HumanBodyBones.LeftHand); var rh = an.GetBoneTransform(HumanBodyBones.RightHand);
        var palm = lh.Cast<Transform>().First(x => x.name.StartsWith("Bone_") && x.childCount > 0); var kn = palm.GetChild(0);
        var up = go.transform.up; var pinch = rh.position + (rh.position - rh.parent.position).normalized * 0.07f;
        var toR = pinch - lh.position; var side = toR - Vector3.Project(toR, up);
        var aim = -side.normalized;
        string V(Vector3 v) => $"{v.x:0.0000};{v.y:0.0000};{v.z:0.0000}";
        var r = $"staveH {V(lh.InverseTransformDirection(up))} sideH {V(lh.InverseTransformDirection(side.normalized))} staveK {V(palm.InverseTransformDirection(up))} " +
                $"knRightVsStave {Vector3.Angle(kn.right, up):0} drawLen {side.magnitude:0.000} aimDir {V(go.transform.InverseTransformDirection(aim))} " +
                $"lhLocal {V(go.transform.InverseTransformPoint(lh.position))} pinchLocal {V(go.transform.InverseTransformPoint(pinch))} " +
                $"fingersR {V(go.transform.InverseTransformDirection((kn.position - palm.position).normalized))} curlXR {V(go.transform.InverseTransformDirection(kn.right))} " +
                $"foreR {V(go.transform.InverseTransformDirection((lh.position - lh.parent.position).normalized))}";
        var bs = go.GetComponentInChildren<DungeonSovereign.Presentation.BowString>();
        if (bs) r += $" bowVsUp {Vector3.Angle(bs.nockTop.position - bs.nockBottom.position, up):0} bowParent {bs.transform.parent.name} bowLocalRot {bs.transform.localEulerAngles}";
        var cam = new GameObject("calcam").AddComponent<Camera>(); var rt = new RenderTexture(512, 512, 24); cam.targetTexture = rt; cam.fieldOfView = 30;
        var lt = new GameObject("callight").AddComponent<Light>(); lt.type = LightType.Directional; lt.transform.eulerAngles = new Vector3(40, -30, 0);
        foreach (var (n, off) in new[] { ("front", new Vector3(0, 0.2f, 4.5f)), ("side", new Vector3(-4.5f, 0.2f, 0.4f)) })
        {
            cam.transform.position = go.transform.position + off + Vector3.up * 1.2f; cam.transform.LookAt(go.transform.position + Vector3.up * 1.2f);
            cam.Render(); var pr = RenderTexture.active; RenderTexture.active = rt; var tx = new Texture2D(512, 512, TextureFormat.RGB24, false);
            tx.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); tx.Apply(); RenderTexture.active = pr;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "../../../.local/sylwen/cal_" + n + ".png"), tx.EncodeToPNG());
        }
        Object.Destroy(cam.gameObject); Object.Destroy(lt.gameObject); rt.Release();
        Object.Destroy(go); return r;
    }


    /// <summary>Staff/hand-weapon calibration for rigs with real finger bones: in the given pose, the hand-local direction
    /// of the hero's up axis, the hand-local centre of the curled fingers (proximal..distal ring) and its height.</summary>
    public static async Task<string> CalibrateGrip(string prefab, string controller, string state, float t, string side)
    {
        if (!Application.isPlaying) return "enter Play Mode first";
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefab), new Vector3(30, 0, 0), Quaternion.identity);
        var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controller);
        an.Play(state, 0, t); await Task.Delay(300); an.speed = 0; await Task.Delay(100);
        bool r = side == "R";
        var h = an.GetBoneTransform(r ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        var ring = new[] { r ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal, r ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal,
                           r ? HumanBodyBones.RightRingProximal : HumanBodyBones.LeftRingProximal, r ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal,
                           r ? HumanBodyBones.RightIndexDistal : HumanBodyBones.LeftIndexDistal, r ? HumanBodyBones.RightMiddleDistal : HumanBodyBones.LeftMiddleDistal,
                           r ? HumanBodyBones.RightRingDistal : HumanBodyBones.LeftRingDistal, r ? HumanBodyBones.RightLittleDistal : HumanBodyBones.LeftLittleDistal }
                   .Select(b => an.GetBoneTransform(b)).Where(b => b).ToList();
        var c = ring.Aggregate(Vector3.zero, (a, b) => a + b.position) / Mathf.Max(1, ring.Count);
        // fist axis (index -> little) tells the fingers wrap around: report its angle to up
        var ix = an.GetBoneTransform(r ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
        var lt = an.GetBoneTransform(r ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
        string V(Vector3 v) => $"{v.x:0.0000};{v.y:0.0000};{v.z:0.0000}".Replace(',', '.');
        var res = $"upH {V(h.InverseTransformDirection(go.transform.up))} fistH {V(h.InverseTransformPoint(c))} fistY {(c.y - go.transform.position.y):0.000} fistAxisVsUp {Vector3.Angle(ix.position - lt.position, go.transform.up):0} bones {ring.Count} fwdH {V(h.InverseTransformDirection(go.transform.forward))}";
        Object.Destroy(go); return res;
    }

    public static async Task<string> Record(string dir, string prefab, string controller, int fps, float seconds, int size, string views)
    {
        if (!Application.isPlaying) return "enter Play Mode first";
        foreach (var o in Object.FindObjectsByType<GameObject>()) if (o.transform.parent == null) Object.Destroy(o);
        await Task.Delay(100);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.36f, 0.37f, 0.40f);
        RenderSettings.ambientEquatorColor = new Color(0.2f, 0.2f, 0.21f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.07f);
        var key = new GameObject("Key").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = 1.55f; key.shadows = LightShadows.Soft; key.transform.eulerAngles = new Vector3(38, -32, 0);
        var rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.intensity = 0.55f; rim.color = new Color(0.75f, 0.82f, 1f); rim.transform.eulerAngles = new Vector3(20, 160, 0);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); floor.transform.localScale = new Vector3(8, 0.005f, 8); floor.transform.position = new Vector3(0, -0.005f, 0);
        var fm = new Material(Shader.Find("Universal Render Pipeline/Lit")); fm.SetColor("_BaseColor", new Color(0.13f, 0.135f, 0.15f)); floor.GetComponent<Renderer>().sharedMaterial = fm;
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefab), Vector3.zero, Quaternion.identity);
        foreach (var c in go.GetComponentsInChildren<MonoBehaviour>()) if (c.GetType().Namespace != null && c.GetType().Namespace.StartsWith("DungeonSovereign.Architect")) c.enabled = false;
        var an = go.GetComponentInChildren<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controller);
        var cams = new List<(string n, Camera c, RenderTexture rt)>();
        foreach (var v in views.Split(','))
        {
            var cam = new GameObject("Cam " + v).AddComponent<Camera>(); cam.nearClipPlane = 0.02f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.075f, 0.08f, 0.10f);
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rt = new RenderTexture(size, size, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.enabled = false;
            // views: front (full body, archer's front), side (behind the draw hand), bow (upper body close)
            // the longbow clips turn the body: the archer faces +X and aims along +Z (root frame)
            // mage views (CP054): the Mixamo magic clips turn the hero to face +X; staff in the left hand (+Z side)
            if (v == "mfront") { cam.fieldOfView = 27; cam.transform.position = new Vector3(4.3f, 1.45f, 1.5f); cam.transform.LookAt(new Vector3(0, 1.0f, 0.1f)); }
            else if (v == "mside") { cam.fieldOfView = 27; cam.transform.position = new Vector3(1.0f, 1.45f, 4.5f); cam.transform.LookAt(new Vector3(0, 1.0f, 0.1f)); }
            else if (v == "front") { cam.fieldOfView = 28; cam.transform.position = new Vector3(4.2f, 1.5f, 1.6f); cam.transform.LookAt(new Vector3(0, 1.1f, 0.35f)); }
            else if (v == "side") { cam.fieldOfView = 26; cam.transform.position = new Vector3(0.8f, 1.5f, -4.6f); cam.transform.LookAt(new Vector3(0, 1.15f, 0.2f)); }
            else { cam.fieldOfView = 26; cam.transform.position = new Vector3(1.9f, 1.75f, 1.5f); cam.transform.LookAt(new Vector3(0, 1.45f, 0.3f)); }
            cams.Add((v, cam, rt)); Directory.CreateDirectory(Path.Combine(dir, v));
        }
        var bs = go.GetComponentInChildren<DungeonSovereign.Presentation.BowString>();
        var phases = new List<string>();
        var tr = go.GetComponentsInChildren<Transform>(true);
        Transform T(string n) => tr.FirstOrDefault(t => t.name == n);
        var rh = an.GetBoneTransform(HumanBodyBones.RightHand); var lh = an.GetBoneTransform(HumanBodyBones.LeftHand);
        var mouth = T("QUIVER_MOUTH");
        // frame-locked capture: one recorded frame per rendered frame with Time.captureFramerate = fps (1x game time)
        var rec = go.AddComponent<ShotRec>(); rec.n = Mathf.RoundToInt(seconds * fps);
        rec.grab = i =>
        {
            foreach (var (name, cam, rt) in cams)
            {
                cam.Render(); var prev = RenderTexture.active; RenderTexture.active = rt;
                var t = new Texture2D(size, size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply(); RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(dir, name, $"f_{i:000}.png"), t.EncodeToPNG()); Object.Destroy(t);
            }
            var clipName = an.GetCurrentAnimatorClipInfo(0).Select(c => c.clip.name).FirstOrDefault();
            var pinch = rh.position + (rh.position - rh.parent.position).normalized * (bs ? bs.pinch : 0.07f);
            float dq = mouth ? (pinch - mouth.position).magnitude : -1, ds = -1;
            if (bs && bs.nockTop) { var a = bs.nockTop.position; var ab = bs.nockBottom.position - a; float u = Mathf.Clamp01(Vector3.Dot(pinch - a, ab) / ab.sqrMagnitude); ds = (a + ab * u - pinch).magnitude; }
            phases.Add($"{i}\t{Time.time:0.000}\t{clipName}\t{(bs ? bs.phase.ToString() : "-")}\t{(bs ? bs.drawMetres : 0):0.000}\t{dq:0.000}\t{ds:0.000}\t{go.transform.InverseTransformPoint(pinch)}\t{go.transform.InverseTransformDirection(lh.right)}|{go.transform.InverseTransformDirection(lh.up)}|{go.transform.InverseTransformDirection(lh.forward)}\t{go.transform.InverseTransformPoint(lh.position)}");
        };
        Time.captureFramerate = fps;
        try { while (!rec.done) { await Task.Delay(20); if (!Application.isPlaying) return "play mode ended"; } }
        finally { Time.captureFramerate = 0; }
        int n = rec.n;
        File.WriteAllText(Path.Combine(dir, "phases.tsv"), "frame\ttime\tclip\tstring\tdraw_m\tpinch_to_quiver\tpinch_to_string\tpinch_local\tlhand_axes_local\tlhand_local\n" + string.Join("\n", phases));
        foreach (var c in cams) c.rt.Release();
        var changes = phases.Select(p => p.Split('\t')).Select(p => p[2] + "/" + p[3]).Aggregate(new List<string>(), (l, s) => { if (l.Count == 0 || l[l.Count - 1] != s) l.Add(s); return l; });
        return $"frames {n} at {fps} fps; sequence: " + string.Join(" > ", changes) + $"; max draw {phases.Max(p => float.Parse(p.Split('\t')[4])):0.000} m";
    }
}

public sealed class ShotRec : MonoBehaviour
{
    public System.Action<int> grab; public int n; public bool done; int i;
    System.Collections.IEnumerator Start()
    {
        while (i < n) { yield return new WaitForEndOfFrame(); grab(i++); }
        done = true;
    }
}
