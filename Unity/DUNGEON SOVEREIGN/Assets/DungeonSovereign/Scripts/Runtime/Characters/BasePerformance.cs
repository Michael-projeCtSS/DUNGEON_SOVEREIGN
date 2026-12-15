using System;
using UnityEngine;
namespace DungeonSovereign.Characters {
[RequireComponent(typeof(Animator))]
public sealed class BasePerformance : MonoBehaviour {
 [Serializable] public struct HeightTrack {
  public string clip;
  public float[] y;
 }
 public HeightTrack[] support=Array.Empty<HeightTrack>();
 public Transform[] eyes;
 public SkinnedMeshRenderer body;
 public float height;
 Animator actor;
 Transform hips;
 Quaternion[] forward;
 int blink;
 public bool portraitMotion;
 int[] hashes;
 void Awake(){
  actor=GetComponent<Animator>();
  hips=actor.GetBoneTransform(HumanBodyBones.Hips);
  forward=Array.ConvertAll(eyes,e=>e.localRotation);
  hashes=Array.ConvertAll(support,t=>Animator.StringToHash(t.clip));
  blink=body.sharedMesh.GetBlendShapeIndex("Blink");
 }
 float Floor(AnimatorStateInfo s){
  int i=Array.IndexOf(hashes,s.shortNameHash);
  if(i<0)return 0;
  var y=support[i].y;
  float t=(s.loop?Mathf.Repeat(s.normalizedTime,1):Mathf.Clamp01(s.normalizedTime))*(y.Length-1);
  int j=Mathf.Min(y.Length-2,(int)t);
  return Mathf.Lerp(y[j],y[j+1],t-j);
 }
 public bool sampling;
 void LateUpdate(){
  if(sampling||!actor.enabled||!actor.isInitialized||actor.speed==0)return;
  var state=actor.GetCurrentAnimatorStateInfo(0);
  float offset=Floor(state);
  if(actor.IsInTransition(0))offset=Mathf.Lerp(offset,Floor(actor.GetNextAnimatorStateInfo(0)),actor.GetAnimatorTransitionInfo(0).normalizedTime);
  hips.position+=Vector3.up*offset;
  float time=Time.time+height;
  if(portraitMotion){
   float phase=Mathf.Repeat(time,3.55f);
   float horizontal=phase<1.6f?Mathf.SmoothStep(-1,3,Mathf.InverseLerp(.50f,.63f,phase)):
    Mathf.SmoothStep(3,-1,Mathf.InverseLerp(1.6f,1.76f,phase));
   for(int i=0;i<eyes.Length;i++)
    eyes[i].localRotation=forward[i]*Quaternion.Euler(0,0,horizontal+(i==0?1f:-1f));
   if(blink>=0&&body.isVisible)body.SetBlendShapeWeight(blink,PortraitBlink.Weight(time));
   return;
  }
  float look=Mathf.SmoothStep(-5,5,.5f+Mathf.Sin(time*1.65f)*.5f);
  for(int i=0;i<eyes.Length;i++)eyes[i].localRotation=forward[i]*Quaternion.Euler(0,look,0);
  if(blink>=0&&body.isVisible)body.SetBlendShapeWeight(blink,100*Mathf.Clamp01(1-Mathf.Abs(Mathf.Repeat(time,4.7f)-.15f)/.09f));
 }
}
}
