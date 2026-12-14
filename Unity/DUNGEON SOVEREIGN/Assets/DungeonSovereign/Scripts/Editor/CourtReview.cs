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
public static class CourtReview {
 const string DS="Assets/DungeonSovereign/";
 const string D=DS+"Art/CFMesh/Court/";
 const string Scene=DS+"Scenes/Characters/CF_Court.unity";
 static string Proof=>Path.GetFullPath("../../reports/U09-CF/review/cp002");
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
 static void Configure(){
  AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  for(int i=0;i<3;i++){
   var m=(ModelImporter)AssetImporter.GetAtPath(D+"Mage"+i+".fbx");
   if(m.animationType==ModelImporterAnimationType.Human)continue;
   m.materialImportMode=ModelImporterMaterialImportMode.None;m.animationType=ModelImporterAnimationType.Human;
   m.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;m.importAnimation=false;
   m.importNormals=ModelImporterNormals.Import;m.importTangents=ModelImporterTangents.CalculateMikk;
   m.meshCompression=ModelImporterMeshCompression.Off;m.optimizeGameObjects=false;m.SaveAndReimport();
  }
  var lines=new List<string>{"map,width,height,format,sRGB,mipLevels,aniso,filter"};
  foreach(var k in new[]{"BaseColor","Normal","MetallicSmoothness","Sunweave"}){
   bool normal=k=="Normal";string file=k=="Sunweave"?D+"Sunweave.png":D+k+".png";
   if(!File.Exists(file))File.Copy(DS+"Art/Characters/Heroes/HERO-MAGE/T_HERO_MAGE_"+k+".png",file);
   AssetDatabase.ImportAsset(file);
   var m=(TextureImporter)AssetImporter.GetAtPath(file);
   m.sRGBTexture=k=="BaseColor"||k=="Sunweave";m.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
   m.mipmapEnabled=true;m.anisoLevel=8;m.filterMode=FilterMode.Trilinear;m.maxTextureSize=4096;
   var p=m.GetPlatformTextureSettings("Standalone");p.overridden=true;p.maxTextureSize=4096;p.format=normal?TextureImporterFormat.BC5:TextureImporterFormat.BC7;
   m.SetPlatformTextureSettings(p);m.SaveAndReimport();
   var t=Load<Texture2D>(file);lines.Add($"{k},{t.width},{t.height},{t.format},{t.isDataSRGB},{t.mipmapCount},{t.anisoLevel},{t.filterMode}");
  }
  File.WriteAllLines(Proof+"/import.csv",lines);
 }
 static GameObject Mage(){
  var o=Spawn(D+"Mage0.fbx");o.name="Meridian";
  var posture=o.AddComponent<HeadPosture>();posture.maxDown=6;posture.neckShare=.33f;
  var a=o.GetComponent<Animator>();if(!a.avatar.isValid||!a.isHuman)throw new InvalidOperationException("avatar");
  var tex=Load<Texture2D>(D+"Sunweave.png");
  var lod=o.AddComponent<LODGroup>();var levels=new LOD[3];
  var mat=Surface("Court",Load<Texture2D>(D+"BaseColor.png"),1,.84f);
  mat.SetTexture("_BumpMap",Load<Texture2D>(D+"Normal.png"));mat.SetTexture("_MetallicGlossMap",Load<Texture2D>(D+"MetallicSmoothness.png"));
  mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_BumpScale",.9f);
  var head=a.GetBoneTransform(HumanBodyBones.Head);
  var trims=new List<Renderer>();
  var far=Spawn(D+"SunweaveFar.fbx");far.name="Slot_BunFar";far.transform.SetParent(head,true);
  var low=far.GetComponentInChildren<MeshRenderer>();low.sharedMaterial=Surface("Sunweave",tex,0,.36f);
  foreach(string name in new[]{"Sunweave","Meridian","Iris"}){
   var part=Spawn(D+name+".fbx");part.name="Slot_"+name;part.transform.SetParent(head,true);
   var r=part.GetComponentInChildren<MeshRenderer>();r.sharedMaterial=Surface(name,tex,name=="Meridian"?.74f:0,name=="Iris"?.68f:.36f);
   trims.Add(r);
  }
  var body=o.GetComponentInChildren<SkinnedMeshRenderer>();body.sharedMaterial=mat;
  var bones=o.GetComponentsInChildren<Transform>().GroupBy(b=>b.name).ToDictionary(b=>b.Key,b=>b.First());
  for(int i=0;i<3;i++){
   var r=body;
   if(i>0){
    var src=Load<GameObject>(D+"Mage"+i+".fbx").GetComponentInChildren<SkinnedMeshRenderer>();
    r=new GameObject("Body"+i).AddComponent<SkinnedMeshRenderer>();
    r.transform.SetParent(body.transform,false);r.sharedMesh=src.sharedMesh;r.bones=src.bones.Select(b=>bones[b.name]).ToArray();
    r.rootBone=body.rootBone;r.sharedMaterial=mat;r.localBounds=body.localBounds;
   }
   r.forceMatrixRecalculationPerRender=true;
   levels[i]=new LOD(new[]{.33f,.14f,.001f}[i],new Renderer[]{r}.Concat(i==0?trims.ToArray():new Renderer[]{low,trims[1]}).ToArray());
  }
  lod.SetLODs(levels);lod.RecalculateBounds();
  return o;
 }
 public static string Portrait(){
  Configure();Stage();
  var m=Mage();var lod=m.GetComponent<LODGroup>();lod.ForceLOD(0);
  var origin=Spawn(DS+"Prefabs/Characters/Heroes/PF_U09_HERO_MAGE.prefab");
  origin.transform.localScale=Vector3.one;
  var r=m.GetComponentInChildren<SkinnedMeshRenderer>();var pbr=r.sharedMaterial;
  var look=new Vector3(0,1.9009354f-.172f,0);
  Aim(look,.54f);m.SetActive(false);Shot("Before",true);origin.SetActive(false);m.SetActive(true);
  var slots=m.GetComponentsInChildren<MeshRenderer>();
  foreach(var s in slots)s.enabled=false;
  var raw=new Material(Shader.Find("Universal Render Pipeline/Unlit"));raw.mainTexture=pbr.mainTexture;
  r.sharedMaterial=raw;Shot("Unity",true);r.sharedMaterial=pbr;
  foreach(var s in slots)s.enabled=true;lod.ForceLOD(0);
  Shot("After",true);
  Aim(look,.54f,52);Shot("Profile",true);
  Aim(look,.54f,145);Shot("Knot",true);
  Aim(new Vector3(0,1.02f,0),2.18f);
  for(int i=0;i<3;i++){lod.ForceLOD(i);Shot("LOD"+i);}
  lod.ForceLOD(-1);AssetDatabase.SaveAssets();
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  return "Portrait complete";
 }

