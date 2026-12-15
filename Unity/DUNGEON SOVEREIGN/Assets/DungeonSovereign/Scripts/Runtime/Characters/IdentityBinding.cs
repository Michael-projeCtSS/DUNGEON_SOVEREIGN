using System;
using UnityEngine;

namespace DungeonSovereign.Characters
{
    // CP004 pilot. Bind each instance once. A failed match must leave the actor untouched.
    // PortraitStudio strips all scripts in component order. Avoid dependencies on sibling scripts.
    public sealed class IdentityBinding : MonoBehaviour
    {
        public string modelId, raceId, headId, materialId, wristsId;
        public BodySex sex;
        public BodyCoverage coverage;
        public string HeroId { get; private set; }

        public VisualIdentity DefaultLook(string heroId)
        {
            var v = new VisualIdentity {heroId=heroId, sex=sex, headId=headId, materialId=materialId,
                appearance=new CharacterAppearance {raceId=raceId, bodyVariantId=modelId}};
            v.appearance.SetItem(EquipmentSlot.Wrists, wristsId);
            return v;
        }

        public bool TryApply(VisualIdentity v)
        {
            if (v == null || !GetComponent<ModularOutfit>()) return false;
            v.Validate();
            var a=v.appearance;
            if ((HeroId!=null && HeroId!=v.heroId) || v.sex!=sex || a.raceId!=raceId || a.bodyVariantId!=modelId ||
                v.headId!=headId || v.materialId!=materialId || a.skinTone!=0 || a.eyeColor!=0 || a.hairColor!=0 ||
                a.faceVariant!=0 || !string.IsNullOrEmpty(a.hairId) || !string.IsNullOrEmpty(a.facialHairId)) return false;
            foreach (var e in a.equipment)
                if (e.slot!=EquipmentSlot.Wrists || e.itemId!=wristsId) return false;
            var outfit=GetComponent<ModularOutfit>();
            var l=outfit.Find("LeftRidge"); var r=outfit.Find("RightRidge");
            if (l==null || r==null || !l.renderer || !r.renderer) return false;
            var wear=a.ItemIn(EquipmentSlot.Wrists)==wristsId;
            if (l.equipped!=wear || r.equipped!=wear) outfit.SetSlot(EquipmentSlot.Wrists,wear);
            HeroId=v.heroId;
            return true;
        }

        public PortraitCapabilities Describe(int lod)
        {
            if (lod<0 || lod>2) throw new ArgumentOutOfRangeException(nameof(lod));
            var a=GetComponent<Animator>();
            var f=GetComponent<BasePerformance>();
            bool mapped=a && a.avatar && a.avatar.isValid && a.isHuman;
            bool lids=lod==0 && f && f.body && f.body.sharedMesh && f.body.sharedMesh.GetBlendShapeIndex("Blink")>=0;
            return new PortraitCapabilities {
                lod=lod, head=mapped && a.GetBoneTransform(HumanBodyBones.Head),
                neck=mapped && a.GetBoneTransform(HumanBodyBones.Neck),
                eyeLeft=f && f.eyes?.Length==2 && f.eyes[0], eyeRight=f && f.eyes?.Length==2 && f.eyes[1],
                blink=lids, eyelids=lids, jaw=false, visemes=Array.Empty<string>(),
                expressions=Array.Empty<string>(), centerBelowCrown=.165f,
                verticalSpan=raceId=="troll"?.53f:.48f
            };
        }
    }
}
