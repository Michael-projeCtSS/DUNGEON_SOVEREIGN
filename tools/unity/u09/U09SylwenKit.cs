// U09-CP053 Sylwen RECON v1 kit: the live-string bow in the left fist, a separate quiver on the back and the arrow
// prefab, baked into the isolated candidate PF_U09_SYLWEN_RECON_v1 (run after U09AldaRecon.Build("original","SYLWEN")).
// Inputs: Art/Reconstruction/Sylwen/SM_BOW_TRACKER_LIVE.fbx, SM_ARROW_TRACKER.fbx, SM_QUIVER_TRACKER.fbx
// (tools/blender/u09_bow_live.py). The world, the CF hunter prefab and ClassLoadouts.asset are not touched.
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class U09SylwenKit
{
    const string Dir = "Assets/DungeonSovereign/Art/Reconstruction/Sylwen/";
    const string PDir = "Assets/DungeonSovereign/Prefabs/Reconstruction/";
    const string Hero = PDir + "PF_U09_SYLWEN_RECON_v1.prefab";

    static Material Mat(string n, Color c, float metal, float smooth, Texture2D tex = null, Texture2D nrm = null)
    {
        var path = Dir + n + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
        m.SetTexture("_BaseMap", tex);
        if (nrm) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
        EditorUtility.SetDirty(m); return m;
    }

    static void Imp(string fbx)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
        imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.importAnimation = false;
        imp.animationType = ModelImporterAnimationType.None; imp.SaveAndReimport();
    }

    static GameObject Wrap(string fbx, string prefab, Material[] mats, Vector3 euler)
    {
        var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(prefab));
        var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        m.transform.SetParent(root.transform, false); m.transform.localRotation = Quaternion.Euler(euler);
        foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true))
            r.sharedMaterials = Enumerable.Range(0, r.sharedMaterials.Length).Select(i => mats[Mathf.Min(i, mats.Length - 1)]).ToArray();
        return root;
    }

    static Vector3 P(string v) { var f = v.Split(';').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return new Vector3(f[0], f[1], f[2]); }

    public static string Run(string staveHand = "0.6997;0.0740;-0.7106", string sideHand = "0.2113;-0.9716;0.1069")
    {
        var stave = P(staveHand); var side = P(sideHand);
        foreach (var f in new[] { "SM_BOW_TRACKER_LIVE", "SM_ARROW_TRACKER", "SM_QUIVER_TRACKER" }) Imp(Dir + f + ".fbx");
        var bowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/DungeonSovereign/Art/Equipment/U07/BOW_TRACKER/M_U07_ARM_BOW_TRACKER.mat");
        var wood = Mat("M_SYLWEN_ARROW_WOOD", new Color(0.36f, 0.24f, 0.13f), 0, 0.28f);
        var steel = Mat("M_SYLWEN_ARROW_STEEL", new Color(0.52f, 0.53f, 0.55f), 0.85f, 0.55f);
        var feather = Mat("M_SYLWEN_ARROW_FEATHER", new Color(0.62f, 0.58f, 0.50f), 0, 0.08f);
        var leather = Mat("M_SYLWEN_QUIVER_LEATHER", new Color(0.21f, 0.13f, 0.08f), 0, 0.32f);
        var trim = Mat("M_SYLWEN_QUIVER_TRIM", new Color(0.09f, 0.07f, 0.06f), 0, 0.4f);
        var str = Mat("M_SYLWEN_BOW_STRING", new Color(0.70f, 0.64f, 0.52f), 0, 0.2f);
        AssetDatabase.SaveAssets();
        var log = new System.Collections.Generic.List<string>();

        // arrow: the FBX arrow lies along +Y (Blender Z up); the prefab points it along +Z (LookRotation forward)
        var ar = Wrap(Dir + "SM_ARROW_TRACKER.fbx", PDir + "PF_U09_SYLWEN_ARROW.prefab", new[] { wood, steel, feather }, new Vector3(90, 0, 0));
        var arrowPf = PrefabUtility.SaveAsPrefabAsset(ar, PDir + "PF_U09_SYLWEN_ARROW.prefab"); Object.DestroyImmediate(ar);

        var hero = PrefabUtility.LoadPrefabContents(Hero);
        foreach (var t in hero.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Kit · ")).ToList()) Object.DestroyImmediate(t.gameObject);
        var bones = hero.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
        Transform B(string n) => bones.TryGetValue("mixamorig:" + n, out var t) ? t : null;
        var lh = B("LeftHand"); var lf = B("LeftForeArm"); var rh = B("RightHand"); var chest = B("Spine2") ?? B("Spine1");
        var root = hero.transform;

        // --- bow in the left fist (same rule as ClassLoadouts' knuckle grip; roll: string towards the forearm side)
        var bowGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "SM_BOW_TRACKER_LIVE.fbx"));
        PrefabUtility.UnpackPrefabInstance(bowGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        bowGo.name = "Kit · BOW_TRACKER_LIVE";
        foreach (var r in bowGo.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = bowMat;
        var palm = lh.Cast<Transform>().First(t => t.name.StartsWith("Bone_") && t.childCount > 0); var knuckle = palm.GetChild(0);
        var fdir = (knuckle.position - palm.position).normalized; var palmN = Vector3.Cross(knuckle.right, fdir).normalized;
        var top = bowGo.GetComponentsInChildren<Transform>(true).First(t => t.name == "NOCK_TOP");
        var bot = bowGo.GetComponentsInChildren<Transform>(true).First(t => t.name == "NOCK_BOTTOM");
        bowGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        // the bow's own frame: stave axis towards NOCK_TOP, string side = from the grip (pivot) to the string
        var axB = (top.position - bot.position).normalized; var sdB = (top.position + bot.position) * 0.5f; sdB -= Vector3.Project(sdB, axB);
        // hand-local stave / string directions measured in the full-draw pose (U09ShotSeq.Calibrate): the stave stands
        // vertical and the string faces the draw hand while aiming; idle and walk follow from the same hand-local grip
        var staveH = stave.normalized; var sideH = (side - Vector3.Project(side, staveH)).normalized;
        bowGo.transform.SetParent(lh, false);
        bowGo.transform.localRotation = Quaternion.LookRotation(staveH, sideH) * Quaternion.Inverse(Quaternion.LookRotation(axB, sdB.normalized));
        bowGo.transform.position = knuckle.position + palmN * 0.022f + fdir * 0.004f;
        var bs = bowGo.AddComponent<DungeonSovereign.Presentation.BowString>();
        bs.nockTop = top; bs.nockBottom = bot; bs.catchRadius = 0.32f; bs.quiverRadius = 0.16f; bs.pinch = 0.07f; bs.width = 0.0026f; bs.drawHand = rh; bs.arrowPrefab = arrowPf; bs.stringMaterial = str;
        log.Add($"bow: staveH {staveH} sideH {sideH} nocks {(top.position - bot.position).magnitude:0.000} m");

        // --- quiver on the back: opening up and towards the right shoulder (the draw hand), against the back of the chest
        var q = Wrap(Dir + "SM_QUIVER_TRACKER.fbx", "q", new[] { leather, trim, wood, steel, feather }, Vector3.zero);
        q.name = "Kit · QUIVER_TRACKER";
        var qmf = q.GetComponentInChildren<MeshFilter>(); var qb = qmf.sharedMesh.bounds;
        var qe = qb.extents; int qk = qe.x >= qe.y && qe.x >= qe.z ? 0 : qe.y >= qe.z ? 1 : 2;
        var qUpL = Vector3.zero; qUpL[qk] = Mathf.Abs(qb.max[qk]) >= Mathf.Abs(qb.min[qk]) ? 1 : -1;
        var qUp = qmf.transform.TransformDirection(qUpL);
        var tilt = (root.up * 0.92f + root.right * 0.40f).normalized;
        q.transform.rotation = Quaternion.FromToRotation(qUp, tilt);
        var centre = q.transform.TransformPoint(qb.center);
        q.transform.position += (chest.position - root.forward * 0.16f + root.right * 0.03f - root.up * 0.08f) - centre;
        var mouth = new GameObject("QUIVER_MOUTH").transform; mouth.SetParent(q.transform, false);
        mouth.position = q.transform.TransformPoint(qb.center) + tilt * (qb.extents[qk] * 0.72f);
        q.transform.SetParent(chest, true);
        bs.quiverMouth = mouth;
        log.Add($"quiver: up axis {qk} height {qb.size[qk]:0.000} m at {q.transform.position}");

        PrefabUtility.SaveAsPrefabAsset(hero, Hero); PrefabUtility.UnloadPrefabContents(hero);
        return string.Join("\n", log) + "\nsaved " + Hero;
    }
}
