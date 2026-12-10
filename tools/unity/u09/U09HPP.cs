// U09 CP023 · HeadPosture profiles per archetype (GD review CP022, P0-5) and their assignment to every prefab that carries HeadPosture.
// Archetype from the single height table (race / kind / id): humanoid, small folk, brute, creature (own clips: off), boss (own clips: off).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Characters;
using UnityEditor;
using UnityEngine;

public static class U09HPP
{
  const string Dir = "Assets/DungeonSovereign/Data/Characters/HeadPosture/";
  static HeadPostureProfile Make(string id, float w, float down, float up, float neck, string[] free)
  {
    Directory.CreateDirectory(Dir); string p = Dir + $"HPP_{id}.asset";
    var a = AssetDatabase.LoadAssetAtPath<HeadPostureProfile>(p);
    if (!a) { a = ScriptableObject.CreateInstance<HeadPostureProfile>(); AssetDatabase.CreateAsset(a, p); }
    a.id = id; a.weight = w; a.maxDown = down; a.maxUp = up; a.neckShare = neck; a.freeStates = free; a.freeTag = "HeadFree"; a.fadeTime = 0.2f;
    EditorUtility.SetDirty(a); return a;
  }

  public static string Archetype(RaceHeightTable.Character c)
  {
    if (c.kind == "boss") return "Boss";
    if (new[] { "CRE-GHOUL", "CRE-GARGOYLE", "CRE-ICE-CONSTRUCT", "CRE-STONE-CONSTRUCT" }.Contains(c.id)) return "Creature";
    if (c.id == "CRE-STITCHED-BRUTE") return "Brute";
    switch (c.race) { case "dwarf": case "gnome": case "goblin": return "SmallFolk"; case "orc": case "troll": case "ogre": case "bullkin": case "werewolf": return "Brute"; }
    return "Humanoid";
  }

  public static string Run()
  {
    var free = new[] { "Attack", "Cast", "Hit", "Death" };
    var prof = new Dictionary<string, HeadPostureProfile> {
      { "Humanoid", Make("Humanoid", 1f, 12f, 20f, 0.4f, free) },   // CP022 values: shared hero clips droop on retargeted bodies
      { "SmallFolk", Make("SmallFolk", 1f, 10f, 30f, 0.4f, free) },  // short races look up at others: more upward freedom
      { "Brute", Make("Brute", 1f, 20f, 15f, 0.55f, free) },        // hunched brutes keep a lower head carriage, more of it in the neck
      { "Creature", Make("Creature", 0f, 30f, 30f, 0.5f, free) },   // creatures with their own carriage: no correction
      { "Boss", Make("Boss", 0f, 30f, 30f, 0.5f, free) } };         // Death Sovereign: authored boss clips own the head
    AssetDatabase.SaveAssets();
    var t = RaceHeightTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>(RaceHeightTable.AssetPath).text);
    var sb = new StringBuilder();
    foreach (var c in t.characters.Where(c => !string.IsNullOrEmpty(c.prefab) && !c.locked && File.Exists(c.prefab)))
    {
      var root = PrefabUtility.LoadPrefabContents(c.prefab);
      try
      {
        var hp = root.GetComponentInChildren<HeadPosture>(true); if (!hp) continue;
        string a = Archetype(c); hp.profile = prof[a]; hp.maxDown = prof[a].maxDown; hp.maxUp = prof[a].maxUp; hp.neckShare = prof[a].neckShare;
        PrefabUtility.SaveAsPrefabAsset(root, c.prefab); sb.Append($"{c.id}:{a} ");
      }
      finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    AssetDatabase.SaveAssets();
    return sb.ToString();
  }
}
