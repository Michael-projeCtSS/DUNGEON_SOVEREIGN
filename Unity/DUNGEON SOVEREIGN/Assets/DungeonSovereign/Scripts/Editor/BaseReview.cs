using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using DungeonSovereign.Characters;
using Object=UnityEngine.Object;
namespace DungeonSovereign.EditorTools {
public static partial class BaseReview {
 const string DS="Assets/DungeonSovereign/";
 const string Root=DS+"Art/CFMesh/Bases/";
 static string D;
 const string Scene=DS+"Scenes/Characters/CF_Bases.unity";
 static string Proof=>Path.GetFullPath("../../reports/U09-CF/review/cp003");
 static T Load<T>(string p) where T:Object => AssetDatabase.LoadAssetAtPath<T>(p)??throw new InvalidDataException(p);
 static GameObject Spawn(string p) => Object.Instantiate(Load<GameObject>(p));
 static Material Surface(string name,Texture map,float metal,float smooth) {
  string path=D+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
  mat.SetTexture("_BaseMap",map);mat.SetFloat("_Metallic",metal);mat.SetFloat("_Smoothness",smooth);
  mat.SetFloat("_Cull",0);mat.doubleSidedGI=true;EditorUtility.SetDirty(mat);return mat;
 }
 static void Aim(Vector3 at,float h,float yaw=0,float tilt=0){
  var c=Camera.main;c.orthographicSize=h*.5f;
  c.transform.position=at+Quaternion.Euler(-tilt,yaw,0)*Vector3.forward*9;c.transform.LookAt(at);
 }
 static void Lamp(Vector3 dir,float power,Color tint,bool shadow=false){
  var l=new GameObject("Studio").AddComponent<Light>();l.type=LightType.Directional;
  l.transform.forward=dir;l.intensity=power;l.color=tint;
  if(shadow){l.shadows=LightShadows.Soft;l.shadowBias=.08f;l.shadowNormalBias=.21f;RenderSettings.sun=l;}
 }
 static void Stage(){
  if(Application.isPlaying||SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save current scene first");
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.53f,.55f,.58f);RenderSettings.fog=false;
  Lamp(new Vector3(-.55f,-.58f,-1),1.25f,new Color(1,.93f,.85f),true);
  Lamp(new Vector3(.9f,-.15f,-.55f),.64f,new Color(.72f,.81f,1));
  Lamp(new Vector3(.12f,-.31f,.8f),1.03f,new Color(1,.89f,.72f));
  var c=new GameObject("Inspection").AddComponent<Camera>();c.tag="MainCamera";
  c.orthographic=true;c.nearClipPlane=.1f;c.farClipPlane=65;c.clearFlags=CameraClearFlags.SolidColor;
  c.backgroundColor=new Color(.17f,.20f,.24f);c.GetUniversalAdditionalCameraData().renderPostProcessing=false;
  c.allowMSAA=false;
 }
 static void Shot(string file,bool close=false,bool film=false){
  int w=close?2560:1920,h=close?1440:1080;var c=Camera.main;
  var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,1);
  var old=RenderTexture.active;var prev=c.targetTexture;var t=new Texture2D(w,h,TextureFormat.RGB24,false);
  try{
   c.targetTexture=rt;c.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,w,h),0,0);t.Apply();
   File.WriteAllBytes(Path.Combine(Proof,file+(film?".jpg":".png")),film?t.EncodeToJPG(95):t.EncodeToPNG());
  }finally{c.targetTexture=prev;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(t);}
 }

 static readonly string[] states={"Idle","Walk","Run","Sprint","Turn","Attack","Cast","Block","Hit","Death","Strafe"};
 static AnimatorController Motion(bool big){
  string[] names=big?new[]{"Idle_Loop","sword and shield walk","sword and shield run","Sprint_Loop","great sword 180 turn","Melee_Hook","Standing 2H Cast Spell 01","Sword_Block","Hit_Chest","Death01","left strafe walking"}
       :new[]{"Spell_Simple_Idle_Loop","Walk_Formal_Loop","Jog_Fwd_Loop","Sprint_Loop","sword and shield 180 turn","Punch_Jab","Standing 1H Magic Attack 01","sword and shield block","Hit_Head","Death01","left strafe walking"};
  var ctl=AssetDatabase.LoadAssetAtPath<AnimatorController>(D+"Motion.controller");
  if(ctl)return ctl;
  var all=AssetDatabase.FindAssets("t:Model",new[]{DS+"Art/Animation/Library"}).SelectMany(g=>AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g))).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")&&c.humanMotion).ToList();
  var clips=names.Select(n=>all.First(c=>c.name.Split('|').Last()==n)).ToArray();
  ctl=AnimatorController.CreateAnimatorControllerAtPath(D+"Motion.controller");
  ctl.AddParameter("Speed",AnimatorControllerParameterType.Float);
  var sm=ctl.layers[0].stateMachine;var st=new List<AnimatorState>();
  for(int i=0;i<clips.Length;i++){
   var clip=Object.Instantiate(clips[i]);clip.name=states[i];
   var setup=AnimationUtility.GetAnimationClipSettings(clip);
   setup.loopTime=i<4||i==10;setup.loopBlendPositionY=true;setup.loopBlendPositionXZ=true;setup.keepOriginalPositionY=setup.keepOriginalPositionXZ=false;setup.heightFromFeet=true;
   setup.loopBlendOrientation=true;setup.keepOriginalOrientation=false;setup.orientationOffsetY=0;
   AnimationUtility.SetAnimationClipSettings(clip,setup);
   AssetDatabase.CreateAsset(clip,D+states[i]+".anim");
   var s=sm.AddState(states[i]);s.motion=clip;s.speed=big?(i==0?.86f:i==5?.90f:i==3?.88f:.94f):i==0?1:1.04f;st.Add(s);
  }
  sm.defaultState=st[0];
  for(int i=4;i<=8;i++){var t=st[i].AddTransition(st[0]);t.hasExitTime=true;t.exitTime=.93f;t.duration=.12f;}
  return ctl;
 }
 static GameObject Make(string key,bool atlas=false){
  bool big=key=="Orc";D=Root+key+"/";
  string model=atlas?Atlas+key+"/":D;
  var o=Spawn(model+"Body0.fbx");o.name=key;
  var a=o.GetComponent<Animator>();if(!a.avatar.isValid||!a.isHuman)throw new InvalidOperationException("avatar");
  var body=o.GetComponentInChildren<SkinnedMeshRenderer>();
  var perf=o.AddComponent<BasePerformance>();perf.body=body;perf.height=big?2.2f:2.4f;
  var outfit=o.AddComponent<ModularOutfit>();outfit.body=body;
  o.AddComponent<HeadPosture>().maxDown=big?11:8;
  var mat=atlas?Load<Material>(model+"Skin.mat"):Surface("Skin",Load<Texture2D>(D+"BaseColor.png"),1,.58f);
  if(!atlas){
  mat.SetTexture("_BumpMap",Load<Texture2D>(D+"Normal.png"));mat.SetTexture("_MetallicGlossMap",Load<Texture2D>(D+"MetallicSmoothness.png"));
  mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_BumpScale",.87f);mat.SetFloat("_Cull",2);}
  outfit.bodyMaterial=mat;
  var root=a.GetBoneTransform(HumanBodyBones.Head);
  var eyes=new List<Transform>();var saved=D;D=model;
  var eyeMat=Surface("Eyes",Load<Texture2D>(D+"Iris.png"),0,atlas?.46f:.64f);D=saved;
  var armorMat=atlas?Load<Material>(D+"Bronze.mat"):Surface("Bronze",Load<Texture2D>(D+"Ridge.png"),.48f,.44f);
  foreach(bool left in new[]{true,false}){
   var eye=Spawn(D+"Eye.fbx");eye.name=left?"Eye_L":"Eye_R";
   eye.transform.position=new Vector3((left?-1:1)*(big?.051f:.049f),big?2.05f:2.243f,big?.0977f:.0005f);
   eye.transform.SetParent(root,true);eyes.Add(eye.transform);
   eye.GetComponentInChildren<MeshRenderer>().sharedMaterial=eyeMat;
   string part=left?"LeftRidge":"RightRidge";
   var bracer=Spawn(D+part+".fbx");bracer.name=part;
   var bone=a.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
   bracer.transform.SetParent(bone,true);
   var rr=bracer.GetComponentInChildren<MeshRenderer>();rr.sharedMaterial=armorMat;
   outfit.pieces.Add(new ModularOutfit.Piece{id=part,renderer=rr,slot=EquipmentSlot.Wrists,rigidity=EquipmentRigidity.Rigid});
  }
  perf.eyes=eyes.ToArray();
  foreach(var id in new[]{HumanBodyBones.LeftHand,HumanBodyBones.RightHand,HumanBodyBones.Head,HumanBodyBones.Chest,HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm,HumanBodyBones.Hips}){
   var socket=new GameObject("Socket_"+id).transform;socket.SetParent(a.GetBoneTransform(id),false);
  }
  var lod=o.AddComponent<LODGroup>();var levels=new LOD[3];
  var bones=o.GetComponentsInChildren<Transform>().GroupBy(b=>b.name).ToDictionary(b=>b.Key,b=>b.First());
  for(int i=0;i<3;i++){
   var rr=body;
   if(i>0){
    var src=Load<GameObject>(model+"Body"+i+".fbx").GetComponentInChildren<SkinnedMeshRenderer>();
    rr=new GameObject("Body"+i).AddComponent<SkinnedMeshRenderer>();
    rr.transform.SetParent(body.transform,false);rr.sharedMesh=src.sharedMesh;rr.bones=src.bones.Select(b=>bones[b.name]).ToArray();
    rr.rootBone=body.rootBone;rr.localBounds=body.localBounds;
   }
   rr.sharedMaterial=mat;
   rr.forceMatrixRecalculationPerRender=true;
   levels[i]=new LOD(new[]{.52f,.19f,.001f}[i],new Renderer[]{rr});
  }
  lod.SetLODs(levels);lod.RecalculateBounds();
  a.runtimeAnimatorController=Motion(big);a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
  return o;
 }
 public static string Inspect(){
  var report=new List<string>();
  foreach(string key in new[]{"Orc","Troll"}){
   Stage();var go=Make(key);var f=go.GetComponent<BasePerformance>();var a=go.GetComponent<Animator>();
   var lod=go.GetComponent<LODGroup>();lod.ForceLOD(0);
   var outfit=go.GetComponent<ModularOutfit>();outfit.SetSlot(EquipmentSlot.Wrists,false);
   var eye=f.eyes[0];var head=new Vector3(0,f.height-.165f,0);Aim(head,.44f);
   var raw=new Material(Shader.Find("Universal Render Pipeline/Unlit"));var all=go.GetComponentsInChildren<SkinnedMeshRenderer>();
   var orig=f.body.sharedMaterial;raw.mainTexture=orig.mainTexture;
   foreach(var m in all)m.sharedMaterial=raw;
   Shot(key+"Unity",true);lod.ForceLOD(1);Shot(key+"Gameplay",true);
   foreach(var m in all)m.sharedMaterial=orig;Object.DestroyImmediate(raw);
   lod.ForceLOD(0);Shot(key+"Face",true);
   int blink=f.body.sharedMesh.GetBlendShapeIndex("Blink");
   if(blink!=-1){f.body.SetBlendShapeWeight(blink,100);Shot(key+"Blink",true);f.body.SetBlendShapeWeight(blink,0);}
   Aim(head,.50f,50);Shot(key+"Profile",true);
   foreach(int yaw in new[]{0,90,180,35}){Aim(Vector3.up*f.height*.5f,f.height*1.07f,yaw);Shot(key+yaw);}
   var hand=a.GetBoneTransform(HumanBodyBones.LeftHand);var foot=a.GetBoneTransform(HumanBodyBones.LeftFoot);
   Aim(hand.position+new Vector3(-.14f,key=="Orc"?-.12f:0,0),.57f,0,49);Shot(key+"Hand",true);
   Aim(new Vector3(0,.15f,.12f),.61f,24,29);Shot(key+"Feet",true);
   outfit.SetSlot(EquipmentSlot.Wrists,true);
   var fore=a.GetBoneTransform(HumanBodyBones.LeftLowerArm);
   Aim(Vector3.Lerp(fore.position,hand.position,.6f),.51f,17,12);Shot(key+"Bracer",true);
   Aim(Vector3.up*f.height*.5f,f.height*1.07f);Shot(key+"Kit");lod.ForceLOD(-1);
   report.Add(key+" "+eye.position.ToString("F4")+" "+blink+" "+f.body.sharedMesh.blendShapeCount+" "+a.avatar.isValid+" "+outfit.VisibleBodyTriangles);
  }
  Stage();AssetDatabase.SaveAssets();return string.Join("\n",report);
 }

 [Serializable] public class Bank {public BasePerformance.HeightTrack[] support;}
 static void Travel(AnimatorController ctl){
  if(ctl.parameters.Any(p=>p.name=="Spatial"))return;
  ctl.AddParameter("Spatial",AnimatorControllerParameterType.Bool);
  var sm=ctl.layers[0].stateMachine.states.Select(c=>c.state).ToDictionary(s=>s.name);
  foreach(bool start in new[]{true,false}){
   var tr=sm[start?"Idle":"Run"].AddTransition(sm[start?"Run":"Idle"]);
   tr.hasExitTime=false;tr.hasFixedDuration=true;tr.duration=.145f;
   tr.AddCondition(AnimatorConditionMode.If,0,"Spatial");
   tr.AddCondition(start?AnimatorConditionMode.Greater:AnimatorConditionMode.Less,start?.25f:.16f,"Speed");
  }
  EditorUtility.SetDirty(ctl);
 }
 public static string Build(){
  Stage();
  var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="Sol";
  floor.transform.localScale=Vector3.one*4;
  D=Root;
  var tile=Surface("Court",Load<Material>(DS+"Art/Environment/NecroKit/Materials/M_NK_Floor.mat").mainTexture,0,.24f);
  tile.mainTextureScale=Vector2.one*12;tile.color=new Color(.64f,.66f,.69f);
  floor.GetComponent<MeshRenderer>().sharedMaterial=tile;
  var nav=floor.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
  nav.collectObjects=Unity.AI.Navigation.CollectObjects.Children;nav.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
  var data=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Root+"Ground.asset");
  if(!data){nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Root+"Ground.asset");}
  else {nav.navMeshData=data;nav.AddData();}
  var f=Camera.main.gameObject.AddComponent<BaseTrial>();f.catalog=U05ArchitectContent.Load();
  f.view=f.gameObject.AddComponent<DungeonSovereign.Architect.View.EncounterView>();
  var info=new List<string>();
  f.party=new[]{"Orc","Troll"}.Select(key=>{
   var o=Make(key);var a=o.GetComponent<Animator>();
   Travel((AnimatorController)a.runtimeAnimatorController);
   var perf=o.GetComponent<BasePerformance>();
   if(File.Exists(D+"support.json"))perf.support=JsonUtility.FromJson<Bank>(File.ReadAllText(D+"support.json")).support;
   info.Add(key+" "+perf.support.Length);
   PrefabUtility.SaveAsPrefabAssetAndConnect(o,D+"PF_"+key+".prefab",InteractionMode.AutomatedAction);return a;
  }).ToArray();
  f.enemies=new[]{"HEALER","ROGUE","HUNTER","SkelA","SkelB"}.Select(k=>{
   var o=Spawn(DS+"Prefabs/Characters/"+(k.StartsWith("Skel")?"Creatures/PF_U09_CRE_SKEL_SWORD":"Heroes/PF_U09_HERO_"+k)+".prefab");
   o.SetActive(false);return o;
  }).ToArray();
  f.Show(-1);
  AssetDatabase.SaveAssets();
  return string.Join(",",info)+" scene="+EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),Scene);
 }
 static float Lowest(SkinnedMeshRenderer r,Mesh mesh,List<Vector3> v){
  r.BakeMesh(mesh,true);mesh.GetVertices(v);float low=100;
  var m=r.transform.localToWorldMatrix;
  foreach(var p in v)low=Mathf.Min(low,m.MultiplyPoint3x4(p).y);
  return low;
 }

 static BaseTrial Trial(){
  if(!Application.isPlaying||SceneManager.GetActiveScene().path!=Scene)throw new InvalidOperationException("CF_Bases Play Mode required");
  var f=Camera.main.GetComponent<BaseTrial>();f.diagnostic=true;return f;
 }
 public static string Bake(){
  var f=Trial();var mesh=new Mesh();var vertices=new List<Vector3>();
  var lines=new List<string>{"model,clip,samples,minBefore,minAfter,maxBefore,maxAfter"};
  for(int i=0;i<2;i++){
   f.Show(i);var a=f.party[i];var perf=a.GetComponent<BasePerformance>();
   perf.sampling=true;a.speed=0;
   var bank=new List<BasePerformance.HeightTrack>();
   foreach(var key in states){
    bool loop=a.runtimeAnimatorController.animationClips.First(c=>c.name==key).isLooping;
    const int n=48;var raw=new float[n+1];var y=new float[n+1];
    for(int j=0;j<=n;j++){
     a.Play(key,0,(float)j/n);a.Update(0);raw[j]=Lowest(perf.body,mesh,vertices);
    }
    bool running=key=="Run"||key=="Sprint"||(!loop&&key!="Death");
    for(int j=0;j<n;j++){
     float lift=running?0:-.12f;
     for(int d=-3;d<=3;d++)lift=Mathf.Max(lift,-raw[loop?(j+d+n)%n:Mathf.Clamp(j+d,0,n)]-.004f*d*d);
     y[j]=Mathf.Clamp(lift+.0030f,-.10f,.38f);
    }
    y[n]=loop?y[0]:Mathf.Clamp(-raw[n],running?0:-.12f,.38f);
    bank.Add(new BasePerformance.HeightTrack{clip=key,y=y});
    var test=new List<float>();
    for(int j=0;j<n;j+=3){
     a.Play(key,0,(j+.5f)/n);a.Update(0);test.Add(Lowest(perf.body,mesh,vertices)+.5f*(y[j]+y[j+1]));
    }
    lines.Add(FormattableString.Invariant($"{a.name},{key},{test.Count},{raw.Min():F5},{test.Min():F5},{raw.Max():F5},{test.Max():F5}"));
   }
   File.WriteAllText(Root+a.name+"/support.json",JsonUtility.ToJson(new Bank{support=bank.ToArray()}));
  }
  Object.DestroyImmediate(mesh);
  File.WriteAllLines(Proof+"/support.csv",lines);return string.Join("\n",lines);
 }
 public static async System.Threading.Tasks.Task<string> Record(int mode){
  var f=Trial();f.Show(-1);
  string dir=Path.GetFullPath("../../.local/CF3/take"+mode);Directory.CreateDirectory(dir);
  var log=new List<string>{"frame,actor,state,phase,leftY,rightY,rootX,rootZ"};
  int prior=Time.captureFramerate;var bg=Application.runInBackground;
  Application.runInBackground=true;Time.captureFramerate=24;
  try{
   if(mode==2)f.Fight();
   for(int j=0;j<(mode==2?288:432);j++){
    if(mode==1){
     var action=j switch{38=>"Walk",90=>"Run",132=>"Sprint",164=>"Turn",212=>"Attack",252=>"Cast",302=>"Block",333=>"Hit",362=>"Death",_=>null};
     if(j==14||j==35)f.Wear(j==35);
     if(action!=null)foreach(var a in f.party)a.CrossFadeInFixedTime(action,.14f,0,0);
     Aim(Vector3.up*1.16f,j>=362?4.6f:3.34f,j>=38&&j<164?26:9,10);
    }
    await Awaitable.NextFrameAsync();
    foreach(var a in f.party){
     var s=a.GetCurrentAnimatorStateInfo(0);
     log.Add(FormattableString.Invariant($"{j},{a.name},{states.FirstOrDefault(x=>s.shortNameHash==Animator.StringToHash(x))},{s.normalizedTime:F4},{a.GetBoneTransform(HumanBodyBones.LeftFoot).position.y:F4},{a.GetBoneTransform(HumanBodyBones.RightFoot).position.y:F4},{a.transform.position.x:F4},{a.transform.position.z:F4}"));
    }
    Shot(Path.Combine(dir,"frame"+j.ToString("D4")),false,true);
    if(j==28||j==101||j==268)Shot("Motion"+mode+"_"+j);
   }
  }finally{Time.captureFramerate=prior;Application.runInBackground=bg;}
  File.WriteAllLines(Proof+"/motion"+mode+".csv",log);
  if(mode==2)File.WriteAllLines(Proof+"/events.txt",f.battle.events.Select(e=>e.ToString()));
  return mode==2?f.battle.outcome+" "+f.battle.time+" "+f.battle.events.Count:log.Last();
 }
 public static async System.Threading.Tasks.Task<string> Measure(){
  var f=Trial();f.Show(-1);
  bool bg=Application.runInBackground;Application.runInBackground=true;
  var log=new List<string>{"lod,width,height,frames,seconds,ms,p99,drawCalls,triangles,vsync,limit"};
  try{
   for(int i=0;i<3;i++){
    foreach(var a in f.party){a.GetComponent<LODGroup>().ForceLOD(i);a.Play("Walk",0,0);}
    var frames=new List<double>();
    for(int j=0;j<20;j++)await Awaitable.NextFrameAsync();
    double start=Time.realtimeSinceStartupAsDouble,prev=start;
    do{
     await Awaitable.NextFrameAsync();
     double now=Time.realtimeSinceStartupAsDouble;frames.Add((now-prev)*1000);prev=now;
    }while(prev-start<3);
    frames.Sort();
    log.Add(FormattableString.Invariant($"{i},{Screen.width},{Screen.height},{frames.Count},{prev-start:F3},{frames.Average():F3},{frames[(int)(frames.Count*.99)]:F3},{UnityStats.drawCalls},{UnityStats.triangles},{QualitySettings.vSyncCount},{Application.targetFrameRate}"));
   }
  }finally{foreach(var a in f.party)a.GetComponent<LODGroup>().ForceLOD(-1);Application.runInBackground=bg;}
  File.WriteAllLines(Proof+"/performance.csv",log);return string.Join("\n",log);
 }
 public static string Configure(){
var report=new System.Collections.Generic.List<string>{"id,map,width,height,format,sRGB,mipLevels,aniso,filter"};
foreach(var race in new[]{"Orc","Troll"}){
 string d="Assets/DungeonSovereign/Art/CFMesh/Bases/"+race+"/";
 for(int i=0;i<3;i++){
  string file=d+"Body"+i+".fbx";
  var m=(UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(file);
  m.animationType=UnityEditor.ModelImporterAnimationType.Human;
  m.avatarSetup=UnityEditor.ModelImporterAvatarSetup.CreateFromThisModel;m.importAnimation=false;
  m.importNormals=UnityEditor.ModelImporterNormals.Import;m.importTangents=UnityEditor.ModelImporterTangents.CalculateMikk;
  m.importBlendShapes=true;m.isReadable=true;m.meshCompression=UnityEditor.ModelImporterMeshCompression.Off;m.optimizeGameObjects=false;m.SaveAndReimport();
 }
 foreach(var k in new[]{"BaseColor","Normal","MetallicSmoothness","Iris"}){
  string file=d+k+".png";bool normal=k=="Normal";int sz=k=="Iris"?1024:k=="MetallicSmoothness"?2048:4096;
  var m=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(file);
  m.sRGBTexture=k=="BaseColor"||k=="Iris";m.textureType=normal?UnityEditor.TextureImporterType.NormalMap:UnityEditor.TextureImporterType.Default;
  m.mipmapEnabled=true;m.anisoLevel=8;m.filterMode=UnityEngine.FilterMode.Trilinear;m.maxTextureSize=sz;
  var p=m.GetPlatformTextureSettings("Standalone");p.overridden=true;p.maxTextureSize=sz;p.format=normal?UnityEditor.TextureImporterFormat.BC5:UnityEditor.TextureImporterFormat.BC7;
  m.SetPlatformTextureSettings(p);m.SaveAndReimport();
  var t=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(file);report.Add($"{race},{k},{t.width},{t.height},{t.format},{t.isDataSRGB},{t.mipmapCount},{t.anisoLevel},{t.filterMode}");
 }
}
System.IO.File.WriteAllLines("../../reports/U09-CF/review/cp003/import.csv",report);
return string.Join("\n",report);
 }

}}