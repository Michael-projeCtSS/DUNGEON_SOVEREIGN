// U09-CP054 Ilmar staff candidate: the CF HERO-MAGE (face/hair untouched - Codex CF-CP002 Court/Meridian/Sunweave is
// in progress in DS_CF_U09) with the Meshy armoury staff ARM-ARCANE_STAFF in the RIGHT fist instead of the U07 staff
// stowed on the back. Grip measured in the Mixamo Pro Magic idle (U09ShotSeq.CalibrateGrip): the shaft passes through
// the centre of the curled fingers, vertical in the hero's frame, foot just above the floor. Isolated prefab
// Prefabs/Reconstruction/PF_U09_ILMAR_STAFF_v1 (local); the world, the CF prefab and ClassLoadouts.asset are untouched.
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class U09MageKit
{
    const string Src = "Assets/DungeonSovereign/Prefabs/Characters/Heroes/PF_U09_HERO_MAGE.prefab";
    const string Staff = "Assets/DungeonSovereign/Art/Equipment/U09/ARM-ARCANE_STAFF/";

    /// <summary>Turns on the IK Pass of every layer of a candidate controller (needed by StaffHandIK).</summary>
    public static string IkPass(string controller)
    {
        var ac = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(controller);
        var ls = ac.layers; foreach (var l in ls) l.iKPass = true; ac.layers = ls; EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets();
        return $"IK pass on {ls.Length} layer(s) of {controller}";
    }

    static Vector3 P(string v) { var f = v.Split(';').Select(x => float.Parse(x.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return new Vector3(f[0], f[1], f[2]); }

    public static string Run(string upHand, string fistHand, string fwdHand, float fistY, float length = 1.75f, float footClear = 0.03f, string mode = "fist", string outName = "PF_U09_ILMAR_STAFF_v1", float curl = -0.55f, float thumbCurl = -0.2f, string side = "R", float balance = 1f, float balancedBelow = 1.15f, float followAbove = 1.45f)
    {
        var up = P(upHand).normalized; var fist = P(fistHand); var fwd = P(fwdHand); fwd = (fwd - Vector3.Project(fwd, up)).normalized;
        var Out = "Assets/DungeonSovereign/Prefabs/Reconstruction/" + outName + ".prefab";
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Src));
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "PF_U09_ILMAR_STAFF_v1";
        var an = go.GetComponentInChildren<Animator>();
        var rh = go.GetComponentsInChildren<Transform>(true).First(t => t.name == (side == "L" ? "mixamorig:LeftHand" : "mixamorig:RightHand"));
        Vector3 gAx = Vector3.zero, gPalm = Vector3.zero, gBase = Vector3.zero;
        if (mode == "grip")
        {   // CP054 IK carry: grip axis = little -> index knuckle line, palm normal from the knuckles x finger direction
            // (signed by the thumb, which sits on the palm side); the staff axis is the grip axis, the orb faces forward
            Vector3 L(string n) => rh.Cast<Transform>().First(t => t.name.Contains(n)).localPosition;
            var ix1 = L("Index1"); var lt1 = L("Pinky1"); var md1 = L("Middle1"); var rg1 = L("Ring1"); var th1 = L("Thumb1");
            gAx = (ix1 - lt1).normalized; var fdir = md1.normalized;
            gPalm = Vector3.Cross(fdir, gAx).normalized; if (Vector3.Dot(th1, gPalm) < 0) gPalm = -gPalm;
            gPalm = (gPalm - Vector3.Project(gPalm, gAx)).normalized;
            var towardBody = side == "L" ? Vector3.right : Vector3.left;
            var rt = Quaternion.LookRotation(Vector3.up, towardBody) * Quaternion.Inverse(Quaternion.LookRotation(gAx, gPalm));
            up = gAx; fwd = Quaternion.Inverse(rt) * Vector3.forward; fwd = (fwd - Vector3.Project(fwd, up)).normalized;
            gBase = Vector3.Lerp(Vector3.zero, (ix1 + md1 + rg1 + lt1) / 4f, 0.55f);
            fist = gBase;                                                   // palm offset added once the shaft radius is known
        }
        else if (mode == "fist")
        {   // shaft along the knuckle line (little -> index proximal, constant in the hand frame), signed toward the idle up:
            // the curled fingers then wrap the shaft in every pose instead of crossing it at an angle
            var ix = rh.Cast<Transform>().First(t => t.name.Contains("Index1")).localPosition; var lt = rh.Cast<Transform>().First(t => t.name.Contains("Pinky1")).localPosition;
            var ax = (ix - lt).normalized; if (Vector3.Dot(ax, up) < 0) ax = -ax; up = ax; fwd = (fwd - Vector3.Project(fwd, up)).normalized;
        }
        var st = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Staff + "SM_ARM_ARCANE_STAFF.fbx"));
        PrefabUtility.UnpackPrefabInstance(st, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        st.name = "Kit · ARM_ARCANE_STAFF";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Staff + "M_ARM_ARCANE_STAFF.mat");
        foreach (var r in st.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = mat;
        st.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var mf = st.GetComponentInChildren<MeshFilter>(); var m = mf.sharedMesh; var b = m.bounds;
        var e = b.extents; int k = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2;
        // head end = the wider end (the orb): compare the cross-section spread of the top and bottom 15 %
        var vs = m.vertices; float lo = b.min[k], hi = b.max[k], span = hi - lo;
        float scale = length / span;                                             // the armoury FBX imports at 0.01 (2 cm): size it in metres
        float Spread(bool top) { var sel = vs.Where(v => top ? v[k] > hi - 0.15f * span : v[k] < lo + 0.15f * span).ToList(); int a1 = (k + 1) % 3, a2 = (k + 2) % 3; return sel.Count == 0 ? 0 : sel.Max(v => Mathf.Abs(v[a1]) + Mathf.Abs(v[a2])); }
        bool headAtMax = Spread(true) >= Spread(false);
        var axisL = Vector3.zero; axisL[k] = headAtMax ? 1 : -1;
        var axisW = mf.transform.TransformDirection(axisL).normalized;
        float footFromPivot = (headAtMax ? -b.min[k] : b.max[k]) * scale;       // pivot -> foot distance along the shaft
        st.transform.SetParent(rh, false); st.transform.localScale = Vector3.one * scale / rh.lossyScale.x;   // world length = length
        // hand-local: shaft up = up (calibrated idle), orb faces the hero's forward
        var sideL = Vector3.zero; sideL[(k + 1) % 3] = 1; var sideW = mf.transform.TransformDirection(sideL);
        st.transform.localRotation = Quaternion.LookRotation(up, fwd) * Quaternion.Inverse(Quaternion.LookRotation(axisW, sideW));
        // the shaft passes through the fist; slide along it so the foot is footClear above the floor in the idle pose
        float along = (fistY - footClear) - footFromPivot * 1f;                  // pivot above the fist (+) or below (-)
        float radius = 0f;
        if (mode == "grip")
        {   // shaft radius at the grip height (median radial distance of the vertices within 4 cm): the fist sits on the palm side
            float footC = headAtMax ? lo : hi, dirS = headAtMax ? 1f : -1f, gripC = footC + dirS * (fistY - footClear) / scale;
            int a1 = (k + 1) % 3, a2 = (k + 2) % 3; var cx = b.center[a1]; var cz = b.center[a2];
            var rs = vs.Where(v => Mathf.Abs(v[k] - gripC) < 0.04f / scale).Select(v => new Vector2(v[a1] - cx, v[a2] - cz).magnitude * scale).OrderBy(x => x).ToList();
            radius = rs.Count > 0 ? rs[rs.Count / 2] : 0.02f;
            fist = gBase + gPalm * ((radius + 0.012f) / rh.lossyScale.x);
        }
        st.transform.localPosition = fist + up * (-along) * (1f / rh.lossyScale.y);
        // STAFF_FOCUS: the orb centre (spell origin for VFX / the cast glow), 8 % of the length below the head end
        var focus = new GameObject("STAFF_FOCUS").transform; focus.SetParent(mf.transform, false);
        var fp = b.center; fp[k] = headAtMax ? b.max[k] - 0.08f * span : b.min[k] + 0.08f * span; focus.localPosition = fp;
        // the library clips animate open casting fingers: close the staff hand after the Animator (presentation only)
        var grip = an.gameObject.GetComponent<DungeonSovereign.Presentation.HandGrip>();
        if (!grip) grip = an.gameObject.AddComponent<DungeonSovereign.Presentation.HandGrip>();
        grip.side = side == "L" ? DungeonSovereign.Presentation.HandGrip.Side.Left : DungeonSovereign.Presentation.HandGrip.Side.Right; grip.curl = curl; grip.thumbCurl = thumbCurl; grip.weight = 1f;
        // loose fist: hanging hand keeps the shaft near the vertical, a raised (cast) hand points it
        var sb = st.GetComponent<DungeonSovereign.Presentation.StaffBalance>();
        if (!sb) sb = st.AddComponent<DungeonSovereign.Presentation.StaffBalance>();
        sb.shaftLocal = axisL; sb.gripLocal = st.transform.InverseTransformPoint(rh.TransformPoint(fist));
        sb.freeTilt = 12f; sb.balancedBelow = balancedBelow; sb.followAbove = followAbove; sb.weight = balance;
        if (mode == "grip")
        {
            var ik = an.gameObject.GetComponent<DungeonSovereign.Presentation.StaffHandIK>();
            if (!ik) ik = an.gameObject.AddComponent<DungeonSovereign.Presentation.StaffHandIK>();
            ik.side = side == "L" ? DungeonSovereign.Presentation.HandGrip.Side.Left : DungeonSovereign.Presentation.HandGrip.Side.Right;
            ik.gripAxisHand = gAx; ik.palmHand = gPalm; ik.carryLeft = new Vector3(-0.24f, fistY, 0.22f); ik.weight = 1f; ik.follow = 0.2f;
        }
        System.IO.Directory.CreateDirectory("Assets/DungeonSovereign/Prefabs/Reconstruction");
        PrefabUtility.SaveAsPrefabAsset(go, Out); Object.DestroyImmediate(go);
        return $"radius {radius:0.000} gAx {gAx} gPalm {gPalm} side {side} mode {mode} staff axis {k} head {(headAtMax ? "+" : "-")} length {length:0.000} m scale {scale:0.0} foot->pivot {footFromPivot:0.000} fistY {fistY:0.000} along {along:0.000}\nsaved {Out} guid {AssetDatabase.AssetPathToGUID(Out)}";
    }
}
