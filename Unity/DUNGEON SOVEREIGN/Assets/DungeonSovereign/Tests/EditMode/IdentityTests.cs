using System;
using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace DungeonSovereign.Tests.EditMode
{
 public class IdentityTests {
  static VisualIdentity Example() => new VisualIdentity {
   heroId="world.129", sex=BodySex.Female,headId="head.4",materialId="blue.3",
   appearance=new CharacterAppearance{seed=918,bodyVariantId="troll.variant",raceId="troll",hairId="plait",skinTone=3,eyeColor=2,faceVariant=.2f}
  };
  [Test] public void SavedIdentityIsDetachedAndKeepsEquipment(){
   var v=Example();v.appearance.SetItem(EquipmentSlot.Head,"crown");
   var text=v.Save();var other=VisualIdentity.Load(text,v.heroId);
   Assert.AreEqual(text,other.Save());
   other.appearance.SetItem(EquipmentSlot.Head,"");
   Assert.AreEqual("crown",v.appearance.ItemIn(EquipmentSlot.Head));
  }
  [Test] public void NoCrossHeroOrForwardSchema(){
   var v=Example();Assert.Throws<FormatException>(()=>VisualIdentity.Load(v.Save(),"other"));
   v.version++;Assert.Throws<FormatException>(()=>v.Save());
   v.version--;v.appearance.version++;Assert.Throws<FormatException>(()=>v.Save());
  }
  [Test] public void NoDuplicateSlot(){
   var v=Example();v.appearance.SetItem(EquipmentSlot.Head,"a");
   v.appearance.equipment.Add(new EquippedItem{slot=EquipmentSlot.Head,itemId="b"});
   Assert.Throws<FormatException>(()=>v.Save());
  }
  [Test] public void NoImplicitTalkingOrDeathAnimation(){
   var data=new PortraitCapabilities{head=true};
   Assert.AreEqual("Idle",data.Resolve(PortraitCue.Speaking));
   Assert.AreEqual("Still",data.Resolve(PortraitCue.Death));
   Assert.AreEqual("Still",new PortraitCapabilities().Resolve(PortraitCue.Idle));
  }
  [TestCase("Troll")][TestCase("Orc")]
  public void PortraitCopyRetainsAppearanceAfterScriptRemoval(string k){
   var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/DungeonSovereign/Art/CFMesh/Atlas/"+k+"/PF_"+k+".prefab");
   if(!model)Assert.Ignore("Local CF004 assets required");
   var world=UnityEngine.Object.Instantiate(model);
   var holder=new GameObject("holder");holder.SetActive(false);
   try{
    var a=world.GetComponent<IdentityBinding>();
    var saved=a.DefaultLook("hero.421");saved.appearance.SetItem(EquipmentSlot.Wrists,"");
    Assert.IsTrue(a.TryApply(saved));
    var copy=UnityEngine.Object.Instantiate(world,holder.transform);
    var body=copy.GetComponent<BasePerformance>().body;
    var wrists=copy.GetComponent<ModularOutfit>().Find("LeftRidge").renderer;
    var driver=new PortraitBlink(body);
    foreach(var b in copy.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(b);
    Assert.IsFalse(wrists.enabled);
    Assert.AreEqual(0,copy.GetComponentsInChildren<MonoBehaviour>(true).Length);
    int index=body.sharedMesh.GetBlendShapeIndex("Blink");
    Assert.IsTrue(driver.Sample(.1f));Assert.AreEqual(100,body.GetBlendShapeWeight(index));
    Assert.AreEqual(0,world.GetComponent<BasePerformance>().body.GetBlendShapeWeight(index));
    Assert.IsTrue(driver.Sample(.35f));Assert.AreEqual(0,body.GetBlendShapeWeight(index));
    Assert.IsFalse(default(PortraitBlink).Sample(.1f));
   }finally{UnityEngine.Object.DestroyImmediate(world);UnityEngine.Object.DestroyImmediate(holder);}
  }
  [TestCase("Troll")][TestCase("Orc")]
  public void TwoIndependentInstances(string k){
   string path="Assets/DungeonSovereign/Art/CFMesh/Atlas/"+k+"/PF_"+k+".prefab";
   var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
   if(!model)Assert.Ignore("Local CF004 assets required");
   var world=UnityEngine.Object.Instantiate(model);var portrait=UnityEngine.Object.Instantiate(model);
   try{
    var a=world.GetComponent<IdentityBinding>();var b=portrait.GetComponent<IdentityBinding>();
    var saved=a.DefaultLook("hero.421");saved.appearance.SetItem(EquipmentSlot.Wrists,"");
    Assert.IsTrue(a.TryApply(saved));Assert.IsTrue(b.TryApply(VisualIdentity.Load(saved.Save(),"hero.421")));
    var w=world.GetComponent<ModularOutfit>();var p=portrait.GetComponent<ModularOutfit>();
    Assert.IsFalse(w.IsEquipped("LeftRidge")||p.IsEquipped("LeftRidge"));
    Assert.IsTrue(a.TryApply(a.DefaultLook("hero.421")));
    Assert.IsTrue(w.IsEquipped("LeftRidge"));Assert.IsFalse(p.IsEquipped("LeftRidge"));
    Assert.IsFalse(a.TryApply(a.DefaultLook("other")));
    saved.appearance.hairId="not-fitted";Assert.IsFalse(a.TryApply(saved));
    Assert.IsTrue(w.IsEquipped("LeftRidge"));
    var flags=a.Describe(0);
    Assert.IsTrue(flags.blink&&flags.eyeLeft&&flags.eyeRight&&flags.head&&flags.neck);
    Assert.IsFalse(flags.jaw||a.Describe(1).blink);
    var actor=world.GetComponent<Animator>();
    foreach(var side in new[]{"Left","Right"})
     foreach(var finger in new[]{"Thumb","Index","Middle","Ring"})
      foreach(var joint in new[]{"Proximal","Intermediate","Distal"})
       Assert.IsNotNull(actor.GetBoneTransform((HumanBodyBones)Enum.Parse(typeof(HumanBodyBones),side+finger+joint)));
   }finally{UnityEngine.Object.DestroyImmediate(world);UnityEngine.Object.DestroyImmediate(portrait);}
  }
 }
}
