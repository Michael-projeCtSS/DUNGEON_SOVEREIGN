using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DungeonSovereign.Combat;
using DungeonSovereign.Architect;

namespace DungeonSovereign.Characters {
[Serializable] public class SupportTrack {
 public int state;
 public bool loop;
 public string subject;
 public float[] y;
 public float At(float t){
  float x=(loop?Mathf.Repeat(t,1):Mathf.Clamp01(t))*(y.Length-1);int i=Math.Min((int)x,y.Length-2);
  return Mathf.Lerp(y[i],y[i+1],x-i);
 }
}
[Serializable] public class SupportLibrary {
 public SupportTrack[] tracks;
 public float Lookup(string subject,AnimatorStateInfo s){
  if(tracks!=null)foreach(var t in tracks)
   if(t.subject==subject && t.state==s.shortNameHash)return t.At(s.normalizedTime);
  return 0;
 }
}
// Flat-floor correction. Called after animation, never during root pathfinding.
// Runtime uses only baked samples and the actual transition weight.
[DefaultExecutionOrder(75)]
public sealed class CourtMotion:MonoBehaviour {
 public Animator[] subjects;
 public GameObject[] gear;
 void Attach(int slot,int id,HumanBodyBones bone,Vector3 scale,Vector3 offset,Vector3 angles){
  var obj=gear[slot];var a=subjects[id];
  var hand=a.GetBoneTransform(bone);var grip=obj.transform.Find("Grip");
  var joint=hand.position;
  if(bone==HumanBodyBones.RightHand||bone==HumanBodyBones.LeftHand){
   var middle=a.GetBoneTransform(bone==HumanBodyBones.RightHand?HumanBodyBones.RightMiddleProximal:HumanBodyBones.LeftMiddleProximal);
   if(middle)joint=Vector3.Lerp(joint,middle.position,.9f);
  }
  var t=obj.transform;t.localScale=scale;t.rotation=Quaternion.Euler(angles);
  t.position=joint+offset-(grip?t.TransformVector(grip.localPosition):Vector3.zero);
  t.SetParent(hand,true);
 }
 void Gear(){
  for(int i=0;i<8;i++){
   var a=subjects[i];a.gameObject.SetActive(true);a.Play(idle[i],0,.38f);a.Update(0);
  }
  Attach(0,0,HumanBodyBones.RightHand,Vector3.one*.81f,new Vector3(-.005f,0,.01f),new Vector3(35,0,-12));
  Attach(1,0,HumanBodyBones.LeftHand,Vector3.one*.78f,new Vector3(-.055f,.005f,.135f),new Vector3(-8,-21,0));
  Attach(2,2,HumanBodyBones.RightHand,Vector3.one,Vector3.zero,new Vector3(55,0,-12));
  Attach(3,3,HumanBodyBones.LeftHand,Vector3.one*.87f,new Vector3(-.085f,0,.09f),new Vector3(12,-15,2));
  for(int j=0;j<3;j++)Attach(4+j,5+j,HumanBodyBones.RightHand,Vector3.one*.85f,Vector3.zero,new Vector3(40,0,-14));
 }
 public GameObject[] accessories;
 public ArchitectCatalog catalog;
 public TextAsset profiles;
 public bool diagnostic;
 [NonSerialized]public bool disableCorrection;
 public SupportLibrary library;
 public string[] idle,run,attack;
 public int focus=4;
 Transform[] hips;
 CombatSim sim;
 Vector3[] from,to;
 int index;
 public bool travel;
 Vector3 lastL,lastR; bool moving;
 float acc;
 float[] busy;
 string[] active;
 float yaw;
 void Awake(){
  library=profiles?JsonUtility.FromJson<SupportLibrary>(profiles.text):new SupportLibrary();
  hips=new Transform[subjects.Length];
  for(int i=0;i<subjects.Length;i++)hips[i]=subjects[i].GetBoneTransform(HumanBodyBones.Hips);
  Gear();Focus(focus);
 }
 public void Focus(int i){
  sim=null;focus=i;moving=false;
  for(int j=0;j<subjects.Length;j++){
   var a=subjects[j];a.gameObject.SetActive(i==j);
   if(i!=j)continue;
   a.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
   a.Play(idle[i],0,0);a.Update(0);
  }
  Frame(2.26f,1.04f);
 }
 public void Frame(float h,float mid){
  var c=GetComponent<Camera>();c.orthographicSize=h*.5f;
  Vector3 p=subjects[focus].transform.position+Vector3.up*mid;c.transform.position=p+Quaternion.Euler(-4,yaw,0)*Vector3.forward*9;c.transform.LookAt(p);
 }
 public void Toggle(int i){accessories[i].SetActive(!accessories[i].activeSelf);if(i==0)accessories[2].SetActive(accessories[0].activeSelf);}
 void Update(){
  if(diagnostic)return;
  var k=Keyboard.current;
  if(k!=null){
   if(k.tabKey.wasPressedThisFrame)Focus((focus+1)%subjects.Length);
   if(k.tKey.wasPressedThisFrame){travel=!travel;moving=false;}
   if(k.gKey.wasPressedThisFrame)foreach(var g in gear)g.SetActive(!g.activeSelf);
   if(k.bKey.wasPressedThisFrame)Begin();
   if(k.digit1Key.wasPressedThisFrame)Toggle(0);
   if(k.digit2Key.wasPressedThisFrame)Toggle(1);
   if(sim==null){
    var a=subjects[focus];
    string action=k.wKey.wasPressedThisFrame?"Walk":k.rKey.wasPressedThisFrame?run[focus]:k.spaceKey.wasPressedThisFrame&&focus!=3?attack[focus]:k.iKey.wasPressedThisFrame?idle[focus]:null;
    if(action!=null)a.CrossFadeInFixedTime(action,.18f,0,0);
    float turn=(k.eKey.isPressed?1:0)-(k.qKey.isPressed?1:0);
    if(turn!=0||k.fKey.wasPressedThisFrame){yaw+=turn*Time.deltaTime*65;Frame(k.fKey.isPressed?.64f:2.26f,k.fKey.isPressed?1.69f:1.04f);}
   }
  }
  if(sim!=null){Advance(Time.deltaTime);FitArena();}
 }
 Mesh transitionMesh;
 readonly System.Collections.Generic.List<Vector3> samples=new(60000);
 void OnDestroy(){if(transitionMesh)Destroy(transitionMesh);}
 // Full surface guard is limited to one inspected actor during a blend.
 // Never pay the CPU skinning cost for a crowd or for the spatial fight.
 float Guard(Animator a,float lift){
  if(!transitionMesh)transitionMesh=new Mesh{name="Transition check"};
  var r=a.GetComponentInChildren<SkinnedMeshRenderer>();
  r.BakeMesh(transitionMesh,true);transitionMesh.GetVertices(samples);
  float low=float.MaxValue;var m=r.transform.localToWorldMatrix;
  foreach(Vector3 v in samples)low=Mathf.Min(low,m.MultiplyPoint3x4(v).y);
  return Mathf.Max(lift,Mathf.Clamp(a.transform.position.y-low+.0012f,0,.18f));
 }
 public void Apply(int i){
  var a=subjects[i];
  float lift=library.Lookup(a.name,a.GetCurrentAnimatorStateInfo(0));
  if(a.IsInTransition(0))lift=Mathf.Lerp(lift,library.Lookup(a.name,a.GetNextAnimatorStateInfo(0)),a.GetAnimatorTransitionInfo(0).normalizedTime);
  if(sim==null&&i==focus&&a.IsInTransition(0))lift=Guard(a,lift);
  hips[i].position+=Vector3.up*lift;
  if(sim==null && travel && i==focus)Travel(a);
 }
 public float LastSlide {get; private set;}
 public float RawSlide {get; private set;}
 void Travel(Animator a){
  var s=a.GetCurrentAnimatorStateInfo(0);
  bool walk=s.IsName("Walk"),run=s.IsName("Run")||s.IsName("Rush")||s.IsName("Sprint");
  var l=a.GetBoneTransform(HumanBodyBones.LeftFoot);var r=a.GetBoneTransform(HumanBodyBones.RightFoot);
  Vector3 lp=l.position,rp=r.position;
  LastSlide=RawSlide=-1;
  if(moving&&(walk||run)){
   bool left=lp.y<=rp.y;
   var d=left?lastL-lp:lastR-rp;d.y=0;
   // Only the forward component of the supporting ankle drives the flat rehearsal lane.
   float speed=Vector3.Dot(d,a.transform.forward);
   bool plant=Mathf.Min(lp.y,rp.y)-a.transform.position.y < .155f*a.humanScale;
   float dt=Time.captureFramerate>0?1f/Time.captureFramerate:Time.deltaTime;
   float step=plant?Mathf.Clamp(speed,0,dt*(run?7f:2.6f)):dt*(run?3.8f:1.55f);
   var shift=step*a.transform.forward;a.transform.position+=shift;
   transform.position+=shift;
   if(plant){RawSlide=Mathf.Abs(speed);LastSlide=Mathf.Abs(speed-step);}
  }
  moving=walk||run;lastL=l.position;lastR=r.position;
 }
 void LateUpdate(){
  if(disableCorrection)return;
  for(int i=0;i<subjects.Length;i++)if(subjects[i].isActiveAndEnabled)Apply(i);
 }
 public void FitArena(){
  var cam=GetComponent<Camera>();
  var bounds=new Bounds(subjects[0].transform.position,Vector3.zero);
  for(int i=1;i<to.Length;i++)bounds.Encapsulate(subjects[i].transform.position);
  var aim=bounds.center+Vector3.up*.83f;
  Vector3 delta=new Vector3(6,12,-10);
  var rot=Quaternion.LookRotation(-delta);
  float span=3.4f;
  for(int i=0;i<to.Length;i++){
   var v=Quaternion.Inverse(rot)*(subjects[i].transform.position+Vector3.up*.83f-aim);
   span=Mathf.Max(span,Mathf.Abs(v.y)+1.4f,(Mathf.Abs(v.x)+1.35f)/cam.aspect);
  }
  float k=1-Mathf.Exp(-5*Time.deltaTime);
  cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,span,k);
  cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position,aim+delta,k),rot);
 }
 public CombatSim Current=>sim;
 public void Begin(){
  moving=false;
  var exp=new PartyExpedition(catalog,27);
  var enemies=new System.Collections.Generic.List<Combatant>();
  for(int i=0;i<3;i++)enemies.Add(CombatSim.Unit(catalog.Unit("skeleton_warrior"),5));
  sim=exp.Begin("Próba CP027",enemies);sim.UseArena(ArenaGrid.Open(Vector2.zero,18,.5f,null),new Vector2(0,-4),new Vector2(0,4));
  int n=sim.all.Count;from=new Vector3[n];to=new Vector3[n];busy=new float[n];active=new string[n];
  index=0;acc=0;
  for(int i=0;i<subjects.Length;i++){
   var a=subjects[i];a.gameObject.SetActive(i<n);if(i>=n)continue;
   from[i]=to[i]=Point(sim.all[i].pos);a.transform.position=to[i];
   a.transform.rotation=Quaternion.Euler(0,i<5?0:180,0);
   a.Play(idle[i],0,0);a.Update(0);active[i]=idle[i];
  }
  var c=GetComponent<Camera>();c.orthographicSize=6.9f;c.transform.position=new Vector3(7,11,-9);c.transform.LookAt(Vector3.up*.6f);
 }
 static Vector3 Point(Vector2 p)=>new Vector3(p.x,0,p.y);
 void Act(int i,string name,float delay){
  subjects[i].CrossFadeInFixedTime(name,.13f,0,0);active[i]=name;busy[i]=delay;
 }
 public void Advance(float dt){
  acc+=dt;
  while(acc>=CombatSim.Dt){
   acc-=CombatSim.Dt;sim.Step();
   for(int i=0;i<to.Length;i++){
    from[i]=to[i];to[i]=Point(sim.all[i].pos);busy[i]-=CombatSim.Dt;
    if(!sim.all[i].Alive){if(active[i]!="Death")Act(i,"Death",999);continue;}
    string target=(to[i]-from[i]).sqrMagnitude>.0001f?run[i]:idle[i];
    if(busy[i]<=0&&target!=active[i])Act(i,target,0);
   }
   for(;index<sim.events.Count;index++){
    var ev=sim.events[index];int i=sim.all.FindIndex(x=>x.id==ev.source);
    if(i<0||i>=to.Length||!sim.all[i].Alive||busy[i]>.15f)continue;
    if(i==3)continue; // No compatible bow attack in the current library.
    if(ev.kind==CombatEventKind.Attack||ev.kind==CombatEventKind.Cast||ev.kind==CombatEventKind.Ability||ev.kind==CombatEventKind.Heal)
      Act(i,attack[i],.88f);
   }
  }
  for(int i=0;i<to.Length;i++){
   var tr=subjects[i].transform;tr.position=Vector3.Lerp(from[i],to[i],acc/CombatSim.Dt);
   var look=Point(sim.all[i].facing);
   if(sim.all[i].Alive&&look.sqrMagnitude>.1f)tr.rotation=Quaternion.RotateTowards(tr.rotation,Quaternion.LookRotation(look),dt*490);
  }
 }
}
}