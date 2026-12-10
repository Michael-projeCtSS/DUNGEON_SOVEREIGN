using System.Linq; using System.Threading.Tasks; using UnityEngine;
public static class U09ClothProbe {
  static string Measure(GameObject h) {
    var cl = h.GetComponentInChildren<Cloth>(); var smr = cl.GetComponent<SkinnedMeshRenderer>();
    var v = cl.vertices; var rb = smr.rootBone ? smr.rootBone : smr.transform;
    // Cloth.vertices are in the space of the SkinnedMeshRenderer's root bone after simulation starts
    var ws = v.Select(x => rb.TransformPoint(x)).ToArray(); var ws2 = v.Select(x => smr.transform.TransformPoint(x)).ToArray();
    var an = h.GetComponent<Animator>(); var hips = an.GetBoneTransform(HumanBodyBones.Hips).position;
    var body = h.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r != smr); var bm = new Mesh(); body.BakeMesh(bm, true);
    float bmin = bm.vertices.Min(p => body.transform.TransformPoint(p).y);
    return $"cloth n={v.Length} rootBone-space y[{ws.Min(p => p.y):0.00},{ws.Max(p => p.y):0.00}] renderer-space y[{ws2.Min(p => p.y):0.00},{ws2.Max(p => p.y):0.00}] hips {hips} body min y {bmin:0.000} root y {h.transform.position.y:0.00} enabled={cl.enabled} spheres={cl.sphereColliders?.Length} caps={cl.capsuleColliders?.Length} ground offset {h.GetComponent<DungeonSovereign.Characters.GroundContact>()?.Offset:0.000} lowestSurface {h.GetComponent<DungeonSovereign.Characters.GroundContact>()?.LowestSurface:0.000}";
  }
  public static async Task<string> Run(string state, int ms) {
    var h = GameObject.Find("Subject"); var an = h.GetComponent<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    string a = "start: " + Measure(h);
    an.CrossFade(state, 0.2f, 0, 0f); await Task.Delay(ms);
    return a + "\nafter " + state + ": " + Measure(h);
  }
}
