using System.Linq; using UnityEngine; using DungeonSovereign.Characters;
public static class U09CapeProbe { public static string Run() {
  var cr = Object.FindAnyObjectByType<CapeClothRig>(); if (!cr) return "no rig";
  var c = cr.Cloth; var co = c.coefficients; var v = c.vertices;
  string caps = string.Join(" ", c.capsuleColliders.Select(k => k.name.Replace("ClothCol_", "") + ":" + (k.radius * k.transform.lossyScale.x).ToString("0.000")));
  float dmax = 0; if (cr.freedomPos != null && cr.freedomPos.Length == v.Length) for (int i = 0; i < v.Length; i++) dmax = Mathf.Max(dmax, (v[i] - cr.freedomPos[i]).magnitude);
  var mags = v.Select(x => x.magnitude).OrderBy(x => x).ToArray();
  return $"setupOrderErr {cr.BakeOrderError:0.0000} |v| med {mags[mags.Length / 2]:0.00} p99 {mags[(int)(mags.Length * 0.99)]:0.00} max {mags[^1]:0.0} nan {v.Count(x => float.IsNaN(x.x))} mesh {cr.cape.sharedMesh.vertexCount} clothV {v.Length} coef {co.Length} freedom {(cr.freedom == null ? -1 : cr.freedom.Length)} pinned {co.Count(x => x.maxDistance == 0)} maxD {co.Max(x => x.maxDistance):0.00} scale {cr.transform.lossyScale.x:0.000} | {caps}";
} }
