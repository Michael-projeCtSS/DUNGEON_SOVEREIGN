using UnityEngine;
using UnityEngine.InputSystem;
using DungeonSovereign.Architect;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using System.Collections.Generic;
namespace DungeonSovereign.Characters {
public class BaseTrial:MonoBehaviour {
 public Animator[] party;
 public GameObject[] enemies;
 public ArchitectCatalog catalog;
 public EncounterView view;
 public bool diagnostic;
 float yaw;
 public int focus;
 public bool combat;
 public CombatSim battle;
 public void Show(int i){
  focus=i;
  for(int j=0;j<party.Length;j++){
   var a=party[j];
   a.gameObject.SetActive(i<0||j==i);
   if(a.gameObject.activeSelf){
    a.transform.SetPositionAndRotation(i<0?new Vector3(j==0?-1.38f:1.38f,0,0):Vector3.zero,Quaternion.identity);
    if(Application.isPlaying){a.Rebind();a.Play("Idle",0,0);}
   }
  }
  Frame(false);
 }
 public void Frame(bool face){
  var c=GetComponent<Camera>();float h=focus==0?2.2f:2.4f;
  Vector3 at=Vector3.up*(face?h-.165f:h*.50f);
  c.orthographicSize=face?.27f:focus<0?1.69f:1.36f;
  c.transform.position=at+Quaternion.Euler(-5,yaw,0)*Vector3.forward*9;c.transform.LookAt(at);
 }
 public void Wear(bool on){
  foreach(var a in party)a.GetComponent<ModularOutfit>().SetSlot(EquipmentSlot.Wrists,on);
 }
 public void Fight(){
  if(combat)return;
  combat=true;
  var expedition=new PartyExpedition(catalog,303);
  var sim=expedition.Begin("Próba baz",new(){CombatSim.Unit(catalog.Unit("skeleton_warrior"),5),CombatSim.Unit(catalog.Unit("skeleton_warrior"),5)});
  battle=sim;
  foreach(var actor in party){actor.gameObject.SetActive(true);actor.SetBool("Spatial",true);}
  var map=new List<(Combatant c,Transform t)>();
  for(int i=0;i<sim.all.Count;i++){
   // Preserve the five simulation profiles. Only replace two renderers in this private trial.
   var go=i==0?party[0].gameObject:i==4?party[1].gameObject:enemies[i<4?i-1:i-2];
   go.SetActive(true);
   go.transform.SetPositionAndRotation(new Vector3(i<5?(i==0?0:i%2==0?1.65f:-1.65f):i==5?-1:1,0,i<5?-2.8f-(i==0?0:i<3?1.55f:3.4f):3),Quaternion.Euler(0,i<5?0:180,0));
   map.Add((sim.all[i],go.transform));
  }
  view.showHud=false;view.lordAuto=false;view.spatial=true;view.arenaRadius=13;
  StartCoroutine(view.Fight(sim,map,null,1));
  var c=GetComponent<Camera>();c.orthographicSize=5.8f;c.transform.position=new Vector3(8,10,-7);c.transform.LookAt(new Vector3(0,.8f,-1));
 }
 bool worn=true;
 void Update(){
  var k=Keyboard.current;if(k==null||diagnostic||combat)return;
  if(k.bKey.wasPressedThisFrame){Fight();return;}
  if(k.tabKey.wasPressedThisFrame)Show(focus==1?-1:focus+1);
  if(k.gKey.wasPressedThisFrame)Wear(worn=!worn);
  yaw+=((k.eKey.isPressed?1:0)-(k.qKey.isPressed?1:0))*Time.deltaTime*65;
  Frame(k.fKey.isPressed&&focus>=0);
  string act=k.iKey.wasPressedThisFrame?"Idle":k.wKey.wasPressedThisFrame?"Walk":k.rKey.wasPressedThisFrame?"Run":k.sKey.wasPressedThisFrame?"Sprint":k.tKey.wasPressedThisFrame?"Turn":k.spaceKey.wasPressedThisFrame?"Attack":k.cKey.wasPressedThisFrame?"Cast":k.xKey.wasPressedThisFrame?"Block":k.hKey.wasPressedThisFrame?"Hit":k.dKey.wasPressedThisFrame?"Death":null;
  if(act!=null)foreach(var a in party)if(a.isActiveAndEnabled)a.CrossFadeInFixedTime(act,.15f,0,0);
 }
}
}
