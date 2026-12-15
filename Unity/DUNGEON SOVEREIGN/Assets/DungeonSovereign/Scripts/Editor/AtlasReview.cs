using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using DungeonSovereign.Characters;
using Object=UnityEngine.Object;
namespace DungeonSovereign.EditorTools {
public static partial class BaseReview {
 const string Atlas=DS+"Art/CFMesh/Atlas/";
 static string Output=>Path.GetFullPath("../../reports/U09-CF/review/cp004/");
 const string PilotScene=DS+"Scenes/Characters/CF_Atlas.unity";

 public static string ConfigureAtlas(){
UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceSynchronousImport);

var report=new System.Collections.Generic.List<string>{"id,map,width,height,format,sRGB,mipLevels,aniso,filter"};
foreach(var race in new[]{"Orc","Troll"}){
 string d="Assets/DungeonSovereign/Art/CFMesh/Atlas/"+race+"/";
 for(int i=0;i<3;i++){
  string file=d+"Body"+i+".fbx";
  var m=(UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(file);
  m.animationType=UnityEditor.ModelImporterAnimationType.Human;
  m.avatarSetup=UnityEditor.ModelImporterAvatarSetup.CreateFromThisModel;m.importAnimation=false;
  m.importNormals=UnityEditor.ModelImporterNormals.Import;m.importTangents=UnityEditor.ModelImporterTangents.CalculateMikk;
  m.importBlendShapes=true;m.isReadable=true;m.meshCompression=UnityEditor.ModelImporterMeshCompression.Off;m.optimizeGameObjects=false;m.SaveAndReimport();
 }
 foreach(var k in new[]{"Iris"}){
  string file=d+k+".png";bool normal=k=="Normal";int sz=k=="Iris"?1024:k=="MetallicSmoothness"?2048:4096;
  var m=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(file);
  m.sRGBTexture=k=="BaseColor"||k=="Iris";m.textureType=normal?UnityEditor.TextureImporterType.NormalMap:UnityEditor.TextureImporterType.Default;
  m.mipmapEnabled=true;m.anisoLevel=8;m.filterMode=UnityEngine.FilterMode.Trilinear;m.maxTextureSize=sz;
  var p=m.GetPlatformTextureSettings("Standalone");p.overridden=true;p.maxTextureSize=sz;p.format=normal?UnityEditor.TextureImporterFormat.BC5:UnityEditor.TextureImporterFormat.BC7;
  m.SetPlatformTextureSettings(p);m.SaveAndReimport();
  var t=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(file);report.Add($"{race},{k},{t.width},{t.height},{t.format},{t.isDataSRGB},{t.mipmapCount},{t.anisoLevel},{t.filterMode}");
 }
}
System.IO.File.WriteAllLines("../../reports/U09-CF/review/cp004/import.csv",report);
return string.Join("\n",report);
 }
 static string EyeFrame(string key,GameObject g,string tag){
  var f=g.GetComponent<BasePerformance>();
  var r=f.body;
  r.updateWhenOffscreen=true;r.forceMatrixRecalculationPerRender=true;
  var idx=r.sharedMesh.GetBlendShapeIndex("Blink");
  g.GetComponent<LODGroup>().ForceLOD(0);
  var at=Vector3.up*(f.height-.165f);
  Aim(at,.44f);
  foreach(int w in new[]{0,55,100}){
   r.SetBlendShapeWeight(idx,w);
   Shot(Output+key+tag+w,true);
  }
  r.SetBlendShapeWeight(idx,0);Aim(at,.48f,48);Shot(Output+key+tag+"Side",true);
  Aim(Vector3.up*f.height*.5f,f.height*1.07f);Shot(Output+key+tag+"Body");
  var a=g.GetComponent<Animator>();
  if(key=="Troll"){
   Aim(new Vector3(-1.12f,1.906f,-.109f),.32f,0,89);
   Shot(Output+key+tag+"Hand",true);
  }
  var mapped=Enum.GetValues(typeof(HumanBodyBones)).Cast<HumanBodyBones>().Where(b=>b<HumanBodyBones.LastBone && a.GetBoneTransform(b)!=null).ToArray();
  File.WriteAllLines(Output+key+tag+"Rig.txt",mapped.Select(b=>b+" = "+a.GetBoneTransform(b).name));
  g.GetComponent<LODGroup>().ForceLOD(-1);
  r.updateWhenOffscreen=false;
  return key+" "+tag+" "+mapped.Length+" "+r.sharedMesh.vertexCount;
 }
 public static string ReviewAtlas(){
  var report=new List<string>();
  foreach(var k in new[]{"Orc","Troll"}){
   Stage();
   var old=Make(k);
   report.Add(EyeFrame(k,old,"Before"));Object.DestroyImmediate(old);
   var go=Make(k,true);var perf=go.GetComponent<BasePerformance>();
   perf.portraitMotion=true;perf.support=JsonUtility.FromJson<Bank>(File.ReadAllText(Root+k+"/support.json")).support;
   var bind=go.AddComponent<IdentityBinding>();bind.raceId=k.ToLowerInvariant();
   bind.sex=k=="Orc"?BodySex.Male:BodySex.Female;
   bind.modelId="CF3-"+k.ToUpperInvariant()+"-"+k.ToUpperInvariant();
   bind.materialId=k+".skin.01";bind.headId=k+".head.01";bind.wristsId=k+".ridge.01";
   report.Add(EyeFrame(k,go,"After"));
   var v=bind.DefaultLook("fixture."+bind.raceId+".04");
   var seen=v.Save();
   var replay=VisualIdentity.Load(seen,v.heroId);
   if(replay.Save()!=seen||!bind.TryApply(replay))throw new InvalidDataException(k);
   File.WriteAllText(Output+k+"Identity.json",seen);
   File.WriteAllText(Output+k+"Portrait.json",JsonUtility.ToJson(bind.Describe(0),true));
   PrefabUtility.SaveAsPrefabAsset(go,Atlas+k+"/PF_"+k+".prefab");
  }
  Stage();
  var f=Camera.main.gameObject.AddComponent<BaseTrial>();
  f.catalog=U05ArchitectContent.Load();
  f.view=f.gameObject.AddComponent<DungeonSovereign.Architect.View.EncounterView>();
  f.party=new[]{"Orc","Troll"}.Select(k=>((GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Atlas+k+"/PF_"+k+".prefab"))).GetComponent<Animator>()).ToArray();
  f.enemies=new[]{"HEALER","ROGUE","HUNTER","SkelA","SkelB"}.Select(k=>{
   var o=Spawn(DS+"Prefabs/Characters/"+(k.StartsWith("Skel")?"Creatures/PF_U09_CRE_SKEL_SWORD":"Heroes/PF_U09_HERO_"+k)+".prefab");
   o.SetActive(false);return o;
  }).ToArray();
  var plane=GameObject.CreatePrimitive(PrimitiveType.Plane);
  plane.transform.localScale=Vector3.one*4;
  plane.GetComponent<MeshRenderer>().sharedMaterial=Load<Material>(Root+"Court.mat");
  var surface=plane.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
  surface.navMeshData=Load<UnityEngine.AI.NavMeshData>(Root+"Ground.asset");surface.AddData();
  f.Show(-1);
  AssetDatabase.SaveAssets();
  return string.Join("\n",report)+" "+EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),PilotScene);
 }
 [Serializable] public class BoundarySample {public float angle,u,v;}
 [Serializable] public class Margin {public BoundarySample[] samples;}
 public static string BakeLidAtlas(){
  foreach(string key in new[]{"Orc","Troll"}){
   bool orc=key=="Orc";string path=Atlas+key+"/";
   int cx=orc?4032:1322,cy=orc?4032:4053;
   foreach(string map in new[]{"BaseColor","Normal","MetallicSmoothness"}){
    string png=path+map+".png";
    var source=Root+key+"/"+map+".png";
    var t=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
    if(!t.LoadImage(File.ReadAllBytes(source)))throw new InvalidDataException(source);
    int s=4096/t.width;
    var margin=JsonUtility.FromJson<Margin>(File.ReadAllText("../../.local/CF4/Import/"+key+"/Margin.json"));
    var edge=new Color[128];
    for(int i=0;i<128;i++){
     float theta=(i+.5f)*Mathf.PI/64-Mathf.PI;
     Color sum=Color.clear;float total=0;
     foreach(var q in margin.samples){
      float w=Mathf.Exp((Mathf.Cos(q.angle-theta)-1)*54);
      sum+=w*t.GetPixelBilinear(q.u,q.v);total+=w;
     }
     edge[i]=sum/total;
    }
    var top=orc?new Color(.47f,.417f,.224f):new Color(.41f,.326f,.466f);
    var bottom=orc?new Color(.56f,.505f,.287f):new Color(.47f,.555f,.674f);
    for(int y=(cy-38)/s;y<(cy+38)/s;y++)
    for(int x=(cx-38)/s;x<(cx+38)/s;x++){
     float u=x*s-cx,v=y*s-cy,rad=Mathf.Sqrt(u*u+v*v);
     float t0=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-9,9,v));
     float shade=Mathf.Lerp(.48f,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(15,26,rad)));
     float noise=Mathf.PerlinNoise(u*.5f+50,v*.5f+50)-.5f;
     Color skin=Color.Lerp(bottom,top,t0)*(shade+noise*.055f);
     skin.a=1;
     int bin=Mathf.Clamp((int)(64+Mathf.Atan2(v,u)*64/Mathf.PI),0,127);
     skin=Color.Lerp(skin,edge[bin],Mathf.SmoothStep(0,1,Mathf.InverseLerp(20,31,rad)));
     t.SetPixel(x,y,map=="BaseColor"?skin:map=="Normal"?new Color(.5f,.5f,1f,1f):new Color(0,1,0,.37f));
    }
    File.WriteAllBytes(png,t.EncodeToPNG());Object.DestroyImmediate(t);
    AssetDatabase.ImportAsset(png,ImportAssetOptions.ForceSynchronousImport);
    var orig=(TextureImporter)AssetImporter.GetAtPath(source);
    var dest=(TextureImporter)AssetImporter.GetAtPath(png);
    var settings=new TextureImporterSettings();orig.ReadTextureSettings(settings);
    dest.SetTextureSettings(settings);dest.SetPlatformTextureSettings(orig.GetPlatformTextureSettings("Standalone"));
    dest.SaveAndReimport();
   }
   D=path;var mat=Surface("Skin",Load<Texture2D>(path+"BaseColor.png"),1,.58f);
   mat.CopyPropertiesFromMaterial(Load<Material>(Root+key+"/Skin.mat"));
   mat.SetTexture("_BaseMap",Load<Texture2D>(path+"BaseColor.png"));
   mat.SetTexture("_BumpMap",Load<Texture2D>(path+"Normal.png"));
   mat.SetTexture("_MetallicGlossMap",Load<Texture2D>(path+"MetallicSmoothness.png"));
   EditorUtility.SetDirty(mat);
  }
  AssetDatabase.SaveAssets();return "OK";
 }

 public static async System.Threading.Tasks.Task<string> PortraitTest(){
  if(!Application.isPlaying||SceneManager.GetActiveScene().path!=PilotScene)throw new InvalidOperationException(PilotScene);
  var f=Camera.main.GetComponent<BaseTrial>();f.diagnostic=true;
  var dir=Path.GetFullPath("../../.local/CF4/take");Directory.CreateDirectory(dir);
  var log=new List<string>{"frame,heroId,phase,blink,headY,wrists"};
  var bg=Application.runInBackground;int prior=Time.captureFramerate;
  Application.runInBackground=true;Time.captureFramerate=24;
  try{
   for(int i=0;i<2;i++){
    f.Show(i);var a=f.party[i];var b=a.GetComponent<IdentityBinding>();
    var perf=a.GetComponent<BasePerformance>();
    var gear=a.GetComponent<ModularOutfit>();
    string asset=b.raceId=="orc"?"Orc":"Troll";
    var saved=File.ReadAllText(Output+asset+"Identity.json");
    var id=VisualIdentity.Load(saved,"fixture."+b.raceId+".04");
    if(!b.TryApply(id))throw new InvalidOperationException();
    var cap=b.Describe(0);
    a.GetComponent<LODGroup>().ForceLOD(0);
    var head=a.GetBoneTransform(HumanBodyBones.Head);
    var center=head.InverseTransformPoint(Vector3.up*(perf.height-.165f));
    int index=perf.body.sharedMesh.GetBlendShapeIndex("Blink");
    for(int j=0;j<168;j++){
     if(j==120||j==143){
      if(j==120)id.appearance.SetItem(EquipmentSlot.Wrists,"");
      else id=VisualIdentity.Load(saved,b.HeroId);
      if(!b.TryApply(id))throw new InvalidOperationException("gear");
     }
     await Awaitable.NextFrameAsync();
     Vector3 at=head.TransformPoint(center);
     float wide=Mathf.SmoothStep(0,1,Mathf.InverseLerp(91,119,j));
     Aim(Vector3.Lerp(at,Vector3.up*perf.height*.5f,wide),Mathf.Lerp(cap.verticalSpan,perf.height*1.22f,wide),12*Mathf.Sin(j*.037f),2);
     int frame=j+i*168;
     log.Add(FormattableString.Invariant($"{frame},{b.HeroId},{a.GetCurrentAnimatorStateInfo(0).normalizedTime:F4},{perf.body.GetBlendShapeWeight(index):F2},{head.position.y:F4},{gear.IsEquipped("LeftRidge")}"));
     Shot(Path.Combine(dir,"frame"+frame.ToString("D4")),false,true);
     if(j==33||j==133||j==151)Shot(Output+asset+"Live"+j,j==33);
    }
   }
  }finally{Time.captureFramerate=prior;Application.runInBackground=bg;}
  File.WriteAllLines(Output+"portrait.csv",log);return log.Last();
 }

 public static async System.Threading.Tasks.Task<string> FingerTest(){
  if(!Application.isPlaying||SceneManager.GetActiveScene().path!=PilotScene)throw new InvalidOperationException(PilotScene);
  var f=Camera.main.GetComponent<BaseTrial>();f.diagnostic=true;
  foreach(var a in f.party)a.gameObject.SetActive(false);
  var dir=Path.GetFullPath("../../.local/CF4/fingers");Directory.CreateDirectory(dir);
  var log=new List<string>{"frame,side,driven,indexDeltaMM,middleDeltaMM,ringDeltaMM"};
  var bg=Application.runInBackground;int prior=Time.captureFramerate;
  Application.runInBackground=true;Time.captureFramerate=24;
  var go=Spawn(Atlas+"Troll/PF_Troll.prefab");
  var actor=go.GetComponent<Animator>();actor.enabled=false;go.GetComponent<BasePerformance>().sampling=true;
  go.GetComponent<LODGroup>().ForceLOD(0);

  try{
   foreach(var side in new[]{"Left","Right"}){
    var digits=new[]{"Index","Middle","Ring"};
    var bones=digits.SelectMany(x=>new[]{"Proximal","Intermediate","Distal"}.Select(j=>actor.GetBoneTransform((HumanBodyBones)Enum.Parse(typeof(HumanBodyBones),side+x+j)))).ToArray();
    var rest=bones.Select(b=>b.localRotation).ToArray();
    var axis=Vector3.Cross((bones[2].position-bones[0].position).normalized,Vector3.down).normalized;
    Aim((bones[0].position+bones[8].position)/2+Vector3.down*.038f,.385f,0,45);
    var baseline=bones.Where((b,i)=>i%3==2).Select(b=>b.position).ToArray();
    // Only the diagnostic pose driver acts here. No IK, equipment or grip is implied.
    for(int j=0;j<96;j++){
     int digit=j/24;
     float curl=Mathf.Pow(Mathf.Sin(Mathf.PI*(j%24)/23),2);
     for(int k=0;k<bones.Length;k++)bones[k].localRotation=rest[k];
     for(int k=bones.Length-1;k>=0;k--)
      if(digit==3||digit==k/3)bones[k].rotation=Quaternion.AngleAxis(curl*(k%3==1?54:31),axis)*bones[k].rotation;
     await Awaitable.NextFrameAsync();
     var mm=baseline.Select((v,i)=>Vector3.Distance(v,bones[3*i+2].position)*1000).ToArray();
     int frame=j+(side=="Left"?0:96);
     log.Add(FormattableString.Invariant($"{frame},{side},{digit},{mm[0]:F3},{mm[1]:F3},{mm[2]:F3}"));
     Shot(Path.Combine(dir,"frame"+frame.ToString("D4")),false,true);
     if(j%24==12||j==0)Shot(Output+side+"Curl"+j,true);
    }
   }
  }finally{Time.captureFramerate=prior;Application.runInBackground=bg;Object.Destroy(go);}
  File.WriteAllLines(Output+"fingers.csv",log);return log.Last();
 }

}}