 static readonly Dictionary<string,string> Clips=new(){
  {"Idle","Idle_Loop"},{"Walk","Walk_Loop"},{"Run","Jog_Fwd_Loop"},{"Sprint","Sprint_Loop"},{"Turn","sword and shield 180 turn"},
  {"Strafe","left strafe walking"},{"Sword","Sword_Attack"},{"Heavy","great sword attack"},{"Shield","sword and shield slash"},
  {"Block","sword and shield block"},{"Dodge","Roll"},{"Cast","Standing 1H Magic Attack 01"},{"Heal","Wide Arm Spell Casting"},
  {"Hit","Hit_Chest"},{"Death","Death01"},{"Pickup","PickUp_Table"},{"Rite","Standing 2H Magic Area Attack 01"},
  {"Ready","sword and shield idle"},{"Rush","sword and shield run"},{"Spell","Spell_Simple_Idle_Loop"},
  {"Claw","Zombie_Scratch"},{"Track","Walk_Formal_Loop"},{"Alert","Sword_Idle"}
 };
 static AnimatorController Motion(){
  var ctl=AssetDatabase.LoadAssetAtPath<AnimatorController>(D+"Court.controller");
  if(!ctl)ctl=AnimatorController.CreateAnimatorControllerAtPath(D+"Court.controller");
  var sm=ctl.layers[0].stateMachine;
  var all=AssetDatabase.FindAssets("t:Model",new[]{DS+"Art/Animation/Library"}).SelectMany(g=>AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g))).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToList();
  foreach(var pair in Clips){
   var src=all.First(c=>c.name.Split('|').Last()==pair.Value);
   if(!src.humanMotion)throw new InvalidDataException(pair.Value);
   var st=AnimationUtility.GetAnimationClipSettings(src);
   st.loopBlendPositionY=st.loopBlendPositionXZ=true;st.keepOriginalPositionY=st.keepOriginalPositionXZ=false;st.heightFromFeet=true;
   st.loopBlendOrientation=true;st.keepOriginalOrientation=false;st.orientationOffsetY=0;
   st.loopTime=pair.Value.EndsWith("_Loop")||new[]{"Alert","Ready","Rush","Strafe"}.Contains(pair.Key);
   var copy=Object.Instantiate(src);copy.name=pair.Key;AnimationUtility.SetAnimationClipSettings(copy,st);
   string path=D+pair.Key+".anim";var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
   if(old){EditorUtility.CopySerialized(copy,old);Object.DestroyImmediate(copy);copy=old;}else AssetDatabase.CreateAsset(copy,path);
   var state=sm.states.Select(s=>s.state).FirstOrDefault(s=>s.name==pair.Key)??sm.AddState(pair.Key);
   state.motion=copy;state.writeDefaultValues=true;if(pair.Key=="Idle")sm.defaultState=state;
  }
  return ctl;
 }
 public static string Build(){
  Stage();var motion=Motion();var mage=Mage();var rig=Camera.main.gameObject.AddComponent<CourtMotion>();
  rig.catalog=U05ArchitectContent.Load();rig.profiles=AssetDatabase.LoadAssetAtPath<TextAsset>(D+"support.json");
  rig.idle=new[]{"Ready","Idle","Alert","Idle","Idle","Alert","Alert","Alert","Idle","Idle"};
  rig.attack=new[]{"Shield","Heal","Sword","Cast","Rite","Sword","Sword","Sword","Heavy","Cast"};
  rig.run=new[]{"Rush","Run","Sprint","Run","Run","Run","Run","Run","Run","Run"};
  var subjects=new List<Animator>();
  foreach(string key in new[]{"TANK","HEALER","ROGUE","HUNTER","MAGE","SkelA","SkelB","SkelC","LDR-ORC","LDR-TROLL"}){
   bool leader=key.StartsWith("LDR");var o=key=="MAGE"?mage:leader?Spawn(DS+"Art/CFMesh/"+key+"/"+key+"_Source.prefab"):
   Spawn(DS+"Prefabs/Characters/"+(key.StartsWith("Skel")?"Creatures/PF_U09_CRE_SKEL_SWORD":"Heroes/PF_U09_HERO_"+key)+".prefab");
   o.name=key;o.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
   var a=o.GetComponent<Animator>();a.runtimeAnimatorController=motion;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.applyRootMotion=false;
   foreach(var rr in o.GetComponentsInChildren<SkinnedMeshRenderer>())rr.forceMatrixRecalculationPerRender=true;
   subjects.Add(a);
   if(o==mage){
    rig.accessories=new[]{"Slot_Sunweave","Slot_Meridian","Slot_BunFar"}.Select(n=>o.GetComponentsInChildren<Transform>().First(t=>t.name==n).gameObject).ToArray();
    PrefabUtility.SaveAsPrefabAsset(o,D+"PF_Meridian.prefab");
   }
   o.SetActive(o==mage);
  }
  rig.subjects=subjects.ToArray();
  rig.gear=new[]{"SWORD","KINGDOM_SHIELD","DAGGER","BOW","SWORD","SWORD","SWORD"}.Select(n=>Spawn(DS+"Prefabs/Equipment/U09/PF_U09_ARM_"+n+".prefab")).ToArray();
  var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);plane.name="Ground";plane.transform.localScale=Vector3.one*7;
  var groundPath=D+"SlateCourt.mat";
  var ground=AssetDatabase.LoadAssetAtPath<Material>(groundPath);
  if(!ground){ground=new Material(Load<Material>(DS+"Art/Environment/NecroKit/Materials/M_NK_Floor.mat"));AssetDatabase.CreateAsset(ground,groundPath);}
  ground.SetTextureScale("_BaseMap",Vector2.one*12);ground.SetColor("_BaseColor",new Color(.62f,.66f,.74f));EditorUtility.SetDirty(ground);
  plane.GetComponent<Renderer>().sharedMaterial=ground;
  Aim(Vector3.up*1.04f,2.24f,10,5);
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),Scene);
  return Scene;
 }
 static CourtMotion Rig(){
  if(!Application.isPlaying||SceneManager.GetActiveScene().path!=Scene)throw new InvalidOperationException("Court scene required");
  var f=Camera.main.GetComponent<CourtMotion>();f.diagnostic=true;return f;
 }
 static float Lowest(SkinnedMeshRenderer r,Mesh mesh,List<Vector3> v){
  r.BakeMesh(mesh,true);mesh.GetVertices(v);float low=100;
  var m=r.transform.localToWorldMatrix;
  foreach(var p in v)low=Mathf.Min(low,m.MultiplyPoint3x4(p).y);
  return low;
 }
 public static string Bake(){
  var f=Rig();var tracks=new List<SupportTrack>();
  var mesh=new Mesh();var vertices=new List<Vector3>();var lines=new List<string>{"model,clip,samples,minBefore,minAfter,maxBefore,maxAfter"};
  foreach(int i in new[]{4,8,9,0,1,2,3,5}){
   f.Focus(i);var a=f.subjects[i];var r=a.GetComponentInChildren<SkinnedMeshRenderer>();a.speed=0;
   string[] actions=i switch{0=>new[]{"Shield","Block","Turn"},1=>new[]{"Heal","Pickup"},2=>new[]{"Sword","Strafe","Dodge"},3=>new[]{"Cast"},4=>new[]{"Rite"},5=>new[]{"Sword","Hit","Death"},8=>new[]{"Heavy"},_=>new[]{"Cast"}};
   foreach(string key in new[]{f.idle[i],"Walk",f.run[i],"Sprint"}.Concat(actions).Distinct()){
    bool loop=a.runtimeAnimatorController.animationClips.First(c=>c.name==key).isLooping;
    const int n=72;var raw=new float[n+1];var y=new float[n+1];
    for(int j=0;j<=n;j++){
     a.Play(key,0,(float)j/n);a.Update(0);raw[j]=Lowest(r,mesh,vertices);
    }
    bool running=key=="Run"||key=="Rush"||key=="Sprint"||!loop;
    for(int j=0;j<n;j++){
     // Smooth maximum of required support, never pull an airborne foot down.
     float lift=running?0:-.12f;
     for(int d=-4;d<=4;d++)lift=Mathf.Max(lift,-raw[loop?(j+d+n)%n:Mathf.Clamp(j+d,0,n)]-.0035f*d*d);
     y[j]=Mathf.Clamp(lift+.0012f,-.10f,.17f);
    }
    y[n]=loop?y[0]:Mathf.Clamp(-raw[n],0,.17f);
    var track=new SupportTrack{subject=a.name,loop=loop,state=Animator.StringToHash(key),y=y};
    tracks.Add(track);var adjusted=new List<float>();
    for(int j=0;j<n;j++){
     a.Play(key,0,(j+.5f)/n);a.Update(0);a.GetBoneTransform(HumanBodyBones.Hips).position+=Vector3.up*track.At((j+.5f)/n);
     adjusted.Add(Lowest(r,mesh,vertices));
    }
    lines.Add(FormattableString.Invariant($"{a.name},{key},{n},{raw.Min():F5},{adjusted.Min():F5},{raw.Max():F5},{adjusted.Max():F5}"));
    if(i==5)foreach(string n2 in new[]{"SkelB","SkelC"})tracks.Add(new SupportTrack{subject=n2,loop=loop,state=track.state,y=track.y});
   }
   a.speed=1;
  }
  Object.DestroyImmediate(mesh);
  f.library=new SupportLibrary{tracks=tracks.ToArray()};
  File.WriteAllText(D+"support.json",JsonUtility.ToJson(f.library,true));
  File.WriteAllLines(Proof+"/support.csv",lines);
  return string.Join("\n",lines.Take(13));
 }

 public static async System.Threading.Tasks.Task<string> Review(int mode=0){
  var f=Rig();var c=Camera.main;f.travel=false;
  var root=Path.GetFullPath("../../.local/CF2/take"+mode);Directory.CreateDirectory(root);
  var captureMesh=new Mesh();var captureV=new List<Vector3>();var floorLog=new List<string>{"frame,minY,rootZ,raw,corrected"};
  var log=new List<string>{"frame,actor,state,time,headY,rootY,rootZ,raw,corrected"};
  var cases=new (int i,string key)[]{(4,"Idle"),(4,"Walk"),(4,"Run"),(2,"Sprint"),(0,"Turn"),(2,"Strafe"),(2,"Sword"),(8,"Heavy"),(0,"Shield"),(0,"Block"),(2,"Dodge"),(4,"Rite"),(1,"Heal"),(5,"Hit"),(5,"Death"),(1,"Pickup")};
  if(mode==0){
   foreach(var p in cases){
    f.Focus(p.i);var actor=f.subjects[p.i];actor.speed=0;
    var clip=actor.runtimeAnimatorController.animationClips.First(k=>k.name==p.key);
    var markers=new List<string>{"phase,headPitch,feetMin,hipsY,leftKneeAngle,rightKneeAngle"};
    var mesh=new Mesh();var vertices=new List<Vector3>();
    Aim(Vector3.up*.99f,2.52f,29,6);
    for(int j=0;j<20;j++){
     actor.Play(p.key,0,j/20f);actor.Update(0);f.Apply(p.i);
     var r=actor.GetComponentInChildren<SkinnedMeshRenderer>();float h=Lowest(r,mesh,vertices);
     Vector3 Bone(HumanBodyBones b)=>actor.GetBoneTransform(b).position;
     float Knee(HumanBodyBones up,HumanBodyBones joint,HumanBodyBones foot)=>Vector3.Angle(Bone(up)-Bone(joint),Bone(foot)-Bone(joint));
     markers.Add(FormattableString.Invariant($"{j*.05f:F2},{actor.GetBoneTransform(HumanBodyBones.Head).forward.y:F4},{h:F5},{Bone(HumanBodyBones.Hips).y:F4},{Knee(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot):F2},{Knee(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot):F2}"));
     if(j==4||j==10||j==17){await Awaitable.NextFrameAsync();Shot(Path.Combine(root,p.key+j));}
    }
    File.WriteAllLines(Path.Combine(root,p.key+".csv"),markers);
    Object.DestroyImmediate(mesh);
   }
   f.Focus(4);var a=f.subjects[4];a.speed=0;a.Play("Idle",0,.28f);a.Update(0);
   await Awaitable.NextFrameAsync();
   foreach(var yaw in new[]{0,90,180,35}){
    Aim(Vector3.up*.99f,2.14f,yaw,8);Shot("Mage"+yaw);
   }
   var at=a.GetBoneTransform(HumanBodyBones.Head).position+Vector3.up*.085f;
   Aim(at,.54f,24);Shot("Close",true);
   Aim(Vector3.up*1.35f,.83f,24);Shot("Robe",true);
   for(int i=0;i<5;i++){
    f.Focus(i);var actor=f.subjects[i];actor.speed=0;actor.Play(f.idle[i],0,.38f);actor.Update(0);
    Aim(Vector3.up*.97f,2.24f,23,9);await Awaitable.NextFrameAsync();Shot("Role"+i);
   }
   var snapshots=new[]{("Run",4),("Run",8),("Run",9)};
   foreach(var (key,id) in snapshots){
    f.Focus(id);var ac=f.subjects[id];ac.speed=0;
    var rr=ac.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();var vertices=new List<Vector3>();
    float phase=Enumerable.Range(0,72).OrderBy(n=>{ac.Play(key,0,n/72f);ac.Update(0);return Lowest(rr,mesh,vertices);}).First()/72f;
    Aim(Vector3.up*.89f,2.1f,62,7);
    f.disableCorrection=true;ac.Play(key,0,phase);ac.Update(0);await Awaitable.NextFrameAsync();Shot(ac.name+"Pre");
    f.disableCorrection=false;ac.Play(key,0,phase);ac.Update(0);await Awaitable.NextFrameAsync();Shot(ac.name+"Post");Object.DestroyImmediate(mesh);
   }
   return "16 clips, 320 poses";
  }
  f.disableCorrection=false;if(mode==2)f.Begin();else {f.Focus(4);f.travel=true;}
  int total=mode==2?312:264;
  foreach(var a in f.subjects)a.speed=0;
  await Awaitable.NextFrameAsync();
  Time.captureFramerate=24;
  try{
   for(int j=0;j<total;j++){
    if(mode==2){f.Advance(1f/24);f.FitArena();}
    else{
     var a=f.subjects[4];
     if(j==0||j==24||j==48||j==70)f.Toggle(j<48?1:0);
     if(j==72)a.CrossFadeInFixedTime("Walk",.19f,0,0);
     if(j==122)a.CrossFadeInFixedTime("Run",.24f,0,0);
     if(j==169)a.CrossFadeInFixedTime("Rite",.23f,0,0);
     if(j==236)a.CrossFadeInFixedTime("Idle",.3f,0,0);
     float k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(51,72,j));
     Aim(a.transform.position+Vector3.up*Mathf.Lerp(1.69f,1.02f,k),Mathf.Lerp(.70f,2.38f,k),j<72?23:23+37*Mathf.Sin((j-72)*.021f),4);
    }
    foreach(var a in f.subjects.Where(a=>a.isActiveAndEnabled)){
     a.speed=1;a.Update(1f/24);a.speed=0;

     var s=a.GetCurrentAnimatorStateInfo(0);
     log.Add(FormattableString.Invariant($"{j},{a.name},{s.shortNameHash},{s.normalizedTime:F4},{a.GetBoneTransform(HumanBodyBones.Head).position.y:F4},{a.transform.position.y:F4},{a.transform.position.z:F4},{f.RawSlide:F5},{f.LastSlide:F5}"));
    }
    await Awaitable.NextFrameAsync();
    if(mode==1){
     var m=f.subjects[4];float y=Lowest(m.GetComponentInChildren<SkinnedMeshRenderer>(),captureMesh,captureV);
     floorLog.Add(FormattableString.Invariant($"{j},{y:F5},{m.transform.position.z:F4},{f.RawSlide:F5},{f.LastSlide:F5}"));
    }
    Shot(Path.Combine(root,"frame"+j.ToString("D4")),false,true);
    if(j==101||j==199)Shot("Take"+mode+"_"+j);
   }
  }finally{Time.captureFramerate=0;Object.DestroyImmediate(captureMesh);}
  if(mode==1)File.WriteAllLines(Proof+"/floor.csv",floorLog);
  File.WriteAllLines(Path.Combine(root,"poses.csv"),log);
  if(mode==2)File.WriteAllLines(Proof+"/events.txt",f.Current.events.Select(e=>e.ToString()));
  return mode==2?f.Current.outcome+" "+f.Current.time+" "+f.Current.events.Count:log.Last();
 }

}}